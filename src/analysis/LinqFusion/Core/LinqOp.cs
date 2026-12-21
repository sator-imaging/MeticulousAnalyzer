using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SatorImaging.MeticulousAnalyzer.Analysis.LinqFusion
{
    /// <summary>
    /// Represents a callable argument passed to a LINQ operator: either an expression-bodied lambda
    /// (whose parameters can be substituted directly into loop statements) or a method group expression.
    /// </summary>
    public sealed class LinqCallable
    {
        public LambdaExpressionSyntax? LambdaSyntax { get; }
        public ExpressionSyntax? MethodGroupSyntax { get; }
        public ExpressionSyntax? BodyExpression { get; }
        public ImmutableArray<IParameterSymbol> Parameters { get; }

        public bool IsMethodGroup => MethodGroupSyntax != null;

        private LinqCallable(
            LambdaExpressionSyntax? lambdaSyntax,
            ExpressionSyntax? methodGroupSyntax,
            ExpressionSyntax? bodyExpression,
            ImmutableArray<IParameterSymbol> parameters)
        {
            LambdaSyntax = lambdaSyntax;
            MethodGroupSyntax = methodGroupSyntax;
            BodyExpression = bodyExpression;
            Parameters = parameters;
        }

        public static LinqCallable FromLambda(
            LambdaExpressionSyntax lambdaSyntax,
            ExpressionSyntax bodyExpression,
            ImmutableArray<IParameterSymbol> parameters)
            => new LinqCallable(lambdaSyntax, null, bodyExpression, parameters);

        public static LinqCallable FromMethodGroup(ExpressionSyntax methodGroupSyntax)
            => new LinqCallable(null, methodGroupSyntax, null, ImmutableArray<IParameterSymbol>.Empty);
    }

    /// <summary>
    /// Symbol-free, fully-qualified descriptor of a generic type parameter and its constraints
    /// extracted from IMethodSymbol.OriginalDefinition.
    /// </summary>
    public sealed class LinqTypeParamSpec
    {
        public string OriginalName { get; }
        public bool HasReferenceTypeConstraint { get; }
        public bool HasReferenceTypeConstraintNullable { get; }
        public bool HasValueTypeConstraint { get; }
        public bool HasUnmanagedTypeConstraint { get; }
        public bool HasNotNullConstraint { get; }
        public bool HasConstructorConstraint { get; }
        public ImmutableArray<string> ConstraintTypeFormats { get; }

        public LinqTypeParamSpec(
            string originalName,
            bool hasReferenceTypeConstraint = false,
            bool hasReferenceTypeConstraintNullable = false,
            bool hasValueTypeConstraint = false,
            bool hasUnmanagedTypeConstraint = false,
            bool hasNotNullConstraint = false,
            bool hasConstructorConstraint = false,
            ImmutableArray<string> constraintTypeFormats = default)
        {
            OriginalName = originalName;
            HasReferenceTypeConstraint = hasReferenceTypeConstraint;
            HasReferenceTypeConstraintNullable = hasReferenceTypeConstraintNullable;
            HasValueTypeConstraint = hasValueTypeConstraint;
            HasUnmanagedTypeConstraint = hasUnmanagedTypeConstraint;
            HasNotNullConstraint = hasNotNullConstraint;
            HasConstructorConstraint = hasConstructorConstraint;
            ConstraintTypeFormats = constraintTypeFormats.IsDefault
                ? ImmutableArray<string>.Empty
                : constraintTypeFormats;
        }
    }

    /// <summary>
    /// Symbol-free descriptor of a LINQ method parameter derived from IParameterSymbol
    /// (preserving exact parameter name and fully-qualified type template with {tp:idx} placeholders).
    /// </summary>
    public sealed class LinqParameterSpec
    {
        public string Name { get; }
        public string FullyQualifiedTypeFormat { get; }
        public bool IsDelegate { get; }
        public ExpressionSyntax? ArgumentExpression { get; }

        public LinqParameterSpec(
            string name,
            string fullyQualifiedTypeFormat,
            bool isDelegate,
            ExpressionSyntax? argumentExpression = null)
        {
            Name = name;
            FullyQualifiedTypeFormat = fullyQualifiedTypeFormat;
            IsDelegate = isDelegate;
            ArgumentExpression = argumentExpression;
        }
    }

    /// <summary>
    /// Symbol-free descriptor of a resolved LINQ IMethodSymbol signature, generic constraints,
    /// parameter specs, and return type format. Safe to pass across analyzer/code-fix boundaries.
    /// </summary>
    public sealed class LinqMethodSignatureSpec
    {
        public string FullyQualifiedContainingType { get; }
        public string MethodName { get; }
        public string FullyQualifiedReturnTypeFormat { get; }
        public ImmutableArray<LinqTypeParamSpec> TypeParameters { get; }
        public ImmutableArray<LinqParameterSpec> Parameters { get; }

        public LinqMethodSignatureSpec(
            string fullyQualifiedContainingType,
            string methodName,
            string fullyQualifiedReturnTypeFormat,
            ImmutableArray<LinqTypeParamSpec> typeParameters,
            ImmutableArray<LinqParameterSpec> parameters)
        {
            FullyQualifiedContainingType = fullyQualifiedContainingType;
            MethodName = methodName;
            FullyQualifiedReturnTypeFormat = fullyQualifiedReturnTypeFormat;
            TypeParameters = typeParameters.IsDefault ? ImmutableArray<LinqTypeParamSpec>.Empty : typeParameters;
            Parameters = parameters.IsDefault ? ImmutableArray<LinqParameterSpec>.Empty : parameters;
        }
    }

    /// <summary>
    /// Composable intermediate representation node for a single LINQ operation in a chain.
    /// Passed as params LinqOp[] to LinqLoopGenerator.GenerateLoop.
    /// </summary>
    public sealed class LinqOp
    {
        public LinqOpKind Kind { get; }
        public ITypeSymbol? ElementType { get; }
        public TypeSyntax? ElementTypeSyntax { get; }
        public ITypeSymbol? CollectionType { get; }
        public ITypeSymbol? KeyType { get; }
        public TypeSyntax? KeyTypeSyntax { get; }
        public ITypeSymbol? TargetTypeArgument { get; }
        public TypeSyntax? TargetTypeSyntax { get; }

        /// <summary>
        /// Primary non-lambda expression: collection source (Source/Union), count (Take/Skip),
        /// index (ElementAt), item (Contains), default fallback (FirstOrDefault/DefaultIfEmpty), or seed (Aggregate).
        /// </summary>
        public ExpressionSyntax? PrimaryExpression { get; }

        /// <summary>
        /// Optional secondary expression (e.g., IEqualityComparer&lt;T&gt; for Contains/Union/ToDictionary/ToLookup).
        /// </summary>
        public ExpressionSyntax? SecondaryExpression { get; }

        /// <summary>Primary callable (predicate, projection, collection selector, or accumulator).</summary>
        public LinqCallable? PrimaryCallable { get; }

        /// <summary>Secondary callable (e.g., SelectMany result selector, Aggregate result selector, ToDictionary element selector).</summary>
        public LinqCallable? SecondaryCallable { get; }

        /// <summary>True when the operator uses an indexed lambda overload such as Where((x, i) =&gt; ...).</summary>
        public bool UsesIndexParameter { get; }

        /// <summary>
        /// Symbol-free method/parameter/constraint metadata extracted from IMethodSymbol and IParameterSymbol.
        /// </summary>
        public LinqMethodSignatureSpec? MethodSignature { get; }

        public LinqOp(
            LinqOpKind kind,
            ITypeSymbol? elementType = null,
            ITypeSymbol? keyType = null,
            ITypeSymbol? targetTypeArgument = null,
            ExpressionSyntax? primaryExpression = null,
            ExpressionSyntax? secondaryExpression = null,
            LinqCallable? primaryCallable = null,
            LinqCallable? secondaryCallable = null,
            bool usesIndexParameter = false,
            ITypeSymbol? collectionType = null,
            TypeSyntax? elementTypeSyntax = null,
            TypeSyntax? keyTypeSyntax = null,
            TypeSyntax? targetTypeSyntax = null,
            LinqMethodSignatureSpec? methodSignature = null)
        {
            Kind = kind;
            ElementType = elementType;
            ElementTypeSyntax = elementTypeSyntax;
            CollectionType = collectionType;
            KeyType = keyType;
            KeyTypeSyntax = keyTypeSyntax;
            TargetTypeArgument = targetTypeArgument;
            TargetTypeSyntax = targetTypeSyntax;
            PrimaryExpression = primaryExpression;
            SecondaryExpression = secondaryExpression;
            PrimaryCallable = primaryCallable;
            SecondaryCallable = secondaryCallable;
            UsesIndexParameter = usesIndexParameter;
            MethodSignature = methodSignature;
        }

        public LinqOp WithMethodSignature(LinqMethodSignatureSpec? methodSignature)
            => new LinqOp(
                Kind,
                ElementType,
                KeyType,
                TargetTypeArgument,
                PrimaryExpression,
                SecondaryExpression,
                PrimaryCallable,
                SecondaryCallable,
                UsesIndexParameter,
                CollectionType,
                ElementTypeSyntax,
                KeyTypeSyntax,
                TargetTypeSyntax,
                methodSignature);

        public LinqOpRole Role => Kind switch
        {
            LinqOpKind.Source => LinqOpRole.Source,
            LinqOpKind.Empty => LinqOpRole.Source,
            LinqOpKind.Where => LinqOpRole.Pipeline,
            LinqOpKind.Select => LinqOpRole.Pipeline,
            LinqOpKind.OfType => LinqOpRole.Pipeline,
            LinqOpKind.SelectMany => LinqOpRole.Pipeline,
            LinqOpKind.Skip => LinqOpRole.Pipeline,
            LinqOpKind.SkipWhile => LinqOpRole.Pipeline,
            LinqOpKind.Take => LinqOpRole.Pipeline,
            LinqOpKind.TakeWhile => LinqOpRole.Pipeline,
            LinqOpKind.Union => LinqOpRole.Pipeline,
            LinqOpKind.DefaultIfEmpty => LinqOpRole.Pipeline,
            _ => LinqOpRole.Terminal
        };

        // --- Ergonomic Factory Constructors for programmatic wiring & tests ---

        public static LinqOp Source(
            ExpressionSyntax sourceExpression,
            ITypeSymbol? elementType = null,
            ITypeSymbol? collectionType = null,
            TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(
                LinqOpKind.Source,
                elementType: elementType,
                primaryExpression: sourceExpression,
                collectionType: collectionType,
                elementTypeSyntax: elementTypeSyntax);

        public static LinqOp Empty(ITypeSymbol? elementType, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.Empty, elementType: elementType, targetTypeArgument: elementType, elementTypeSyntax: elementTypeSyntax, targetTypeSyntax: elementTypeSyntax);

        public static LinqOp Union(ExpressionSyntax secondSource, ExpressionSyntax? comparer = null, ITypeSymbol? elementType = null, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.Union, elementType: elementType, primaryExpression: secondSource, secondaryExpression: comparer, elementTypeSyntax: elementTypeSyntax);

        public static LinqOp DefaultIfEmpty(ExpressionSyntax? defaultValue = null, ITypeSymbol? elementType = null, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.DefaultIfEmpty, elementType: elementType, primaryExpression: defaultValue, elementTypeSyntax: elementTypeSyntax);

        public static LinqOp Where(LinqCallable predicate, bool usesIndex = false, ITypeSymbol? elementType = null)
            => new LinqOp(LinqOpKind.Where, elementType: elementType, primaryCallable: predicate, usesIndexParameter: usesIndex);

        public static LinqOp Select(LinqCallable selector, bool usesIndex = false, ITypeSymbol? resultType = null, TypeSyntax? resultTypeSyntax = null)
            => new LinqOp(LinqOpKind.Select, elementType: resultType, primaryCallable: selector, usesIndexParameter: usesIndex, elementTypeSyntax: resultTypeSyntax);

        public static LinqOp OfType(ITypeSymbol? targetType, TypeSyntax? targetTypeSyntax = null)
            => new LinqOp(LinqOpKind.OfType, elementType: targetType, targetTypeArgument: targetType, elementTypeSyntax: targetTypeSyntax, targetTypeSyntax: targetTypeSyntax);

        public static LinqOp SelectMany(
            LinqCallable collectionSelector,
            LinqCallable? resultSelector = null,
            bool usesIndex = false,
            ITypeSymbol? resultElementType = null,
            TypeSyntax? resultElementTypeSyntax = null)
            => new LinqOp(
                LinqOpKind.SelectMany,
                elementType: resultElementType,
                primaryCallable: collectionSelector,
                secondaryCallable: resultSelector,
                usesIndexParameter: usesIndex,
                elementTypeSyntax: resultElementTypeSyntax);

        public static LinqOp Skip(ExpressionSyntax countExpression, ITypeSymbol? elementType = null)
            => new LinqOp(LinqOpKind.Skip, elementType: elementType, primaryExpression: countExpression);

        public static LinqOp SkipWhile(LinqCallable predicate, bool usesIndex = false, ITypeSymbol? elementType = null)
            => new LinqOp(LinqOpKind.SkipWhile, elementType: elementType, primaryCallable: predicate, usesIndexParameter: usesIndex);

        public static LinqOp Take(ExpressionSyntax countExpression, ITypeSymbol? elementType = null)
            => new LinqOp(LinqOpKind.Take, elementType: elementType, primaryExpression: countExpression);

        public static LinqOp TakeWhile(LinqCallable predicate, bool usesIndex = false, ITypeSymbol? elementType = null)
            => new LinqOp(LinqOpKind.TakeWhile, elementType: elementType, primaryCallable: predicate, usesIndexParameter: usesIndex);

        public static LinqOp Any(LinqCallable? predicate = null)
            => new LinqOp(LinqOpKind.Any, primaryCallable: predicate);

        public static LinqOp All(LinqCallable predicate)
            => new LinqOp(LinqOpKind.All, primaryCallable: predicate);

        public static LinqOp Contains(ExpressionSyntax valueExpression, ExpressionSyntax? comparer = null)
            => new LinqOp(LinqOpKind.Contains, primaryExpression: valueExpression, secondaryExpression: comparer);

        public static LinqOp Count(LinqCallable? predicate = null)
            => new LinqOp(LinqOpKind.Count, primaryCallable: predicate);

        public static LinqOp LongCount(LinqCallable? predicate = null)
            => new LinqOp(LinqOpKind.LongCount, primaryCallable: predicate);

        public static LinqOp First(LinqCallable? predicate = null, ITypeSymbol? elementType = null, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.First, elementType: elementType, primaryCallable: predicate, elementTypeSyntax: elementTypeSyntax);

        public static LinqOp FirstOrDefault(LinqCallable? predicate = null, ExpressionSyntax? defaultValue = null, ITypeSymbol? elementType = null, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.FirstOrDefault, elementType: elementType, primaryExpression: defaultValue, primaryCallable: predicate, elementTypeSyntax: elementTypeSyntax);

        public static LinqOp Single(LinqCallable? predicate = null, ITypeSymbol? elementType = null, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.Single, elementType: elementType, primaryCallable: predicate, elementTypeSyntax: elementTypeSyntax);

        public static LinqOp SingleOrDefault(LinqCallable? predicate = null, ExpressionSyntax? defaultValue = null, ITypeSymbol? elementType = null, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.SingleOrDefault, elementType: elementType, primaryExpression: defaultValue, primaryCallable: predicate, elementTypeSyntax: elementTypeSyntax);

        public static LinqOp Last(LinqCallable? predicate = null, ITypeSymbol? elementType = null, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.Last, elementType: elementType, primaryCallable: predicate, elementTypeSyntax: elementTypeSyntax);

        public static LinqOp LastOrDefault(LinqCallable? predicate = null, ExpressionSyntax? defaultValue = null, ITypeSymbol? elementType = null, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.LastOrDefault, elementType: elementType, primaryExpression: defaultValue, primaryCallable: predicate, elementTypeSyntax: elementTypeSyntax);

        public static LinqOp ElementAt(ExpressionSyntax indexExpression, ITypeSymbol? elementType = null, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.ElementAt, elementType: elementType, primaryExpression: indexExpression, elementTypeSyntax: elementTypeSyntax);

        public static LinqOp ElementAtOrDefault(ExpressionSyntax indexExpression, ITypeSymbol? elementType = null, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.ElementAtOrDefault, elementType: elementType, primaryExpression: indexExpression, elementTypeSyntax: elementTypeSyntax);

        public static LinqOp Aggregate(
            LinqCallable accumulator,
            ExpressionSyntax? seedExpression = null,
            LinqCallable? resultSelector = null,
            ITypeSymbol? resultType = null,
            TypeSyntax? resultTypeSyntax = null)
            => new LinqOp(
                LinqOpKind.Aggregate,
                elementType: resultType,
                primaryExpression: seedExpression,
                primaryCallable: accumulator,
                secondaryCallable: resultSelector,
                elementTypeSyntax: resultTypeSyntax);

        public static LinqOp ToList(ITypeSymbol? elementType = null, TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(LinqOpKind.ToList, elementType: elementType, elementTypeSyntax: elementTypeSyntax);

        public static LinqOp ToDictionary(
            LinqCallable keySelector,
            LinqCallable? elementSelector = null,
            ExpressionSyntax? comparer = null,
            ITypeSymbol? keyType = null,
            ITypeSymbol? elementType = null,
            TypeSyntax? keyTypeSyntax = null,
            TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(
                LinqOpKind.ToDictionary,
                elementType: elementType,
                keyType: keyType,
                secondaryExpression: comparer,
                primaryCallable: keySelector,
                secondaryCallable: elementSelector,
                elementTypeSyntax: elementTypeSyntax,
                keyTypeSyntax: keyTypeSyntax);

        public static LinqOp ToLookup(
            LinqCallable keySelector,
            LinqCallable? elementSelector = null,
            ExpressionSyntax? comparer = null,
            ITypeSymbol? keyType = null,
            ITypeSymbol? elementType = null,
            TypeSyntax? keyTypeSyntax = null,
            TypeSyntax? elementTypeSyntax = null)
            => new LinqOp(
                LinqOpKind.ToLookup,
                elementType: elementType,
                keyType: keyType,
                secondaryExpression: comparer,
                primaryCallable: keySelector,
                secondaryCallable: elementSelector,
                elementTypeSyntax: elementTypeSyntax,
                keyTypeSyntax: keyTypeSyntax);
    }
}
