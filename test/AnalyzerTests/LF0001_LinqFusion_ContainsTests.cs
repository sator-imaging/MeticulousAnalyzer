// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using SatorImaging.MeticulousAnalyzer.CodeFixes.Providers;
using Microsoft.CodeAnalysis.Text;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpCodeFixVerifier<LinqFusionAnalyzer, LinqFusionCodeFixProvider>;

    [TestClass]
    public class LF0001_LinqFusion_ContainsTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Contains()
        {
            var source = @"
using System.Linq;

public class C
{
    public bool ContainsFive(int[] values)
    {
        return values.Where(value => value > 0).Contains(5);
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public bool ContainsFive(int[] values)
    {
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                if (global::System.Collections.Generic.EqualityComparer<int>.Default.Equals(_item, 5))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
";
            await VerifyCodeFixAsync(source, fixedSource);
        }

        private static async Task VerifyCodeFixAsync(string source, string fixedSource)
        {
            using var workspace = new AdhocWorkspace();
            ProjectId projectId = ProjectId.CreateNewId();
            DocumentId documentId = DocumentId.CreateNewId(projectId);
            Solution solution = workspace.CurrentSolution
                .AddProject(projectId, "TestProject", "TestProject", LanguageNames.CSharp)
                .WithProjectCompilationOptions(projectId, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
                .WithProjectParseOptions(projectId, new CSharpParseOptions(LanguageVersion.CSharp9))
                .AddMetadataReferences(projectId, GetMetadataReferences())
                .AddDocument(documentId, "Test.cs", SourceText.From(source));
            Document document = solution.GetDocument(documentId)!;
            Compilation compilation = (await document.Project.GetCompilationAsync())!;
            CompilationWithAnalyzers compilationWithAnalyzers = compilation.WithAnalyzers(
                ImmutableArray.Create<DiagnosticAnalyzer>(new LinqFusionAnalyzer()),
                document.Project.AnalyzerOptions);
            ImmutableArray<Diagnostic> diagnostics = await compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync();
            Assert.AreEqual(1, diagnostics.Length);
            Assert.AreEqual(LinqFusionAnalyzer.DiagnosticId, diagnostics[0].Id);
            StringAssert.Contains(diagnostics[0].GetMessage(), "Where -> Contains");

            var actions = new List<CodeAction>();
            var context = new CodeFixContext(
                document,
                diagnostics[0],
                (action, _) => actions.Add(action),
                CancellationToken.None);
            await new LinqFusionCodeFixProvider().RegisterCodeFixesAsync(context);
            CodeAction codeAction = actions.Single(action =>
                action.EquivalenceKey == LinqFusionCodeFixProvider.InlineEquivalenceKey);
            ImmutableArray<CodeActionOperation> operations = await codeAction.GetOperationsAsync(CancellationToken.None);
            ApplyChangesOperation applyChanges = operations.OfType<ApplyChangesOperation>().Single();
            Document changedDocument = applyChanges.ChangedSolution.GetDocument(documentId)!;
            Document formattedDocument = await Formatter.FormatAsync(changedDocument);
            Assert.AreEqual(fixedSource, (await formattedDocument.GetTextAsync()).ToString());
        }

        private static IEnumerable<MetadataReference> GetMetadataReferences()
        {
            string[] trustedAssemblies = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator);
            return trustedAssemblies.Select(path => MetadataReference.CreateFromFile(path));
        }
    }
}
