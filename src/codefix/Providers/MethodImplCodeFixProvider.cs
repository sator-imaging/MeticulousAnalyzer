// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Runtime.CompilerServices;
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
                        title: "Remove 'AggressiveInlining' option",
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

            if (attribute.ArgumentList?.Arguments.Count == 1)
            {
                var argument = attribute.ArgumentList.Arguments[0];
                var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                if (semanticModel == null)
                    return document;

                var constantValue = semanticModel.GetConstantValue(argument.Expression, cancellationToken);
                if (constantValue.Value is int methodImplOptions)
                {
                    var remainingOptions = methodImplOptions & ~(int)MethodImplOptions.AggressiveInlining;
                    if (remainingOptions != 0)
                    {
                        var optionsType = semanticModel.Compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.MethodImplOptions");
                        if (optionsType == null)
                            return document;

                        var optionsTypeName = optionsType.ToMinimalDisplayString(semanticModel, argument.Expression.SpanStart);
                        var optionName = Enum.GetName(typeof(MethodImplOptions), remainingOptions);
                        ExpressionSyntax replacementExpression;
                        if (optionName != null)
                        {
                            replacementExpression = SyntaxFactory.MemberAccessExpression(
                                SyntaxKind.SimpleMemberAccessExpression,
                                SyntaxFactory.ParseExpression(optionsTypeName),
                                SyntaxFactory.IdentifierName(optionName));
                        }
                        else
                        {
                            replacementExpression = SyntaxFactory.CastExpression(
                                SyntaxFactory.ParseTypeName(optionsTypeName),
                                SyntaxFactory.LiteralExpression(
                                    SyntaxKind.NumericLiteralExpression,
                                    SyntaxFactory.Literal(remainingOptions)));
                        }

                        replacementExpression = replacementExpression.WithTriviaFrom(argument.Expression);
                        var updatedRoot = root.ReplaceNode(argument, argument.WithExpression(replacementExpression));
                        return document.WithSyntaxRoot(updatedRoot);
                    }
                }
            }

            SyntaxNode newRoot;
            if (attributes.Count == 1)
            {
                bool hasDirective = false;
                var comments = new List<SyntaxTrivia>();
                hasDirective |= CollectCommentsAndDirectives(attributeList.GetLeadingTrivia(), comments);
                hasDirective |= CollectCommentsAndDirectives(attribute.DescendantTrivia(), comments);
                hasDirective |= CollectCommentsAndDirectives(attributeList.GetTrailingTrivia(), comments);

                if (hasDirective)
                {
                    newRoot = root.RemoveNode(attributeList, SyntaxRemoveOptions.KeepExteriorTrivia) ?? root;
                }
                else
                {
                    var indentation = default(SyntaxTrivia);
                    foreach (var trivia in attributeList.GetLeadingTrivia())
                    {
                        if (trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                        {
                            indentation = trivia;
                            break;
                        }
                    }

                    var lineEnding = default(SyntaxTrivia);
                    foreach (var trivia in attributeList.GetLeadingTrivia())
                    {
                        if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                        {
                            lineEnding = trivia;
                            break;
                        }
                    }

                    foreach (var trivia in attributeList.GetTrailingTrivia())
                    {
                        if (lineEnding.RawKind == 0 && trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                        {
                            lineEnding = trivia;
                            break;
                        }
                    }

                    if (lineEnding.RawKind == 0)
                    {
                        foreach (var trivia in root.DescendantTrivia())
                        {
                            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                            {
                                lineEnding = trivia;
                                break;
                            }
                        }
                    }

                    if (lineEnding.RawKind == 0)
                        lineEnding = SyntaxFactory.EndOfLine("\n");

                    var leadingTrivia = new List<SyntaxTrivia>();
                    bool leadingCommentSeen = false;
                    foreach (var trivia in attributeList.GetLeadingTrivia())
                    {
                        if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
                            || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
                            || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                            || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
                        {
                            leadingCommentSeen = true;
                        }
                        else if (trivia.IsKind(SyntaxKind.EndOfLineTrivia) && !leadingCommentSeen)
                        {
                            leadingTrivia.Add(trivia);
                        }
                    }

                    foreach (var comment in comments)
                    {
                        if (indentation.RawKind != 0)
                            leadingTrivia.Add(indentation);
                        leadingTrivia.Add(comment);
                        leadingTrivia.Add(lineEnding);
                    }

                    var attributeListAnnotation = new SyntaxAnnotation();
                    var attributeListWithTrivia = attributeList
                        .WithLeadingTrivia(SyntaxFactory.TriviaList(leadingTrivia))
                        .WithTrailingTrivia(SyntaxTriviaList.Empty)
                        .WithAdditionalAnnotations(attributeListAnnotation);
                    root = root.ReplaceNode(attributeList, attributeListWithTrivia);

                    AttributeListSyntax? updatedAttributeList = null;
                    foreach (var annotatedNode in root.GetAnnotatedNodes(attributeListAnnotation))
                    {
                        if (annotatedNode is AttributeListSyntax foundAttributeList)
                        {
                            updatedAttributeList = foundAttributeList;
                            break;
                        }
                    }

                    if (updatedAttributeList == null)
                        return document;

                    newRoot = root.RemoveNode(updatedAttributeList, SyntaxRemoveOptions.KeepExteriorTrivia) ?? root;
                }
            }
            else
            {
                newRoot = root.ReplaceNode(attributeList, attributeList.WithAttributes(attributes.RemoveAt(index)));
            }

            return document.WithSyntaxRoot(newRoot);
        }

        private static bool CollectCommentsAndDirectives(IEnumerable<SyntaxTrivia> triviaList, List<SyntaxTrivia> comments)
        {
            bool hasDirective = false;
            foreach (var trivia in triviaList)
            {
                if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
                    || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
                    || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                    || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
                {
                    comments.Add(trivia);
                }
                else if (trivia.IsDirective)
                {
                    hasDirective = true;
                }
            }

            return hasDirective;
        }
    }
}
