using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using SatorImaging.MeticulousAnalyzer.Analysis.LinqFusion;

namespace SatorImaging.MeticulousAnalyzer.CodeFixes.Providers
{
    /// <summary>
    /// Roslyn CodeFixProvider for LF0001 offering both inline procedural loop lowering
    /// and LinqFusion_* method extraction (helper method / local function).
    /// Supports FixAll across Document, Project, and Solution via WellKnownFixAllProviders.BatchFixer.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(LinqFusionCodeFixProvider))]
    [Shared]
    public sealed class LinqFusionCodeFixProvider : CodeFixProvider
    {
        public const string InlineEquivalenceKey = "FuseLinqChainIntoInlineLoop";
        public const string ExtensionMethodEquivalenceKey = "FuseLinqChainIntoExtensionMethod";
        public const string HelperMethodEquivalenceKey = "FuseLinqChainIntoHelperMethod";
        public const string LocalFunctionEquivalenceKey = "FuseLinqChainIntoLocalFunction";

        public override ImmutableArray<string> FixableDiagnosticIds =>
            ImmutableArray.Create(LinqFusionAnalyzer.DiagnosticId);

        public override FixAllProvider GetFixAllProvider() =>
            WellKnownFixAllProviders.BatchFixer;

        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            SyntaxNode? root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            SemanticModel? semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
            if (root == null || semanticModel == null)
            {
                return;
            }

            Diagnostic diagnostic = context.Diagnostics[0];
            SyntaxNode node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
            InvocationExpressionSyntax? invocation = node as InvocationExpressionSyntax ?? node.FirstAncestorOrSelf<InvocationExpressionSyntax>();
            if (invocation == null)
            {
                return;
            }

            LinqFusionOptions baseOptions = LinqFusionAnalyzer.ReadOptionsFromConfig(
                context.Document.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider,
                invocation.SyntaxTree);

            // Register the configured primary mode first, then offer the remaining valid modes as alternatives.
            RegisterModeIfSupported(context, diagnostic, invocation, semanticModel, baseOptions.OutputMode, baseOptions);

            if (baseOptions.OutputMode != LoopOutputMode.Inline)
            {
                RegisterModeIfSupported(context, diagnostic, invocation, semanticModel, LoopOutputMode.Inline, baseOptions);
            }

            if (baseOptions.OutputMode != LoopOutputMode.ExtensionMethod)
            {
                RegisterModeIfSupported(context, diagnostic, invocation, semanticModel, LoopOutputMode.ExtensionMethod, baseOptions);
            }

            if (baseOptions.OutputMode != LoopOutputMode.HelperMethod)
            {
                RegisterModeIfSupported(context, diagnostic, invocation, semanticModel, LoopOutputMode.HelperMethod, baseOptions);
            }

            if (baseOptions.OutputMode != LoopOutputMode.LocalFunction)
            {
                RegisterModeIfSupported(context, diagnostic, invocation, semanticModel, LoopOutputMode.LocalFunction, baseOptions);
            }
        }

        private static void RegisterModeIfSupported(
            CodeFixContext context,
            Diagnostic diagnostic,
            InvocationExpressionSyntax invocation,
            SemanticModel semanticModel,
            LoopOutputMode mode,
            LinqFusionOptions baseOptions)
        {
            LinqFusionOptions modeOptions = baseOptions.WithOutputMode(mode);
            var engine = new LinqFusionEngine(modeOptions);
            if (!engine.CanFuse(invocation, semanticModel, out ParsedLinqChain? chain) || chain == null)
            {
                return;
            }

            string methodName = BuildMethodDisplayName(modeOptions.MethodNamePrefix, chain);
            (string title, string eqKey) = mode switch
            {
                LoopOutputMode.Inline => ("Fuse LINQ chain into procedural loop (inline)", InlineEquivalenceKey),
                LoopOutputMode.ExtensionMethod => ($"Fuse LINQ chain into extension method '.{methodName}()'", ExtensionMethodEquivalenceKey),
                LoopOutputMode.HelperMethod => ($"Fuse LINQ chain into helper method '{methodName}'", HelperMethodEquivalenceKey),
                _ => ($"Fuse LINQ chain into local function '{methodName}'", LocalFunctionEquivalenceKey)
            };

            context.RegisterCodeFix(
                CodeAction.Create(
                    title: title,
                    createChangedDocument: ct => ApplyFixAsync(context.Document, invocation, modeOptions, ct),
                    equivalenceKey: eqKey),
                diagnostic);
        }

        private static string BuildMethodDisplayName(string prefix, ParsedLinqChain chain)
        {
            var arr = new LinqOp[chain.Operations.Length];
            for (int i = 0; i < chain.Operations.Length; i++)
            {
                arr[i] = chain.Operations[i];
            }

            return LinqLoopGenerator.BuildMethodName(prefix, arr);
        }

        private static async Task<Document> ApplyFixAsync(
            Document document,
            InvocationExpressionSyntax invocation,
            LinqFusionOptions options,
            CancellationToken cancellationToken)
        {
            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            SemanticModel? semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
            if (root == null || semanticModel == null)
            {
                return document;
            }

            var engine = new LinqFusionEngine(options);
            if (!engine.TryCreateFusionPlan(invocation, semanticModel, out FusionPlan? plan) || plan == null)
            {
                return document;
            }

            SyntaxNode updatedRoot = engine.ApplyFusionPlan(root, plan, Formatter.Annotation);
            return document.WithSyntaxRoot(updatedRoot);
        }
    }
}
