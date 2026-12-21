using System;
using System.IO;
using System.Text;
using Microsoft.CodeAnalysis;

namespace SatorImaging.MeticulousAnalyzer.CodeFixes.Providers
{
    internal static class LinqFusionGeneratedFileName
    {
        public static string GetNamespaceName(SemanticModel semanticModel, SyntaxNode invocation)
        {
            ISymbol? symbol = semanticModel.GetEnclosingSymbol(invocation.SpanStart);
            while (symbol != null)
            {
                INamespaceSymbol? containingNamespace = symbol switch
                {
                    IMethodSymbol method => method.ContainingType?.ContainingNamespace,
                    IPropertySymbol property => property.ContainingType?.ContainingNamespace,
                    _ => symbol.ContainingType?.ContainingNamespace
                };
                if (containingNamespace != null)
                {
                    return containingNamespace.IsGlobalNamespace
                        ? string.Empty
                        : containingNamespace.ToDisplayString();
                }

                symbol = symbol.ContainingSymbol;
            }

            return string.Empty;
        }

        public static string GetFileName(string namespaceName)
        {
            if (string.IsNullOrEmpty(namespaceName))
            {
                return "LinqFusion.g.cs";
            }

            var fileName = new StringBuilder(namespaceName.Length + ".LinqFusion.g.cs".Length);
            char[] invalidFileNameCharacters = Path.GetInvalidFileNameChars();
            foreach (char character in namespaceName)
            {
                fileName.Append(Array.IndexOf(invalidFileNameCharacters, character) >= 0 ||
                                character == '<' || character == '>' || character == ':' ||
                                character == '"' || character == '/' || character == '\\' ||
                                character == '|' || character == '?' || character == '*'
                    ? '_'
                    : character);
            }

            return fileName.Append(".LinqFusion.g.cs").ToString();
        }
    }
}
