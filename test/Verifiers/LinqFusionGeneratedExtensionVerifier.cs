// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using SatorImaging.MeticulousAnalyzer.CodeFixes.Providers;

namespace SatorImaging.MeticulousAnalyzer.Tests
{
    using VerifyCS = CSharpCodeFixVerifier<LinqFusionAnalyzer, LinqFusionCodeFixProvider>;

    public static class LinqFusionGeneratedExtensionVerifier
    {
        public static async Task VerifyCodeFixAsync(
            string source,
            string fixedSource,
            string generatedFileName,
            string generatedSource,
            DiagnosticResult expectedDiagnostic,
            string runtimeTypeName,
            object expectedResult,
            string? lookupWrapperTypeName = null)
        {
            var test = new VerifyCS.Test
            {
                CodeFixTestBehaviors = CodeFixTestBehaviors.SkipFixAllCheck,
                TestState =
                {
                    Sources = { ("Test0.cs", source) },
                    ExpectedDiagnostics = { expectedDiagnostic }
                },
                FixedState =
                {
                    Sources =
                    {
                        ("Test0.cs", fixedSource),
                        (generatedFileName, generatedSource)
                    }
                }
            };

            string analyzerConfig = @"
is_global = true
linq_fusion.output_mode = extension_method
";
            if (!string.IsNullOrEmpty(lookupWrapperTypeName))
            {
                analyzerConfig += "linq_fusion.lookup_wrapper_type = " + lookupWrapperTypeName + "\n";
            }
            test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", analyzerConfig));

            await test.RunAsync();

            string originalSource = source.Replace("{|#0:", string.Empty).Replace("|}", string.Empty);
            object? originalResult = CompileAndRun(
                "LinqFusionOriginalTest" + Guid.NewGuid().ToString("N"),
                new[] { CSharpSyntaxTree.ParseText(originalSource, path: "Test0.cs") },
                runtimeTypeName);

            CSharpCompilation compilation = CSharpCompilation.Create(
                "LinqFusionGeneratedExtensionTest" + Guid.NewGuid().ToString("N"),
                new[]
                {
                    CSharpSyntaxTree.ParseText(fixedSource, path: "Test0.cs"),
                    CSharpSyntaxTree.ParseText(generatedSource, path: generatedFileName)
                },
                GetPlatformReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            object? actualResult = CompileAndRun(compilation, runtimeTypeName);
            Assert.AreEqual(originalResult, actualResult, "The generated extension result differed from the original LINQ chain.");
            Assert.AreEqual(expectedResult, actualResult);
        }

        private static object? CompileAndRun(
            string assemblyName,
            IEnumerable<SyntaxTree> syntaxTrees,
            string runtimeTypeName)
        {
            CSharpCompilation compilation = CSharpCompilation.Create(
                assemblyName,
                syntaxTrees,
                GetPlatformReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            return CompileAndRun(compilation, runtimeTypeName);
        }

        private static object? CompileAndRun(CSharpCompilation compilation, string runtimeTypeName)
        {
            using (var assemblyStream = new MemoryStream())
            {
                EmitResult emitResult = compilation.Emit(assemblyStream);
                var errors = new StringBuilder();
                foreach (Diagnostic diagnostic in emitResult.Diagnostics)
                {
                    if (diagnostic.Severity == DiagnosticSeverity.Error)
                    {
                        errors.AppendLine(diagnostic.ToString());
                    }
                }

                Assert.IsTrue(emitResult.Success, errors.ToString());
                Assembly assembly = Assembly.Load(assemblyStream.ToArray());
                Type? runtimeType = assembly.GetType(runtimeTypeName);
                Assert.IsNotNull(runtimeType, $"Runtime type '{runtimeTypeName}' was not found.");
                MethodInfo? runMethod = runtimeType!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static);
                Assert.IsNotNull(runMethod, $"Static Run method was not found on '{runtimeTypeName}'.");
                return runMethod!.Invoke(null, null);
            }
        }

        private static IEnumerable<MetadataReference> GetPlatformReferences()
        {
            string? trustedAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
            Assert.IsNotNull(trustedAssemblies, "The runtime platform assembly list was not available.");

            foreach (string assemblyPath in trustedAssemblies!.Split(Path.PathSeparator))
            {
                yield return MetadataReference.CreateFromFile(assemblyPath);
            }
        }
    }
}
