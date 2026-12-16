// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace SatorImaging.MeticulousAnalyzer.Analysis.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class MethodImplAnalyzer : DiagnosticAnalyzer
    {
        public const string RuleId_AggressiveInliningOnPublicMember = "SMA7020";

        private static readonly DiagnosticDescriptor Rule_AggressiveInliningOnPublicMember = new(
            RuleId_AggressiveInliningOnPublicMember,
            new LocalizableResourceString(nameof(Resources.SMA7020_Title), Resources.ResourceManager, typeof(Resources)),
            new LocalizableResourceString(nameof(Resources.SMA7020_MessageFormat), Resources.ResourceManager, typeof(Resources)),
            Core.CategoryPrefix + nameof(MethodImplAnalyzer),
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: new LocalizableResourceString(nameof(Resources.SMA7020_MessageFormat), Resources.ResourceManager, typeof(Resources), "$member"));

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule_AggressiveInliningOnPublicMember);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterSymbolAction(AnalyzeMethod, SymbolKind.Method);
        }

        private static void AnalyzeMethod(SymbolAnalysisContext context)
        {
            if (context.Symbol is not IMethodSymbol method)
                return;

            if (method.ContainingType != null && method.ContainingType.DeclaredAccessibility != Accessibility.Public)
                return;

            if (method.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
                return;

            var methodImplAttr = GetMethodImplAttributeWithAggressiveInlining(method);
            if (methodImplAttr == null)
                return;

            if (IsSmallMethod(method))
                return;

            ReportWithFallback(context, method, methodImplAttr);
        }

        private static bool IsSmallMethod(IMethodSymbol method)
        {
            foreach (var syntaxRef in method.DeclaringSyntaxReferences)
            {
                var syntax = syntaxRef.GetSyntax();
                if (syntax switch
                {
                    BaseMethodDeclarationSyntax declaration => declaration.ExpressionBody != null || (declaration.Body != null
                        && declaration.Body.Statements.Count > 0
                        && HasAtMostStatements(declaration.Body, method.ReturnsVoid ? 1 : 2)),
                    AccessorDeclarationSyntax accessor => accessor.ExpressionBody != null || (accessor.Body != null
                        && accessor.Body.Statements.Count > 0
                        && HasAtMostStatements(accessor.Body, method.ReturnsVoid ? 1 : 2)),
                    _ => false
                })
                {
                    // Expression bodies and single-statement blocks are small enough to inline.
                    return true;
                }
            }

            return false;
        }

        private static bool HasAtMostStatements(SyntaxNode body, int maximum)
        {
            var statementCount = 0;
            return CountStatements(body, body, maximum, ref statementCount);
        }

        private static bool CountStatements(SyntaxNode node, SyntaxNode body, int maximum, ref int statementCount)
        {
            if (node != body && node is StatementSyntax and not BlockSyntax)
            {
                statementCount++;
                if (statementCount > maximum)
                    return false;
            }

            // Nested callable bodies are not part of this method's statement count.
            if (node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)
                return true;

            foreach (var child in node.ChildNodes())
            {
                if (!CountStatements(child, body, maximum, ref statementCount))
                    return false;
            }

            return true;
        }

        private static AttributeData? GetMethodImplAttributeWithAggressiveInlining(IMethodSymbol method)
        {
            foreach (var attribute in method.GetAttributes())
            {
                var attrSymbol = attribute.AttributeClass;
                if (attrSymbol?.Name == "MethodImplAttribute" &&
                    attrSymbol.ContainingNamespace is INamespaceSymbol
                    {
                        Name: "CompilerServices", ContainingNamespace: INamespaceSymbol
                        {
                            Name: "Runtime", ContainingNamespace: INamespaceSymbol
                            {
                                Name: "System", ContainingNamespace: INamespaceSymbol
                                {
                                    IsGlobalNamespace: true,
                                }
                            }
                        }
                    })
                {
                    if (attribute.ConstructorArguments.Length > 0)
                    {
                        var arg = attribute.ConstructorArguments[0];
                        if (arg.Value is int intVal)
                        {
                            if ((intVal & 256) != 0) // 256 is AggressiveInlining
                            {
                                return attribute;
                            }
                        }
                    }
                }
            }
            return null;
        }

        private static void ReportWithFallback(SymbolAnalysisContext context, IMethodSymbol method, AttributeData methodImplAttr)
        {
            var attributeSyntax = methodImplAttr.ApplicationSyntaxReference?.GetSyntax();
            if (attributeSyntax != null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Rule_AggressiveInliningOnPublicMember,
                    attributeSyntax.GetLocation(),
                    method.ToDiagnosticMessageName()));
                return;
            }

            ReportFallback(context, method);
        }

        private static void ReportFallback(SymbolAnalysisContext context, IMethodSymbol method)
        {
            foreach (var syntaxRef in method.DeclaringSyntaxReferences)
            {
                var syntax = syntaxRef.GetSyntax();
                var location = syntax switch
                {
                    AccessorDeclarationSyntax accessorDecl => accessorDecl.Keyword.GetLocation(),
                    MethodDeclarationSyntax methodDecl => methodDecl.Identifier.GetLocation(),
                    ConstructorDeclarationSyntax ctorDecl => ctorDecl.Identifier.GetLocation(),
                    _ => syntax.GetLocation()
                };

                context.ReportDiagnostic(Diagnostic.Create(
                    Rule_AggressiveInliningOnPublicMember,
                    location,
                    method.ToDiagnosticMessageName()));
            }
        }
    }
}
