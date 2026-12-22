using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SatorImaging.MeticulousAnalyzer.Analysis.LinqFusion
{
    public sealed class FusionPlan
    {
        public ParsedLinqChain Chain { get; }
        public FusionContext Context { get; }
        public LoopOutputMode OutputMode { get; }
        public LoopGenerationResult? GeneratedLoop { get; }
        public StatementSyntax? AnchorStatement { get; }
        public MethodGenerationResult? MethodResult { get; }
        public BlockSyntax? LocalFunctionHostBlock { get; }
        public TypeDeclarationSyntax? HelperMethodHostType { get; }
        public SyntaxNode? ExtensionContainer { get; }
        public bool SkipExtensionMethodDeclaration { get; }

        public FusionPlan(
            ParsedLinqChain chain,
            FusionContext context,
            LoopGenerationResult generatedLoop,
            StatementSyntax anchorStatement)
        {
            Chain = chain;
            Context = context;
            OutputMode = LoopOutputMode.Inline;
            GeneratedLoop = generatedLoop;
            AnchorStatement = anchorStatement;
        }

        public FusionPlan(
            ParsedLinqChain chain,
            FusionContext context,
            LoopOutputMode outputMode,
            MethodGenerationResult methodResult,
            BlockSyntax? localFunctionHostBlock = null,
            TypeDeclarationSyntax? helperMethodHostType = null,
            SyntaxNode? extensionContainer = null,
            bool skipExtensionMethodDeclaration = false)
        {
            Chain = chain;
            Context = context;
            OutputMode = outputMode;
            MethodResult = methodResult;
            LocalFunctionHostBlock = localFunctionHostBlock;
            HelperMethodHostType = helperMethodHostType;
            ExtensionContainer = extensionContainer;
            SkipExtensionMethodDeclaration = skipExtensionMethodDeclaration;
        }
    }

    /// <summary>
    /// High-level facade for wiring LINQ fusion into existing Roslyn analyzers, refactorings,
    /// or batch code-fix suites without coupling to a specific DiagnosticAnalyzer or CodeFixProvider.
    /// </summary>
    public interface ILinqFusionEngine
    {
        LinqFusionOptions Options { get; }

        bool CanFuse(InvocationExpressionSyntax invocation, SemanticModel semanticModel, out ParsedLinqChain? chain);

        bool TryCreateFusionPlan(
            InvocationExpressionSyntax invocation,
            SemanticModel semanticModel,
            out FusionPlan? plan);

        SyntaxNode ApplyFusionPlan(SyntaxNode root, FusionPlan plan, SyntaxAnnotation? formattingAnnotation = null);
    }

    /// <summary>
    /// Default pure-Roslyn implementation of ILinqFusionEngine.
    /// Supports Inline statement lowering, HelperMethod, LocalFunction, and ExtensionMethod (items.LinqFusion_*).
    /// </summary>
    public sealed class LinqFusionEngine : ILinqFusionEngine
    {
        public LinqFusionOptions Options { get; }

        public LinqFusionEngine(LinqFusionOptions? options = null)
        {
            Options = options ?? LinqFusionOptions.AllSupported();
        }

        public bool CanFuse(InvocationExpressionSyntax invocation, SemanticModel semanticModel, out ParsedLinqChain? chain)
        {
            if (!LinqChainParser.TryParseChain(invocation, semanticModel, Options, out chain) || chain == null)
            {
                return false;
            }

            if (Options.OutputMode == LoopOutputMode.Inline)
            {
                return TryResolveTargetContext(invocation, semanticModel, chain.ResultType, out _, out _);
            }

            return CanExtractMethod(invocation, semanticModel, chain, Options.OutputMode, out _, out _, out _);
        }

        public bool TryCreateFusionPlan(
            InvocationExpressionSyntax invocation,
            SemanticModel semanticModel,
            out FusionPlan? plan)
        {
            plan = null;
            if (!LinqChainParser.TryParseChain(invocation, semanticModel, Options, out ParsedLinqChain? chain) || chain == null)
            {
                return false;
            }

            if (Options.OutputMode != LoopOutputMode.Inline)
            {
                return TryCreateMethodFusionPlan(invocation, semanticModel, chain, Options.OutputMode, out plan);
            }

            if (!TryResolveTargetContext(
                    invocation,
                    semanticModel,
                    chain.ResultType,
                    out FusionContext? context,
                    out StatementSyntax? anchorStatement) ||
                context == null ||
                anchorStatement == null)
            {
                return false;
            }

            LinqOp[] opsArray = ToArray(chain.Operations);
            LoopGenerationResult loopResult = LinqLoopGenerator.GenerateLoop(context, opsArray);
            plan = new FusionPlan(chain, context, loopResult, anchorStatement);
            return true;
        }

        public SyntaxNode ApplyFusionPlan(
            SyntaxNode root,
            FusionPlan plan,
            SyntaxAnnotation? formattingAnnotation = null)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (plan == null) throw new ArgumentNullException(nameof(plan));

            if (plan.OutputMode != LoopOutputMode.Inline && plan.MethodResult != null)
            {
                return ApplyMethodFusionPlan(root, plan, formattingAnnotation);
            }

            StatementSyntax anchor = plan.AnchorStatement!;
            ImmutableArray<StatementSyntax> generated = plan.GeneratedLoop!.Statements;

            StatementSyntax[] annotated = new StatementSyntax[generated.Length];
            for (int i = 0; i < generated.Length; i++)
            {
                annotated[i] = formattingAnnotation != null
                    ? generated[i].WithAdditionalAnnotations(formattingAnnotation)
                    : generated[i];
            }

            if (plan.Context.TargetKind == FusionTargetKind.ReturnStatement ||
                plan.Context.TargetKind == FusionTargetKind.LocalDeclaration ||
                plan.Context.TargetKind == FusionTargetKind.AssignmentStatement)
            {
                if (annotated.Length > 0)
                {
                    annotated[0] = annotated[0].WithLeadingTrivia(anchor.GetLeadingTrivia());
                }

                if (anchor.Parent is BlockSyntax)
                {
                    return root.ReplaceNode(anchor, annotated);
                }

                BlockSyntax block = SyntaxFactory.Block(annotated);
                if (formattingAnnotation != null)
                {
                    block = block.WithAdditionalAnnotations(formattingAnnotation);
                }

                return root.ReplaceNode(anchor, block);
            }

            // NestedExpression (e.g. `if (src.Where(...).Any())`)
            StatementSyntax rewrittenAnchor = anchor.ReplaceNode(
                plan.Chain.RootInvocation,
                plan.GeneratedLoop.ResultExpression!.WithTriviaFrom(plan.Chain.RootInvocation));

            if (formattingAnnotation != null)
            {
                rewrittenAnchor = rewrittenAnchor.WithAdditionalAnnotations(formattingAnnotation);
            }

            var combined = new StatementSyntax[annotated.Length + 1];
            for (int i = 0; i < annotated.Length; i++)
            {
                combined[i] = annotated[i];
            }
            combined[annotated.Length] = rewrittenAnchor;

            if (combined.Length > 0)
            {
                combined[0] = combined[0].WithLeadingTrivia(anchor.GetLeadingTrivia());
            }

            if (anchor.Parent is BlockSyntax)
            {
                return root.ReplaceNode(anchor, combined);
            }

            BlockSyntax wrapped = SyntaxFactory.Block(combined);
            if (formattingAnnotation != null)
            {
                wrapped = wrapped.WithAdditionalAnnotations(formattingAnnotation);
            }

            return root.ReplaceNode(anchor, wrapped);
        }

        private SyntaxNode ApplyMethodFusionPlan(
            SyntaxNode root,
            FusionPlan plan,
            SyntaxAnnotation? formattingAnnotation)
        {
            MethodGenerationResult methodResult = plan.MethodResult!;
            InvocationExpressionSyntax callExpr = methodResult.CallExpression
                .WithTriviaFrom(plan.Chain.RootInvocation);

            if (formattingAnnotation != null)
            {
                callExpr = callExpr.WithAdditionalAnnotations(formattingAnnotation);
            }

            if (plan.OutputMode == LoopOutputMode.LocalFunction &&
                methodResult.LocalFunction != null &&
                plan.LocalFunctionHostBlock != null)
            {
                BlockSyntax hostBlock = plan.LocalFunctionHostBlock;
                BlockSyntax updatedBlock = hostBlock.ReplaceNode(plan.Chain.RootInvocation, callExpr);

                LocalFunctionStatementSyntax localFunc = formattingAnnotation != null
                    ? methodResult.LocalFunction.WithAdditionalAnnotations(formattingAnnotation)
                    : methodResult.LocalFunction;

                updatedBlock = updatedBlock.AddStatements(localFunc);
                return root.ReplaceNode(hostBlock, updatedBlock);
            }

            if (plan.OutputMode == LoopOutputMode.HelperMethod &&
                methodResult.HelperMethod != null &&
                plan.HelperMethodHostType != null)
            {
                TypeDeclarationSyntax hostType = plan.HelperMethodHostType;
                TypeDeclarationSyntax updatedType = hostType.ReplaceNode(plan.Chain.RootInvocation, callExpr);

                MethodDeclarationSyntax helperMethod = formattingAnnotation != null
                    ? methodResult.HelperMethod.WithAdditionalAnnotations(formattingAnnotation)
                    : methodResult.HelperMethod;

                updatedType = updatedType.AddMembers(helperMethod);
                return root.ReplaceNode(hostType, updatedType);
            }

            if (plan.OutputMode == LoopOutputMode.ExtensionMethod &&
                methodResult.HelperMethod != null &&
                plan.ExtensionContainer != null)
            {
                if (plan.ExtensionContainer is NamespaceDeclarationSyntax nsDecl)
                {
                    NamespaceDeclarationSyntax updatedNs = nsDecl.ReplaceNode(plan.Chain.RootInvocation, callExpr);
                    if (!plan.SkipExtensionMethodDeclaration)
                    {
                        MethodDeclarationSyntax extMethod = formattingAnnotation != null
                            ? methodResult.HelperMethod.WithAdditionalAnnotations(formattingAnnotation)
                            : methodResult.HelperMethod;
                        updatedNs = AddOrAppendExtensionClass(
                            updatedNs,
                            updatedNs.Members,
                            (container, member) => container.AddMembers(member),
                            extMethod,
                            formattingAnnotation);
                    }
                    return root.ReplaceNode(nsDecl, updatedNs);
                }

                if (plan.ExtensionContainer is CompilationUnitSyntax compUnit)
                {
                    CompilationUnitSyntax updatedUnit = compUnit.ReplaceNode(plan.Chain.RootInvocation, callExpr);
                    if (!plan.SkipExtensionMethodDeclaration)
                    {
                        MethodDeclarationSyntax extMethod = formattingAnnotation != null
                            ? methodResult.HelperMethod.WithAdditionalAnnotations(formattingAnnotation)
                            : methodResult.HelperMethod;
                        updatedUnit = AddOrAppendExtensionClass(
                            updatedUnit,
                            updatedUnit.Members,
                            (container, member) => container.AddMembers(member),
                            extMethod,
                            formattingAnnotation);
                    }
                    return updatedUnit;
                }
            }

            return root;
        }

        private TContainer AddOrAppendExtensionClass<TContainer>(
            TContainer container,
            SyntaxList<MemberDeclarationSyntax> members,
            Func<TContainer, MemberDeclarationSyntax, TContainer> addMember,
            MethodDeclarationSyntax extMethod,
            SyntaxAnnotation? formattingAnnotation)
            where TContainer : SyntaxNode
        {
            ClassDeclarationSyntax? existingClass = System.Linq.Enumerable.FirstOrDefault(
                System.Linq.Enumerable.OfType<ClassDeclarationSyntax>(members),
                c => c.Identifier.ValueText == Options.ExtensionClassName &&
                     c.Modifiers.Any(SyntaxKind.StaticKeyword));

            if (existingClass != null)
            {
                ClassDeclarationSyntax updatedClass = existingClass.AddMembers(extMethod);
                return container.ReplaceNode(existingClass, updatedClass);
            }

            ClassDeclarationSyntax newExtClass = SyntaxFactory.ClassDeclaration(Options.ExtensionClassName)
                .WithModifiers(SyntaxFactory.TokenList(
                    SyntaxFactory.Token(SyntaxKind.InternalKeyword),
                    SyntaxFactory.Token(SyntaxKind.StaticKeyword),
                    SyntaxFactory.Token(SyntaxKind.PartialKeyword)))
                .WithMembers(SyntaxFactory.SingletonList<MemberDeclarationSyntax>(extMethod));

            if (formattingAnnotation != null)
            {
                newExtClass = newExtClass.WithAdditionalAnnotations(formattingAnnotation);
            }

            return addMember(container, newExtClass);
        }

        private bool CanExtractMethod(
            InvocationExpressionSyntax invocation,
            SemanticModel semanticModel,
            ParsedLinqChain chain,
            LoopOutputMode mode,
            out BlockSyntax? hostBlock,
            out TypeDeclarationSyntax? hostType,
            out SyntaxNode? extensionContainer)
        {
            hostBlock = null;
            hostType = null;
            extensionContainer = null;

            if (mode == LoopOutputMode.ExtensionMethod)
            {
                if (chain.Operations.Length == 0 ||
                    (chain.Operations[0].Kind != LinqOpKind.Source &&
                     chain.Operations[0].Kind != LinqOpKind.Empty))
                {
                    return false;
                }

                if (chain.Operations[0].ElementType == null)
                {
                    return false;
                }

                // If explicit type arguments are required at the call site (OfType<T>), verify concrete types have no anonymous types.
                foreach (LinqOp op in chain.Operations)
                {
                    if (op.Kind == LinqOpKind.OfType)
                    {
                        if (op.TargetTypeArgument == null || ContainsAnonymousType(op.TargetTypeArgument) ||
                            ContainsAnonymousType(chain.Operations[0].ElementType!))
                        {
                            return false;
                        }
                    }
                }

                extensionContainer = (SyntaxNode?)invocation.FirstAncestorOrSelf<NamespaceDeclarationSyntax>()
                                     ?? invocation.SyntaxTree.GetRoot();
                return extensionContainer != null;
            }

            if (chain.ResultType == null || ContainsAnonymousType(chain.ResultType))
            {
                return false;
            }

            if (chain.Operations.Length > 0 && chain.Operations[0].Kind == LinqOpKind.Source)
            {
                LinqOp srcOp = chain.Operations[0];
                ITypeSymbol? srcType = srcOp.CollectionType ?? semanticModel.GetTypeInfo(srcOp.PrimaryExpression!).Type;
                if (srcType == null || ContainsAnonymousType(srcType))
                {
                    return false;
                }
            }

            if (mode == LoopOutputMode.LocalFunction)
            {
                hostBlock = FindEnclosingCallableBodyBlock(invocation);
                return hostBlock != null;
            }

            hostType = invocation.FirstAncestorOrSelf<TypeDeclarationSyntax>();
            return hostType != null;
        }

        private bool TryCreateMethodFusionPlan(
            InvocationExpressionSyntax invocation,
            SemanticModel semanticModel,
            ParsedLinqChain chain,
            LoopOutputMode mode,
            out FusionPlan? plan)
        {
            plan = null;
            if (!CanExtractMethod(
                    invocation,
                    semanticModel,
                    chain,
                    mode,
                    out BlockSyntax? hostBlock,
                    out TypeDeclarationSyntax? hostType,
                    out SyntaxNode? extensionContainer))
            {
                return false;
            }

            if (mode == LoopOutputMode.ExtensionMethod)
            {
                return TryCreateExtensionMethodPlan(
                    invocation,
                    semanticModel,
                    chain,
                    extensionContainer!,
                    out plan);
            }

            LinqOp[] opsArray = ToArray(chain.Operations);
            var methodContext = new FusionContext(
                semanticModel,
                invocation.SpanStart,
                FusionTargetKind.ReturnStatement,
                Options,
                resultTypeSymbol: chain.ResultType);

            string baseMethodName = LinqLoopGenerator.BuildMethodName(Options.MethodNamePrefix, opsArray);
            string uniqueMethodName = methodContext.AllocateIdentifier(baseMethodName);

            var parameters = ImmutableArray.CreateBuilder<ParameterSyntax>();
            var callArgs = ImmutableArray.CreateBuilder<ArgumentSyntax>();
            var usedParamNames = new HashSet<string>(StringComparer.Ordinal);
            var mappedSymbols = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
            var renames = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
            bool capturesThis = false;

            // 1. Source parameter (unless Enumerable.Empty<T>())
            ExpressionSyntax? rootSourceExpr = null;
            if (opsArray[0].Kind == LinqOpKind.Source)
            {
                rootSourceExpr = opsArray[0].PrimaryExpression!;
                ITypeSymbol rootSourceType = opsArray[0].CollectionType ?? semanticModel.GetTypeInfo(rootSourceExpr).Type!;

                string preferredSrcName = rootSourceExpr is IdentifierNameSyntax srcIdent
                    ? srcIdent.Identifier.ValueText
                    : "source";

                string sourceParamName = AllocateParamName(preferredSrcName, usedParamNames);
                methodContext.ReserveIdentifier(sourceParamName);

                parameters.Add(MakeParameter(rootSourceType, sourceParamName, semanticModel, invocation.SpanStart));
                callArgs.Add(SyntaxFactory.Argument(rootSourceExpr.WithoutTrivia()));

                ISymbol? srcSymbol = semanticModel.GetSymbolInfo(rootSourceExpr).Symbol;
                if (srcSymbol is ILocalSymbol || srcSymbol is IParameterSymbol)
                {
                    mappedSymbols[srcSymbol] = sourceParamName;
                    if (srcSymbol.Name != sourceParamName)
                    {
                        renames[srcSymbol] = sourceParamName;
                    }
                }

                opsArray[0] = LinqOp.Source(
                    SyntaxFactory.IdentifierName(sourceParamName),
                    opsArray[0].ElementType,
                    rootSourceType);
            }

            // 2. Discover outer variables captured inside lambdas/arguments via SemanticModel.AnalyzeDataFlow
            foreach (ExpressionSyntax argExpr in EnumerateChainArguments(invocation, rootSourceExpr))
            {
                DataFlowAnalysis flow = semanticModel.AnalyzeDataFlow(argExpr);
                if (!flow.Succeeded)
                {
                    continue;
                }

                foreach (ISymbol sym in flow.DataFlowsIn)
                {
                    if (sym is IParameterSymbol paramSym && paramSym.IsThis)
                    {
                        capturesThis = true;
                        continue;
                    }

                    if (mappedSymbols.ContainsKey(sym))
                    {
                        continue;
                    }

                    ITypeSymbol? symType = sym is ILocalSymbol localSym
                        ? localSym.Type
                        : (sym as IParameterSymbol)?.Type;

                    if (symType == null || ContainsAnonymousType(symType))
                    {
                        return false;
                    }

                    string pName = AllocateParamName(sym.Name, usedParamNames);
                    methodContext.ReserveIdentifier(pName);
                    mappedSymbols[sym] = pName;
                    if (pName != sym.Name)
                    {
                        renames[sym] = pName;
                    }

                    parameters.Add(MakeParameter(symType, pName, semanticModel, invocation.SpanStart));
                    callArgs.Add(SyntaxFactory.Argument(SyntaxFactory.IdentifierName(sym.Name)));
                }
            }

            if (renames.Count > 0)
            {
                opsArray = RewriteCapturedRenames(opsArray, semanticModel, renames);
            }

            MethodGenerationResult methodResult = LinqLoopGenerator.GenerateMethod(
                methodContext,
                uniqueMethodName,
                parameters.ToImmutable(),
                callArgs.ToImmutable(),
                chain.ResultType!,
                isStatic: !capturesThis,
                asLocalFunction: mode == LoopOutputMode.LocalFunction,
                opsArray);

            plan = new FusionPlan(
                chain,
                methodContext,
                mode,
                methodResult,
                localFunctionHostBlock: hostBlock,
                helperMethodHostType: hostType,
                extensionContainer: extensionContainer);

            return true;
        }

        private static readonly Regex TypeParamTokenRegex = new Regex(@"\{tp:(\d+)\}", RegexOptions.Compiled);
        private static readonly Regex GlobalQualifiedTypeRegex = new Regex(
            @"global::([A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z_][A-Za-z0-9_]*)*)\.([A-Za-z_][A-Za-z0-9_]*)",
            RegexOptions.Compiled);

        private bool TryCreateExtensionMethodPlan(
            InvocationExpressionSyntax invocation,
            SemanticModel semanticModel,
            ParsedLinqChain chain,
            SyntaxNode extensionContainer,
            out FusionPlan? plan)
        {
            plan = null;
            int pos = invocation.SpanStart;
            LinqOp[] opsArray = ToArray(chain.Operations);

            var methodContext = new FusionContext(
                semanticModel,
                pos,
                FusionTargetKind.ReturnStatement,
                Options,
                resultTypeSymbol: chain.ResultType);

            var usedParamNames = new HashSet<string>(StringComparer.Ordinal);
            var usedTypeParamNames = new HashSet<string>(StringComparer.Ordinal);
            var typeParameters = ImmutableArray.CreateBuilder<TypeParameterSyntax>();
            var typeParameterNames = new List<string>();
            var concreteTypeArgs = new List<ITypeSymbol?>();
            var constraintsByTypeParam = new Dictionary<string, TypeConstraintAccumulator>(StringComparer.Ordinal);
            var extraParameters = ImmutableArray.CreateBuilder<ParameterSyntax>();
            var extraCallArgs = ImmutableArray.CreateBuilder<ArgumentSyntax>();
            var extOps = new LinqOp[opsArray.Length];

            bool requiresExplicitTypeArgs = false;

            CSharpParseOptions? parseOpts = semanticModel.SyntaxTree.Options as CSharpParseOptions;
            bool supportsCSharp8 = parseOpts == null ||
                                   parseOpts.LanguageVersion == LanguageVersion.Default ||
                                   parseOpts.LanguageVersion >= LanguageVersion.CSharp8;
            bool nullableAnnotationsEnabled =
                (semanticModel.GetNullableContext(pos) & NullableContext.AnnotationsEnabled) != 0;

            string AllocTypeParam(string preferred)
            {
                string name = AllocateParamName(preferred, usedTypeParamNames);
                methodContext.ReserveIdentifier(name);
                return name;
            }

            void RegisterTypeParam(string tpName, ITypeSymbol? concreteType)
            {
                typeParameters.Add(SyntaxFactory.TypeParameter(tpName));
                typeParameterNames.Add(tpName);
                concreteTypeArgs.Add(concreteType);
                if (!constraintsByTypeParam.ContainsKey(tpName))
                {
                    constraintsByTypeParam[tpName] = new TypeConstraintAccumulator();
                }
            }

            string AddValueParam(TypeSyntax paramType, string preferredName, ExpressionSyntax argExpr)
            {
                string pName = AllocateParamName(preferredName, usedParamNames);
                methodContext.ReserveIdentifier(pName);
                extraParameters.Add(SyntaxFactory.Parameter(SyntaxFactory.Identifier(pName)).WithType(paramType));
                extraCallArgs.Add(SyntaxFactory.Argument(argExpr.WithoutTrivia()));
                return pName;
            }

            string AddCallableParam(string preferredName, TypeSyntax[] funcTypeArgs, LinqCallable callable)
            {
                ExpressionSyntax callableExpr = callable.LambdaSyntax != null
                    ? (ExpressionSyntax)callable.LambdaSyntax
                    : callable.MethodGroupSyntax!;
                TypeSyntax funcType = FormatGenericType(semanticModel, pos, "System", "Func", funcTypeArgs);
                return AddValueParam(funcType, preferredName, callableExpr);
            }

            TypeSyntax boolType = SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.BoolKeyword));
            TypeSyntax intType = SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.IntKeyword));
            TypeSyntax longType = SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.LongKeyword));

            // 1. Source (`this IEnumerable<TSource> source`) derived from Source's LinqMethodSignatureSpec when available.
            bool isEmptySource = opsArray[0].Kind == LinqOpKind.Empty;
            ExpressionSyntax receiverExpr = isEmptySource
                ? CreateEmptySourceExpression(opsArray[0])
                : opsArray[0].PrimaryExpression!;
            LinqMethodSignatureSpec? sourceSig = opsArray[0].MethodSignature;
            string tSourceName = AllocTypeParam("TSource");
            TypeSyntax tSourceSyntax = SyntaxFactory.IdentifierName(tSourceName);
            RegisterTypeParam(tSourceName, opsArray[0].ElementType);

            string preferredSourceParamName = sourceSig != null && sourceSig.Parameters.Length > 0
                ? sourceSig.Parameters[0].Name
                : "source";
            string sourceParamName = AllocateParamName(preferredSourceParamName, usedParamNames);
            methodContext.ReserveIdentifier(sourceParamName);

            var sourceTpMap = new Dictionary<int, string> { { 0, tSourceName } };
            TypeSyntax receiverTypeSyntax = sourceSig != null && sourceSig.Parameters.Length > 0
                ? RenderSignatureTypeSyntax(sourceSig.Parameters[0].FullyQualifiedTypeFormat, sourceTpMap, semanticModel, pos)
                : FormatGenericType(semanticModel, pos, "System.Collections.Generic", "IEnumerable", tSourceSyntax);

            extOps[0] = isEmptySource
                ? LinqOp.Empty(elementType: null, elementTypeSyntax: tSourceSyntax)
                : LinqOp.Source(
                    SyntaxFactory.IdentifierName(sourceParamName),
                    elementType: null,
                    collectionType: null,
                    elementTypeSyntax: tSourceSyntax);

            // Count pipeline element-type transitions so the final element type gets named TResult when appropriate.
            int totalPipelineTransitions = 0;
            for (int i = 1; i < opsArray.Length - 1; i++)
            {
                LinqOpKind k = opsArray[i].Kind;
                if (k == LinqOpKind.Select || k == LinqOpKind.OfType || k == LinqOpKind.SelectMany)
                {
                    totalPipelineTransitions++;
                }
            }

            LinqOp finalOp = opsArray[opsArray.Length - 1];
            bool terminalDefinesTResult = finalOp.Kind == LinqOpKind.Aggregate && finalOp.SecondaryCallable != null;
            int transitionIdx = 0;

            string AllocNextElemTypeParam()
            {
                transitionIdx++;
                string preferred = transitionIdx == totalPipelineTransitions && !terminalDefinesTResult
                    ? "TResult"
                    : "T" + transitionIdx;
                return AllocTypeParam(preferred);
            }

            string currTypeName = tSourceName;
            TypeSyntax currTypeSyntax = tSourceSyntax;
            TypeSyntax returnTypeSyntax = currTypeSyntax;

            // 2. Promote pipeline + terminal parameters and propagate generic constraints directly from IMethodSymbol metadata
            for (int i = 1; i < opsArray.Length; i++)
            {
                LinqOp op = opsArray[i];
                if (op.MethodSignature != null)
                {
                    LinqMethodSignatureSpec sig = op.MethodSignature;
                    var tpMap = new Dictionary<int, string>();
                    string nextElemTypeName = currTypeName;

                    if (op.Kind == LinqOpKind.OfType)
                    {
                        requiresExplicitTypeArgs = true;
                        string nextName = AllocNextElemTypeParam();
                        RegisterTypeParam(nextName, op.TargetTypeArgument);
                        tpMap[0] = nextName;
                        nextElemTypeName = nextName;
                    }
                    else
                    {
                        ImmutableArray<LinqTypeParamSpec> sigTps = sig.TypeParameters;
                        if (sigTps.Length > 0)
                        {
                            tpMap[0] = currTypeName;
                        }

                        for (int tpIdx = 1; tpIdx < sigTps.Length; tpIdx++)
                        {
                            string allocName;
                            ITypeSymbol? concreteArg;

                            if ((op.Kind == LinqOpKind.Select || op.Kind == LinqOpKind.SelectMany) &&
                                tpIdx == sigTps.Length - 1)
                            {
                                allocName = AllocNextElemTypeParam();
                                concreteArg = op.ElementType;
                                nextElemTypeName = allocName;
                            }
                            else if (op.Kind == LinqOpKind.SelectMany && tpIdx == 1 && sigTps.Length == 3)
                            {
                                allocName = AllocTypeParam(sigTps[tpIdx].OriginalName);
                                concreteArg = TryInferCollectionSelectorElementType(op.PrimaryCallable!, semanticModel);
                            }
                            else if (op.Kind == LinqOpKind.Aggregate)
                            {
                                allocName = AllocTypeParam(sigTps[tpIdx].OriginalName);
                                concreteArg = tpIdx == 1 && sigTps.Length == 3
                                    ? TryInferAggregateAccumulateType(op, semanticModel)
                                    : chain.ResultType;
                            }
                            else if (op.Kind == LinqOpKind.ToDictionary || op.Kind == LinqOpKind.ToLookup)
                            {
                                allocName = AllocTypeParam(sigTps[tpIdx].OriginalName);
                                concreteArg = tpIdx == 1 ? op.KeyType : op.ElementType;
                            }
                            else
                            {
                                allocName = AllocTypeParam(sigTps[tpIdx].OriginalName);
                                concreteArg = op.ElementType ?? chain.ResultType;
                            }

                            RegisterTypeParam(allocName, concreteArg);
                            tpMap[tpIdx] = allocName;
                        }
                    }

                    // Record generic type parameter constraints from the resolved LINQ IMethodSymbol.
                    for (int tpIdx = 0; tpIdx < sig.TypeParameters.Length; tpIdx++)
                    {
                        if (tpMap.TryGetValue(tpIdx, out string? mappedName) &&
                            constraintsByTypeParam.TryGetValue(mappedName, out TypeConstraintAccumulator? acc))
                        {
                            acc.AddFromSpec(sig.TypeParameters[tpIdx], tpMap, semanticModel, pos);
                        }
                    }

                    currTypeName = nextElemTypeName;
                    currTypeSyntax = SyntaxFactory.IdentifierName(currTypeName);

                    var opParamNames = new List<string>(sig.Parameters.Length);
                    foreach (LinqParameterSpec pSpec in sig.Parameters)
                    {
                        if (pSpec.ArgumentExpression == null)
                        {
                            return false;
                        }

                        TypeSyntax pType = RenderSignatureTypeSyntax(pSpec.FullyQualifiedTypeFormat, tpMap, semanticModel, pos);
                        string pName = AddValueParam(pType, pSpec.Name, pSpec.ArgumentExpression);
                        opParamNames.Add(pName);
                    }

                    if (!TryBuildExtensionOpFromSignature(op, opParamNames, tpMap, currTypeSyntax, out LinqOp? builtOp) ||
                        builtOp == null)
                    {
                        return false;
                    }

                    extOps[i] = builtOp;

                    if (i == opsArray.Length - 1)
                    {
                        returnTypeSyntax = RenderSignatureTypeSyntax(
                            sig.FullyQualifiedReturnTypeFormat,
                            tpMap,
                            semanticModel,
                            pos);
                    }

                    continue;
                }

                // Fallback path when LinqOp instances are created programmatically without MethodSignature metadata.
                switch (op.Kind)
                {
                    case LinqOpKind.Where:
                    {
                        TypeSyntax[] funcArgs = op.UsesIndexParameter
                            ? new[] { currTypeSyntax, intType, boolType }
                            : new[] { currTypeSyntax, boolType };
                        string pName = AddCallableParam("predicate", funcArgs, op.PrimaryCallable!);
                        extOps[i] = LinqOp.Where(
                            LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(pName)),
                            op.UsesIndexParameter);
                        break;
                    }

                    case LinqOpKind.OfType:
                    {
                        requiresExplicitTypeArgs = true;
                        string nextName = AllocNextElemTypeParam();
                        TypeSyntax nextSyntax = SyntaxFactory.IdentifierName(nextName);
                        RegisterTypeParam(nextName, op.TargetTypeArgument);

                        extOps[i] = LinqOp.OfType(targetType: null, targetTypeSyntax: nextSyntax);
                        currTypeName = nextName;
                        currTypeSyntax = nextSyntax;
                        break;
                    }

                    case LinqOpKind.Select:
                    {
                        string nextName = AllocNextElemTypeParam();
                        TypeSyntax nextSyntax = SyntaxFactory.IdentifierName(nextName);
                        RegisterTypeParam(nextName, op.ElementType);

                        TypeSyntax[] funcArgs = op.UsesIndexParameter
                            ? new[] { currTypeSyntax, intType, nextSyntax }
                            : new[] { currTypeSyntax, nextSyntax };
                        string pName = AddCallableParam("selector", funcArgs, op.PrimaryCallable!);

                        extOps[i] = LinqOp.Select(
                            LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(pName)),
                            op.UsesIndexParameter,
                            resultType: null,
                            resultTypeSyntax: nextSyntax);
                        currTypeName = nextName;
                        currTypeSyntax = nextSyntax;
                        break;
                    }

                    case LinqOpKind.SelectMany:
                    {
                        if (op.SecondaryCallable == null)
                        {
                            string nextName = AllocNextElemTypeParam();
                            TypeSyntax nextSyntax = SyntaxFactory.IdentifierName(nextName);
                            RegisterTypeParam(nextName, op.ElementType);

                            TypeSyntax ieNext = FormatGenericType(semanticModel, pos, "System.Collections.Generic", "IEnumerable", nextSyntax);
                            TypeSyntax[] colFuncArgs = op.UsesIndexParameter
                                ? new[] { currTypeSyntax, intType, ieNext }
                                : new[] { currTypeSyntax, ieNext };
                            string colSelName = AddCallableParam("selector", colFuncArgs, op.PrimaryCallable!);

                            extOps[i] = LinqOp.SelectMany(
                                LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(colSelName)),
                                resultSelector: null,
                                usesIndex: op.UsesIndexParameter,
                                resultElementType: null,
                                resultElementTypeSyntax: nextSyntax);
                            currTypeName = nextName;
                            currTypeSyntax = nextSyntax;
                        }
                        else
                        {
                            string colName = AllocTypeParam("TCollection");
                            TypeSyntax colSyntax = SyntaxFactory.IdentifierName(colName);
                            RegisterTypeParam(colName, TryInferCollectionSelectorElementType(op.PrimaryCallable!, semanticModel));

                            string nextName = AllocNextElemTypeParam();
                            TypeSyntax nextSyntax = SyntaxFactory.IdentifierName(nextName);
                            RegisterTypeParam(nextName, op.ElementType);

                            TypeSyntax ieCol = FormatGenericType(semanticModel, pos, "System.Collections.Generic", "IEnumerable", colSyntax);
                            TypeSyntax[] colFuncArgs = op.UsesIndexParameter
                                ? new[] { currTypeSyntax, intType, ieCol }
                                : new[] { currTypeSyntax, ieCol };
                            string colSelName = AddCallableParam("collectionSelector", colFuncArgs, op.PrimaryCallable!);
                            string resSelName = AddCallableParam("resultSelector", new[] { currTypeSyntax, colSyntax, nextSyntax }, op.SecondaryCallable);

                            extOps[i] = LinqOp.SelectMany(
                                LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(colSelName)),
                                LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(resSelName)),
                                usesIndex: op.UsesIndexParameter,
                                resultElementType: null,
                                resultElementTypeSyntax: nextSyntax);
                            currTypeName = nextName;
                            currTypeSyntax = nextSyntax;
                        }
                        break;
                    }

                    case LinqOpKind.Skip:
                    {
                        string pName = AddValueParam(intType, "count", op.PrimaryExpression!);
                        extOps[i] = LinqOp.Skip(SyntaxFactory.IdentifierName(pName));
                        break;
                    }

                    case LinqOpKind.Take:
                    {
                        string pName = AddValueParam(intType, "count", op.PrimaryExpression!);
                        extOps[i] = LinqOp.Take(SyntaxFactory.IdentifierName(pName));
                        break;
                    }

                    case LinqOpKind.SkipWhile:
                    case LinqOpKind.TakeWhile:
                    {
                        TypeSyntax[] funcArgs = op.UsesIndexParameter
                            ? new[] { currTypeSyntax, intType, boolType }
                            : new[] { currTypeSyntax, boolType };
                        string pName = AddCallableParam("predicate", funcArgs, op.PrimaryCallable!);
                        LinqCallable callable = LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(pName));
                        extOps[i] = op.Kind == LinqOpKind.SkipWhile
                            ? LinqOp.SkipWhile(callable, op.UsesIndexParameter)
                            : LinqOp.TakeWhile(callable, op.UsesIndexParameter);
                        break;
                    }

                    case LinqOpKind.DefaultIfEmpty:
                    {
                        ExpressionSyntax? defIdent = op.PrimaryExpression != null
                            ? SyntaxFactory.IdentifierName(AddValueParam(currTypeSyntax, "defaultValue", op.PrimaryExpression))
                            : null;
                        extOps[i] = LinqOp.DefaultIfEmpty(defIdent, elementTypeSyntax: currTypeSyntax);
                        break;
                    }

                    case LinqOpKind.Union:
                    {
                        TypeSyntax ieCurr = FormatGenericType(semanticModel, pos, "System.Collections.Generic", "IEnumerable", currTypeSyntax);
                        string secName = AddValueParam(ieCurr, "second", op.PrimaryExpression!);
                        ExpressionSyntax? cmpIdent = null;
                        if (op.SecondaryExpression != null)
                        {
                            TypeSyntax eqCurr = FormatGenericType(semanticModel, pos, "System.Collections.Generic", "IEqualityComparer", currTypeSyntax);
                            cmpIdent = SyntaxFactory.IdentifierName(AddValueParam(eqCurr, "comparer", op.SecondaryExpression));
                        }
                        extOps[i] = LinqOp.Union(SyntaxFactory.IdentifierName(secName), cmpIdent, elementTypeSyntax: currTypeSyntax);
                        break;
                    }

                    case LinqOpKind.Any:
                    {
                        extOps[i] = LinqOp.Any();
                        returnTypeSyntax = boolType;
                        break;
                    }

                    case LinqOpKind.All:
                    {
                        string pName = AddCallableParam("predicate", new[] { currTypeSyntax, boolType }, op.PrimaryCallable!);
                        extOps[i] = LinqOp.All(LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(pName)));
                        returnTypeSyntax = boolType;
                        break;
                    }

                    case LinqOpKind.Contains:
                    {
                        string valName = AddValueParam(currTypeSyntax, "value", op.PrimaryExpression!);
                        ExpressionSyntax? cmpIdent = null;
                        if (op.SecondaryExpression != null)
                        {
                            TypeSyntax eqCurr = FormatGenericType(semanticModel, pos, "System.Collections.Generic", "IEqualityComparer", currTypeSyntax);
                            cmpIdent = SyntaxFactory.IdentifierName(AddValueParam(eqCurr, "comparer", op.SecondaryExpression));
                        }
                        extOps[i] = LinqOp.Contains(SyntaxFactory.IdentifierName(valName), cmpIdent);
                        returnTypeSyntax = boolType;
                        break;
                    }

                    case LinqOpKind.Count:
                    {
                        extOps[i] = LinqOp.Count();
                        returnTypeSyntax = intType;
                        break;
                    }

                    case LinqOpKind.LongCount:
                    {
                        extOps[i] = LinqOp.LongCount();
                        returnTypeSyntax = longType;
                        break;
                    }

                    case LinqOpKind.First:
                    case LinqOpKind.Single:
                    case LinqOpKind.Last:
                    {
                        extOps[i] = new LinqOp(op.Kind, elementTypeSyntax: currTypeSyntax);
                        returnTypeSyntax = currTypeSyntax;
                        break;
                    }

                    case LinqOpKind.FirstOrDefault:
                    case LinqOpKind.SingleOrDefault:
                    case LinqOpKind.LastOrDefault:
                    {
                        ExpressionSyntax? defIdent = op.PrimaryExpression != null
                            ? SyntaxFactory.IdentifierName(AddValueParam(currTypeSyntax, "defaultValue", op.PrimaryExpression))
                            : null;
                        extOps[i] = new LinqOp(op.Kind, primaryExpression: defIdent, elementTypeSyntax: currTypeSyntax);
                        returnTypeSyntax = currTypeSyntax;
                        break;
                    }

                    case LinqOpKind.ElementAt:
                    case LinqOpKind.ElementAtOrDefault:
                    {
                        string idxName = AddValueParam(intType, "index", op.PrimaryExpression!);
                        extOps[i] = new LinqOp(op.Kind, primaryExpression: SyntaxFactory.IdentifierName(idxName), elementTypeSyntax: currTypeSyntax);
                        returnTypeSyntax = currTypeSyntax;
                        break;
                    }

                    case LinqOpKind.Aggregate:
                    {
                        if (op.PrimaryExpression == null)
                        {
                            string accName = AddCallableParam("func", new[] { currTypeSyntax, currTypeSyntax, currTypeSyntax }, op.PrimaryCallable!);
                            extOps[i] = LinqOp.Aggregate(
                                LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(accName)),
                                resultTypeSyntax: currTypeSyntax);
                            returnTypeSyntax = currTypeSyntax;
                        }
                        else if (op.SecondaryCallable == null)
                        {
                            string tAccName = AllocTypeParam("TAccumulate");
                            TypeSyntax tAccSyntax = SyntaxFactory.IdentifierName(tAccName);
                            RegisterTypeParam(tAccName, chain.ResultType);

                            string seedName = AddValueParam(tAccSyntax, "seed", op.PrimaryExpression);
                            string funcName = AddCallableParam("func", new[] { tAccSyntax, currTypeSyntax, tAccSyntax }, op.PrimaryCallable!);

                            extOps[i] = LinqOp.Aggregate(
                                LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(funcName)),
                                seedExpression: SyntaxFactory.IdentifierName(seedName),
                                resultTypeSyntax: tAccSyntax);
                            returnTypeSyntax = tAccSyntax;
                        }
                        else
                        {
                            string tAccName = AllocTypeParam("TAccumulate");
                            TypeSyntax tAccSyntax = SyntaxFactory.IdentifierName(tAccName);
                            RegisterTypeParam(tAccName, TryInferAggregateAccumulateType(op, semanticModel));

                            string tResName = AllocTypeParam("TResult");
                            TypeSyntax tResSyntax = SyntaxFactory.IdentifierName(tResName);
                            RegisterTypeParam(tResName, chain.ResultType);

                            string seedName = AddValueParam(tAccSyntax, "seed", op.PrimaryExpression);
                            string funcName = AddCallableParam("func", new[] { tAccSyntax, currTypeSyntax, tAccSyntax }, op.PrimaryCallable!);
                            string resName = AddCallableParam("resultSelector", new[] { tAccSyntax, tResSyntax }, op.SecondaryCallable);

                            extOps[i] = LinqOp.Aggregate(
                                LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(funcName)),
                                seedExpression: SyntaxFactory.IdentifierName(seedName),
                                resultSelector: LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(resName)),
                                resultTypeSyntax: tResSyntax);
                            returnTypeSyntax = tResSyntax;
                        }
                        break;
                    }

                    case LinqOpKind.ToList:
                    {
                        extOps[i] = LinqOp.ToList(elementTypeSyntax: currTypeSyntax);
                        returnTypeSyntax = FormatGenericType(semanticModel, pos, "System.Collections.Generic", "List", currTypeSyntax);
                        break;
                    }

                    case LinqOpKind.ToDictionary:
                    case LinqOpKind.ToLookup:
                    {
                        string tKeyName = AllocTypeParam("TKey");
                        TypeSyntax tKeySyntax = SyntaxFactory.IdentifierName(tKeyName);
                        RegisterTypeParam(tKeyName, op.KeyType);
                        if (supportsCSharp8)
                        {
                            constraintsByTypeParam[tKeyName].HasNotNullConstraint = true;
                        }

                        string keySelName = AddCallableParam("keySelector", new[] { currTypeSyntax, tKeySyntax }, op.PrimaryCallable!);
                        TypeSyntax valSyntax = currTypeSyntax;
                        LinqCallable? valCallable = null;

                        if (op.SecondaryCallable != null)
                        {
                            string tElemName = AllocTypeParam("TElement");
                            TypeSyntax tElemSyntax = SyntaxFactory.IdentifierName(tElemName);
                            RegisterTypeParam(tElemName, op.ElementType);

                            string elemSelName = AddCallableParam("elementSelector", new[] { currTypeSyntax, tElemSyntax }, op.SecondaryCallable);
                            valSyntax = tElemSyntax;
                            valCallable = LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(elemSelName));
                        }

                        ExpressionSyntax? cmpIdent = null;
                        if (op.SecondaryExpression != null)
                        {
                            TypeSyntax eqKey = FormatGenericType(semanticModel, pos, "System.Collections.Generic", "IEqualityComparer", tKeySyntax);
                            cmpIdent = SyntaxFactory.IdentifierName(AddValueParam(eqKey, "comparer", op.SecondaryExpression));
                        }

                        if (op.Kind == LinqOpKind.ToDictionary)
                        {
                            extOps[i] = LinqOp.ToDictionary(
                                LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(keySelName)),
                                valCallable,
                                cmpIdent,
                                keyTypeSyntax: tKeySyntax,
                                elementTypeSyntax: valSyntax);
                            returnTypeSyntax = FormatGenericType(semanticModel, pos, "System.Collections.Generic", "Dictionary", tKeySyntax, valSyntax);
                        }
                        else
                        {
                            extOps[i] = LinqOp.ToLookup(
                                LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(keySelName)),
                                valCallable,
                                cmpIdent,
                                keyTypeSyntax: tKeySyntax,
                                elementTypeSyntax: valSyntax);
                            returnTypeSyntax = FormatGenericType(semanticModel, pos, "System.Linq", "ILookup", tKeySyntax, valSyntax);
                        }
                        break;
                    }

                    default:
                        return false;
                }
            }

            var constraintClausesBuilder = ImmutableArray.CreateBuilder<TypeParameterConstraintClauseSyntax>();
            foreach (string tpName in typeParameterNames)
            {
                if (constraintsByTypeParam.TryGetValue(tpName, out TypeConstraintAccumulator? acc))
                {
                    TypeParameterConstraintClauseSyntax? clause = acc.BuildClause(
                        tpName,
                        supportsCSharp8,
                        nullableAnnotationsEnabled);
                    if (clause != null)
                    {
                        constraintClausesBuilder.Add(clause);
                    }
                }
            }
            ImmutableArray<TypeParameterConstraintClauseSyntax> constraintClauses = constraintClausesBuilder.ToImmutable();

            var explicitCallTypeArgs = ImmutableArray<TypeSyntax>.Empty;
            if (requiresExplicitTypeArgs)
            {
                var argBuilder = ImmutableArray.CreateBuilder<TypeSyntax>(concreteTypeArgs.Count);
                foreach (ITypeSymbol? concreteType in concreteTypeArgs)
                {
                    if (concreteType == null || ContainsAnonymousType(concreteType))
                    {
                        return false;
                    }

                    argBuilder.Add(SyntaxFactory.ParseTypeName(
                        concreteType.ToMinimalDisplayString(semanticModel, pos)));
                }

                explicitCallTypeArgs = argBuilder.ToImmutable();
            }

            // Check existing LinqFusionExtensions class so identical generic signatures are reused instead of duplicated.
            string baseMethodName = LinqLoopGenerator.BuildMethodName(Options.MethodNamePrefix, opsArray);
            string methodName = baseMethodName;
            bool skipExtensionMethodDeclaration = false;

            ClassDeclarationSyntax? existingExt = FindExtensionClass(extensionContainer);
            if (existingExt != null)
            {
                ImmutableArray<ParameterSyntax> extraParamArr = extraParameters.ToImmutable();
                ParameterSyntax[] fullCandidateParams = BuildFullParamArray(sourceParamName, receiverTypeSyntax, extraParamArr);
                int arity = typeParameters.Count;

                bool foundExactMatch = false;
                var conflictingNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (MethodDeclarationSyntax existingMethod in existingExt.Members.OfType<MethodDeclarationSyntax>())
                {
                    if (SameExtensionSignature(
                            existingMethod,
                            arity,
                            fullCandidateParams,
                            constraintClauses,
                            returnTypeSyntax,
                            out bool sameReturnAndConstraints))
                    {
                        if (existingMethod.Identifier.ValueText == baseMethodName && sameReturnAndConstraints)
                        {
                            foundExactMatch = true;
                            break;
                        }

                        if (!sameReturnAndConstraints)
                        {
                            conflictingNames.Add(existingMethod.Identifier.ValueText);
                        }
                    }
                }

                if (foundExactMatch)
                {
                    skipExtensionMethodDeclaration = true;
                }
                else if (conflictingNames.Contains(methodName))
                {
                    int suffix = 1;
                    while (conflictingNames.Contains(baseMethodName + suffix))
                    {
                        suffix++;
                    }
                    methodName = baseMethodName + suffix;
                }
            }

            MethodGenerationResult methodResult = LinqLoopGenerator.GenerateExtensionMethod(
                methodContext,
                methodName,
                receiverExpr,
                receiverTypeSyntax,
                sourceParamName,
                typeParameters.ToImmutable(),
                constraintClauses,
                explicitCallTypeArgs,
                extraParameters.ToImmutable(),
                extraCallArgs.ToImmutable(),
                returnTypeSyntax,
                extOps);

            plan = new FusionPlan(
                chain,
                methodContext,
                LoopOutputMode.ExtensionMethod,
                methodResult,
                extensionContainer: extensionContainer,
                skipExtensionMethodDeclaration: skipExtensionMethodDeclaration);

            return true;
        }

        private static ExpressionSyntax CreateEmptySourceExpression(LinqOp emptySource)
        {
            string elementTypeName = emptySource.ElementType?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                ?? emptySource.ElementTypeSyntax?.ToString()
                ?? throw new InvalidOperationException("Enumerable.Empty<T> must have an element type.");
            return SyntaxFactory.ParseExpression(
                "global::System.Linq.Enumerable.Empty<" + elementTypeName + ">()");
        }

        private static bool TryBuildExtensionOpFromSignature(
            LinqOp op,
            List<string> paramNames,
            IReadOnlyDictionary<int, string> tpMap,
            TypeSyntax currTypeSyntax,
            out LinqOp? result)
        {
            result = null;
            switch (op.Kind)
            {
                case LinqOpKind.Where:
                    result = LinqOp.Where(
                        LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[0])),
                        op.UsesIndexParameter);
                    return true;

                case LinqOpKind.OfType:
                    result = LinqOp.OfType(targetType: null, targetTypeSyntax: currTypeSyntax);
                    return true;

                case LinqOpKind.Select:
                    result = LinqOp.Select(
                        LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[0])),
                        op.UsesIndexParameter,
                        resultType: null,
                        resultTypeSyntax: currTypeSyntax);
                    return true;

                case LinqOpKind.SelectMany:
                    result = LinqOp.SelectMany(
                        LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[0])),
                        paramNames.Count > 1
                            ? LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[1]))
                            : null,
                        usesIndex: op.UsesIndexParameter,
                        resultElementType: null,
                        resultElementTypeSyntax: currTypeSyntax);
                    return true;

                case LinqOpKind.Skip:
                    result = LinqOp.Skip(SyntaxFactory.IdentifierName(paramNames[0]));
                    return true;

                case LinqOpKind.Take:
                    result = LinqOp.Take(SyntaxFactory.IdentifierName(paramNames[0]));
                    return true;

                case LinqOpKind.SkipWhile:
                    result = LinqOp.SkipWhile(
                        LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[0])),
                        op.UsesIndexParameter);
                    return true;

                case LinqOpKind.TakeWhile:
                    result = LinqOp.TakeWhile(
                        LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[0])),
                        op.UsesIndexParameter);
                    return true;

                case LinqOpKind.DefaultIfEmpty:
                    result = LinqOp.DefaultIfEmpty(
                        paramNames.Count > 0 ? SyntaxFactory.IdentifierName(paramNames[0]) : null,
                        elementTypeSyntax: currTypeSyntax);
                    return true;

                case LinqOpKind.Union:
                    result = LinqOp.Union(
                        SyntaxFactory.IdentifierName(paramNames[0]),
                        paramNames.Count > 1 ? SyntaxFactory.IdentifierName(paramNames[1]) : null,
                        elementTypeSyntax: currTypeSyntax);
                    return true;

                case LinqOpKind.Any:
                    result = LinqOp.Any();
                    return true;

                case LinqOpKind.All:
                    result = LinqOp.All(LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[0])));
                    return true;

                case LinqOpKind.Contains:
                    result = LinqOp.Contains(
                        SyntaxFactory.IdentifierName(paramNames[0]),
                        paramNames.Count > 1 ? SyntaxFactory.IdentifierName(paramNames[1]) : null);
                    return true;

                case LinqOpKind.Count:
                    result = LinqOp.Count();
                    return true;

                case LinqOpKind.LongCount:
                    result = LinqOp.LongCount();
                    return true;

                case LinqOpKind.First:
                case LinqOpKind.Single:
                case LinqOpKind.Last:
                    result = new LinqOp(op.Kind, elementTypeSyntax: currTypeSyntax);
                    return true;

                case LinqOpKind.FirstOrDefault:
                case LinqOpKind.SingleOrDefault:
                case LinqOpKind.LastOrDefault:
                    result = new LinqOp(
                        op.Kind,
                        primaryExpression: paramNames.Count > 0 ? SyntaxFactory.IdentifierName(paramNames[0]) : null,
                        elementTypeSyntax: currTypeSyntax);
                    return true;

                case LinqOpKind.ElementAt:
                case LinqOpKind.ElementAtOrDefault:
                    result = new LinqOp(
                        op.Kind,
                        primaryExpression: SyntaxFactory.IdentifierName(paramNames[0]),
                        elementTypeSyntax: currTypeSyntax);
                    return true;

                case LinqOpKind.Aggregate:
                    if (paramNames.Count == 1)
                    {
                        result = LinqOp.Aggregate(
                            LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[0])),
                            resultTypeSyntax: currTypeSyntax);
                        return true;
                    }

                    if (paramNames.Count == 2)
                    {
                        TypeSyntax accTypeSyntax = tpMap.TryGetValue(1, out string? accName)
                            ? SyntaxFactory.IdentifierName(accName)
                            : currTypeSyntax;
                        result = LinqOp.Aggregate(
                            LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[1])),
                            seedExpression: SyntaxFactory.IdentifierName(paramNames[0]),
                            resultTypeSyntax: accTypeSyntax);
                        return true;
                    }

                    TypeSyntax resTypeSyntax = tpMap.TryGetValue(2, out string? resName)
                        ? SyntaxFactory.IdentifierName(resName)
                        : currTypeSyntax;
                    result = LinqOp.Aggregate(
                        LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[1])),
                        seedExpression: SyntaxFactory.IdentifierName(paramNames[0]),
                        resultSelector: LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[2])),
                        resultTypeSyntax: resTypeSyntax);
                    return true;

                case LinqOpKind.ToList:
                    result = LinqOp.ToList(elementTypeSyntax: currTypeSyntax);
                    return true;

                case LinqOpKind.ToDictionary:
                case LinqOpKind.ToLookup:
                {
                    TypeSyntax keyTypeSyntax = tpMap.TryGetValue(1, out string? keyName)
                        ? SyntaxFactory.IdentifierName(keyName)
                        : currTypeSyntax;
                    bool hasValSel = op.SecondaryCallable != null;
                    TypeSyntax valTypeSyntax = hasValSel && tpMap.TryGetValue(2, out string? valName)
                        ? SyntaxFactory.IdentifierName(valName)
                        : currTypeSyntax;

                    LinqCallable keySel = LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[0]));
                    LinqCallable? valSel = hasValSel
                        ? LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName(paramNames[1]))
                        : null;
                    ExpressionSyntax? cmpIdent = op.SecondaryExpression != null
                        ? SyntaxFactory.IdentifierName(paramNames[hasValSel ? 2 : 1])
                        : null;

                    result = op.Kind == LinqOpKind.ToDictionary
                        ? LinqOp.ToDictionary(keySel, valSel, cmpIdent, keyTypeSyntax: keyTypeSyntax, elementTypeSyntax: valTypeSyntax)
                        : LinqOp.ToLookup(keySel, valSel, cmpIdent, keyTypeSyntax: keyTypeSyntax, elementTypeSyntax: valTypeSyntax);
                    return true;
                }

                default:
                    return false;
            }
        }

        private sealed class TypeConstraintAccumulator
        {
            public bool HasClassConstraint { get; set; }
            public bool HasClassNullable { get; set; }
            public bool HasStructConstraint { get; set; }
            public bool HasUnmanagedConstraint { get; set; }
            public bool HasNotNullConstraint { get; set; }
            public bool HasConstructorConstraint { get; set; }
            private readonly List<string> _typeConstraints = new List<string>();
            private readonly HashSet<string> _typeConstraintSet = new HashSet<string>(StringComparer.Ordinal);

            public void AddFromSpec(
                LinqTypeParamSpec spec,
                IReadOnlyDictionary<int, string> tpMap,
                SemanticModel semanticModel,
                int position)
            {
                if (spec.HasUnmanagedTypeConstraint)
                {
                    HasUnmanagedConstraint = true;
                }
                else if (spec.HasValueTypeConstraint)
                {
                    HasStructConstraint = true;
                }
                else if (spec.HasReferenceTypeConstraint)
                {
                    HasClassConstraint = true;
                    if (spec.HasReferenceTypeConstraintNullable)
                    {
                        HasClassNullable = true;
                    }
                }
                else if (spec.HasNotNullConstraint)
                {
                    HasNotNullConstraint = true;
                }

                if (spec.HasConstructorConstraint)
                {
                    HasConstructorConstraint = true;
                }

                foreach (string fmt in spec.ConstraintTypeFormats)
                {
                    string rendered = RenderSignatureTypeString(fmt, tpMap, semanticModel, position);
                    if (_typeConstraintSet.Add(rendered))
                    {
                        _typeConstraints.Add(rendered);
                    }
                }
            }

            public TypeParameterConstraintClauseSyntax? BuildClause(
                string typeParamName,
                bool supportsCSharp8,
                bool nullableAnnotationsEnabled)
            {
                var constraints = new List<TypeParameterConstraintSyntax>();

                // Primary constraint must come first per C# syntax rules.
                if (HasUnmanagedConstraint)
                {
                    constraints.Add(SyntaxFactory.TypeConstraint(SyntaxFactory.IdentifierName("unmanaged")));
                }
                else if (HasStructConstraint)
                {
                    constraints.Add(SyntaxFactory.ClassOrStructConstraint(SyntaxKind.StructConstraint));
                }
                else if (HasClassConstraint)
                {
                    ClassOrStructConstraintSyntax classConstraint = SyntaxFactory.ClassOrStructConstraint(SyntaxKind.ClassConstraint);
                    if (HasClassNullable && supportsCSharp8 && nullableAnnotationsEnabled)
                    {
                        classConstraint = classConstraint.WithQuestionToken(SyntaxFactory.Token(SyntaxKind.QuestionToken));
                    }
                    constraints.Add(classConstraint);
                }
                else if (HasNotNullConstraint && supportsCSharp8)
                {
                    constraints.Add(SyntaxFactory.TypeConstraint(SyntaxFactory.IdentifierName("notnull")));
                }

                foreach (string typeConstraint in _typeConstraints)
                {
                    constraints.Add(SyntaxFactory.TypeConstraint(SyntaxFactory.ParseTypeName(typeConstraint)));
                }

                if (HasConstructorConstraint && !HasStructConstraint && !HasUnmanagedConstraint)
                {
                    constraints.Add(SyntaxFactory.ConstructorConstraint());
                }

                if (constraints.Count == 0)
                {
                    return null;
                }

                return SyntaxFactory.TypeParameterConstraintClause(
                    SyntaxFactory.IdentifierName(typeParamName),
                    SyntaxFactory.SeparatedList(constraints));
            }
        }

        private ClassDeclarationSyntax? FindExtensionClass(SyntaxNode extensionContainer)
        {
            SyntaxList<MemberDeclarationSyntax> members = extensionContainer is NamespaceDeclarationSyntax ns
                ? ns.Members
                : ((CompilationUnitSyntax)extensionContainer).Members;

            return System.Linq.Enumerable.FirstOrDefault(
                System.Linq.Enumerable.OfType<ClassDeclarationSyntax>(members),
                c => c.Identifier.ValueText == Options.ExtensionClassName &&
                     c.Modifiers.Any(SyntaxKind.StaticKeyword));
        }

        private static ParameterSyntax[] BuildFullParamArray(
            string sourceParamName,
            TypeSyntax receiverTypeSyntax,
            ImmutableArray<ParameterSyntax> extraParameters)
        {
            var result = new ParameterSyntax[1 + extraParameters.Length];
            result[0] = SyntaxFactory.Parameter(SyntaxFactory.Identifier(sourceParamName))
                .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.ThisKeyword)))
                .WithType(receiverTypeSyntax);
            for (int i = 0; i < extraParameters.Length; i++)
            {
                result[i + 1] = extraParameters[i];
            }
            return result;
        }

        private static bool SameExtensionSignature(
            MethodDeclarationSyntax existingMethod,
            int candidateArity,
            ParameterSyntax[] candidateParams,
            ImmutableArray<TypeParameterConstraintClauseSyntax> candidateConstraints,
            TypeSyntax candidateReturnType,
            out bool sameReturnAndConstraints)
        {
            int existingArity = existingMethod.TypeParameterList?.Parameters.Count ?? 0;
            if (existingArity != candidateArity || existingMethod.ParameterList.Parameters.Count != candidateParams.Length)
            {
                sameReturnAndConstraints = false;
                return false;
            }

            for (int i = 0; i < candidateParams.Length; i++)
            {
                string existingType = existingMethod.ParameterList.Parameters[i].Type?.NormalizeWhitespace().ToFullString() ?? string.Empty;
                string candidateType = candidateParams[i].Type?.NormalizeWhitespace().ToFullString() ?? string.Empty;
                if (!string.Equals(existingType, candidateType, StringComparison.Ordinal))
                {
                    sameReturnAndConstraints = false;
                    return false;
                }
            }

            string existingRet = existingMethod.ReturnType.NormalizeWhitespace().ToFullString();
            string candidateRet = candidateReturnType.NormalizeWhitespace().ToFullString();
            bool sameRet = string.Equals(existingRet, candidateRet, StringComparison.Ordinal);

            string existingConstraintStr = NormalizeConstraintClauses(existingMethod.ConstraintClauses);
            string candidateConstraintStr = NormalizeConstraintClauses(candidateConstraints);
            sameReturnAndConstraints = sameRet && string.Equals(existingConstraintStr, candidateConstraintStr, StringComparison.Ordinal);
            return true;
        }

        private static string NormalizeConstraintClauses(IEnumerable<TypeParameterConstraintClauseSyntax> clauses)
        {
            return string.Join(
                " ",
                clauses.Select(c => c.NormalizeWhitespace().ToFullString()));
        }

        private static string RenderSignatureTypeString(
            string format,
            IReadOnlyDictionary<int, string> tpMap,
            SemanticModel semanticModel,
            int position)
        {
            string substituted = TypeParamTokenRegex.Replace(format, match =>
            {
                if (int.TryParse(match.Groups[1].Value, out int tpIdx) &&
                    tpMap.TryGetValue(tpIdx, out string? name))
                {
                    return name;
                }

                return match.Value;
            });

            return GlobalQualifiedTypeRegex.Replace(substituted, match =>
            {
                string ns = match.Groups[1].Value;
                string typeName = match.Groups[2].Value;
                ImmutableArray<ISymbol> candidates = semanticModel.LookupNamespacesAndTypes(position, name: typeName);
                bool inScope =
                    candidates.Any(s => s is INamedTypeSymbol && s.ContainingNamespace?.ToDisplayString() == ns) &&
                    candidates.All(s => !(s is INamedTypeSymbol) || s.ContainingNamespace?.ToDisplayString() == ns);
                return inScope ? typeName : match.Value;
            });
        }

        private static TypeSyntax RenderSignatureTypeSyntax(
            string format,
            IReadOnlyDictionary<int, string> tpMap,
            SemanticModel semanticModel,
            int position)
        {
            return SyntaxFactory.ParseTypeName(
                RenderSignatureTypeString(format, tpMap, semanticModel, position));
        }

        private static TypeSyntax FormatGenericType(
            SemanticModel semanticModel,
            int position,
            string expectedNamespace,
            string typeName,
            params TypeSyntax[] typeArgs)
        {
            bool inScope = semanticModel
                .LookupNamespacesAndTypes(position, name: typeName)
                .Any(s => s.ContainingNamespace?.ToDisplayString() == expectedNamespace);

            string prefix = inScope ? typeName : $"global::{expectedNamespace}.{typeName}";
            string joined = string.Join(", ", typeArgs.Select(t => t.NormalizeWhitespace().ToFullString()));
            return SyntaxFactory.ParseTypeName($"{prefix}<{joined}>");
        }

        private static ITypeSymbol? TryInferCollectionSelectorElementType(LinqCallable collectionSelector, SemanticModel semanticModel)
        {
            ExpressionSyntax? expr = collectionSelector.LambdaSyntax ?? (ExpressionSyntax?)collectionSelector.MethodGroupSyntax;
            if (expr != null && expr.SyntaxTree == semanticModel.SyntaxTree)
            {
                ITypeSymbol? delegateType = semanticModel.GetTypeInfo(expr).ConvertedType;
                if (delegateType is INamedTypeSymbol named && named.DelegateInvokeMethod != null)
                {
                    ITypeSymbol retType = named.DelegateInvokeMethod.ReturnType;
                    if (retType is IArrayTypeSymbol arr)
                    {
                        return arr.ElementType;
                    }
                    if (retType is INamedTypeSymbol retNamed && retNamed.TypeArguments.Length == 1)
                    {
                        return retNamed.TypeArguments[0];
                    }
                }
            }

            return null;
        }

        private static ITypeSymbol? TryInferAggregateAccumulateType(LinqOp aggregateOp, SemanticModel semanticModel)
        {
            if (aggregateOp.SecondaryCallable != null)
            {
                if (aggregateOp.SecondaryCallable.Parameters.Length > 0)
                {
                    return aggregateOp.SecondaryCallable.Parameters[0].Type;
                }
            }

            if (aggregateOp.PrimaryExpression != null && aggregateOp.PrimaryExpression.SyntaxTree == semanticModel.SyntaxTree)
            {
                return semanticModel.GetTypeInfo(aggregateOp.PrimaryExpression).Type;
            }

            return null;
        }

        private static bool IsAccessibleOutsideType(ITypeSymbol type)
        {
            if (type.DeclaredAccessibility == Accessibility.Private)
            {
                return false;
            }

            if (type is IArrayTypeSymbol arr)
            {
                return IsAccessibleOutsideType(arr.ElementType);
            }

            if (type is INamedTypeSymbol named)
            {
                if (named.ContainingType != null && !IsAccessibleOutsideType(named.ContainingType))
                {
                    return false;
                }

                foreach (ITypeSymbol arg in named.TypeArguments)
                {
                    if (!IsAccessibleOutsideType(arg))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static IEnumerable<ExpressionSyntax> EnumerateChainArguments(
            InvocationExpressionSyntax rootInvocation,
            ExpressionSyntax? rootSourceExpr)
        {
            var collected = new List<ExpressionSyntax>();
            InvocationExpressionSyntax? current = rootInvocation;

            while (current != null)
            {
                foreach (ArgumentSyntax arg in current.ArgumentList.Arguments)
                {
                    if (rootSourceExpr != null && arg.Expression == rootSourceExpr)
                    {
                        continue;
                    }

                    collected.Add(arg.Expression);
                }

                if (current.Expression is MemberAccessExpressionSyntax ma)
                {
                    if (ma.Expression == rootSourceExpr)
                    {
                        break;
                    }

                    current = ma.Expression as InvocationExpressionSyntax;
                }
                else
                {
                    break;
                }
            }

            collected.Reverse();
            return collected;
        }

        private static LinqOp[] RewriteCapturedRenames(
            LinqOp[] ops,
            SemanticModel semanticModel,
            Dictionary<ISymbol, string> renames)
        {
            var rewriter = new CapturedSymbolRenameRewriter(semanticModel, renames);
            var updated = new LinqOp[ops.Length];
            updated[0] = ops[0];

            for (int i = 1; i < ops.Length; i++)
            {
                LinqOp op = ops[i];
                updated[i] = new LinqOp(
                    op.Kind,
                    op.ElementType,
                    op.KeyType,
                    op.TargetTypeArgument,
                    op.PrimaryExpression != null ? (ExpressionSyntax)rewriter.Visit(op.PrimaryExpression) : null,
                    op.SecondaryExpression != null ? (ExpressionSyntax)rewriter.Visit(op.SecondaryExpression) : null,
                    RewriteCallable(op.PrimaryCallable, rewriter),
                    RewriteCallable(op.SecondaryCallable, rewriter),
                    op.UsesIndexParameter,
                    op.CollectionType);
            }

            return updated;
        }

        private static LinqCallable? RewriteCallable(LinqCallable? callable, CapturedSymbolRenameRewriter rewriter)
        {
            if (callable == null || callable.IsMethodGroup || callable.LambdaSyntax == null || callable.BodyExpression == null)
            {
                return callable;
            }

            ExpressionSyntax newBody = (ExpressionSyntax)rewriter.Visit(callable.BodyExpression);
            return LinqCallable.FromLambda(callable.LambdaSyntax, newBody, callable.Parameters);
        }

        private sealed class CapturedSymbolRenameRewriter : CSharpSyntaxRewriter
        {
            private readonly SemanticModel _semanticModel;
            private readonly Dictionary<ISymbol, string> _renames;

            public CapturedSymbolRenameRewriter(SemanticModel semanticModel, Dictionary<ISymbol, string> renames)
            {
                _semanticModel = semanticModel;
                _renames = renames;
            }

            public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
            {
                if (node.SyntaxTree == _semanticModel.SyntaxTree)
                {
                    ISymbol? sym = _semanticModel.GetSymbolInfo(node).Symbol;
                    if (sym != null && _renames.TryGetValue(sym, out string? newName))
                    {
                        return SyntaxFactory.IdentifierName(newName).WithTriviaFrom(node);
                    }
                }

                return base.VisitIdentifierName(node);
            }
        }

        private static BlockSyntax? FindEnclosingCallableBodyBlock(SyntaxNode node)
        {
            SyntaxNode? current = node.Parent;
            while (current != null)
            {
                if (current is BaseMethodDeclarationSyntax method && method.Body != null)
                {
                    return method.Body;
                }

                if (current is LocalFunctionStatementSyntax localFunc && localFunc.Body != null)
                {
                    return localFunc.Body;
                }

                if (current is AccessorDeclarationSyntax accessor && accessor.Body != null)
                {
                    return accessor.Body;
                }

                if (current is AnonymousFunctionExpressionSyntax anon && anon.Block != null)
                {
                    return anon.Block;
                }

                current = current.Parent;
            }

            return null;
        }

        private static ParameterSyntax MakeParameter(
            ITypeSymbol typeSymbol,
            string name,
            SemanticModel semanticModel,
            int position)
        {
            TypeSyntax typeSyntax = SyntaxFactory.ParseTypeName(
                typeSymbol.ToMinimalDisplayString(semanticModel, position));
            return SyntaxFactory.Parameter(SyntaxFactory.Identifier(name)).WithType(typeSyntax);
        }

        private static string AllocateParamName(string preferred, HashSet<string> used)
        {
            string clean = string.IsNullOrWhiteSpace(preferred) ? "arg" : preferred.TrimStart('@');
            if (used.Add(clean))
            {
                return clean;
            }

            int i = 1;
            while (true)
            {
                string candidate = clean + i;
                if (used.Add(candidate))
                {
                    return candidate;
                }
                i++;
            }
        }

        private static bool ContainsAnonymousType(ITypeSymbol type)
        {
            if (type.IsAnonymousType)
            {
                return true;
            }

            if (type is IArrayTypeSymbol arr)
            {
                return ContainsAnonymousType(arr.ElementType);
            }

            if (type is INamedTypeSymbol named)
            {
                foreach (ITypeSymbol arg in named.TypeArguments)
                {
                    if (ContainsAnonymousType(arg))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static LinqOp[] ToArray(ImmutableArray<LinqOp> ops)
        {
            var arr = new LinqOp[ops.Length];
            for (int i = 0; i < ops.Length; i++)
            {
                arr[i] = ops[i];
            }
            return arr;
        }

        private bool TryResolveTargetContext(
            InvocationExpressionSyntax invocation,
            SemanticModel semanticModel,
            ITypeSymbol? resultType,
            out FusionContext? context,
            out StatementSyntax? anchorStatement)
        {
            context = null;
            anchorStatement = null;

            SyntaxNode? parent = invocation.Parent;

            // 1. `return source.Where(...).FirstOrDefault();`
            if (parent is ReturnStatementSyntax returnStmt && returnStmt.Expression == invocation)
            {
                anchorStatement = returnStmt;
                context = new FusionContext(
                    semanticModel,
                    returnStmt.SpanStart,
                    FusionTargetKind.ReturnStatement,
                    Options,
                    resultTypeSymbol: resultType);
                return true;
            }

            // 2. `var x = source.Where(...).FirstOrDefault();`
            if (parent is EqualsValueClauseSyntax equalsClause &&
                equalsClause.Parent is VariableDeclaratorSyntax declarator &&
                declarator.Parent is VariableDeclarationSyntax varDecl &&
                varDecl.Variables.Count == 1 &&
                varDecl.Parent is LocalDeclarationStatementSyntax localDecl &&
                !localDecl.IsConst &&
                localDecl.UsingKeyword.IsKind(SyntaxKind.None))
            {
                anchorStatement = localDecl;
                context = new FusionContext(
                    semanticModel,
                    localDecl.SpanStart,
                    FusionTargetKind.LocalDeclaration,
                    Options,
                    targetVariableName: declarator.Identifier.ValueText,
                    targetVariableType: varDecl.Type,
                    resultTypeSymbol: resultType);
                return true;
            }

            // 3. `x = source.Where(...).FirstOrDefault();`
            if (parent is AssignmentExpressionSyntax assignExpr &&
                assignExpr.IsKind(SyntaxKind.SimpleAssignmentExpression) &&
                assignExpr.Right == invocation &&
                assignExpr.Left is IdentifierNameSyntax targetIdent &&
                assignExpr.Parent is ExpressionStatementSyntax exprStmt)
            {
                anchorStatement = exprStmt;
                context = new FusionContext(
                    semanticModel,
                    exprStmt.SpanStart,
                    FusionTargetKind.AssignmentStatement,
                    Options,
                    targetVariableName: targetIdent.Identifier.ValueText,
                    resultTypeSymbol: resultType);
                return true;
            }

            // 4. Nested inside `if (source.Where(...).Any())` or other unconditional single-evaluation statement
            if (TryFindHoistableStatement(invocation, out StatementSyntax? hoistTarget))
            {
                anchorStatement = hoistTarget;
                context = new FusionContext(
                    semanticModel,
                    hoistTarget!.SpanStart,
                    FusionTargetKind.NestedExpression,
                    Options,
                    resultTypeSymbol: resultType);
                return true;
            }

            return false;
        }

        private static bool TryFindHoistableStatement(InvocationExpressionSyntax invocation, out StatementSyntax? statement)
        {
            statement = null;
            SyntaxNode? current = invocation.Parent;

            while (current != null)
            {
                if (current is BinaryExpressionSyntax bin &&
                    (bin.IsKind(SyntaxKind.LogicalAndExpression) ||
                     bin.IsKind(SyntaxKind.LogicalOrExpression) ||
                     bin.IsKind(SyntaxKind.CoalesceExpression)))
                {
                    return false;
                }

                if (current is ConditionalExpressionSyntax ||
                    current is LambdaExpressionSyntax ||
                    current is WhileStatementSyntax ||
                    current is DoStatementSyntax ||
                    current is ForStatementSyntax)
                {
                    return false;
                }

                if (current is StatementSyntax stmt)
                {
                    if (stmt.Parent is BlockSyntax || stmt.Parent is SwitchSectionSyntax)
                    {
                        statement = stmt;
                        return true;
                    }

                    return false;
                }

                current = current.Parent;
            }

            return false;
        }
    }
}
