namespace SatorImaging.MeticulousAnalyzer.Analysis.LinqFusion
{
    /// <summary>
    /// All LINQ operators modeled by the composable loop fusion intermediate representation.
    /// Organized into rollout tiers so teams can start small with Tier 1 and enable Tier 2/3 incrementally.
    /// </summary>
    public enum LinqOpKind
    {
        // Generators / Sources
        Source = 0,
        Empty,
        Union,
        DefaultIfEmpty,

        // Pipeline Transformations & Filters
        Where,
        Select,
        OfType,
        SelectMany,

        // Slicing & Control-Flow Gates
        Skip,
        SkipWhile,
        Take,
        TakeWhile,

        // Terminal Boolean & Membership Sinks
        Any,
        All,
        Contains,

        // Terminal Counting & Aggregation Sinks
        Count,
        LongCount,
        Aggregate,

        // Terminal Element Access Sinks
        First,
        FirstOrDefault,
        Single,
        SingleOrDefault,
        Last,
        LastOrDefault,
        ElementAt,
        ElementAtOrDefault,

        // Terminal Materialization Sinks
        ToList,
        ToDictionary,
        ToLookup
    }

    public enum LinqOpRole
    {
        Source,
        Pipeline,
        Terminal
    }

    public enum OperatorTier
    {
        /// <summary>Core filters, projections, and short-circuit/list sinks safe for immediate rollout.</summary>
        Tier1Core = 1,

        /// <summary>Slicing, indexed access, and trailing-element operators.</summary>
        Tier2SlicingAndIndexing = 2,

        /// <summary>Nested flattening, multi-source union, custom folding, and keyed materializers.</summary>
        Tier3MultiSourceAndAggregates = 3
    }
}
