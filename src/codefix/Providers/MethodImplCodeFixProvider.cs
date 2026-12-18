// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;

namespace SatorImaging.MeticulousAnalyzer.CodeFixes.Providers
{
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MethodImplCodeFixProvider)), Shared]
    public sealed class MethodImplCodeFixProvider : CodeFixProvider
    {
        public sealed override ImmutableArray<string> FixableDiagnosticIds
        {
            get => ImmutableArray.Create(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember);
        }

        public sealed override FixAllProvider GetFixAllProvider()
        {
            return WellKnownFixAllProviders.BatchFixer;
        }

        public sealed override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (root == null) return;

            foreach (var diagnostic in context.Diagnostics)
            {
                var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
                var attribute = node?.AncestorsAndSelf().OfType_FirstOrDefault<AttributeSyntax>();
                if (attribute?.Parent is not AttributeListSyntax)
                    continue;

                context.RegisterCodeFix(
                    CodeAction.Create(
                        title: "Remove 'AggressiveInlining' attribute",
                        createChangedDocument: cancellationToken => RemoveAttributeAsync(context.Document, diagnostic, cancellationToken),
                        equivalenceKey: "RemoveAggressiveInliningAttribute"),
                    diagnostic);
            }
        }

        private async Task<Document> RemoveAttributeAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
        {
            var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (root == null)
                return document;

            var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
            var attribute = node?.AncestorsAndSelf().OfType_FirstOrDefault<AttributeSyntax>();
            if (attribute?.Parent is not AttributeListSyntax attributeList)
                return document;

            var attributes = attributeList.Attributes;
            var index = attributes.IndexOf(attribute);
            if (index < 0)
                return document;

            SyntaxNode newRoot;
            if (attributes.Count == 1)
            {
                newRoot = root.RemoveNode(attributeList, SyntaxRemoveOptions.KeepExteriorTrivia) ?? root;
            }
            else
            {
                newRoot = root.ReplaceNode(attributeList, attributeList.WithAttributes(attributes.RemoveAt(index)));
            }

            return document.WithSyntaxRoot(newRoot);
        }
    }
}
