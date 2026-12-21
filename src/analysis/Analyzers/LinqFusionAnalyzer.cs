using System;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using SatorImaging.MeticulousAnalyzer.Analysis.LinqFusion;

namespace SatorImaging.MeticulousAnalyzer.Analysis.Analyzers
{
    /// <summary>
    /// Roslyn DiagnosticAnalyzer that detects fusible System.Linq.Enumerable chains
    /// and reports LF0001 with .editorconfig-configurable tier, loop strategy, and output mode options.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class LinqFusionAnalyzer : DiagnosticAnalyzer
    {
        public const string DiagnosticId = "LF0001";

        private static readonly LocalizableString Title =
            "Fuse LINQ chain into allocation-free loop";

        private static readonly LocalizableString MessageFormat =
            "LINQ chain ({0}) can be fused into a single procedural loop to eliminate enumerator allocations";

        private static readonly LocalizableString Description =
            "Detects chained System.Linq.Enumerable calls and offers code fixes to rewrite them inline or into a LinqFusion_* helper method.";

        public static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticId,
            title: Title,
            messageFormat: MessageFormat,
            category: "Performance",
            defaultSeverity: DiagnosticSeverity.Info,
            isEnabledByDefault: true,
            description: Description);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        }

        private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            var invocation = (InvocationExpressionSyntax)context.Node;
            LinqFusionOptions options = ReadOptionsFromConfig(context.Options.AnalyzerConfigOptionsProvider, invocation.SyntaxTree);
            var engine = new LinqFusionEngine(options);

            if (!engine.CanFuse(invocation, context.SemanticModel, out ParsedLinqChain? chain) || chain == null)
            {
                return;
            }

            string summary = FormatChainSummary(chain);
            Diagnostic diagnostic = Diagnostic.Create(Rule, invocation.GetLocation(), summary);
            context.ReportDiagnostic(diagnostic);
        }

        public static LinqFusionOptions ReadOptionsFromConfig(AnalyzerConfigOptionsProvider provider, SyntaxTree tree)
        {
            AnalyzerConfigOptions config = provider.GetOptions(tree);

            LoopStrategy strategy = LoopStrategy.Foreach;
            if (config.TryGetValue("linq_fusion.loop_strategy", out string? strategyVal) &&
                string.Equals(strategyVal.Trim(), "indexed_for", StringComparison.OrdinalIgnoreCase))
            {
                strategy = LoopStrategy.IndexedForWhenSupported;
            }

            LoopOutputMode outputMode = LoopOutputMode.ExtensionMethod;
            if (config.TryGetValue("linq_fusion.output_mode", out string? outputVal))
            {
                string trimmedMode = outputVal.Trim().ToLowerInvariant();
                if (trimmedMode == "inline")
                {
                    outputMode = LoopOutputMode.Inline;
                }
                else if (trimmedMode == "extension_method" || trimmedMode == "extension")
                {
                    outputMode = LoopOutputMode.ExtensionMethod;
                }
                else if (trimmedMode == "helper_method" || trimmedMode == "method")
                {
                    outputMode = LoopOutputMode.HelperMethod;
                }
                else if (trimmedMode == "local_function" || trimmedMode == "local")
                {
                    outputMode = LoopOutputMode.LocalFunction;
                }
            }

            string methodPrefix = "LinqFusion";
            if (config.TryGetValue("linq_fusion.method_prefix", out string? prefixVal) &&
                !string.IsNullOrWhiteSpace(prefixVal))
            {
                methodPrefix = prefixVal.Trim();
            }

            string extensionClassName = "LinqFusionExtensions";
            if (config.TryGetValue("linq_fusion.extension_class", out string? extClassVal) &&
                !string.IsNullOrWhiteSpace(extClassVal))
            {
                extensionClassName = extClassVal.Trim();
            }

            string? lookupWrapper = null;
            if (config.TryGetValue("linq_fusion.lookup_wrapper_type", out string? wrapperVal) &&
                !string.IsNullOrWhiteSpace(wrapperVal))
            {
                lookupWrapper = wrapperVal.Trim();
            }

            ImmutableHashSet<LinqOpKind> enabledOps = LinqFusionOptions.Tier1Operators
                .Union(LinqFusionOptions.Tier2Operators)
                .Union(LinqFusionOptions.Tier3Operators);

            if (config.TryGetValue("linq_fusion.tier", out string? tierVal))
            {
                string trimmed = tierVal.Trim().ToLowerInvariant();
                if (trimmed == "tier1")
                {
                    enabledOps = LinqFusionOptions.Tier1Operators;
                }
                else if (trimmed == "tier1_2")
                {
                    enabledOps = LinqFusionOptions.Tier1Operators.Union(LinqFusionOptions.Tier2Operators);
                }
            }

            return new LinqFusionOptions(
                enabledOperators: enabledOps,
                loopStrategy: strategy,
                outputMode: outputMode,
                methodNamePrefix: methodPrefix,
                extensionClassName: extensionClassName,
                lookupWrapperTypeName: lookupWrapper);
        }

        private static string FormatChainSummary(ParsedLinqChain chain)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < chain.Operations.Length; i++)
            {
                LinqOp op = chain.Operations[i];
                if (op.Kind == LinqOpKind.Source)
                {
                    continue;
                }

                if (sb.Length > 0)
                {
                    sb.Append(" -> ");
                }

                sb.Append(op.Kind.ToString());
            }

            return sb.ToString();
        }
    }
}
