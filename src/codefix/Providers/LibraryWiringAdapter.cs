using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using SatorImaging.MeticulousAnalyzer.Analysis.LinqFusion;

namespace SatorImaging.MeticulousAnalyzer.CodeFixes.Providers
{
    /// <summary>
    /// Drop-in adapter demonstrating how to wire LinqFusion.Core into any existing Roslyn
    /// analyzer, CodeFixProvider, or CodeRefactoringProvider library without duplicating loop logic.
    /// </summary>
    public static class ExistingLibraryWiringAdapter
    {
        private static readonly ILinqFusionEngine DefaultInlineEngine =
            new LinqFusionEngine(LinqFusionOptions.StartSmallTier1(outputMode: LoopOutputMode.Inline));

        private static readonly ILinqFusionEngine DefaultMethodEngine =
            new LinqFusionEngine(LinqFusionOptions.StartSmallTier1(outputMode: LoopOutputMode.HelperMethod));

        /// <summary>
        /// Wire into an existing DiagnosticAnalyzer's SyntaxNodeAnalysisContext.
        /// Returns true and provides the parsed chain if your external rule should report a diagnostic.
        /// </summary>
        public static bool ShouldReportLinqFusion(
            InvocationExpressionSyntax invocation,
            SemanticModel semanticModel,
            out ParsedLinqChain? chain,
            LinqFusionOptions? customOptions = null)
        {
            ILinqFusionEngine engine = customOptions != null
                ? new LinqFusionEngine(customOptions)
                : DefaultInlineEngine;

            return engine.CanFuse(invocation, semanticModel, out chain);
        }

        /// <summary>
        /// Wire into an existing CodeFixProvider or CodeRefactoringProvider to produce a transformed Document
        /// using either inline statements or extracted LinqFusion_* methods depending on customOptions.OutputMode.
        /// </summary>
        public static async Task<Document> FuseInvocationInDocumentAsync(
            Document document,
            InvocationExpressionSyntax invocation,
            LinqFusionOptions? customOptions = null,
            CancellationToken cancellationToken = default)
        {
            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            SemanticModel? semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
            if (root == null || semanticModel == null)
            {
                return document;
            }

            ILinqFusionEngine engine = customOptions != null
                ? new LinqFusionEngine(customOptions)
                : DefaultInlineEngine;

            if (!engine.TryCreateFusionPlan(invocation, semanticModel, out FusionPlan? plan) || plan == null)
            {
                return document;
            }

            SyntaxNode newRoot = engine.ApplyFusionPlan(root, plan, Formatter.Annotation);
            return document.WithSyntaxRoot(newRoot);
        }

        /// <summary>
        /// Convenience method to fuse an invocation into a named LinqFusion_* helper method or local function.
        /// </summary>
        public static Task<Document> FuseAsMethodInDocumentAsync(
            Document document,
            InvocationExpressionSyntax invocation,
            LoopOutputMode methodMode = LoopOutputMode.HelperMethod,
            LinqFusionOptions? customOptions = null,
            CancellationToken cancellationToken = default)
        {
            LinqFusionOptions effective = (customOptions ?? DefaultMethodEngine.Options).WithOutputMode(methodMode);
            return FuseInvocationInDocumentAsync(document, invocation, effective, cancellationToken);
        }

        /// <summary>
        /// Convenience method to fuse an IEnumerable&lt;T&gt; invocation into an extension method
        /// (e.g. items.LinqFusion_Where_Any(...)) inside a static LinqFusionExtensions class.
        /// </summary>
        public static Task<Document> FuseAsExtensionMethodInDocumentAsync(
            Document document,
            InvocationExpressionSyntax invocation,
            LinqFusionOptions? customOptions = null,
            CancellationToken cancellationToken = default)
        {
            LinqFusionOptions effective = (customOptions ?? DefaultMethodEngine.Options).WithOutputMode(LoopOutputMode.ExtensionMethod);
            return FuseInvocationInDocumentAsync(document, invocation, effective, cancellationToken);
        }

        /// <summary>
        /// Helper for external libraries that already parsed their own LINQ operations and only want
        /// to call LinqLoopGenerator.GenerateLoop(ctx, params LinqOp[]) directly.
        /// </summary>
        public static LoopGenerationResult GenerateCustomLoop(
            SemanticModel semanticModel,
            int insertionPosition,
            FusionTargetKind targetKind,
            params LinqOp[] operations)
        {
            var context = new FusionContext(semanticModel, insertionPosition, targetKind);
            return LinqLoopGenerator.GenerateLoop(context, operations);
        }

        /// <summary>
        /// Helper for external libraries that want a standalone LinqFusion_* method + call expression
        /// directly from a custom LinqOp[] sequence.
        /// </summary>
        public static MethodGenerationResult GenerateCustomMethod(
            SemanticModel semanticModel,
            int insertionPosition,
            ImmutableArray<ParameterSyntax> parameters,
            ImmutableArray<ArgumentSyntax> callArguments,
            ITypeSymbol returnType,
            bool isStatic = true,
            bool asLocalFunction = false,
            string prefix = "LinqFusion",
            params LinqOp[] operations)
        {
            var context = new FusionContext(semanticModel, insertionPosition, FusionTargetKind.ReturnStatement);
            string methodName = context.AllocateIdentifier(LinqLoopGenerator.BuildMethodName(prefix, operations));
            return LinqLoopGenerator.GenerateMethod(
                context,
                methodName,
                parameters,
                callArguments,
                returnType,
                isStatic,
                asLocalFunction,
                operations);
        }

        /// <summary>
        /// Convenience CodeAction registration helper for external CodeFixProvider implementations.
        /// </summary>
        public static void RegisterAsExternalCodeFix(
            CodeFixContext context,
            Diagnostic diagnostic,
            InvocationExpressionSyntax invocation,
            LinqFusionOptions? customOptions = null,
            string title = "Fuse LINQ chain into loop")
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    title,
                    ct => FuseInvocationInDocumentAsync(context.Document, invocation, customOptions, ct),
                    equivalenceKey: "ExternalLinqFusion"),
                diagnostic);
        }
    }
}
