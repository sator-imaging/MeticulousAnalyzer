// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;

namespace SatorImaging.MeticulousAnalyzer.Analysis.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class MutableCollectionReturnAnalyzer : DiagnosticAnalyzer
    {
        private const string SuppressionComment = "// Allow exposing mutable collection";
        private const string NonGenericICollectionMetadataName = "System.Collections.ICollection";

        public const string RuleId_AvoidExposingMutableCollection = "SMA7052";

        private static readonly DiagnosticDescriptor Rule_AvoidExposingMutableCollection = new(
            RuleId_AvoidExposingMutableCollection,
            new LocalizableResourceString("SMA7052_Title", Resources.ResourceManager, typeof(Resources)),
            new LocalizableResourceString("SMA7052_MessageFormat", Resources.ResourceManager, typeof(Resources)),
            Core.CategoryPrefix + nameof(MutableCollectionReturnAnalyzer),
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: new LocalizableResourceString("SMA7052_MessageFormat", Resources.ResourceManager, typeof(Resources)));

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule_AvoidExposingMutableCollection);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterSymbolAction(AnalyzeMethod, SymbolKind.Method);
            context.RegisterSymbolAction(AnalyzeProperty, SymbolKind.Property);
        }

        private static void AnalyzeMethod(SymbolAnalysisContext context)
        {
            if (context.Symbol is not IMethodSymbol method
                || method.MethodKind != MethodKind.Ordinary
                || method.DeclaredAccessibility != Accessibility.Public)
            {
                return;
            }

            AnalyzeMember(context, method, method.ReturnType);
        }

        private static void AnalyzeProperty(SymbolAnalysisContext context)
        {
            if (context.Symbol is not IPropertySymbol property
                || property.DeclaredAccessibility != Accessibility.Public)
            {
                return;
            }

            AnalyzeMember(context, property, property.Type);
        }

        private static void AnalyzeMember(SymbolAnalysisContext context, ISymbol member, ITypeSymbol returnType)
        {
            foreach (var syntaxReference in member.DeclaringSyntaxReferences)
            {
                var declaration = syntaxReference.GetSyntax(context.CancellationToken);
                if (Core.HasSuppressionComment(declaration, SuppressionComment))
                {
                    return;
                }

                var returnTypeSyntax = declaration switch
                {
                    MethodDeclarationSyntax method => method.ReturnType,
                    PropertyDeclarationSyntax property => property.Type,
                    IndexerDeclarationSyntax indexer => indexer.Type,
                    _ => null
                };

                if (returnTypeSyntax != null)
                {
                    AnalyzeReturnType(context, returnTypeSyntax, returnType);
                    return;
                }
            }

            if (HasMutableCollectionType(context.Compilation, returnType))
            {
                var location = member.Locations.Length > 0 ? member.Locations[0] : Location.None;
                ReportDiagnostic(context, location);
            }
        }

        private static void AnalyzeReturnType(SymbolAnalysisContext context, TypeSyntax typeSyntax, ITypeSymbol type)
        {
            if (type is INamedTypeSymbol tupleType && tupleType.IsTupleType && typeSyntax is TupleTypeSyntax tupleSyntax)
            {
                for (int i = 0, count = tupleType.TupleElements.Length; i < count; i++)
                {
                    AnalyzeReturnType(context, tupleSyntax.Elements[i].Type, tupleType.TupleElements[i].Type);
                }

                return;
            }

            if (IsMutableCollectionType(context.Compilation, type))
            {
                ReportDiagnostic(context, GetTypeIdentifierLocation(typeSyntax));
            }
        }

        private static bool HasMutableCollectionType(Compilation compilation, ITypeSymbol type)
        {
            if (type is INamedTypeSymbol tupleType && tupleType.IsTupleType)
            {
                for (int i = 0, count = tupleType.TupleElements.Length; i < count; i++)
                {
                    if (HasMutableCollectionType(compilation, tupleType.TupleElements[i].Type))
                    {
                        return true;
                    }
                }

                return false;
            }

            return IsMutableCollectionType(compilation, type);
        }

        private static bool IsMutableCollectionType(Compilation compilation, ITypeSymbol type)
        {
            if (type is not INamedTypeSymbol namedType)
            {
                return false;
            }

            var nonGenericCollectionInterface = compilation.GetTypeByMetadataName(NonGenericICollectionMetadataName);
            if (namedType.SpecialType == SpecialType.System_Collections_Generic_ICollection_T
                || (nonGenericCollectionInterface != null
                    && SymbolEqualityComparer.Default.Equals(namedType.OriginalDefinition, nonGenericCollectionInterface)))
            {
                return true;
            }

            foreach (var implementedInterface in namedType.AllInterfaces)
            {
                if (implementedInterface.SpecialType == SpecialType.System_Collections_Generic_ICollection_T
                    || (nonGenericCollectionInterface != null
                        && SymbolEqualityComparer.Default.Equals(implementedInterface.OriginalDefinition, nonGenericCollectionInterface)))
                {
                    return true;
                }
            }

            return false;
        }

        private static Location GetTypeIdentifierLocation(TypeSyntax typeSyntax)
        {
            return typeSyntax switch
            {
                IdentifierNameSyntax identifier => identifier.Identifier.GetLocation(),
                GenericNameSyntax generic => generic.Identifier.GetLocation(),
                QualifiedNameSyntax qualified => GetTypeIdentifierLocation(qualified.Right),
                AliasQualifiedNameSyntax alias => GetTypeIdentifierLocation(alias.Name),
                NullableTypeSyntax nullable => GetTypeIdentifierLocation(nullable.ElementType),
                _ => typeSyntax.GetLocation()
            };
        }

        private static void ReportDiagnostic(SymbolAnalysisContext context, Location location)
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule_AvoidExposingMutableCollection, location));
        }
    }
}
