using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SatorImaging.MeticulousAnalyzer.Analysis.LinqFusion
{
    /// <summary>
    /// Substitutes lambda parameters with active loop expressions using Roslyn symbol identity
    /// rather than fragile string matching, preserving operator precedence and member access.
    /// </summary>
    internal sealed class LambdaBodyRewriter : CSharpSyntaxRewriter
    {
        private readonly SemanticModel _semanticModel;
        private readonly Dictionary<ISymbol, ExpressionSyntax> _substitutions;

        public LambdaBodyRewriter(
            SemanticModel semanticModel,
            Dictionary<ISymbol, ExpressionSyntax> substitutions)
        {
            _semanticModel = semanticModel;
            _substitutions = substitutions;
        }

        public static ExpressionSyntax Rewrite(
            LinqCallable callable,
            SemanticModel semanticModel,
            params (IParameterSymbol? Symbol, ExpressionSyntax Replacement)[] bindings)
        {
            if (callable.IsMethodGroup)
            {
                var args = new List<ArgumentSyntax>(bindings.Length);
                foreach (var binding in bindings)
                {
                    args.Add(SyntaxFactory.Argument(binding.Replacement));
                }

                return SyntaxFactory.InvocationExpression(
                    callable.MethodGroupSyntax!.WithoutTrivia(),
                    SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(args)));
            }

            var map = new Dictionary<ISymbol, ExpressionSyntax>(SymbolEqualityComparer.Default);
            foreach (var binding in bindings)
            {
                if (binding.Symbol != null)
                {
                    map[binding.Symbol] = binding.Replacement;
                }
            }

            var rewriter = new LambdaBodyRewriter(semanticModel, map);
            var rewritten = (ExpressionSyntax)rewriter.Visit(callable.BodyExpression!);
            return rewritten.WithoutTrivia();
        }

        public static ExpressionSyntax RewriteSingle(
            LinqCallable callable,
            SemanticModel semanticModel,
            ExpressionSyntax elementExpr,
            ExpressionSyntax? indexExpr = null)
        {
            if (callable.IsMethodGroup)
            {
                var args = indexExpr != null
                    ? new[] { SyntaxFactory.Argument(elementExpr), SyntaxFactory.Argument(indexExpr) }
                    : new[] { SyntaxFactory.Argument(elementExpr) };

                return SyntaxFactory.InvocationExpression(
                    callable.MethodGroupSyntax!.WithoutTrivia(),
                    SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(args)));
            }

            IParameterSymbol? itemParam = callable.Parameters.Length > 0 ? callable.Parameters[0] : null;
            IParameterSymbol? idxParam = callable.Parameters.Length > 1 ? callable.Parameters[1] : null;

            return indexExpr != null && idxParam != null
                ? Rewrite(callable, semanticModel, (itemParam, elementExpr), (idxParam, indexExpr))
                : Rewrite(callable, semanticModel, (itemParam, elementExpr));
        }

        public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
        {
            // Do not rewrite the right-hand member name in `x.Name` or `x?.Name`.
            if (node.Parent is MemberAccessExpressionSyntax memberAccess && memberAccess.Name == node)
            {
                return node;
            }

            if (node.Parent is MemberBindingExpressionSyntax memberBinding && memberBinding.Name == node)
            {
                return node;
            }

            ISymbol? symbol = node.SyntaxTree == _semanticModel.SyntaxTree
                ? _semanticModel.GetSymbolInfo(node).Symbol
                : null;
            if (symbol != null && _substitutions.TryGetValue(symbol, out ExpressionSyntax? replacement))
            {
                ExpressionSyntax clean = replacement.WithoutTrivia();
                if (NeedsParentheses(clean, node.Parent))
                {
                    return SyntaxFactory.ParenthesizedExpression(clean).WithTriviaFrom(node);
                }

                return clean.WithTriviaFrom(node);
            }

            return base.VisitIdentifierName(node);
        }

        private static bool NeedsParentheses(ExpressionSyntax replacement, SyntaxNode? parent)
        {
            if (replacement is IdentifierNameSyntax ||
                replacement is LiteralExpressionSyntax ||
                replacement is ParenthesizedExpressionSyntax ||
                replacement is InvocationExpressionSyntax ||
                replacement is MemberAccessExpressionSyntax ||
                replacement is ElementAccessExpressionSyntax)
            {
                return false;
            }

            return parent is BinaryExpressionSyntax ||
                   parent is PrefixUnaryExpressionSyntax ||
                   parent is PostfixUnaryExpressionSyntax ||
                   parent is MemberAccessExpressionSyntax ||
                   parent is CastExpressionSyntax;
        }
    }
}
