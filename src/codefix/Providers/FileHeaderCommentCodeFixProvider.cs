// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;

namespace SatorImaging.MeticulousAnalyzer.CodeFixes.Providers
{
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(FileHeaderCommentCodeFixProvider)), Shared]
    public sealed class FileHeaderCommentCodeFixProvider : CodeFixProvider
    {
        private const string HeaderComment = "// TODO: Add file header comment";
        private const string CodeFixTitle = "Add file header comment";

        public sealed override ImmutableArray<string> FixableDiagnosticIds
        {
            get => ImmutableArray.Create(FileHeaderCommentAnalyzer.RuleId_MissingFileHeaderComment);
        }

        public sealed override FixAllProvider GetFixAllProvider()
        {
            return WellKnownFixAllProviders.BatchFixer;
        }

        public sealed override Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            foreach (var diagnostic in context.Diagnostics)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        title: CodeFixTitle,
                        createChangedDocument: c => AddHeaderCommentAsync(context.Document, c),
                        equivalenceKey: CodeFixTitle),
                    diagnostic);
            }

            return Task.CompletedTask;
        }

        private async Task<Document> AddHeaderCommentAsync(Document document, CancellationToken cancellationToken)
        {
            var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (root == null) return document;

            var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            var insertionPosition = 0;
            if (text.Length >= 2 && text[0] == '#' && text[1] == '!')
            {
                var firstToken = root.GetFirstToken(
                    includeZeroWidth: true,
                    includeSkipped: true,
                    includeDirectives: false,
                    includeDocumentationComments: true);
                insertionPosition = text.Lines.GetLineFromPosition(firstToken.SpanStart).Start;
            }

            var lineEnding = GetLineEnding(text);
            var insertion = HeaderComment + lineEnding;
            var newText = text.WithChanges(new TextChange(new TextSpan(insertionPosition, 0), insertion));

            return document.WithText(newText);
        }

        private static string GetLineEnding(SourceText text)
        {
            foreach (var line in text.Lines)
            {
                var lineEndingLength = line.EndIncludingLineBreak - line.End;
                if (lineEndingLength > 0)
                {
                    return text.ToString(new TextSpan(line.End, lineEndingLength));
                }
            }

            return "\n";
        }
    }
}
