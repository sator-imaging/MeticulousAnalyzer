using System.Collections.Immutable;

namespace SatorImaging.MeticulousAnalyzer.Analysis.LinqFusion
{
    public enum LoopStrategy
    {
        /// <summary>Emit standard foreach loops for universal compatibility across IEnumerable&lt;T&gt; sources.</summary>
        Foreach = 0,

        /// <summary>Emit indexed for-loops when the semantic receiver is an array, List&lt;T&gt;, or IReadOnlyList&lt;T&gt;.</summary>
        IndexedForWhenSupported = 1
    }

    public enum LoopOutputMode
    {
        /// <summary>Emit procedural loop statements inline at the call site (no helper method extracted).</summary>
        Inline = 0,

        /// <summary>Extract into a static local function (e.g. LinqFusion_Where_Select(...)) inside the enclosing method.</summary>
        LocalFunction = 1,

        /// <summary>Extract into a private static helper method (e.g. LinqFusion_Where_Select(...)) on the containing type.</summary>
        HelperMethod = 2,

        /// <summary>Extract into an extension method (e.g. items.LinqFusion_Where_Any(...)) in a static extension class.</summary>
        ExtensionMethod = 3
    }

    /// <summary>
    /// Configuration governing which LINQ operators are eligible for fusion, how loops are lowered,
    /// and whether fused loops are emitted inline or as named LinqFusion_* methods.
    /// </summary>
    public sealed class LinqFusionOptions
    {
        public static readonly ImmutableHashSet<LinqOpKind> Tier1Operators = ImmutableHashSet.Create(
            LinqOpKind.Source,
            LinqOpKind.Where,
            LinqOpKind.Select,
            LinqOpKind.OfType,
            LinqOpKind.First,
            LinqOpKind.FirstOrDefault,
            LinqOpKind.Any,
            LinqOpKind.All,
            LinqOpKind.Count,
            LinqOpKind.ToList);

        public static readonly ImmutableHashSet<LinqOpKind> Tier2Operators = ImmutableHashSet.Create(
            LinqOpKind.Take,
            LinqOpKind.TakeWhile,
            LinqOpKind.Skip,
            LinqOpKind.SkipWhile,
            LinqOpKind.Contains,
            LinqOpKind.LongCount,
            LinqOpKind.ElementAt,
            LinqOpKind.ElementAtOrDefault,
            LinqOpKind.Last,
            LinqOpKind.LastOrDefault);

        public static readonly ImmutableHashSet<LinqOpKind> Tier3Operators = ImmutableHashSet.Create(
            LinqOpKind.Empty,
            LinqOpKind.Union,
            LinqOpKind.DefaultIfEmpty,
            LinqOpKind.SelectMany,
            LinqOpKind.Aggregate,
            LinqOpKind.Single,
            LinqOpKind.SingleOrDefault,
            LinqOpKind.ToDictionary,
            LinqOpKind.ToLookup);

        public ImmutableHashSet<LinqOpKind> EnabledOperators { get; }
        public LoopStrategy LoopStrategy { get; }
        public LoopOutputMode OutputMode { get; }
        public string MethodNamePrefix { get; }
        public string ExtensionClassName { get; }
        public bool AllowIndexedLambdaOverloads { get; }
        public bool SkipQueryableSources { get; }
        public int MinimumChainLength { get; }

        /// <summary>
        /// Optional fully qualified ILookup wrapper type name (e.g. "MyLib.FusedLookup") when fusing ToLookup.
        /// When null, ToLookup is skipped unless handled as a Dictionary&lt;TKey, List&lt;TVal&gt;&gt; or upstream fusion.
        /// </summary>
        public string? LookupWrapperTypeName { get; }

        public LinqFusionOptions(
            ImmutableHashSet<LinqOpKind>? enabledOperators = null,
            LoopStrategy loopStrategy = LoopStrategy.Foreach,
            LoopOutputMode outputMode = LoopOutputMode.ExtensionMethod,
            string methodNamePrefix = "LinqFusion",
            string extensionClassName = "LinqFusionExtensions",
            bool allowIndexedLambdaOverloads = true,
            bool skipQueryableSources = true,
            int minimumChainLength = 2,
            string? lookupWrapperTypeName = null)
        {
            EnabledOperators = (enabledOperators ?? Tier1Operators).Add(LinqOpKind.Source);
            LoopStrategy = loopStrategy;
            OutputMode = outputMode;
            MethodNamePrefix = string.IsNullOrWhiteSpace(methodNamePrefix) ? "LinqFusion" : methodNamePrefix.Trim();
            ExtensionClassName = string.IsNullOrWhiteSpace(extensionClassName) ? "LinqFusionExtensions" : extensionClassName.Trim();
            AllowIndexedLambdaOverloads = allowIndexedLambdaOverloads;
            SkipQueryableSources = skipQueryableSources;
            MinimumChainLength = minimumChainLength < 1 ? 1 : minimumChainLength;
            LookupWrapperTypeName = lookupWrapperTypeName;
        }

        public LinqFusionOptions WithOutputMode(LoopOutputMode outputMode)
            => new LinqFusionOptions(
                EnabledOperators,
                LoopStrategy,
                outputMode,
                MethodNamePrefix,
                ExtensionClassName,
                AllowIndexedLambdaOverloads,
                SkipQueryableSources,
                MinimumChainLength,
                LookupWrapperTypeName);

        public static LinqFusionOptions StartSmallTier1(
            LoopStrategy strategy = LoopStrategy.Foreach,
            LoopOutputMode outputMode = LoopOutputMode.ExtensionMethod)
            => new LinqFusionOptions(Tier1Operators, strategy, outputMode);

        public static LinqFusionOptions Tier1And2(
            LoopStrategy strategy = LoopStrategy.Foreach,
            LoopOutputMode outputMode = LoopOutputMode.ExtensionMethod)
            => new LinqFusionOptions(Tier1Operators.Union(Tier2Operators), strategy, outputMode);

        public static LinqFusionOptions AllSupported(
            LoopStrategy strategy = LoopStrategy.Foreach,
            LoopOutputMode outputMode = LoopOutputMode.ExtensionMethod,
            string? lookupWrapperTypeName = null)
            => new LinqFusionOptions(
                Tier1Operators.Union(Tier2Operators).Union(Tier3Operators),
                strategy,
                outputMode,
                lookupWrapperTypeName: lookupWrapperTypeName);

        public bool IsEnabled(LinqOpKind kind) => EnabledOperators.Contains(kind);

        public static OperatorTier GetTier(LinqOpKind kind)
        {
            if (Tier1Operators.Contains(kind))
            {
                return OperatorTier.Tier1Core;
            }

            if (Tier2Operators.Contains(kind))
            {
                return OperatorTier.Tier2SlicingAndIndexing;
            }

            return OperatorTier.Tier3MultiSourceAndAggregates;
        }
    }
}
