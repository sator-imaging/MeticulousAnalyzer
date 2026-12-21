// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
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
            DiagnosticResult expectedDiagnostic)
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

            await test.RunAsync();
        }
    }
}
