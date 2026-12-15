// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using System;
using System.Collections.Immutable;

namespace SatorImaging.MeticulousAnalyzer.Analysis.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class CollectionAllocationAnalyzer : DiagnosticAnalyzer
    {
        private const string SuppressionComment = "// Allow allocation";

        public const string RuleId_CollectionAllocation = "SMA7051";
        private static readonly DiagnosticDescriptor Rule_CollectionAllocation = new(
            RuleId_CollectionAllocation,
            new LocalizableResourceString("SMA7051_Title", Resources.ResourceManager, typeof(Resources)),
            new LocalizableResourceString("SMA7051_MessageFormat", Resources.ResourceManager, typeof(Resources)),
            Core.CategoryPrefix + nameof(CollectionAllocationAnalyzer),
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: new LocalizableResourceString("SMA7051_MessageFormat", Resources.ResourceManager, typeof(Resources)));

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule_CollectionAllocation);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
        }

        private static void AnalyzeInvocation(OperationAnalysisContext context)
        {
            if (context.Operation is not IInvocationOperation invocation)
            {
                return;
            }

            if (!invocation.TargetMethod.IsStatic)
            {
                return;
            }

            var methodName = invocation.TargetMethod.Name;
            if (!methodName.StartsWith("ToArray", StringComparison.Ordinal)
                && !methodName.StartsWith("ToDictionary", StringComparison.Ordinal)
                && !methodName.StartsWith("ToHashSet", StringComparison.Ordinal)
                && !methodName.StartsWith("ToList", StringComparison.Ordinal))
            {
                return;
            }

            if (Core.IsSuppressedByCommentIncludingStatement(invocation.Syntax, SuppressionComment))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                Rule_CollectionAllocation, invocation.Syntax.GetLocation(), methodName));
        }
    }
}
