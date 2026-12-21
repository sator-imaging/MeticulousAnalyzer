using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SatorImaging.MeticulousAnalyzer.Analysis.LinqFusion
{
    public sealed class LoopGenerationResult
    {
        public ImmutableArray<StatementSyntax> Statements { get; }
        public ExpressionSyntax? ResultExpression { get; }

        public LoopGenerationResult(
            ImmutableArray<StatementSyntax> statements,
            ExpressionSyntax? resultExpression = null)
        {
            Statements = statements;
            ResultExpression = resultExpression;
        }
    }

    public sealed class MethodGenerationResult
    {
        public string MethodName { get; }
        public InvocationExpressionSyntax CallExpression { get; }
        public MethodDeclarationSyntax? HelperMethod { get; }
        public LocalFunctionStatementSyntax? LocalFunction { get; }

        public MethodGenerationResult(
            string methodName,
            InvocationExpressionSyntax callExpression,
            MethodDeclarationSyntax? helperMethod = null,
            LocalFunctionStatementSyntax? localFunction = null)
        {
            MethodName = methodName;
            CallExpression = callExpression;
            HelperMethod = helperMethod;
            LocalFunction = localFunction;
        }
    }

    /// <summary>
    /// Composable Roslyn loop-fusion syntax generator.
    /// Converts an arbitrary sequence of LinqOp nodes into allocation-free procedural loops
    /// without hardcoded per-pair templates.
    /// </summary>
    public static class LinqLoopGenerator
    {
        public static LoopGenerationResult GenerateLoop(FusionContext context, params LinqOp[] operations)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (operations == null || operations.Length == 0)
            {
                throw new ArgumentException("At least one LinqOp (Source or Empty) is required.", nameof(operations));
            }

            // Normalize any terminal operators that still carry an inline predicate
            // (e.g. programmatic callers passing First(pred) directly instead of Where(pred), First()).
            List<LinqOp> normalized = NormalizeInlinePredicates(operations);

            LinqOp sourceOp = normalized[0];
            if (sourceOp.Role != LinqOpRole.Source)
            {
                throw new ArgumentException("First operation must be LinqOpKind.Source or LinqOpKind.Empty.", nameof(operations));
            }

            LinqOp terminalOp = normalized[normalized.Count - 1];
            if (terminalOp.Role != LinqOpRole.Terminal)
            {
                throw new ArgumentException("Final operation must be a Terminal sink (e.g. FirstOrDefault, Any, Count, ToList).", nameof(operations));
            }

            var pipeline = new List<LinqOp>();
            for (int i = 1; i < normalized.Count - 1; i++)
            {
                pipeline.Add(normalized[i]);
            }

            var state = new EmitterState(context, terminalOp);

            // Handle Enumerable.Empty<T>() directly without emitting any loop.
            if (sourceOp.Kind == LinqOpKind.Empty)
            {
                state.EmitTerminalPrologue(
                    terminalOp.ElementType ?? sourceOp.ElementType,
                    terminalOp.ElementTypeSyntax ?? sourceOp.ElementTypeSyntax);
                state.EmitTerminalEpilogue(
                    terminalOp.ElementType ?? sourceOp.ElementType,
                    terminalOp.ElementTypeSyntax ?? sourceOp.ElementTypeSyntax);
                return new LoopGenerationResult(state.BuildStatements(), state.ResultExpression);
            }

            // Emit terminal prologue accumulators/flags before any loop.
            ITypeSymbol? currentType = sourceOp.ElementType;
            TypeSyntax? currentTypeSyntax = sourceOp.ElementTypeSyntax;
            for (int i = 0; i < pipeline.Count; i++)
            {
                if (pipeline[i].ElementType != null)
                {
                    currentType = pipeline[i].ElementType;
                }
                if (pipeline[i].ElementTypeSyntax != null)
                {
                    currentTypeSyntax = pipeline[i].ElementTypeSyntax;
                }
            }

            state.EmitTerminalPrologue(
                terminalOp.ElementType ?? currentType,
                terminalOp.ElementTypeSyntax ?? currentTypeSyntax);

            // Lower the pipeline recursively from index 0.
            StatementSyntax[] coreLoopStatements = BuildLoopFromSource(
                state,
                sourceOp.PrimaryExpression!,
                sourceOp.ElementType,
                sourceOp.ElementTypeSyntax,
                sourceOp.CollectionType,
                pipeline,
                0,
                loopDepth: 0);

            state.BodyStatements.AddRange(coreLoopStatements);
            state.EmitTerminalEpilogue(
                terminalOp.ElementType ?? currentType,
                terminalOp.ElementTypeSyntax ?? currentTypeSyntax);

            return new LoopGenerationResult(state.BuildStatements(), state.ResultExpression);
        }

        /// <summary>
        /// Builds a descriptive method name such as LinqFusion_Where_FirstOrDefault from a LinqOp chain.
        /// </summary>
        public static string BuildMethodName(string prefix, params LinqOp[] operations)
        {
            string cleanPrefix = string.IsNullOrWhiteSpace(prefix) ? "LinqFusion" : prefix.Trim();
            var parts = new List<string>();
            if (operations != null)
            {
                foreach (LinqOp op in operations)
                {
                    if (op.Kind == LinqOpKind.Source)
                    {
                        continue;
                    }

                    parts.Add(op.Kind.ToString());
                }
            }

            return parts.Count == 0
                ? cleanPrefix + "_Loop"
                : cleanPrefix + "_" + string.Join("_", parts);
        }

        /// <summary>
        /// Generates a standalone private static helper method or local function (e.g. LinqFusion_Where_Select(...))
        /// wrapping GenerateLoop(ReturnStatement, ops) along with the matching call-site invocation expression.
        /// </summary>
        public static MethodGenerationResult GenerateMethod(
            FusionContext context,
            string methodName,
            ImmutableArray<ParameterSyntax> parameters,
            ImmutableArray<ArgumentSyntax> callArguments,
            ITypeSymbol returnType,
            bool isStatic,
            bool asLocalFunction,
            params LinqOp[] operations)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (string.IsNullOrWhiteSpace(methodName)) throw new ArgumentException("Method name is required.", nameof(methodName));
            if (returnType == null) throw new ArgumentNullException(nameof(returnType));

            LoopGenerationResult bodyResult = GenerateLoop(context, operations);

            TypeSyntax returnTypeSyntax = SyntaxFactory.ParseTypeName(
                returnType.ToMinimalDisplayString(context.SemanticModel, context.Position));

            ParameterListSyntax paramList = SyntaxFactory.ParameterList(SyntaxFactory.SeparatedList(parameters));
            BlockSyntax bodyBlock = SyntaxFactory.Block(bodyResult.Statements);

            InvocationExpressionSyntax callExpr = SyntaxFactory.InvocationExpression(
                SyntaxFactory.IdentifierName(methodName),
                SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(callArguments)));

            if (asLocalFunction)
            {
                SyntaxTokenList modifiers = isStatic
                    ? SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.StaticKeyword))
                    : SyntaxFactory.TokenList();

                LocalFunctionStatementSyntax localFunc = SyntaxFactory.LocalFunctionStatement(
                        returnTypeSyntax,
                        SyntaxFactory.Identifier(methodName))
                    .WithModifiers(modifiers)
                    .WithParameterList(paramList)
                    .WithBody(bodyBlock);

                return new MethodGenerationResult(methodName, callExpr, localFunction: localFunc);
            }

            SyntaxTokenList methodModifiers = isStatic
                ? SyntaxFactory.TokenList(
                    SyntaxFactory.Token(SyntaxKind.PrivateKeyword),
                    SyntaxFactory.Token(SyntaxKind.StaticKeyword))
                : SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PrivateKeyword));

            MethodDeclarationSyntax helperMethod = SyntaxFactory.MethodDeclaration(
                    returnTypeSyntax,
                    SyntaxFactory.Identifier(methodName))
                .WithModifiers(methodModifiers)
                .WithParameterList(paramList)
                .WithBody(bodyBlock);

            return new MethodGenerationResult(methodName, callExpr, helperMethod: helperMethod);
        }

        /// <summary>
        /// Generates a static extension method (e.g. public static bool LinqFusion_Where_Any&lt;TSource&gt;(this IEnumerable&lt;TSource&gt; source, Func&lt;TSource, bool&gt; predicate))
        /// along with the matching receiver.LinqFusion_...(...) call expression.
        /// </summary>
        public static MethodGenerationResult GenerateExtensionMethod(
            FusionContext context,
            string methodName,
            ExpressionSyntax receiverExpression,
            TypeSyntax receiverTypeSyntax,
            string receiverParamName,
            ImmutableArray<TypeParameterSyntax> typeParameters,
            ImmutableArray<TypeSyntax> explicitCallTypeArguments,
            ImmutableArray<ParameterSyntax> extraParameters,
            ImmutableArray<ArgumentSyntax> extraCallArguments,
            TypeSyntax returnTypeSyntax,
            params LinqOp[] operations)
            => GenerateExtensionMethod(
                context,
                methodName,
                receiverExpression,
                receiverTypeSyntax,
                receiverParamName,
                typeParameters,
                ImmutableArray<TypeParameterConstraintClauseSyntax>.Empty,
                explicitCallTypeArguments,
                extraParameters,
                extraCallArguments,
                returnTypeSyntax,
                operations);

        public static MethodGenerationResult GenerateExtensionMethod(
            FusionContext context,
            string methodName,
            ExpressionSyntax receiverExpression,
            TypeSyntax receiverTypeSyntax,
            string receiverParamName,
            ImmutableArray<TypeParameterSyntax> typeParameters,
            ImmutableArray<TypeParameterConstraintClauseSyntax> constraintClauses,
            ImmutableArray<TypeSyntax> explicitCallTypeArguments,
            ImmutableArray<ParameterSyntax> extraParameters,
            ImmutableArray<ArgumentSyntax> extraCallArguments,
            TypeSyntax returnTypeSyntax,
            params LinqOp[] operations)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (string.IsNullOrWhiteSpace(methodName)) throw new ArgumentException("Method name is required.", nameof(methodName));
            if (receiverExpression == null) throw new ArgumentNullException(nameof(receiverExpression));
            if (receiverTypeSyntax == null) throw new ArgumentNullException(nameof(receiverTypeSyntax));
            if (returnTypeSyntax == null) throw new ArgumentNullException(nameof(returnTypeSyntax));

            LoopGenerationResult bodyResult = GenerateLoop(context, operations);

            ParameterSyntax thisParam = SyntaxFactory.Parameter(SyntaxFactory.Identifier(receiverParamName))
                .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.ThisKeyword)))
                .WithType(receiverTypeSyntax);

            var allParams = ImmutableArray.CreateBuilder<ParameterSyntax>(1 + extraParameters.Length);
            allParams.Add(thisParam);
            allParams.AddRange(extraParameters);

            ParameterListSyntax paramList = SyntaxFactory.ParameterList(
                SyntaxFactory.SeparatedList(allParams.ToImmutable()));
            BlockSyntax bodyBlock = SyntaxFactory.Block(bodyResult.Statements);

            MethodDeclarationSyntax extMethod = SyntaxFactory.MethodDeclaration(
                    returnTypeSyntax,
                    SyntaxFactory.Identifier(methodName))
                .WithModifiers(SyntaxFactory.TokenList(
                    SyntaxFactory.Token(SyntaxKind.PublicKeyword),
                    SyntaxFactory.Token(SyntaxKind.StaticKeyword)))
                .WithParameterList(paramList)
                .WithBody(bodyBlock);

            if (!typeParameters.IsDefaultOrEmpty)
            {
                extMethod = extMethod.WithTypeParameterList(
                    SyntaxFactory.TypeParameterList(SyntaxFactory.SeparatedList(typeParameters)));
            }

            if (!constraintClauses.IsDefaultOrEmpty)
            {
                extMethod = extMethod.WithConstraintClauses(
                    SyntaxFactory.List(constraintClauses));
            }

            ExpressionSyntax cleanReceiver = receiverExpression.WithoutTrivia();
            if (cleanReceiver is BinaryExpressionSyntax ||
                cleanReceiver is ConditionalExpressionSyntax ||
                cleanReceiver is CastExpressionSyntax ||
                cleanReceiver is AssignmentExpressionSyntax)
            {
                cleanReceiver = SyntaxFactory.ParenthesizedExpression(cleanReceiver);
            }

            SimpleNameSyntax memberName = !explicitCallTypeArguments.IsDefaultOrEmpty
                ? (SimpleNameSyntax)SyntaxFactory.GenericName(
                    SyntaxFactory.Identifier(methodName),
                    SyntaxFactory.TypeArgumentList(SyntaxFactory.SeparatedList(explicitCallTypeArguments)))
                : SyntaxFactory.IdentifierName(methodName);

            InvocationExpressionSyntax callExpr = SyntaxFactory.InvocationExpression(
                SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    cleanReceiver,
                    memberName),
                SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(extraCallArguments)));

            return new MethodGenerationResult(methodName, callExpr, helperMethod: extMethod);
        }

        /// <summary>
        /// Overload accepting concrete ITypeSymbol receiver/return types (delegates to TypeSyntax overload).
        /// </summary>
        public static MethodGenerationResult GenerateExtensionMethod(
            FusionContext context,
            string methodName,
            ExpressionSyntax receiverExpression,
            ITypeSymbol receiverType,
            string receiverParamName,
            ImmutableArray<ParameterSyntax> extraParameters,
            ImmutableArray<ArgumentSyntax> extraCallArguments,
            ITypeSymbol returnType,
            params LinqOp[] operations)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (receiverType == null) throw new ArgumentNullException(nameof(receiverType));
            if (returnType == null) throw new ArgumentNullException(nameof(returnType));

            TypeSyntax receiverTypeSyntax = SyntaxFactory.ParseTypeName(
                receiverType.ToMinimalDisplayString(context.SemanticModel, context.Position));
            TypeSyntax returnTypeSyntax = SyntaxFactory.ParseTypeName(
                returnType.ToMinimalDisplayString(context.SemanticModel, context.Position));

            return GenerateExtensionMethod(
                context,
                methodName,
                receiverExpression,
                receiverTypeSyntax,
                receiverParamName,
                ImmutableArray<TypeParameterSyntax>.Empty,
                ImmutableArray<TypeSyntax>.Empty,
                extraParameters,
                extraCallArguments,
                returnTypeSyntax,
                operations);
        }

        private static List<LinqOp> NormalizeInlinePredicates(LinqOp[] ops)
        {
            var list = new List<LinqOp>(ops.Length + 1);
            foreach (LinqOp op in ops)
            {
                bool terminalWithPredicate =
                    op.PrimaryCallable != null &&
                    (op.Kind == LinqOpKind.Any ||
                     op.Kind == LinqOpKind.Count ||
                     op.Kind == LinqOpKind.LongCount ||
                     op.Kind == LinqOpKind.First ||
                     op.Kind == LinqOpKind.FirstOrDefault ||
                     op.Kind == LinqOpKind.Single ||
                     op.Kind == LinqOpKind.SingleOrDefault ||
                     op.Kind == LinqOpKind.Last ||
                     op.Kind == LinqOpKind.LastOrDefault);

                if (terminalWithPredicate)
                {
                    list.Add(LinqOp.Where(op.PrimaryCallable!, op.UsesIndexParameter));
                    list.Add(new LinqOp(
                        op.Kind,
                        elementType: op.ElementType,
                        keyType: op.KeyType,
                        targetTypeArgument: op.TargetTypeArgument,
                        primaryExpression: op.PrimaryExpression,
                        secondaryExpression: op.SecondaryExpression,
                        elementTypeSyntax: op.ElementTypeSyntax,
                        keyTypeSyntax: op.KeyTypeSyntax,
                        targetTypeSyntax: op.TargetTypeSyntax));
                }
                else
                {
                    list.Add(op);
                }
            }

            return list;
        }

        private static StatementSyntax[] BuildLoopFromSource(
            EmitterState state,
            ExpressionSyntax sourceExpr,
            ITypeSymbol? sourceElemType,
            TypeSyntax? sourceElemTypeSyntax,
            ITypeSymbol? sourceCollectionType,
            List<LinqOp> pipeline,
            int startIndex,
            int loopDepth)
        {
            string itemVar = state.Context.AllocateIdentifier("_item");
            ExpressionSyntax itemIdent = SyntaxFactory.IdentifierName(itemVar);

            // Emit the remainder of pipeline + terminal inside the loop frame.
            List<StatementSyntax> loopBody = EmitPipelineStep(
                state,
                pipeline,
                startIndex,
                itemIdent,
                sourceElemType,
                sourceElemTypeSyntax,
                activeIndexExpr: null,
                loopDepth: loopDepth);

            var result = new List<StatementSyntax>();

            // Fast-path indexed for-loop when enabled and receiver is an array or IReadOnlyList/List.
            ITypeSymbol? receiverType = sourceCollectionType ?? (sourceExpr.SyntaxTree == state.Context.SemanticModel.SyntaxTree
                ? state.Context.SemanticModel.GetTypeInfo(sourceExpr).Type
                : null);
            if (loopDepth == 0 &&
                state.Context.Options.LoopStrategy == LoopStrategy.IndexedForWhenSupported &&
                TryGetLengthMember(receiverType, out string? lengthMember))
            {
                ExpressionSyntax iterSource = sourceExpr;
                if (!(sourceExpr is IdentifierNameSyntax))
                {
                    string srcVar = state.Context.AllocateIdentifier("_src");
                    result.Add(LocalVar(srcVar, sourceExpr));
                    iterSource = SyntaxFactory.IdentifierName(srcVar);
                }

                string idxVar = state.Context.AllocateIdentifier("_i");
                IdentifierNameSyntax idxIdent = SyntaxFactory.IdentifierName(idxVar);

                var elementDecl = LocalVar(
                    itemVar,
                    SyntaxFactory.ElementAccessExpression(
                        iterSource,
                        SyntaxFactory.BracketedArgumentList(
                            SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Argument(idxIdent)))));

                var fullBody = new List<StatementSyntax> { elementDecl };
                fullBody.AddRange(loopBody);

                var forInit = SyntaxFactory.VariableDeclaration(
                        SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.IntKeyword)))
                    .WithVariables(SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier(idxVar))
                            .WithInitializer(SyntaxFactory.EqualsValueClause(IntLiteral(0)))));

                var forCond = SyntaxFactory.BinaryExpression(
                    SyntaxKind.LessThanExpression,
                    idxIdent,
                    SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        iterSource,
                        SyntaxFactory.IdentifierName(lengthMember!)));

                var forIncr = SyntaxFactory.PostfixUnaryExpression(SyntaxKind.PostIncrementExpression, idxIdent);

                result.Add(SyntaxFactory.ForStatement(
                    forInit,
                    SyntaxFactory.SeparatedList<ExpressionSyntax>(),
                    forCond,
                    SyntaxFactory.SingletonSeparatedList<ExpressionSyntax>(forIncr),
                    SyntaxFactory.Block(fullBody)));

                return result.ToArray();
            }

            result.Add(SyntaxFactory.ForEachStatement(
                SyntaxFactory.IdentifierName("var"),
                SyntaxFactory.Identifier(itemVar),
                sourceExpr.WithoutTrivia(),
                SyntaxFactory.Block(loopBody)));

            return result.ToArray();
        }

        private static List<StatementSyntax> EmitPipelineStep(
            EmitterState state,
            List<LinqOp> pipeline,
            int index,
            ExpressionSyntax currentElem,
            ITypeSymbol? currentType,
            TypeSyntax? currentTypeSyntax,
            ExpressionSyntax? activeIndexExpr,
            int loopDepth)
        {
            if (index >= pipeline.Count)
            {
                return EmitTerminalBody(state, currentElem, currentType, currentTypeSyntax, loopDepth);
            }

            LinqOp op = pipeline[index];

            // Lazily allocate a stage element counter if this step uses an indexed lambda (e.g., Where((x, i) => ...)).
            var preStatements = new List<StatementSyntax>();
            ExpressionSyntax? stepIndexExpr = activeIndexExpr;
            if (op.UsesIndexParameter)
            {
                string stageIdxVar = state.Context.AllocateIdentifier("_idx");
                state.PrologueStatements.Add(TypedLocalVar("int", stageIdxVar, IntLiteral(0)));
                stepIndexExpr = SyntaxFactory.IdentifierName(stageIdxVar);
            }

            List<StatementSyntax> EmitNext(ExpressionSyntax nextElem, ITypeSymbol? nextType, TypeSyntax? nextTypeSyntax)
            {
                return EmitPipelineStep(state, pipeline, index + 1, nextElem, nextType, nextTypeSyntax, null, loopDepth);
            }

            List<StatementSyntax> WrapWithStageIndexIncrement(List<StatementSyntax> inner)
            {
                if (stepIndexExpr == null)
                {
                    return inner;
                }

                // Increment stage index after evaluating current step condition/projection.
                var postIncrement = SyntaxFactory.ExpressionStatement(
                    SyntaxFactory.PostfixUnaryExpression(SyntaxKind.PostIncrementExpression, stepIndexExpr));
                var combined = new List<StatementSyntax>(inner.Count + 1);
                combined.AddRange(inner);
                combined.Add(postIncrement);
                return combined;
            }

            switch (op.Kind)
            {
                case LinqOpKind.Where:
                {
                    ExpressionSyntax cond = LambdaBodyRewriter.RewriteSingle(
                        op.PrimaryCallable!,
                        state.Context.SemanticModel,
                        currentElem,
                        stepIndexExpr);

                    List<StatementSyntax> inner = EmitNext(currentElem, currentType, currentTypeSyntax);
                    var ifStmt = SyntaxFactory.IfStatement(cond, SyntaxFactory.Block(inner));
                    preStatements.Add(ifStmt);
                    return WrapWithStageIndexIncrement(preStatements);
                }

                case LinqOpKind.OfType:
                {
                    ITypeSymbol? targetType = op.TargetTypeArgument;
                    TypeSyntax typeSyntax = op.TargetTypeSyntax ?? state.RenderType(targetType);
                    string typedVar = state.Context.AllocateIdentifier("_typed");

                    var pattern = SyntaxFactory.DeclarationPattern(
                        typeSyntax,
                        SyntaxFactory.SingleVariableDesignation(SyntaxFactory.Identifier(typedVar)));
                    var isPattern = SyntaxFactory.IsPatternExpression(currentElem, pattern);

                    List<StatementSyntax> inner = EmitNext(
                        SyntaxFactory.IdentifierName(typedVar),
                        targetType,
                        op.TargetTypeSyntax ?? op.ElementTypeSyntax);
                    return new List<StatementSyntax>
                    {
                        SyntaxFactory.IfStatement(isPattern, SyntaxFactory.Block(inner))
                    };
                }

                case LinqOpKind.Select:
                {
                    ExpressionSyntax projectedExpr = LambdaBodyRewriter.RewriteSingle(
                        op.PrimaryCallable!,
                        state.Context.SemanticModel,
                        currentElem,
                        stepIndexExpr);

                    string projVar = state.Context.AllocateIdentifier("_proj");
                    preStatements.Add(LocalVar(projVar, projectedExpr));

                    List<StatementSyntax> inner = EmitNext(
                        SyntaxFactory.IdentifierName(projVar),
                        op.ElementType ?? currentType,
                        op.ElementTypeSyntax ?? currentTypeSyntax);

                    preStatements.AddRange(inner);
                    return WrapWithStageIndexIncrement(preStatements);
                }

                case LinqOpKind.SelectMany:
                {
                    ExpressionSyntax collectionExpr = LambdaBodyRewriter.RewriteSingle(
                        op.PrimaryCallable!,
                        state.Context.SemanticModel,
                        currentElem,
                        stepIndexExpr);

                    string innerVar = state.Context.AllocateIdentifier("_inner");
                    ExpressionSyntax innerIdent = SyntaxFactory.IdentifierName(innerVar);
                    ExpressionSyntax yieldedExpr = innerIdent;

                    var nestedBody = new List<StatementSyntax>();
                    if (op.SecondaryCallable != null)
                    {
                        IParameterSymbol? outerParam = op.SecondaryCallable.Parameters.Length > 0
                            ? op.SecondaryCallable.Parameters[0]
                            : null;
                        IParameterSymbol? innerParam = op.SecondaryCallable.Parameters.Length > 1
                            ? op.SecondaryCallable.Parameters[1]
                            : null;

                        ExpressionSyntax combinedExpr = LambdaBodyRewriter.Rewrite(
                            op.SecondaryCallable,
                            state.Context.SemanticModel,
                            (outerParam, currentElem),
                            (innerParam, innerIdent));

                        string resVar = state.Context.AllocateIdentifier("_flat");
                        nestedBody.Add(LocalVar(resVar, combinedExpr));
                        yieldedExpr = SyntaxFactory.IdentifierName(resVar);
                    }

                    List<StatementSyntax> downstream = EmitPipelineStep(
                        state,
                        pipeline,
                        index + 1,
                        yieldedExpr,
                        op.ElementType ?? currentType,
                        op.ElementTypeSyntax ?? currentTypeSyntax,
                        null,
                        loopDepth + 1);

                    nestedBody.AddRange(downstream);

                    // If downstream requested an early stop (e.g. Take/TakeWhile/First in assignment mode),
                    // check stop flag in outer loop as well.
                    var innerForeach = SyntaxFactory.ForEachStatement(
                        SyntaxFactory.IdentifierName("var"),
                        SyntaxFactory.Identifier(innerVar),
                        collectionExpr,
                        SyntaxFactory.Block(nestedBody));

                    preStatements.Add(innerForeach);
                    if (state.StopFlagName != null)
                    {
                        preStatements.Add(SyntaxFactory.IfStatement(
                            SyntaxFactory.IdentifierName(state.StopFlagName),
                            SyntaxFactory.BreakStatement()));
                    }

                    return WrapWithStageIndexIncrement(preStatements);
                }

                case LinqOpKind.Skip:
                {
                    string skipVar = state.Context.AllocateIdentifier("_skip");
                    state.PrologueStatements.Add(TypedLocalVar("int", skipVar, op.PrimaryExpression!.WithoutTrivia()));
                    IdentifierNameSyntax skipIdent = SyntaxFactory.IdentifierName(skipVar);

                    var cond = SyntaxFactory.BinaryExpression(
                        SyntaxKind.GreaterThanExpression,
                        skipIdent,
                        IntLiteral(0));

                    var decr = SyntaxFactory.ExpressionStatement(
                        SyntaxFactory.PostfixUnaryExpression(SyntaxKind.PostDecrementExpression, skipIdent));

                    List<StatementSyntax> inner = EmitNext(currentElem, currentType, currentTypeSyntax);
                    if (loopDepth == 0)
                    {
                        var skipIf = SyntaxFactory.IfStatement(
                            cond,
                            SyntaxFactory.Block(decr, SyntaxFactory.ContinueStatement()));
                        preStatements.Add(skipIf);
                        preStatements.AddRange(inner);
                    }
                    else
                    {
                        var skipIfElse = SyntaxFactory.IfStatement(
                            cond,
                            SyntaxFactory.Block(decr),
                            SyntaxFactory.ElseClause(SyntaxFactory.Block(inner)));
                        preStatements.Add(skipIfElse);
                    }

                    return preStatements;
                }

                case LinqOpKind.SkipWhile:
                {
                    string skippingVar = state.Context.AllocateIdentifier("_skipping");
                    state.PrologueStatements.Add(TypedLocalVar(
                        "bool",
                        skippingVar,
                        SyntaxFactory.LiteralExpression(SyntaxKind.TrueLiteralExpression)));
                    IdentifierNameSyntax skippingIdent = SyntaxFactory.IdentifierName(skippingVar);

                    ExpressionSyntax predExpr = LambdaBodyRewriter.RewriteSingle(
                        op.PrimaryCallable!,
                        state.Context.SemanticModel,
                        currentElem,
                        stepIndexExpr);

                    var setFalse = SyntaxFactory.ExpressionStatement(
                        SyntaxFactory.AssignmentExpression(
                            SyntaxKind.SimpleAssignmentExpression,
                            skippingIdent,
                            SyntaxFactory.LiteralExpression(SyntaxKind.FalseLiteralExpression)));

                    List<StatementSyntax> inner = EmitNext(currentElem, currentType, currentTypeSyntax);
                    if (loopDepth == 0)
                    {
                        var innerIf = SyntaxFactory.IfStatement(
                            predExpr,
                            SyntaxFactory.Block(SyntaxFactory.ContinueStatement()));
                        var outerIf = SyntaxFactory.IfStatement(
                            skippingIdent,
                            SyntaxFactory.Block(innerIf, setFalse));
                        preStatements.Add(outerIf);
                        preStatements.AddRange(inner);
                    }
                    else
                    {
                        var elseBlock = new List<StatementSyntax> { setFalse };
                        elseBlock.AddRange(inner);
                        var innerIf = SyntaxFactory.IfStatement(
                            predExpr,
                            SyntaxFactory.Block(),
                            SyntaxFactory.ElseClause(SyntaxFactory.Block(elseBlock)));
                        var outerIf = SyntaxFactory.IfStatement(
                            skippingIdent,
                            SyntaxFactory.Block(innerIf),
                            SyntaxFactory.ElseClause(SyntaxFactory.Block(inner)));
                        preStatements.Add(outerIf);
                    }

                    return WrapWithStageIndexIncrement(preStatements);
                }

                case LinqOpKind.Take:
                {
                    string takeVar = state.Context.AllocateIdentifier("_take");
                    state.PrologueStatements.Add(TypedLocalVar("int", takeVar, op.PrimaryExpression!.WithoutTrivia()));
                    IdentifierNameSyntax takeIdent = SyntaxFactory.IdentifierName(takeVar);

                    var exhausted = SyntaxFactory.BinaryExpression(
                        SyntaxKind.LessThanOrEqualExpression,
                        takeIdent,
                        IntLiteral(0));

                    var breakStatements = new List<StatementSyntax>();
                    if (loopDepth > 0)
                    {
                        string stopVar = state.EnsureStopFlag();
                        breakStatements.Add(AssignTrue(stopVar));
                    }
                    breakStatements.Add(SyntaxFactory.BreakStatement());

                    preStatements.Add(SyntaxFactory.IfStatement(exhausted, SyntaxFactory.Block(breakStatements)));
                    preStatements.Add(SyntaxFactory.ExpressionStatement(
                        SyntaxFactory.PostfixUnaryExpression(SyntaxKind.PostDecrementExpression, takeIdent)));
                    preStatements.AddRange(EmitNext(currentElem, currentType, currentTypeSyntax));
                    return preStatements;
                }

                case LinqOpKind.TakeWhile:
                {
                    ExpressionSyntax predExpr = LambdaBodyRewriter.RewriteSingle(
                        op.PrimaryCallable!,
                        state.Context.SemanticModel,
                        currentElem,
                        stepIndexExpr);

                    var negated = SyntaxFactory.PrefixUnaryExpression(
                        SyntaxKind.LogicalNotExpression,
                        SyntaxFactory.ParenthesizedExpression(predExpr));

                    var breakStatements = new List<StatementSyntax>();
                    if (loopDepth > 0)
                    {
                        string stopVar = state.EnsureStopFlag();
                        breakStatements.Add(AssignTrue(stopVar));
                    }
                    breakStatements.Add(SyntaxFactory.BreakStatement());

                    preStatements.Add(SyntaxFactory.IfStatement(negated, SyntaxFactory.Block(breakStatements)));
                    preStatements.AddRange(EmitNext(currentElem, currentType, currentTypeSyntax));
                    return WrapWithStageIndexIncrement(preStatements);
                }

                case LinqOpKind.DefaultIfEmpty:
                {
                    string hasAnyVar = state.Context.AllocateIdentifier("_hasAny");
                    state.PrologueStatements.Add(TypedLocalVar(
                        "bool",
                        hasAnyVar,
                        SyntaxFactory.LiteralExpression(SyntaxKind.FalseLiteralExpression)));

                    preStatements.Add(AssignTrue(hasAnyVar));
                    List<StatementSyntax> inner = EmitNext(currentElem, currentType, currentTypeSyntax);
                    preStatements.AddRange(inner);

                    // Schedule post-loop fallback execution once if source yielded zero elements.
                    ExpressionSyntax fallbackElem = op.PrimaryExpression != null
                        ? op.PrimaryExpression.WithoutTrivia()
                        : SyntaxFactory.DefaultExpression(state.RenderType(currentType, currentTypeSyntax));

                    List<StatementSyntax> fallbackBody = EmitNext(fallbackElem, currentType, currentTypeSyntax);
                    state.PostLoopHooks.Add(
                        SyntaxFactory.IfStatement(
                            SyntaxFactory.PrefixUnaryExpression(
                                SyntaxKind.LogicalNotExpression,
                                SyntaxFactory.IdentifierName(hasAnyVar)),
                            SyntaxFactory.Block(fallbackBody)));

                    return preStatements;
                }

                case LinqOpKind.Union:
                {
                    // Deduplicate using HashSet<T> across primary + secondary sources.
                    string seenVar = state.Context.AllocateIdentifier("_seen");
                    TypeSyntax elemTypeSyntax = state.RenderType(op.ElementType ?? currentType, op.ElementTypeSyntax ?? currentTypeSyntax);
                    string hashSetTypeName = state.FormatGenericCollection("HashSet", elemTypeSyntax);

                    ArgumentListSyntax ctorArgs = op.SecondaryExpression != null
                        ? SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                            SyntaxFactory.Argument(op.SecondaryExpression.WithoutTrivia())))
                        : SyntaxFactory.ArgumentList();

                    var seenInit = SyntaxFactory.ObjectCreationExpression(SyntaxFactory.ParseTypeName(hashSetTypeName))
                        .WithArgumentList(ctorArgs);
                    state.PrologueStatements.Add(LocalVar(seenVar, seenInit));

                    var addCall = SyntaxFactory.InvocationExpression(
                        SyntaxFactory.MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            SyntaxFactory.IdentifierName(seenVar),
                            SyntaxFactory.IdentifierName("Add")),
                        SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                            SyntaxFactory.Argument(currentElem))));

                    List<StatementSyntax> inner = EmitNext(
                        currentElem,
                        op.ElementType ?? currentType,
                        op.ElementTypeSyntax ?? currentTypeSyntax);
                    preStatements.Add(SyntaxFactory.IfStatement(addCall, SyntaxFactory.Block(inner)));

                    // Schedule second loop over Union(secondSource) with identical dedupe + downstream pipeline.
                    string secondItemVar = state.Context.AllocateIdentifier("_item");
                    IdentifierNameSyntax secondItemIdent = SyntaxFactory.IdentifierName(secondItemVar);
                    var secondAdd = SyntaxFactory.InvocationExpression(
                        SyntaxFactory.MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            SyntaxFactory.IdentifierName(seenVar),
                            SyntaxFactory.IdentifierName("Add")),
                        SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                            SyntaxFactory.Argument(secondItemIdent))));
                    List<StatementSyntax> secondInner = EmitNext(
                        secondItemIdent,
                        op.ElementType ?? currentType,
                        op.ElementTypeSyntax ?? currentTypeSyntax);

                    var secondLoop = SyntaxFactory.ForEachStatement(
                        SyntaxFactory.IdentifierName("var"),
                        SyntaxFactory.Identifier(secondItemVar),
                        op.PrimaryExpression!.WithoutTrivia(),
                        SyntaxFactory.Block(
                            SyntaxFactory.IfStatement(secondAdd, SyntaxFactory.Block(secondInner))));

                    if (state.StopFlagName != null)
                    {
                        state.PostLoopHooks.Add(SyntaxFactory.IfStatement(
                            SyntaxFactory.PrefixUnaryExpression(
                                SyntaxKind.LogicalNotExpression,
                                SyntaxFactory.IdentifierName(state.StopFlagName)),
                            SyntaxFactory.Block(secondLoop)));
                    }
                    else
                    {
                        state.PostLoopHooks.Add(secondLoop);
                    }

                    return preStatements;
                }

                default:
                    throw new NotSupportedException($"Pipeline operator {op.Kind} is not supported in mid-chain position.");
            }
        }

        private static List<StatementSyntax> EmitTerminalBody(
            EmitterState state,
            ExpressionSyntax currentElem,
            ITypeSymbol? currentType,
            TypeSyntax? currentTypeSyntax,
            int loopDepth)
        {
            LinqOp term = state.Terminal;
            bool isReturnMode = state.Context.TargetKind == FusionTargetKind.ReturnStatement;

            switch (term.Kind)
            {
                case LinqOpKind.Any:
                {
                    if (isReturnMode)
                    {
                        return new List<StatementSyntax>
                        {
                            SyntaxFactory.ReturnStatement(TrueLiteral())
                        };
                    }

                    return new List<StatementSyntax>
                    {
                        AssignExpr(state.ResultVarName!, TrueLiteral()),
                        BreakWithStopFlag(state, loopDepth)
                    };
                }

                case LinqOpKind.All:
                {
                    ExpressionSyntax pred = LambdaBodyRewriter.RewriteSingle(
                        term.PrimaryCallable!,
                        state.Context.SemanticModel,
                        currentElem);
                    var negated = SyntaxFactory.PrefixUnaryExpression(
                        SyntaxKind.LogicalNotExpression,
                        SyntaxFactory.ParenthesizedExpression(pred));

                    var failBody = isReturnMode
                        ? new StatementSyntax[] { SyntaxFactory.ReturnStatement(FalseLiteral()) }
                        : new StatementSyntax[] { AssignExpr(state.ResultVarName!, FalseLiteral()), BreakWithStopFlag(state, loopDepth) };

                    return new List<StatementSyntax>
                    {
                        SyntaxFactory.IfStatement(negated, SyntaxFactory.Block(failBody))
                    };
                }

                case LinqOpKind.Contains:
                {
                    ExpressionSyntax targetVal = term.PrimaryExpression!.WithoutTrivia();
                    ExpressionSyntax equalityExpr;
                    if (term.SecondaryExpression != null)
                    {
                        equalityExpr = SyntaxFactory.InvocationExpression(
                            SyntaxFactory.MemberAccessExpression(
                                SyntaxKind.SimpleMemberAccessExpression,
                                term.SecondaryExpression.WithoutTrivia(),
                                SyntaxFactory.IdentifierName("Equals")),
                            SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(new[]
                            {
                                SyntaxFactory.Argument(currentElem),
                                SyntaxFactory.Argument(targetVal)
                            })));
                    }
                    else
                    {
                        string eqType = state.FormatGenericCollection("EqualityComparer", state.RenderType(currentType, currentTypeSyntax));
                        equalityExpr = SyntaxFactory.InvocationExpression(
                            SyntaxFactory.MemberAccessExpression(
                                SyntaxKind.SimpleMemberAccessExpression,
                                SyntaxFactory.MemberAccessExpression(
                                    SyntaxKind.SimpleMemberAccessExpression,
                                    SyntaxFactory.ParseTypeName(eqType),
                                    SyntaxFactory.IdentifierName("Default")),
                                SyntaxFactory.IdentifierName("Equals")),
                            SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(new[]
                            {
                                SyntaxFactory.Argument(currentElem),
                                SyntaxFactory.Argument(targetVal)
                            })));
                    }

                    var hitBody = isReturnMode
                        ? new StatementSyntax[] { SyntaxFactory.ReturnStatement(TrueLiteral()) }
                        : new StatementSyntax[] { AssignExpr(state.ResultVarName!, TrueLiteral()), BreakWithStopFlag(state, loopDepth) };

                    return new List<StatementSyntax>
                    {
                        SyntaxFactory.IfStatement(equalityExpr, SyntaxFactory.Block(hitBody))
                    };
                }

                case LinqOpKind.Count:
                case LinqOpKind.LongCount:
                {
                    return new List<StatementSyntax>
                    {
                        SyntaxFactory.ExpressionStatement(
                            SyntaxFactory.PostfixUnaryExpression(
                                SyntaxKind.PostIncrementExpression,
                                SyntaxFactory.IdentifierName(state.ResultVarName!)))
                    };
                }

                case LinqOpKind.First:
                case LinqOpKind.FirstOrDefault:
                {
                    if (isReturnMode)
                    {
                        return new List<StatementSyntax>
                        {
                            SyntaxFactory.ReturnStatement(currentElem)
                        };
                    }

                    var stmts = new List<StatementSyntax>
                    {
                        AssignExpr(state.ResultVarName!, currentElem)
                    };
                    if (state.FoundVarName != null)
                    {
                        stmts.Add(AssignTrue(state.FoundVarName));
                    }
                    stmts.Add(BreakWithStopFlag(state, loopDepth));
                    return stmts;
                }

                case LinqOpKind.Single:
                case LinqOpKind.SingleOrDefault:
                {
                    var throwDuplicate = SyntaxFactory.IfStatement(
                        SyntaxFactory.IdentifierName(state.FoundVarName!),
                        SyntaxFactory.Block(ThrowInvalidOperation("Sequence contains more than one matching element")));

                    return new List<StatementSyntax>
                    {
                        throwDuplicate,
                        AssignExpr(state.ResultVarName!, currentElem),
                        AssignTrue(state.FoundVarName!)
                    };
                }

                case LinqOpKind.Last:
                case LinqOpKind.LastOrDefault:
                {
                    return new List<StatementSyntax>
                    {
                        AssignExpr(state.ResultVarName!, currentElem),
                        AssignTrue(state.FoundVarName!)
                    };
                }

                case LinqOpKind.ElementAt:
                case LinqOpKind.ElementAtOrDefault:
                {
                    var matchCond = SyntaxFactory.BinaryExpression(
                        SyntaxKind.EqualsExpression,
                        SyntaxFactory.IdentifierName(state.CounterVarName!),
                        SyntaxFactory.IdentifierName(state.TargetIndexVarName!));

                    var hitBody = isReturnMode
                        ? new StatementSyntax[] { SyntaxFactory.ReturnStatement(currentElem) }
                        : new StatementSyntax[]
                        {
                            AssignExpr(state.ResultVarName!, currentElem),
                            AssignTrue(state.FoundVarName!),
                            BreakWithStopFlag(state, loopDepth)
                        };

                    return new List<StatementSyntax>
                    {
                        SyntaxFactory.IfStatement(matchCond, SyntaxFactory.Block(hitBody)),
                        SyntaxFactory.ExpressionStatement(
                            SyntaxFactory.PostfixUnaryExpression(
                                SyntaxKind.PostIncrementExpression,
                                SyntaxFactory.IdentifierName(state.CounterVarName!)))
                    };
                }

                case LinqOpKind.Aggregate:
                {
                    IParameterSymbol? accParam = term.PrimaryCallable!.Parameters.Length > 0
                        ? term.PrimaryCallable.Parameters[0]
                        : null;
                    IParameterSymbol? elemParam = term.PrimaryCallable.Parameters.Length > 1
                        ? term.PrimaryCallable.Parameters[1]
                        : null;

                    ExpressionSyntax accIdent = SyntaxFactory.IdentifierName(state.ResultVarName!);
                    ExpressionSyntax combined = LambdaBodyRewriter.Rewrite(
                        term.PrimaryCallable,
                        state.Context.SemanticModel,
                        (accParam, accIdent),
                        (elemParam, currentElem));

                    if (term.PrimaryExpression != null)
                    {
                        // Seeded Aggregate
                        return new List<StatementSyntax>
                        {
                            AssignExpr(state.ResultVarName!, combined)
                        };
                    }

                    // Unseeded Aggregate: first item initializes accumulator
                    var initBranch = SyntaxFactory.Block(
                        AssignExpr(state.ResultVarName!, currentElem),
                        AssignTrue(state.FoundVarName!));
                    var foldBranch = SyntaxFactory.Block(
                        AssignExpr(state.ResultVarName!, combined));

                    return new List<StatementSyntax>
                    {
                        SyntaxFactory.IfStatement(
                            SyntaxFactory.PrefixUnaryExpression(
                                SyntaxKind.LogicalNotExpression,
                                SyntaxFactory.IdentifierName(state.FoundVarName!)),
                            initBranch,
                            SyntaxFactory.ElseClause(foldBranch))
                    };
                }

                case LinqOpKind.ToList:
                {
                    var addCall = SyntaxFactory.InvocationExpression(
                        SyntaxFactory.MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            SyntaxFactory.IdentifierName(state.ResultVarName!),
                            SyntaxFactory.IdentifierName("Add")),
                        SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                            SyntaxFactory.Argument(currentElem))));

                    return new List<StatementSyntax>
                    {
                        SyntaxFactory.ExpressionStatement(addCall)
                    };
                }

                case LinqOpKind.ToDictionary:
                {
                    ExpressionSyntax keyExpr = LambdaBodyRewriter.RewriteSingle(
                        term.PrimaryCallable!,
                        state.Context.SemanticModel,
                        currentElem);
                    ExpressionSyntax valExpr = term.SecondaryCallable != null
                        ? LambdaBodyRewriter.RewriteSingle(
                            term.SecondaryCallable,
                            state.Context.SemanticModel,
                            currentElem)
                        : currentElem;

                    var addCall = SyntaxFactory.InvocationExpression(
                        SyntaxFactory.MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            SyntaxFactory.IdentifierName(state.ResultVarName!),
                            SyntaxFactory.IdentifierName("Add")),
                        SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(new[]
                        {
                            SyntaxFactory.Argument(keyExpr),
                            SyntaxFactory.Argument(valExpr)
                        })));

                    return new List<StatementSyntax>
                    {
                        SyntaxFactory.ExpressionStatement(addCall)
                    };
                }

                case LinqOpKind.ToLookup:
                {
                    ExpressionSyntax keyExpr = LambdaBodyRewriter.RewriteSingle(
                        term.PrimaryCallable!,
                        state.Context.SemanticModel,
                        currentElem);
                    ExpressionSyntax valExpr = term.SecondaryCallable != null
                        ? LambdaBodyRewriter.RewriteSingle(
                            term.SecondaryCallable,
                            state.Context.SemanticModel,
                            currentElem)
                        : currentElem;

                    string keyVar = state.Context.AllocateIdentifier("_key");
                    string bucketVar = state.Context.AllocateIdentifier("_bucket");
                    TypeSyntax elemTypeSyntax = state.RenderType(term.ElementType ?? currentType, term.ElementTypeSyntax ?? currentTypeSyntax);
                    string listTypeName = state.FormatGenericCollection("List", elemTypeSyntax);

                    // if (!_dict.TryGetValue(_key, out var _bucket)) { _bucket = new List<T>(); _dict[_key] = _bucket; } _bucket.Add(val);
                    var tryGet = SyntaxFactory.InvocationExpression(
                        SyntaxFactory.MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            SyntaxFactory.IdentifierName(state.ResultVarName!),
                            SyntaxFactory.IdentifierName("TryGetValue")),
                        SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(new[]
                        {
                            SyntaxFactory.Argument(SyntaxFactory.IdentifierName(keyVar)),
                            SyntaxFactory.Argument(
                                SyntaxFactory.DeclarationExpression(
                                    SyntaxFactory.IdentifierName("var"),
                                    SyntaxFactory.SingleVariableDesignation(SyntaxFactory.Identifier(bucketVar))))
                                .WithRefKindKeyword(SyntaxFactory.Token(SyntaxKind.OutKeyword))
                        })));

                    var createBucket = AssignExpr(
                        bucketVar,
                        SyntaxFactory.ObjectCreationExpression(SyntaxFactory.ParseTypeName(listTypeName))
                            .WithArgumentList(SyntaxFactory.ArgumentList()));

                    var assignBucket = SyntaxFactory.ExpressionStatement(
                        SyntaxFactory.AssignmentExpression(
                            SyntaxKind.SimpleAssignmentExpression,
                            SyntaxFactory.ElementAccessExpression(
                                SyntaxFactory.IdentifierName(state.ResultVarName!),
                                SyntaxFactory.BracketedArgumentList(SyntaxFactory.SingletonSeparatedList(
                                    SyntaxFactory.Argument(SyntaxFactory.IdentifierName(keyVar))))),
                            SyntaxFactory.IdentifierName(bucketVar)));

                    var ifMissing = SyntaxFactory.IfStatement(
                        SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, tryGet),
                        SyntaxFactory.Block(createBucket, assignBucket));

                    var addBucket = SyntaxFactory.ExpressionStatement(
                        SyntaxFactory.InvocationExpression(
                            SyntaxFactory.MemberAccessExpression(
                                SyntaxKind.SimpleMemberAccessExpression,
                                SyntaxFactory.IdentifierName(bucketVar),
                                SyntaxFactory.IdentifierName("Add")),
                            SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                                SyntaxFactory.Argument(valExpr)))));

                    return new List<StatementSyntax>
                    {
                        LocalVar(keyVar, keyExpr),
                        ifMissing,
                        addBucket
                    };
                }

                default:
                    throw new NotSupportedException($"Terminal operator {term.Kind} is not supported.");
            }
        }

        private static StatementSyntax BreakWithStopFlag(EmitterState state, int loopDepth)
        {
            if (loopDepth > 0)
            {
                string flag = state.EnsureStopFlag();
                return SyntaxFactory.Block(AssignTrue(flag), SyntaxFactory.BreakStatement());
            }

            return SyntaxFactory.BreakStatement();
        }

        private sealed class EmitterState
        {
            public FusionContext Context { get; }
            public LinqOp Terminal { get; }
            public List<StatementSyntax> PrologueStatements { get; } = new List<StatementSyntax>();
            public List<StatementSyntax> BodyStatements { get; } = new List<StatementSyntax>();
            public List<StatementSyntax> PostLoopHooks { get; } = new List<StatementSyntax>();
            public List<StatementSyntax> EpilogueStatements { get; } = new List<StatementSyntax>();

            public string? ResultVarName { get; private set; }
            public string? FoundVarName { get; private set; }
            public string? CounterVarName { get; private set; }
            public string? TargetIndexVarName { get; private set; }
            public string? StopFlagName { get; private set; }
            public ExpressionSyntax? ResultExpression { get; private set; }

            public EmitterState(FusionContext context, LinqOp terminal)
            {
                Context = context;
                Terminal = terminal;
            }

            public string EnsureStopFlag()
            {
                if (StopFlagName == null)
                {
                    StopFlagName = Context.AllocateIdentifier("_stopped");
                    PrologueStatements.Add(TypedLocalVar("bool", StopFlagName, FalseLiteral()));
                }

                return StopFlagName;
            }

            public void EmitTerminalPrologue(ITypeSymbol? inferredElemType, TypeSyntax? inferredElemTypeSyntax = null)
            {
                bool isReturn = Context.TargetKind == FusionTargetKind.ReturnStatement;
                string preferredResultName = !string.IsNullOrEmpty(Context.TargetVariableName) &&
                                             Context.TargetKind == FusionTargetKind.LocalDeclaration
                    ? Context.TargetVariableName!
                    : Context.AllocateIdentifier("_result");

                switch (Terminal.Kind)
                {
                    case LinqOpKind.Any:
                        if (!isReturn)
                        {
                            ResultVarName = preferredResultName;
                            PrologueStatements.Add(DeclareTargetOrLocal("bool", ResultVarName, FalseLiteral()));
                        }
                        break;

                    case LinqOpKind.All:
                        if (!isReturn)
                        {
                            ResultVarName = preferredResultName;
                            PrologueStatements.Add(DeclareTargetOrLocal("bool", ResultVarName, TrueLiteral()));
                        }
                        break;

                    case LinqOpKind.Contains:
                        if (!isReturn)
                        {
                            ResultVarName = preferredResultName;
                            PrologueStatements.Add(DeclareTargetOrLocal("bool", ResultVarName, FalseLiteral()));
                        }
                        break;

                    case LinqOpKind.Count:
                        ResultVarName = isReturn ? Context.AllocateIdentifier("_count") : preferredResultName;
                        PrologueStatements.Add(DeclareTargetOrLocal("int", ResultVarName, IntLiteral(0)));
                        break;

                    case LinqOpKind.LongCount:
                        ResultVarName = isReturn ? Context.AllocateIdentifier("_count") : preferredResultName;
                        PrologueStatements.Add(DeclareTargetOrLocal("long", ResultVarName, LongLiteral(0)));
                        break;

                    case LinqOpKind.First:
                        if (!isReturn)
                        {
                            ResultVarName = preferredResultName;
                            FoundVarName = Context.AllocateIdentifier("_found");
                            PrologueStatements.Add(DeclareTargetOrLocal(RenderType(inferredElemType, inferredElemTypeSyntax), ResultVarName, DefaultOf(inferredElemType, inferredElemTypeSyntax)));
                            PrologueStatements.Add(TypedLocalVar("bool", FoundVarName, FalseLiteral()));
                        }
                        break;

                    case LinqOpKind.FirstOrDefault:
                        if (!isReturn)
                        {
                            ResultVarName = preferredResultName;
                            ExpressionSyntax initVal = Terminal.PrimaryExpression != null
                                ? Terminal.PrimaryExpression.WithoutTrivia()
                                : DefaultOf(inferredElemType, inferredElemTypeSyntax);
                            PrologueStatements.Add(DeclareTargetOrLocal(RenderType(inferredElemType, inferredElemTypeSyntax), ResultVarName, initVal));
                        }
                        break;

                    case LinqOpKind.Single:
                    case LinqOpKind.Last:
                        ResultVarName = isReturn ? Context.AllocateIdentifier("_result") : preferredResultName;
                        FoundVarName = Context.AllocateIdentifier("_found");
                        PrologueStatements.Add(DeclareTargetOrLocal(RenderType(inferredElemType, inferredElemTypeSyntax), ResultVarName, DefaultOf(inferredElemType, inferredElemTypeSyntax)));
                        PrologueStatements.Add(TypedLocalVar("bool", FoundVarName, FalseLiteral()));
                        break;

                    case LinqOpKind.SingleOrDefault:
                    case LinqOpKind.LastOrDefault:
                        ResultVarName = isReturn ? Context.AllocateIdentifier("_result") : preferredResultName;
                        FoundVarName = Context.AllocateIdentifier("_found");
                        ExpressionSyntax fallbackInit = Terminal.PrimaryExpression != null
                            ? Terminal.PrimaryExpression.WithoutTrivia()
                            : DefaultOf(inferredElemType, inferredElemTypeSyntax);
                        PrologueStatements.Add(DeclareTargetOrLocal(RenderType(inferredElemType, inferredElemTypeSyntax), ResultVarName, fallbackInit));
                        PrologueStatements.Add(TypedLocalVar("bool", FoundVarName, FalseLiteral()));
                        break;

                    case LinqOpKind.ElementAt:
                    case LinqOpKind.ElementAtOrDefault:
                        TargetIndexVarName = Context.AllocateIdentifier("_targetIndex");
                        CounterVarName = Context.AllocateIdentifier("_currentIndex");
                        PrologueStatements.Add(TypedLocalVar("int", TargetIndexVarName, Terminal.PrimaryExpression!.WithoutTrivia()));
                        PrologueStatements.Add(TypedLocalVar("int", CounterVarName, IntLiteral(0)));
                        if (!isReturn)
                        {
                            ResultVarName = preferredResultName;
                            PrologueStatements.Add(DeclareTargetOrLocal(RenderType(inferredElemType, inferredElemTypeSyntax), ResultVarName, DefaultOf(inferredElemType, inferredElemTypeSyntax)));
                            if (Terminal.Kind == LinqOpKind.ElementAt)
                            {
                                FoundVarName = Context.AllocateIdentifier("_found");
                                PrologueStatements.Add(TypedLocalVar("bool", FoundVarName, FalseLiteral()));
                            }
                        }
                        break;

                    case LinqOpKind.Aggregate:
                        ResultVarName = isReturn ? Context.AllocateIdentifier("_acc") : preferredResultName;
                        if (Terminal.PrimaryExpression != null)
                        {
                            ExpressionSyntax seed = Terminal.PrimaryExpression.WithoutTrivia();
                            if (Context.TargetKind == FusionTargetKind.LocalDeclaration && Context.TargetVariableType != null && !Context.TargetVariableType.IsVar)
                            {
                                PrologueStatements.Add(DeclareTargetOrLocal(Context.TargetVariableType, ResultVarName, seed));
                            }
                            else
                            {
                                PrologueStatements.Add(LocalVar(ResultVarName, seed));
                            }
                        }
                        else
                        {
                            FoundVarName = Context.AllocateIdentifier("_hasAcc");
                            PrologueStatements.Add(DeclareTargetOrLocal(RenderType(inferredElemType, inferredElemTypeSyntax), ResultVarName, DefaultOf(inferredElemType, inferredElemTypeSyntax)));
                            PrologueStatements.Add(TypedLocalVar("bool", FoundVarName, FalseLiteral()));
                        }
                        break;

                    case LinqOpKind.ToList:
                        ResultVarName = isReturn ? Context.AllocateIdentifier("_list") : preferredResultName;
                        string listType = FormatGenericCollection("List", RenderType(inferredElemType, inferredElemTypeSyntax));
                        PrologueStatements.Add(DeclareTargetOrLocal(
                            SyntaxFactory.ParseTypeName(listType),
                            ResultVarName,
                            SyntaxFactory.ObjectCreationExpression(SyntaxFactory.ParseTypeName(listType))
                                .WithArgumentList(SyntaxFactory.ArgumentList())));
                        break;

                    case LinqOpKind.ToDictionary:
                    case LinqOpKind.ToLookup:
                        bool isLookup = Terminal.Kind == LinqOpKind.ToLookup;
                        ResultVarName = isReturn || isLookup ? Context.AllocateIdentifier("_dict") : preferredResultName;
                        TypeSyntax keyTypeSyntax = RenderType(Terminal.KeyType, Terminal.KeyTypeSyntax);
                        TypeSyntax valTypeSyntax = RenderType(Terminal.ElementType ?? inferredElemType, Terminal.ElementTypeSyntax ?? inferredElemTypeSyntax);
                        TypeSyntax dictValSyntax = isLookup
                            ? SyntaxFactory.ParseTypeName(FormatGenericCollection("List", valTypeSyntax))
                            : valTypeSyntax;
                        string dictType = FormatGenericDictionary(keyTypeSyntax, dictValSyntax);

                        ArgumentListSyntax dictArgs = Terminal.SecondaryExpression != null
                            ? SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                                SyntaxFactory.Argument(Terminal.SecondaryExpression.WithoutTrivia())))
                            : SyntaxFactory.ArgumentList();

                        PrologueStatements.Add(DeclareTargetOrLocal(
                            SyntaxFactory.ParseTypeName(dictType),
                            ResultVarName,
                            SyntaxFactory.ObjectCreationExpression(SyntaxFactory.ParseTypeName(dictType))
                                .WithArgumentList(dictArgs)));
                        break;
                }
            }

            public void EmitTerminalEpilogue(ITypeSymbol? inferredElemType, TypeSyntax? inferredElemTypeSyntax = null)
            {
                EpilogueStatements.AddRange(PostLoopHooks);
                bool isReturn = Context.TargetKind == FusionTargetKind.ReturnStatement;

                switch (Terminal.Kind)
                {
                    case LinqOpKind.Any:
                        if (isReturn)
                        {
                            EpilogueStatements.Add(SyntaxFactory.ReturnStatement(FalseLiteral()));
                        }
                        else
                        {
                            SetResult(ResultVarName!);
                        }
                        break;

                    case LinqOpKind.All:
                        if (isReturn)
                        {
                            EpilogueStatements.Add(SyntaxFactory.ReturnStatement(TrueLiteral()));
                        }
                        else
                        {
                            SetResult(ResultVarName!);
                        }
                        break;

                    case LinqOpKind.Contains:
                        if (isReturn)
                        {
                            EpilogueStatements.Add(SyntaxFactory.ReturnStatement(FalseLiteral()));
                        }
                        else
                        {
                            SetResult(ResultVarName!);
                        }
                        break;

                    case LinqOpKind.Count:
                    case LinqOpKind.LongCount:
                    case LinqOpKind.ToList:
                    case LinqOpKind.ToDictionary:
                        if (isReturn)
                        {
                            EpilogueStatements.Add(SyntaxFactory.ReturnStatement(SyntaxFactory.IdentifierName(ResultVarName!)));
                        }
                        else
                        {
                            SetResult(ResultVarName!);
                        }
                        break;

                    case LinqOpKind.ToLookup:
                    {
                        string wrapper = Context.Options.LookupWrapperTypeName!;
                        ExpressionSyntax wrapped = SyntaxFactory.ObjectCreationExpression(
                                SyntaxFactory.ParseTypeName($"{wrapper}<{RenderType(Terminal.KeyType, Terminal.KeyTypeSyntax)}, {RenderType(Terminal.ElementType ?? inferredElemType, Terminal.ElementTypeSyntax ?? inferredElemTypeSyntax)}>"))
                            .WithArgumentList(SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                                SyntaxFactory.Argument(SyntaxFactory.IdentifierName(ResultVarName!)))));

                        if (isReturn)
                        {
                            EpilogueStatements.Add(SyntaxFactory.ReturnStatement(wrapped));
                        }
                        else if (Context.TargetKind == FusionTargetKind.LocalDeclaration && !string.IsNullOrEmpty(Context.TargetVariableName))
                        {
                            EpilogueStatements.Add(LocalVar(Context.TargetVariableName!, wrapped));
                            ResultExpression = SyntaxFactory.IdentifierName(Context.TargetVariableName!);
                        }
                        else if (Context.TargetKind == FusionTargetKind.AssignmentStatement && !string.IsNullOrEmpty(Context.TargetVariableName))
                        {
                            EpilogueStatements.Add(AssignExpr(Context.TargetVariableName!, wrapped));
                            ResultExpression = SyntaxFactory.IdentifierName(Context.TargetVariableName!);
                        }
                        else
                        {
                            ResultExpression = wrapped;
                        }
                        break;
                    }

                    case LinqOpKind.First:
                        if (isReturn)
                        {
                            EpilogueStatements.Add(ThrowInvalidOperation("Sequence contains no matching element"));
                        }
                        else
                        {
                            EpilogueStatements.Add(SyntaxFactory.IfStatement(
                                SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, SyntaxFactory.IdentifierName(FoundVarName!)),
                                SyntaxFactory.Block(ThrowInvalidOperation("Sequence contains no matching element"))));
                            SetResult(ResultVarName!);
                        }
                        break;

                    case LinqOpKind.FirstOrDefault:
                        if (isReturn)
                        {
                            ExpressionSyntax defExpr = Terminal.PrimaryExpression != null
                                ? Terminal.PrimaryExpression.WithoutTrivia()
                                : DefaultOf(inferredElemType, inferredElemTypeSyntax);
                            EpilogueStatements.Add(SyntaxFactory.ReturnStatement(defExpr));
                        }
                        else
                        {
                            SetResult(ResultVarName!);
                        }
                        break;

                    case LinqOpKind.Single:
                    case LinqOpKind.Last:
                        EpilogueStatements.Add(SyntaxFactory.IfStatement(
                            SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, SyntaxFactory.IdentifierName(FoundVarName!)),
                            SyntaxFactory.Block(ThrowInvalidOperation("Sequence contains no matching element"))));
                        if (isReturn)
                        {
                            EpilogueStatements.Add(SyntaxFactory.ReturnStatement(SyntaxFactory.IdentifierName(ResultVarName!)));
                        }
                        else
                        {
                            SetResult(ResultVarName!);
                        }
                        break;

                    case LinqOpKind.SingleOrDefault:
                    case LinqOpKind.LastOrDefault:
                        if (isReturn)
                        {
                            EpilogueStatements.Add(SyntaxFactory.ReturnStatement(SyntaxFactory.IdentifierName(ResultVarName!)));
                        }
                        else
                        {
                            SetResult(ResultVarName!);
                        }
                        break;

                    case LinqOpKind.ElementAt:
                        if (isReturn)
                        {
                            EpilogueStatements.Add(ThrowArgumentOutOfRange("index"));
                        }
                        else
                        {
                            EpilogueStatements.Add(SyntaxFactory.IfStatement(
                                SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, SyntaxFactory.IdentifierName(FoundVarName!)),
                                SyntaxFactory.Block(ThrowArgumentOutOfRange("index"))));
                            SetResult(ResultVarName!);
                        }
                        break;

                    case LinqOpKind.ElementAtOrDefault:
                        if (isReturn)
                        {
                            EpilogueStatements.Add(SyntaxFactory.ReturnStatement(DefaultOf(inferredElemType, inferredElemTypeSyntax)));
                        }
                        else
                        {
                            SetResult(ResultVarName!);
                        }
                        break;

                    case LinqOpKind.Aggregate:
                    {
                        if (FoundVarName != null)
                        {
                            EpilogueStatements.Add(SyntaxFactory.IfStatement(
                                SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, SyntaxFactory.IdentifierName(FoundVarName)),
                                SyntaxFactory.Block(ThrowInvalidOperation("Sequence contains no elements"))));
                        }

                        ExpressionSyntax finalExpr = SyntaxFactory.IdentifierName(ResultVarName!);
                        if (Terminal.SecondaryCallable != null)
                        {
                            finalExpr = LambdaBodyRewriter.RewriteSingle(
                                Terminal.SecondaryCallable,
                                Context.SemanticModel,
                                finalExpr);
                        }

                        if (isReturn)
                        {
                            EpilogueStatements.Add(SyntaxFactory.ReturnStatement(finalExpr));
                        }
                        else if (Terminal.SecondaryCallable != null)
                        {
                            if (Context.TargetKind == FusionTargetKind.LocalDeclaration && !string.IsNullOrEmpty(Context.TargetVariableName))
                            {
                                EpilogueStatements.Add(LocalVar(Context.TargetVariableName!, finalExpr));
                                ResultExpression = SyntaxFactory.IdentifierName(Context.TargetVariableName!);
                            }
                            else if (Context.TargetKind == FusionTargetKind.AssignmentStatement && !string.IsNullOrEmpty(Context.TargetVariableName))
                            {
                                EpilogueStatements.Add(AssignExpr(Context.TargetVariableName!, finalExpr));
                                ResultExpression = SyntaxFactory.IdentifierName(Context.TargetVariableName!);
                            }
                            else
                            {
                                ResultExpression = finalExpr;
                            }
                        }
                        else
                        {
                            SetResult(ResultVarName!);
                        }
                        break;
                    }
                }
            }

            private void SetResult(string resultVarName)
            {
                if (Context.TargetKind == FusionTargetKind.AssignmentStatement &&
                    !string.IsNullOrEmpty(Context.TargetVariableName) &&
                    Context.TargetVariableName != resultVarName)
                {
                    EpilogueStatements.Add(AssignExpr(Context.TargetVariableName!, SyntaxFactory.IdentifierName(resultVarName)));
                    ResultExpression = SyntaxFactory.IdentifierName(Context.TargetVariableName!);
                    return;
                }

                ResultExpression = SyntaxFactory.IdentifierName(resultVarName);
            }

            private StatementSyntax DeclareTargetOrLocal(string typeName, string varName, ExpressionSyntax initializer)
                => DeclareTargetOrLocal(SyntaxFactory.ParseTypeName(typeName), varName, initializer);

            private StatementSyntax DeclareTargetOrLocal(TypeSyntax typeSyntax, string varName, ExpressionSyntax initializer)
            {
                if (Context.TargetKind == FusionTargetKind.LocalDeclaration &&
                    varName == Context.TargetVariableName &&
                    Context.TargetVariableType != null &&
                    !Context.TargetVariableType.IsVar)
                {
                    return TypedLocalVar(Context.TargetVariableType, varName, initializer);
                }

                return TypedLocalVar(typeSyntax, varName, initializer);
            }

            public ImmutableArray<StatementSyntax> BuildStatements()
            {
                var all = ImmutableArray.CreateBuilder<StatementSyntax>(
                    PrologueStatements.Count + BodyStatements.Count + EpilogueStatements.Count);
                all.AddRange(PrologueStatements);
                all.AddRange(BodyStatements);
                all.AddRange(EpilogueStatements);
                return all.ToImmutable();
            }

            public TypeSyntax RenderType(ITypeSymbol? typeSymbol, TypeSyntax? typeSyntaxOverride = null)
            {
                if (typeSyntaxOverride != null)
                {
                    return typeSyntaxOverride;
                }

                if (typeSymbol == null)
                {
                    return SyntaxFactory.IdentifierName("var");
                }

                return SyntaxFactory.ParseTypeName(
                    typeSymbol.ToMinimalDisplayString(Context.SemanticModel, Context.Position));
            }

            public ExpressionSyntax DefaultOf(ITypeSymbol? typeSymbol, TypeSyntax? typeSyntaxOverride = null)
            {
                // In ReturnStatement / typed LocalDeclaration, `default` literal is concise and valid in C# 7.1+.
                if ((typeSymbol == null && typeSyntaxOverride == null) ||
                    Context.TargetKind == FusionTargetKind.ReturnStatement ||
                    (Context.TargetKind == FusionTargetKind.LocalDeclaration && Context.TargetVariableType != null && !Context.TargetVariableType.IsVar))
                {
                    return SyntaxFactory.LiteralExpression(SyntaxKind.DefaultLiteralExpression);
                }

                return SyntaxFactory.DefaultExpression(RenderType(typeSymbol, typeSyntaxOverride));
            }

            public string FormatGenericCollection(string collectionName, TypeSyntax argType)
            {
                bool hasCollectionsGeneric = Context.SemanticModel
                    .LookupNamespacesAndTypes(Context.Position, name: collectionName)
                    .Any(s => s.ContainingNamespace?.ToDisplayString() == "System.Collections.Generic");

                string prefix = hasCollectionsGeneric ? collectionName : $"global::System.Collections.Generic.{collectionName}";
                return $"{prefix}<{argType}>";
            }

            public string FormatGenericDictionary(TypeSyntax keyType, TypeSyntax valType)
            {
                bool hasCollectionsGeneric = Context.SemanticModel
                    .LookupNamespacesAndTypes(Context.Position, name: "Dictionary")
                    .Any(s => s.ContainingNamespace?.ToDisplayString() == "System.Collections.Generic");

                string prefix = hasCollectionsGeneric ? "Dictionary" : "global::System.Collections.Generic.Dictionary";
                return $"{prefix}<{keyType}, {valType}>";
            }
        }

        private static bool TryGetLengthMember(ITypeSymbol? type, out string? lengthMember)
        {
            lengthMember = null;
            if (type == null)
            {
                return false;
            }

            if (type is IArrayTypeSymbol)
            {
                lengthMember = "Length";
                return true;
            }

            if (type is INamedTypeSymbol named)
            {
                string fullName = named.OriginalDefinition.ToDisplayString();
                if (fullName == "System.Collections.Generic.List<T>" ||
                    fullName == "System.Collections.Generic.IReadOnlyList<T>" ||
                    fullName == "System.Collections.Generic.IList<T>")
                {
                    lengthMember = "Count";
                    return true;
                }
            }

            return false;
        }

        private static StatementSyntax LocalVar(string name, ExpressionSyntax initializer)
            => TypedLocalVar(SyntaxFactory.IdentifierName("var"), name, initializer);

        private static StatementSyntax TypedLocalVar(string typeName, string name, ExpressionSyntax initializer)
            => TypedLocalVar(SyntaxFactory.ParseTypeName(typeName), name, initializer);

        private static StatementSyntax TypedLocalVar(TypeSyntax typeSyntax, string name, ExpressionSyntax initializer)
        {
            return SyntaxFactory.LocalDeclarationStatement(
                SyntaxFactory.VariableDeclaration(typeSyntax)
                    .WithVariables(SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier(name))
                            .WithInitializer(SyntaxFactory.EqualsValueClause(initializer)))));
        }

        private static StatementSyntax AssignTrue(string varName)
            => AssignExpr(varName, TrueLiteral());

        private static StatementSyntax AssignExpr(string varName, ExpressionSyntax value)
        {
            return SyntaxFactory.ExpressionStatement(
                SyntaxFactory.AssignmentExpression(
                    SyntaxKind.SimpleAssignmentExpression,
                    SyntaxFactory.IdentifierName(varName),
                    value));
        }

        private static LiteralExpressionSyntax TrueLiteral()
            => SyntaxFactory.LiteralExpression(SyntaxKind.TrueLiteralExpression);

        private static LiteralExpressionSyntax FalseLiteral()
            => SyntaxFactory.LiteralExpression(SyntaxKind.FalseLiteralExpression);

        private static LiteralExpressionSyntax IntLiteral(int value)
            => SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(value));

        private static LiteralExpressionSyntax LongLiteral(long value)
            => SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(value));

        private static StatementSyntax ThrowInvalidOperation(string message)
        {
            return SyntaxFactory.ThrowStatement(
                SyntaxFactory.ObjectCreationExpression(
                        SyntaxFactory.ParseTypeName("global::System.InvalidOperationException"))
                    .WithArgumentList(SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory.Argument(SyntaxFactory.LiteralExpression(
                            SyntaxKind.StringLiteralExpression,
                            SyntaxFactory.Literal(message)))))));
        }

        private static StatementSyntax ThrowArgumentOutOfRange(string paramName)
        {
            return SyntaxFactory.ThrowStatement(
                SyntaxFactory.ObjectCreationExpression(
                        SyntaxFactory.ParseTypeName("global::System.ArgumentOutOfRangeException"))
                    .WithArgumentList(SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory.Argument(SyntaxFactory.LiteralExpression(
                            SyntaxKind.StringLiteralExpression,
                            SyntaxFactory.Literal(paramName)))))));
        }
    }
}
