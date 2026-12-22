// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;

namespace SatorImaging.MeticulousAnalyzer.CodeFixes.Providers
{
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ExplicitNumberDeclarationCodeFixProvider)), Shared]
    public sealed class ExplicitNumberDeclarationCodeFixProvider : CodeFixProvider
    {
        private const string CodeFixTitle = "Use explicit numeric type";

        public sealed override ImmutableArray<string> FixableDiagnosticIds
        {
            get => ImmutableArray.Create(ExplicitNumberDeclarationAnalyzer.RuleId_ExplicitNumber);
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
                        createChangedDocument: c => MakeNumberTypeExplicitAsync(context.Document, diagnostic, c),
                        equivalenceKey: CodeFixTitle),
                    diagnostic);
            }

            return Task.CompletedTask;
        }

        private static async Task<Document> MakeNumberTypeExplicitAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
        {
            var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (root == null) return document;

            var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (semanticModel == null) return document;

            var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
            var typeNode = node as TypeSyntax ?? node?.AncestorsAndSelf().OfType_FirstOrDefault<TypeSyntax>();
            if (typeNode == null) return document;

            SyntaxNode? replacement;
            if (typeNode.Parent is DeclarationExpressionSyntax declaration)
            {
                if (declaration.Designation is ParenthesizedVariableDesignationSyntax tuple)
                {
                    // Deconstruction requires a declaration for each tuple element.
                    replacement = CreateTupleExpression(
                        tuple,
                        typeNode.GetLeadingTrivia(),
                        typeNode.GetTrailingTrivia(),
                        semanticModel,
                        typeNode.SpanStart,
                        cancellationToken);
                }
                else
                {
                    var type = GetDesignationType(declaration.Designation, semanticModel, cancellationToken);
                    replacement = type == null
                        ? null
                        : CreateTypeSyntax(type, semanticModel, typeNode.SpanStart).WithTriviaFrom(typeNode);
                }
            }
            else if (typeNode.Parent is VariableDeclarationSyntax variableDeclaration)
            {
                ITypeSymbol? type = null;
                foreach (var variable in variableDeclaration.Variables)
                {
                    if (semanticModel.GetDeclaredSymbol(variable, cancellationToken) is ILocalSymbol local)
                    {
                        type = local.Type;
                        break;
                    }
                }

                replacement = type == null
                    ? null
                    : CreateTypeSyntax(type, semanticModel, typeNode.SpanStart).WithTriviaFrom(typeNode);
            }
            else if (typeNode.Parent is ForEachStatementSyntax forEach
                && semanticModel.GetDeclaredSymbol(forEach, cancellationToken) is ILocalSymbol local)
            {
                replacement = CreateTypeSyntax(local.Type, semanticModel, typeNode.SpanStart).WithTriviaFrom(typeNode);
            }
            else
            {
                replacement = null;
            }

            if (replacement == null) return document;

            SyntaxNode nodeToReplace = typeNode;
            if (typeNode.Parent is DeclarationExpressionSyntax tupleDeclaration
                && tupleDeclaration.Designation is ParenthesizedVariableDesignationSyntax)
            {
                nodeToReplace = tupleDeclaration;
            }

            var newRoot = root.ReplaceNode(nodeToReplace, replacement);
            return document.WithSyntaxRoot(newRoot);
        }

        private static TupleExpressionSyntax? CreateTupleExpression(
            ParenthesizedVariableDesignationSyntax designation,
            SyntaxTriviaList typeLeadingTrivia,
            SyntaxTriviaList typeTrailingTrivia,
            SemanticModel semanticModel,
            int position,
            CancellationToken cancellationToken)
        {
            var arguments = new List<ArgumentSyntax>(designation.Variables.Count);
            var separators = new List<SyntaxToken>(designation.Variables.SeparatorCount);

            for (int i = 0; i < designation.Variables.Count; i++)
            {
                var variable = designation.Variables[i];
                ExpressionSyntax expression;
                if (variable is ParenthesizedVariableDesignationSyntax nested)
                {
                    var nestedTuple = CreateTupleExpression(
                        nested,
                        default,
                        i == 0 ? typeTrailingTrivia : default,
                        semanticModel,
                        position,
                        cancellationToken);
                    if (nestedTuple == null) return null;
                    expression = nestedTuple;
                }
                else
                {
                    var type = GetDesignationType(variable, semanticModel, cancellationToken);
                    if (type == null) return null;

                    var typeSyntax = IsSystemPrimitiveNumber(type)
                        ? CreateTypeSyntax(type, semanticModel, position)
                        : SyntaxFactory.IdentifierName("var");
                    var trailingTrivia = i == 0 && typeTrailingTrivia.Count > 0
                        ? typeTrailingTrivia
                        : SyntaxFactory.TriviaList(SyntaxFactory.Space);
                    typeSyntax = typeSyntax.WithTrailingTrivia(trailingTrivia);
                    expression = SyntaxFactory.DeclarationExpression(typeSyntax, variable);
                }

                arguments.Add(SyntaxFactory.Argument(expression));
                if (i < designation.Variables.SeparatorCount)
                {
                    separators.Add(designation.Variables.GetSeparator(i));
                }
            }

            var tupleExpression = SyntaxFactory.TupleExpression(
                SyntaxFactory.SeparatedList(arguments, separators));
            var openParen = designation.OpenParenToken
                .WithLeadingTrivia(typeLeadingTrivia.AddRange(designation.OpenParenToken.LeadingTrivia));
            return tupleExpression
                .WithOpenParenToken(openParen)
                .WithCloseParenToken(designation.CloseParenToken);
        }

        private static TypeSyntax CreateTypeSyntax(ITypeSymbol type, SemanticModel semanticModel, int position)
        {
            return SyntaxFactory.ParseTypeName(type.ToMinimalDisplayString(semanticModel, position));
        }

        private static bool IsSystemPrimitiveNumber(ITypeSymbol type)
        {
            return type.SpecialType switch
            {
                SpecialType.System_SByte => true,
                SpecialType.System_Byte => true,
                SpecialType.System_Int16 => true,
                SpecialType.System_UInt16 => true,
                SpecialType.System_Int32 => true,
                SpecialType.System_UInt32 => true,
                SpecialType.System_Int64 => true,
                SpecialType.System_UInt64 => true,
                SpecialType.System_Single => true,
                SpecialType.System_Double => true,
                SpecialType.System_Decimal => true,
                SpecialType.System_IntPtr => true,
                SpecialType.System_UIntPtr => true,
                _ => false,
            };
        }

        private static ITypeSymbol? GetDesignationType(
            VariableDesignationSyntax designation,
            SemanticModel semanticModel,
            CancellationToken cancellationToken)
        {
            if (designation is SingleVariableDesignationSyntax single
                && semanticModel.GetDeclaredSymbol(single, cancellationToken) is ILocalSymbol local)
            {
                return local.Type;
            }

            if (designation is DiscardDesignationSyntax discard)
            {
                var type = semanticModel.GetSymbolInfo(discard, cancellationToken).Symbol switch
                {
                    IDiscardSymbol discardSymbol => discardSymbol.Type,
                    _ => (semanticModel.GetOperation(discard, cancellationToken) as IDiscardOperation)?.Type
                };
                if (type == null && discard.Parent is DeclarationExpressionSyntax declaration)
                {
                    type = semanticModel.GetTypeInfo(declaration, cancellationToken).ConvertedType;
                }

                return type;
            }

            return null;
        }
    }
}
