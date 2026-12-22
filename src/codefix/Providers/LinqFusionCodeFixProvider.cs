using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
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
                    createChangedSolution: ct => ApplyFixAsync(context.Document, invocation, modeOptions, ct),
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

        private static async Task<Solution> ApplyFixAsync(
            Document document,
            InvocationExpressionSyntax invocation,
            LinqFusionOptions options,
            CancellationToken cancellationToken)
        {
            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            SemanticModel? semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
            if (root == null || semanticModel == null)
            {
                return document.Project.Solution;
            }

            var engine = new LinqFusionEngine(options);
            if (!engine.TryCreateFusionPlan(invocation, semanticModel, out FusionPlan? plan) || plan == null)
            {
                return document.Project.Solution;
            }

            if (plan.OutputMode == LoopOutputMode.ExtensionMethod && plan.MethodResult?.HelperMethod != null)
            {
                InvocationExpressionSyntax call = plan.MethodResult.CallExpression
                    .WithTriviaFrom(plan.Chain.RootInvocation)
                    .WithAdditionalAnnotations(Formatter.Annotation);
                SyntaxNode updatedInvocationRoot = root.ReplaceNode(plan.Chain.RootInvocation, call);
                Document updatedDocument = document.WithSyntaxRoot(updatedInvocationRoot);

                string namespaceName = LinqFusionGeneratedFileName.GetNamespaceName(semanticModel, invocation);
                string fileName = LinqFusionGeneratedFileName.GetFileName(namespaceName);
                MethodDeclarationSyntax extensionMethod = plan.MethodResult.HelperMethod
                    .WithAdditionalAnnotations(Formatter.Annotation);
                return await AddOrUpdateGeneratedDocumentAsync(
                    updatedDocument.Project.Solution,
                    document.Project.Id,
                    fileName,
                    namespaceName,
                    options.ExtensionClassName,
                    extensionMethod,
                    GetRelevantUsings(root, invocation),
                    cancellationToken).ConfigureAwait(false);
            }

            SyntaxNode updatedRoot = engine.ApplyFusionPlan(root, plan, Formatter.Annotation);
            return document.WithSyntaxRoot(updatedRoot).Project.Solution;
        }

        private static async Task<Solution> AddOrUpdateGeneratedDocumentAsync(
            Solution solution,
            ProjectId projectId,
            string fileName,
            string namespaceName,
            string extensionClassName,
            MethodDeclarationSyntax extensionMethod,
            List<UsingDirectiveSyntax> usingDirectives,
            CancellationToken cancellationToken)
        {
            Project project = solution.GetProject(projectId)!;
            Document? generatedDocument = null;
            foreach (Document candidate in project.Documents)
            {
                if (candidate.Name == fileName)
                {
                    generatedDocument = candidate;
                    break;
                }
            }

            if (generatedDocument == null)
            {
                CompilationUnitSyntax generatedRoot = CreateGeneratedCompilationUnit(
                    namespaceName,
                    extensionClassName,
                    extensionMethod,
                    usingDirectives);
                return solution.AddDocument(
                    DocumentId.CreateNewId(projectId, fileName),
                    fileName,
                    generatedRoot);
            }

            SyntaxNode? existingRoot = await generatedDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (existingRoot is not CompilationUnitSyntax compilationUnit)
            {
                return solution;
            }

            CompilationUnitSyntax updatedCompilationUnit = AddExtensionMethod(
                compilationUnit,
                namespaceName,
                extensionClassName,
                extensionMethod,
                usingDirectives);
            return solution.WithDocumentSyntaxRoot(generatedDocument.Id, updatedCompilationUnit);
        }

        private static CompilationUnitSyntax CreateGeneratedCompilationUnit(
            string namespaceName,
            string extensionClassName,
            MethodDeclarationSyntax extensionMethod,
            List<UsingDirectiveSyntax> usingDirectives)
        {
            ClassDeclarationSyntax extensionClass = CreateExtensionClass(extensionClassName)
                .AddMembers(extensionMethod);
            CompilationUnitSyntax compilationUnit = SyntaxFactory.CompilationUnit()
                .WithUsings(SyntaxFactory.List(usingDirectives));
            if (string.IsNullOrEmpty(namespaceName))
            {
                return compilationUnit.AddMembers(extensionClass)
                    .WithEndOfFileToken(CreateGeneratedEndOfFileToken(compilationUnit))
                    .WithAdditionalAnnotations(Formatter.Annotation);
            }

            NamespaceDeclarationSyntax namespaceDeclaration = SyntaxFactory.NamespaceDeclaration(
                SyntaxFactory.ParseName(namespaceName))
                .AddMembers(extensionClass);
            return compilationUnit.AddMembers(namespaceDeclaration)
                .WithEndOfFileToken(CreateGeneratedEndOfFileToken(compilationUnit))
                .WithAdditionalAnnotations(Formatter.Annotation);
        }

        private static CompilationUnitSyntax AddExtensionMethod(
            CompilationUnitSyntax compilationUnit,
            string namespaceName,
            string extensionClassName,
            MethodDeclarationSyntax extensionMethod,
            List<UsingDirectiveSyntax> usingDirectives)
        {
            compilationUnit = AddUsingDirectives(compilationUnit, usingDirectives);
            ClassDeclarationSyntax? existingExtensionClass = null;
            foreach (SyntaxNode node in compilationUnit.DescendantNodes())
            {
                if (node is ClassDeclarationSyntax classDeclaration &&
                    classDeclaration.Identifier.ValueText == extensionClassName)
                {
                    existingExtensionClass = classDeclaration;
                    break;
                }
            }

            if (existingExtensionClass != null)
            {
                bool methodAlreadyExists = false;
                foreach (MemberDeclarationSyntax member in existingExtensionClass.Members)
                {
                    if (member is MethodDeclarationSyntax method && HasSameSignature(method, extensionMethod))
                    {
                        methodAlreadyExists = true;
                        break;
                    }
                }

                if (!methodAlreadyExists)
                {
                    compilationUnit = compilationUnit.ReplaceNode(
                        existingExtensionClass,
                        existingExtensionClass.AddMembers(extensionMethod));
                }

                return compilationUnit
                    .WithEndOfFileToken(CreateGeneratedEndOfFileToken(compilationUnit))
                    .WithAdditionalAnnotations(Formatter.Annotation);
            }

            ClassDeclarationSyntax newExtensionClass = CreateExtensionClass(extensionClassName)
                .AddMembers(extensionMethod);
            if (string.IsNullOrEmpty(namespaceName))
            {
                return compilationUnit.AddMembers(newExtensionClass)
                    .WithEndOfFileToken(CreateGeneratedEndOfFileToken(compilationUnit))
                    .WithAdditionalAnnotations(Formatter.Annotation);
            }

            NamespaceDeclarationSyntax? existingNamespace = null;
            foreach (MemberDeclarationSyntax member in compilationUnit.Members)
            {
                if (member is NamespaceDeclarationSyntax namespaceDeclaration &&
                    namespaceDeclaration.Name.ToString() == namespaceName)
                {
                    existingNamespace = namespaceDeclaration;
                    break;
                }
            }
            if (existingNamespace != null)
            {
                return compilationUnit.ReplaceNode(
                        existingNamespace,
                        existingNamespace.AddMembers(newExtensionClass))
                    .WithEndOfFileToken(CreateGeneratedEndOfFileToken(compilationUnit))
                    .WithAdditionalAnnotations(Formatter.Annotation);
            }

            NamespaceDeclarationSyntax newNamespace = SyntaxFactory.NamespaceDeclaration(
                SyntaxFactory.ParseName(namespaceName))
                .AddMembers(newExtensionClass);
            return compilationUnit.AddMembers(newNamespace)
                .WithEndOfFileToken(CreateGeneratedEndOfFileToken(compilationUnit))
                .WithAdditionalAnnotations(Formatter.Annotation);
        }

        private static SyntaxToken CreateGeneratedEndOfFileToken(CompilationUnitSyntax compilationUnit)
            => compilationUnit.EndOfFileToken.WithTrailingTrivia(SyntaxFactory.EndOfLine("\n"));

        private static CompilationUnitSyntax AddUsingDirectives(
            CompilationUnitSyntax compilationUnit,
            List<UsingDirectiveSyntax> usingDirectives)
        {
            var combinedUsings = new List<UsingDirectiveSyntax>(compilationUnit.Usings);
            foreach (UsingDirectiveSyntax usingDirective in usingDirectives)
            {
                bool alreadyExists = false;
                foreach (UsingDirectiveSyntax existingUsing in combinedUsings)
                {
                    if (existingUsing.WithoutTrivia().ToString() == usingDirective.WithoutTrivia().ToString())
                    {
                        alreadyExists = true;
                        break;
                    }
                }

                if (!alreadyExists)
                {
                    combinedUsings.Add(usingDirective.WithoutTrivia());
                }
            }

            return compilationUnit.WithUsings(SyntaxFactory.List(combinedUsings));
        }

        private static List<UsingDirectiveSyntax> GetRelevantUsings(SyntaxNode root, SyntaxNode invocation)
        {
            var usingDirectives = new List<UsingDirectiveSyntax>();
            if (root is CompilationUnitSyntax compilationUnit)
            {
                AddUsingDirectives(usingDirectives, compilationUnit.Usings);
            }

            foreach (SyntaxNode ancestor in invocation.Ancestors())
            {
                if (ancestor is NamespaceDeclarationSyntax namespaceDeclaration)
                {
                    AddUsingDirectives(usingDirectives, namespaceDeclaration.Usings);
                }
            }

            return usingDirectives;
        }

        private static void AddUsingDirectives(
            List<UsingDirectiveSyntax> destination,
            SyntaxList<UsingDirectiveSyntax> source)
        {
            foreach (UsingDirectiveSyntax usingDirective in source)
            {
                bool alreadyExists = false;
                foreach (UsingDirectiveSyntax existingUsing in destination)
                {
                    if (existingUsing.WithoutTrivia().ToString() == usingDirective.WithoutTrivia().ToString())
                    {
                        alreadyExists = true;
                        break;
                    }
                }

                if (!alreadyExists)
                {
                    destination.Add(usingDirective.WithoutTrivia());
                }
            }
        }

        private static ClassDeclarationSyntax CreateExtensionClass(string extensionClassName)
            => SyntaxFactory.ClassDeclaration(extensionClassName)
                .WithModifiers(SyntaxFactory.TokenList(
                    SyntaxFactory.Token(SyntaxKind.PublicKeyword),
                    SyntaxFactory.Token(SyntaxKind.StaticKeyword)));

        private static bool HasSameSignature(
            MethodDeclarationSyntax existingMethod,
            MethodDeclarationSyntax newMethod)
            => existingMethod.Identifier.ValueText == newMethod.Identifier.ValueText &&
               existingMethod.TypeParameterList?.Parameters.Count == newMethod.TypeParameterList?.Parameters.Count &&
               existingMethod.ParameterList.Parameters.ToString() == newMethod.ParameterList.Parameters.ToString();
    }
}
