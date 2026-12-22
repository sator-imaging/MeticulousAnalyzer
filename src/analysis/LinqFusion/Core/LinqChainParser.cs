using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SatorImaging.MeticulousAnalyzer.Analysis.LinqFusion
{
    public sealed class ParsedLinqChain
    {
        public InvocationExpressionSyntax RootInvocation { get; }
        public ImmutableArray<LinqOp> Operations { get; }
        public ITypeSymbol? ResultType { get; }
        public bool IsSingleExpressionSource { get; }

        public ParsedLinqChain(
            InvocationExpressionSyntax rootInvocation,
            ImmutableArray<LinqOp> operations,
            ITypeSymbol? resultType,
            bool isSingleExpressionSource = false)
        {
            RootInvocation = rootInvocation;
            Operations = operations;
            ResultType = resultType;
            IsSingleExpressionSource = isSingleExpressionSource;
        }
    }

    /// <summary>
    /// Extracts and validates System.Linq.Enumerable fluent invocation chains into a flat LinqOp[] IR.
    /// Guarantees we never match IQueryable&lt;T&gt;, custom non-LINQ methods, or inner sub-invocations.
    /// </summary>
    public static class LinqChainParser
    {
        private static readonly HashSet<string> SupportedMethodNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Aggregate", "All", "Any", "Contains", "Count", "DefaultIfEmpty",
            "ElementAt", "ElementAtOrDefault", "Empty", "First", "FirstOrDefault",
            "Last", "LastOrDefault", "OfType", "LongCount", "Single", "SingleOrDefault",
            "Select", "SelectMany", "ToDictionary", "ToList", "ToLookup",
            "Skip", "SkipWhile", "Take", "TakeWhile", "Union", "Where"
        };

        /// <summary>
        /// Attempts to parse an outermost LINQ invocation chain into a validated ParsedLinqChain.
        /// Returns false if the invocation is an inner link of a larger LINQ chain, targets IQueryable,
        /// uses unsupported overloads, or contains an operator disabled in options.
        /// </summary>
        public static bool TryParseChain(
            InvocationExpressionSyntax invocation,
            SemanticModel semanticModel,
            LinqFusionOptions options,
            out ParsedLinqChain? chain)
        {
            chain = null;
            if (invocation == null || semanticModel == null || options == null)
            {
                return false;
            }

            // Only trigger on the outermost invocation of a fluent chain so diagnostics never overlap.
            if (IsInnerLinkOfSupportedChain(invocation, semanticModel))
            {
                return false;
            }

            var collected = new List<LinqOp>();
            InvocationExpressionSyntax? currentInvocation = invocation;
            ExpressionSyntax? rootSourceExpression = null;
            ITypeSymbol? rootElementType = null;
            ITypeSymbol? rootCollectionType = null;

            while (currentInvocation != null)
            {
                if (!TryGetEnumerableMethod(currentInvocation, semanticModel, options, out IMethodSymbol? method))
                {
                    return false;
                }

                if (!TryParseSingleOperation(
                    currentInvocation,
                    method!,
                    semanticModel,
                    options,
                    out List<LinqOp>? parsedOps,
                    out ExpressionSyntax? receiverExpression,
                    out bool isStaticSource))
                {
                    return false;
                }

                // Prepend in reverse order since we walk outermost -> innermost.
                for (int i = parsedOps!.Count - 1; i >= 0; i--)
                {
                    collected.Insert(0, parsedOps[i]);
                }

                if (isStaticSource)
                {
                    // Static source such as Enumerable.Empty<T>() terminates chain walk.
                    currentInvocation = null;
                    rootSourceExpression = null;
                    break;
                }

                if (receiverExpression == null)
                {
                    return false;
                }

                if (receiverExpression is InvocationExpressionSyntax nextInvocation &&
                    TryGetEnumerableMethod(nextInvocation, semanticModel, options, out _))
                {
                    currentInvocation = nextInvocation;
                }
                else
                {
                    rootSourceExpression = receiverExpression;
                    rootCollectionType = semanticModel.GetTypeInfo(receiverExpression).Type;
                    rootElementType = InferElementType(rootCollectionType, method!);
                    currentInvocation = null;
                }
            }

            if (rootSourceExpression != null)
            {
                LinqMethodSignatureSpec? firstOpSig = collected.Count > 0 ? collected[0].MethodSignature : null;
                LinqOp sourceOp = LinqOp.Source(rootSourceExpression, rootElementType, rootCollectionType);
                if (firstOpSig != null)
                {
                    sourceOp = sourceOp.WithMethodSignature(new LinqMethodSignatureSpec(
                        firstOpSig.FullyQualifiedContainingType,
                        firstOpSig.MethodName,
                        "global::System.Collections.Generic.IEnumerable<{tp:0}>",
                        firstOpSig.TypeParameters,
                        ImmutableArray.Create(new LinqParameterSpec("source", "global::System.Collections.Generic.IEnumerable<{tp:0}>", isDelegate: false))));
                }
                collected.Insert(0, sourceOp);
            }

            // Count logical LINQ operations (excluding synthetic Source node).
            int opCount = collected.Count(op => op.Kind != LinqOpKind.Source);
            if (opCount < options.MinimumChainLength)
            {
                // Always allow Empty + Terminal or single-op chains if MinimumChainLength <= 1,
                // otherwise require at least MinimumChainLength LINQ calls (default 2, e.g. Where + FirstOrDefault).
                return false;
            }

            // Verify every operator in the chain is enabled in options and the chain ends with a materializable/terminal op.
            foreach (LinqOp op in collected)
            {
                if (!options.IsEnabled(op.Kind))
                {
                    return false;
                }
            }

            LinqOp lastOp = collected[collected.Count - 1];
            if (lastOp.Role != LinqOpRole.Terminal)
            {
                // Deferred-execution sequences without a terminal sink cannot be eagerly fused into a loop
                // without changing deferred semantics.
                return false;
            }

            ITypeSymbol? resultType = semanticModel.GetTypeInfo(invocation).Type;
            chain = new ParsedLinqChain(invocation, collected.ToImmutableArray(), resultType);
            return true;
        }

        private static bool IsInnerLinkOfSupportedChain(InvocationExpressionSyntax invocation, SemanticModel semanticModel)
        {
            if (invocation.Parent is MemberAccessExpressionSyntax memberAccess &&
                memberAccess.Expression == invocation &&
                memberAccess.Parent is InvocationExpressionSyntax parentInvocation)
            {
                ISymbol? parentSymbol = semanticModel.GetSymbolInfo(parentInvocation).Symbol;
                if (parentSymbol is IMethodSymbol parentMethod &&
                    IsSystemLinqEnumerable(parentMethod) &&
                    SupportedMethodNames.Contains(parentMethod.Name))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryGetEnumerableMethod(
            InvocationExpressionSyntax invocation,
            SemanticModel semanticModel,
            LinqFusionOptions options,
            out IMethodSymbol? methodSymbol)
        {
            methodSymbol = null;
            ISymbol? symbol = semanticModel.GetSymbolInfo(invocation).Symbol;
            if (!(symbol is IMethodSymbol method))
            {
                return false;
            }

            if (!SupportedMethodNames.Contains(method.Name))
            {
                return false;
            }

            if (options.SkipQueryableSources && IsSystemLinqQueryable(method))
            {
                return false;
            }

            if (!IsSystemLinqEnumerable(method))
            {
                return false;
            }

            methodSymbol = method;
            return true;
        }

        private static bool IsSystemLinqEnumerable(IMethodSymbol method)
        {
            INamedTypeSymbol? containing = method.ContainingType;
            return containing != null &&
                   containing.Name == "Enumerable" &&
                   containing.ContainingNamespace?.ToDisplayString() == "System.Linq";
        }

        private static bool IsSystemLinqQueryable(IMethodSymbol method)
        {
            INamedTypeSymbol? containing = method.ContainingType;
            return containing != null &&
                   containing.Name == "Queryable" &&
                   containing.ContainingNamespace?.ToDisplayString() == "System.Linq";
        }

        private static bool TryParseSingleOperation(
            InvocationExpressionSyntax invocation,
            IMethodSymbol method,
            SemanticModel semanticModel,
            LinqFusionOptions options,
            out List<LinqOp>? ops,
            out ExpressionSyntax? receiver,
            out bool isStaticSource)
        {
            ops = new List<LinqOp>();
            receiver = null;
            isStaticSource = false;

            // Static Enumerable.Empty<T>()
            if (method.Name == "Empty" && method.IsStatic && method.ReducedFrom == null)
            {
                ITypeSymbol elemType = method.TypeArguments.Length == 1
                    ? method.TypeArguments[0]
                    : (method.ReturnType as INamedTypeSymbol)?.TypeArguments.FirstOrDefault()!;
                if (elemType == null)
                {
                    return false;
                }

                ops.Add(LinqOp.Empty(elemType));
                isStaticSource = true;
                return true;
            }

            // Resolve receiver + explicit arguments depending on extension vs static invocation form.
            ImmutableArray<ArgumentSyntax> args;
            if (method.ReducedFrom != null)
            {
                if (!(invocation.Expression is MemberAccessExpressionSyntax ma))
                {
                    return false;
                }

                receiver = ma.Expression;
                args = invocation.ArgumentList.Arguments.ToImmutableArray();
            }
            else
            {
                // Static call form: Enumerable.Where(source, predicate)
                var rawArgs = invocation.ArgumentList.Arguments;
                if (rawArgs.Count == 0)
                {
                    return false;
                }

                receiver = rawArgs[0].Expression;
                args = rawArgs.Skip(1).ToImmutableArray();
            }

            // Reject named arguments that reorder parameters for simplicity & clarity.
            foreach (ArgumentSyntax arg in args)
            {
                if (arg.NameColon != null)
                {
                    return false;
                }
            }

            ITypeSymbol? elemOut = InferElementType(method.ReturnType, method);
            IMethodSymbol origMethod = (method.ReducedFrom ?? method).OriginalDefinition;
            bool parsedOk = TryParseMethodOperations(
                method,
                origMethod,
                args,
                elemOut,
                semanticModel,
                options,
                ops);
            if (!parsedOk)
            {
                return false;
            }

            AttachMethodSignatures(origMethod, args, ops);
            return true;
        }

        private static bool TryParseMethodOperations(
            IMethodSymbol method,
            IMethodSymbol origMethod,
            ImmutableArray<ArgumentSyntax> args,
            ITypeSymbol? elemOut,
            SemanticModel semanticModel,
            LinqFusionOptions options,
            List<LinqOp> ops)
        {
            switch (method.Name)
            {
                case "Where":
                {
                    if (args.Length != 1 || !TryExtractCallable(args[0].Expression, semanticModel, out LinqCallable? pred, out bool isIndexed))
                    {
                        return false;
                    }

                    if (isIndexed && !options.AllowIndexedLambdaOverloads)
                    {
                        return false;
                    }

                    ops.Add(LinqOp.Where(pred!, isIndexed, elemOut));
                    return true;
                }

                case "Select":
                {
                    if (args.Length != 1 || !TryExtractCallable(args[0].Expression, semanticModel, out LinqCallable? sel, out bool isIndexed))
                    {
                        return false;
                    }

                    if (isIndexed && !options.AllowIndexedLambdaOverloads)
                    {
                        return false;
                    }

                    ops.Add(LinqOp.Select(sel!, isIndexed, elemOut));
                    return true;
                }

                case "OfType":
                {
                    if (args.Length != 0 || method.TypeArguments.Length != 1)
                    {
                        return false;
                    }

                    ops.Add(LinqOp.OfType(method.TypeArguments[0]));
                    return true;
                }

                case "SelectMany":
                {
                    if (args.Length < 1 || args.Length > 2)
                    {
                        return false;
                    }

                    if (!TryExtractCallable(args[0].Expression, semanticModel, out LinqCallable? colSel, out bool isIndexed))
                    {
                        return false;
                    }

                    if (isIndexed && !options.AllowIndexedLambdaOverloads)
                    {
                        return false;
                    }

                    LinqCallable? resSel = null;
                    if (args.Length == 2 && !TryExtractCallable(args[1].Expression, semanticModel, out resSel, out _))
                    {
                        return false;
                    }

                    ops.Add(LinqOp.SelectMany(colSel!, resSel, isIndexed, elemOut));
                    return true;
                }

                case "Skip":
                {
                    if (args.Length != 1)
                    {
                        return false;
                    }

                    // Skip(Range) overload in .NET 6+ is not supported unless integer count.
                    if (semanticModel.GetTypeInfo(args[0].Expression).Type?.SpecialType != SpecialType.System_Int32)
                    {
                        return false;
                    }

                    ops.Add(LinqOp.Skip(args[0].Expression, elemOut));
                    return true;
                }

                case "SkipWhile":
                {
                    if (args.Length != 1 || !TryExtractCallable(args[0].Expression, semanticModel, out LinqCallable? pred, out bool isIndexed))
                    {
                        return false;
                    }

                    if (isIndexed && !options.AllowIndexedLambdaOverloads)
                    {
                        return false;
                    }

                    ops.Add(LinqOp.SkipWhile(pred!, isIndexed, elemOut));
                    return true;
                }

                case "Take":
                {
                    if (args.Length != 1)
                    {
                        return false;
                    }

                    if (semanticModel.GetTypeInfo(args[0].Expression).Type?.SpecialType != SpecialType.System_Int32)
                    {
                        return false;
                    }

                    ops.Add(LinqOp.Take(args[0].Expression, elemOut));
                    return true;
                }

                case "TakeWhile":
                {
                    if (args.Length != 1 || !TryExtractCallable(args[0].Expression, semanticModel, out LinqCallable? pred, out bool isIndexed))
                    {
                        return false;
                    }

                    if (isIndexed && !options.AllowIndexedLambdaOverloads)
                    {
                        return false;
                    }

                    ops.Add(LinqOp.TakeWhile(pred!, isIndexed, elemOut));
                    return true;
                }

                case "Union":
                {
                    if (args.Length < 1 || args.Length > 2)
                    {
                        return false;
                    }

                    ExpressionSyntax second = args[0].Expression;
                    ExpressionSyntax? comparer = args.Length == 2 ? args[1].Expression : null;
                    ops.Add(LinqOp.Union(second, comparer, elemOut));
                    return true;
                }

                case "DefaultIfEmpty":
                {
                    if (args.Length > 1)
                    {
                        return false;
                    }

                    ExpressionSyntax? defaultVal = args.Length == 1 ? args[0].Expression : null;
                    ops.Add(LinqOp.DefaultIfEmpty(defaultVal, elemOut));
                    return true;
                }

                case "Any":
                {
                    if (args.Length > 1)
                    {
                        return false;
                    }

                    if (args.Length == 1)
                    {
                        if (!TryExtractCallable(args[0].Expression, semanticModel, out LinqCallable? pred, out _))
                        {
                            return false;
                        }

                        ops.Add(LinqOp.Where(pred!));
                    }

                    ops.Add(LinqOp.Any());
                    return true;
                }

                case "All":
                {
                    if (args.Length != 1 || !TryExtractCallable(args[0].Expression, semanticModel, out LinqCallable? pred, out _))
                    {
                        return false;
                    }

                    ops.Add(LinqOp.All(pred!));
                    return true;
                }

                case "Contains":
                {
                    if (args.Length < 1 || args.Length > 2)
                    {
                        return false;
                    }

                    ops.Add(LinqOp.Contains(args[0].Expression, args.Length == 2 ? args[1].Expression : null));
                    return true;
                }

                case "Count":
                case "LongCount":
                {
                    if (args.Length > 1)
                    {
                        return false;
                    }

                    if (args.Length == 1)
                    {
                        if (!TryExtractCallable(args[0].Expression, semanticModel, out LinqCallable? pred, out _))
                        {
                            return false;
                        }

                        ops.Add(LinqOp.Where(pred!));
                    }

                    ops.Add(method.Name == "Count" ? LinqOp.Count() : LinqOp.LongCount());
                    return true;
                }

                case "First":
                case "Single":
                case "Last":
                {
                    if (args.Length > 1)
                    {
                        return false;
                    }

                    if (args.Length == 1)
                    {
                        if (!TryExtractCallable(args[0].Expression, semanticModel, out LinqCallable? pred, out _))
                        {
                            return false;
                        }

                        ops.Add(LinqOp.Where(pred!));
                    }

                    ITypeSymbol retType = method.ReturnType;
                    ops.Add(method.Name switch
                    {
                        "First" => LinqOp.First(elementType: retType),
                        "Single" => LinqOp.Single(elementType: retType),
                        _ => LinqOp.Last(elementType: retType)
                    });
                    return true;
                }

                case "FirstOrDefault":
                case "SingleOrDefault":
                case "LastOrDefault":
                {
                    if (args.Length > 2)
                    {
                        return false;
                    }

                    LinqCallable? pred = null;
                    ExpressionSyntax? defaultVal = null;

                    if (args.Length == 1)
                    {
                        if (IsDelegateParameter(method, 0))
                        {
                            if (!TryExtractCallable(args[0].Expression, semanticModel, out pred, out _))
                            {
                                return false;
                            }
                        }
                        else
                        {
                            defaultVal = args[0].Expression;
                        }
                    }
                    else if (args.Length == 2)
                    {
                        if (!TryExtractCallable(args[0].Expression, semanticModel, out pred, out _))
                        {
                            return false;
                        }

                        defaultVal = args[1].Expression;
                    }

                    if (pred != null)
                    {
                        ops.Add(LinqOp.Where(pred));
                    }

                    ITypeSymbol retType = method.ReturnType;
                    ops.Add(method.Name switch
                    {
                        "FirstOrDefault" => LinqOp.FirstOrDefault(defaultValue: defaultVal, elementType: retType),
                        "SingleOrDefault" => LinqOp.SingleOrDefault(defaultValue: defaultVal, elementType: retType),
                        _ => LinqOp.LastOrDefault(defaultValue: defaultVal, elementType: retType)
                    });
                    return true;
                }

                case "ElementAt":
                case "ElementAtOrDefault":
                {
                    if (args.Length != 1)
                    {
                        return false;
                    }

                    // Only support integer index (not System.Index from end `^1`).
                    if (semanticModel.GetTypeInfo(args[0].Expression).Type?.SpecialType != SpecialType.System_Int32)
                    {
                        return false;
                    }

                    ops.Add(method.Name == "ElementAt"
                        ? LinqOp.ElementAt(args[0].Expression, method.ReturnType)
                        : LinqOp.ElementAtOrDefault(args[0].Expression, method.ReturnType));
                    return true;
                }

                case "Aggregate":
                {
                    if (args.Length < 1 || args.Length > 3)
                    {
                        return false;
                    }

                    if (args.Length == 1)
                    {
                        if (!TryExtractCallable(args[0].Expression, semanticModel, out LinqCallable? acc, out _))
                        {
                            return false;
                        }

                        ops.Add(LinqOp.Aggregate(acc!, resultType: method.ReturnType));
                        return true;
                    }

                    if (args.Length == 2)
                    {
                        if (!TryExtractCallable(args[1].Expression, semanticModel, out LinqCallable? acc, out _))
                        {
                            return false;
                        }

                        ops.Add(LinqOp.Aggregate(acc!, seedExpression: args[0].Expression, resultType: method.ReturnType));
                        return true;
                    }

                    // 3 args: seed, func, resultSelector
                    if (!TryExtractCallable(args[1].Expression, semanticModel, out LinqCallable? acc3, out _) ||
                        !TryExtractCallable(args[2].Expression, semanticModel, out LinqCallable? resSel3, out _))
                    {
                        return false;
                    }

                    ops.Add(LinqOp.Aggregate(acc3!, seedExpression: args[0].Expression, resultSelector: resSel3, resultType: method.ReturnType));
                    return true;
                }

                case "ToList":
                {
                    if (args.Length != 0)
                    {
                        return false;
                    }

                    ops.Add(LinqOp.ToList(InferElementType(method.ReturnType, method)));
                    return true;
                }

                case "ToDictionary":
                case "ToLookup":
                {
                    if (args.Length < 1 || args.Length > 3)
                    {
                        return false;
                    }

                    if (!TryExtractCallable(args[0].Expression, semanticModel, out LinqCallable? keySel, out _))
                    {
                        return false;
                    }

                    LinqCallable? valSel = null;
                    ExpressionSyntax? comparer = null;

                    if (args.Length == 2)
                    {
                        if (IsDelegateParameter(method, 1))
                        {
                            if (!TryExtractCallable(args[1].Expression, semanticModel, out valSel, out _))
                            {
                                return false;
                            }
                        }
                        else
                        {
                            comparer = args[1].Expression;
                        }
                    }
                    else if (args.Length == 3)
                    {
                        if (!TryExtractCallable(args[1].Expression, semanticModel, out valSel, out _))
                        {
                            return false;
                        }

                        comparer = args[2].Expression;
                    }

                    var (keyType, valType) = InferKeyValueTypes(method.ReturnType);
                    if (method.Name == "ToLookup" && string.IsNullOrEmpty(options.LookupWrapperTypeName))
                    {
                        // ToLookup returns ILookup<K, V> which has an internal BCL implementation.
                        // Require an explicit LookupWrapperTypeName in options so emitted C# always compiles cleanly.
                        return false;
                    }

                    ops.Add(method.Name == "ToDictionary"
                        ? LinqOp.ToDictionary(keySel!, valSel, comparer, keyType, valType)
                        : LinqOp.ToLookup(keySel!, valSel, comparer, keyType, valType));
                    return true;
                }

                default:
                    return false;
            }
        }

        private static void AttachMethodSignatures(
            IMethodSymbol origMethod,
            ImmutableArray<ArgumentSyntax> args,
            List<LinqOp> ops)
        {
            if (ops.Count == 0)
            {
                return;
            }

            ImmutableArray<ITypeParameterSymbol> typeParams = origMethod.TypeParameters;
            var typeParamSpecs = ImmutableArray.CreateBuilder<LinqTypeParamSpec>(typeParams.Length);
            foreach (ITypeParameterSymbol tp in typeParams)
            {
                var constraintFormats = ImmutableArray.CreateBuilder<string>(tp.ConstraintTypes.Length);
                foreach (ITypeSymbol ct in tp.ConstraintTypes)
                {
                    constraintFormats.Add(FormatFullyQualifiedTypeTemplate(ct, typeParams));
                }

                typeParamSpecs.Add(new LinqTypeParamSpec(
                    tp.Name,
                    hasReferenceTypeConstraint: tp.HasReferenceTypeConstraint,
                    hasReferenceTypeConstraintNullable: tp.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated,
                    hasValueTypeConstraint: tp.HasValueTypeConstraint,
                    hasUnmanagedTypeConstraint: tp.HasUnmanagedTypeConstraint,
                    hasNotNullConstraint: tp.HasNotNullConstraint,
                    hasConstructorConstraint: tp.HasConstructorConstraint,
                    constraintTypeFormats: constraintFormats.ToImmutable()));
            }

            ImmutableArray<LinqTypeParamSpec> tpSpecArray = typeParamSpecs.ToImmutable();
            string containingType = origMethod.ContainingType != null
                ? FormatTypeHead(origMethod.ContainingType, typeParams)
                : "global::System.Linq.Enumerable";
            string retTypeFormat = FormatFullyQualifiedTypeTemplate(origMethod.ReturnType, typeParams);

            // Split case: e.g. Any(pred), Count(pred), FirstOrDefault(pred, defVal) -> [Where(pred), Terminal]
            if (ops.Count == 2 && ops[0].Kind == LinqOpKind.Where && args.Length >= 1 && origMethod.Parameters.Length >= 2)
            {
                IParameterSymbol predParam = origMethod.Parameters[1];
                ImmutableArray<LinqTypeParamSpec> singleTp = tpSpecArray.Length > 0
                    ? ImmutableArray.Create(tpSpecArray[0])
                    : ImmutableArray<LinqTypeParamSpec>.Empty;

                var whereSig = new LinqMethodSignatureSpec(
                    containingType,
                    "Where",
                    "global::System.Collections.Generic.IEnumerable<{tp:0}>",
                    singleTp,
                    ImmutableArray.Create(new LinqParameterSpec(
                        predParam.Name,
                        FormatFullyQualifiedTypeTemplate(predParam.Type, typeParams),
                        predParam.Type.TypeKind == TypeKind.Delegate,
                        args[0].Expression)));

                var termParams = ImmutableArray.CreateBuilder<LinqParameterSpec>();
                for (int i = 1; i < args.Length && i + 1 < origMethod.Parameters.Length; i++)
                {
                    IParameterSymbol p = origMethod.Parameters[i + 1];
                    termParams.Add(new LinqParameterSpec(
                        p.Name,
                        FormatFullyQualifiedTypeTemplate(p.Type, typeParams),
                        p.Type.TypeKind == TypeKind.Delegate,
                        args[i].Expression));
                }

                var termSig = new LinqMethodSignatureSpec(
                    containingType,
                    origMethod.Name,
                    retTypeFormat,
                    tpSpecArray,
                    termParams.ToImmutable());

                ops[0] = ops[0].WithMethodSignature(whereSig);
                ops[1] = ops[1].WithMethodSignature(termSig);
                return;
            }

            // Standard 1:1 mapping: origMethod.Parameters[1..] align with args[0..]
            if (ops.Count == 1)
            {
                var paramSpecs = ImmutableArray.CreateBuilder<LinqParameterSpec>(args.Length);
                for (int i = 0; i < args.Length && i + 1 < origMethod.Parameters.Length; i++)
                {
                    IParameterSymbol p = origMethod.Parameters[i + 1];
                    paramSpecs.Add(new LinqParameterSpec(
                        p.Name,
                        FormatFullyQualifiedTypeTemplate(p.Type, typeParams),
                        p.Type.TypeKind == TypeKind.Delegate,
                        args[i].Expression));
                }

                var sig = new LinqMethodSignatureSpec(
                    containingType,
                    origMethod.Name,
                    retTypeFormat,
                    tpSpecArray,
                    paramSpecs.ToImmutable());

                ops[0] = ops[0].WithMethodSignature(sig);
            }
        }

        internal static string FormatFullyQualifiedTypeTemplate(
            ITypeSymbol type,
            ImmutableArray<ITypeParameterSymbol> methodTypeParams)
        {
            if (type is ITypeParameterSymbol tp)
            {
                for (int i = 0; i < methodTypeParams.Length; i++)
                {
                    if (SymbolEqualityComparer.Default.Equals(tp, methodTypeParams[i]))
                    {
                        return "{tp:" + i + "}";
                    }
                }
                return tp.Name;
            }

            switch (type.SpecialType)
            {
                case SpecialType.System_Boolean: return "bool";
                case SpecialType.System_Byte: return "byte";
                case SpecialType.System_SByte: return "sbyte";
                case SpecialType.System_Int16: return "short";
                case SpecialType.System_UInt16: return "ushort";
                case SpecialType.System_Int32: return "int";
                case SpecialType.System_UInt32: return "uint";
                case SpecialType.System_Int64: return "long";
                case SpecialType.System_UInt64: return "ulong";
                case SpecialType.System_Single: return "float";
                case SpecialType.System_Double: return "double";
                case SpecialType.System_Decimal: return "decimal";
                case SpecialType.System_Char: return "char";
                case SpecialType.System_String: return "string";
                case SpecialType.System_Object: return "object";
                case SpecialType.System_Void: return "void";
            }

            if (type is IArrayTypeSymbol arr)
            {
                string elem = FormatFullyQualifiedTypeTemplate(arr.ElementType, methodTypeParams);
                return elem + "[" + new string(',', arr.Rank - 1) + "]";
            }

            if (type is IPointerTypeSymbol ptr)
            {
                return FormatFullyQualifiedTypeTemplate(ptr.PointedAtType, methodTypeParams) + "*";
            }

            if (type is INamedTypeSymbol named)
            {
                if (named.IsTupleType && named.TupleElements.Length >= 2)
                {
                    string tupleArgs = string.Join(", ", named.TupleElements.Select(
                        e => FormatFullyQualifiedTypeTemplate(e.Type, methodTypeParams)));
                    return "(" + tupleArgs + ")";
                }

                if (named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
                    named.TypeArguments.Length == 1)
                {
                    return FormatFullyQualifiedTypeTemplate(named.TypeArguments[0], methodTypeParams) + "?";
                }

                string head = FormatTypeHead(named, methodTypeParams);
                if (named.TypeArguments.Length > 0)
                {
                    string typeArgs = string.Join(", ", named.TypeArguments.Select(
                        a => FormatFullyQualifiedTypeTemplate(a, methodTypeParams)));
                    return head + "<" + typeArgs + ">";
                }

                return head;
            }

            return type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }

        private static string FormatTypeHead(
            INamedTypeSymbol named,
            ImmutableArray<ITypeParameterSymbol> methodTypeParams)
        {
            string qualifier;
            if (named.ContainingType != null)
            {
                qualifier = FormatFullyQualifiedTypeTemplate(named.ContainingType, methodTypeParams);
            }
            else if (named.ContainingNamespace != null && !named.ContainingNamespace.IsGlobalNamespace)
            {
                qualifier = "global::" + named.ContainingNamespace.ToDisplayString();
            }
            else
            {
                qualifier = "global::";
            }

            return qualifier == "global::"
                ? "global::" + named.Name
                : qualifier + "." + named.Name;
        }

        private static bool IsDelegateParameter(IMethodSymbol method, int unreducedArgIndex)
        {
            // When ReducedFrom != null, method.Parameters already excludes the `this` source parameter.
            // When ReducedFrom == null (static Enumerable.Method call), index 0 is `source`, so offset by +1.
            int paramIdx = method.ReducedFrom != null ? unreducedArgIndex : unreducedArgIndex + 1;
            if (paramIdx < 0 || paramIdx >= method.Parameters.Length)
            {
                return false;
            }

            return method.Parameters[paramIdx].Type.TypeKind == TypeKind.Delegate;
        }

        private static bool TryExtractCallable(
            ExpressionSyntax expr,
            SemanticModel semanticModel,
            out LinqCallable? callable,
            out bool usesIndexParameter)
        {
            callable = null;
            usesIndexParameter = false;

            if (expr is SimpleLambdaExpressionSyntax simpleLambda)
            {
                if (simpleLambda.ExpressionBody == null)
                {
                    return false;
                }

                IParameterSymbol? paramSymbol = semanticModel.GetDeclaredSymbol(simpleLambda.Parameter);
                if (paramSymbol == null)
                {
                    return false;
                }

                callable = LinqCallable.FromLambda(
                    simpleLambda,
                    simpleLambda.ExpressionBody,
                    ImmutableArray.Create(paramSymbol));
                return true;
            }

            if (expr is ParenthesizedLambdaExpressionSyntax parenLambda)
            {
                ExpressionSyntax? body = parenLambda.ExpressionBody ?? TryExtractSingleReturnFromBlock(parenLambda.Block);
                if (body == null)
                {
                    return false;
                }

                var paramSymbols = ImmutableArray.CreateBuilder<IParameterSymbol>();
                foreach (ParameterSyntax p in parenLambda.ParameterList.Parameters)
                {
                    IParameterSymbol? sym = semanticModel.GetDeclaredSymbol(p);
                    if (sym == null)
                    {
                        return false;
                    }

                    paramSymbols.Add(sym);
                }

                usesIndexParameter = paramSymbols.Count == 2 &&
                                     paramSymbols[1].Type.SpecialType == SpecialType.System_Int32;

                callable = LinqCallable.FromLambda(parenLambda, body, paramSymbols.ToImmutable());
                return true;
            }

            // Method group (e.g. Where(IsPositive) or Select(int.Parse))
            SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(expr);
            if (symbolInfo.Symbol is IMethodSymbol || symbolInfo.CandidateSymbols.Any(s => s is IMethodSymbol))
            {
                callable = LinqCallable.FromMethodGroup(expr);
                return true;
            }

            return false;
        }

        private static ExpressionSyntax? TryExtractSingleReturnFromBlock(BlockSyntax? block)
        {
            if (block != null && block.Statements.Count == 1 && block.Statements[0] is ReturnStatementSyntax ret)
            {
                return ret.Expression;
            }

            return null;
        }

        private static ITypeSymbol? InferElementType(ITypeSymbol? type, IMethodSymbol method)
        {
            if (type is IArrayTypeSymbol arrayType)
            {
                return arrayType.ElementType;
            }

            if (type is INamedTypeSymbol named)
            {
                if (named.TypeArguments.Length == 1)
                {
                    return named.TypeArguments[0];
                }

                foreach (INamedTypeSymbol iface in named.AllInterfaces)
                {
                    if (iface.Name == "IEnumerable" && iface.TypeArguments.Length == 1)
                    {
                        return iface.TypeArguments[0];
                    }
                }
            }

            if (method.TypeArguments.Length > 0)
            {
                return method.TypeArguments[method.TypeArguments.Length - 1];
            }

            return null;
        }

        private static (ITypeSymbol? KeyType, ITypeSymbol? ValueType) InferKeyValueTypes(ITypeSymbol? returnType)
        {
            if (returnType is INamedTypeSymbol named && named.TypeArguments.Length == 2)
            {
                return (named.TypeArguments[0], named.TypeArguments[1]);
            }

            return (null, null);
        }
    }
}
