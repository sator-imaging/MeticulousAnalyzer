// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using SatorImaging.MeticulousAnalyzer.CodeFixes.Providers;
using System.Threading.Tasks;
using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpCodeFixVerifier<
    SatorImaging.MeticulousAnalyzer.Analysis.Analyzers.MethodImplAnalyzer,
    SatorImaging.MeticulousAnalyzer.CodeFixes.Providers.MethodImplCodeFixProvider>;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    [TestClass]
    public class FixAllTest_SMA7020_MethodImplCodeFixProvider
    {
        private const string SourceTemplate = @"using System.Runtime.CompilerServices;

public class TestClass_{0}
{{
    // Leading comment {1}
    [{{|#{1}:MethodImpl(MethodImplOptions.AggressiveInlining)|}}] // Trailing comment {1}
    public void M_{1}()
    {{
        var first = 1;
        var second = 2;
    }}

    // Leading comment {2}
    [{{|#{2}:MethodImpl(MethodImplOptions.AggressiveInlining)|}}] // Trailing comment {2}
    public void M_{2}()
    {{
        var first = 1;
        var second = 2;
    }}

    // Leading comment {3}
    [{{|#{3}:MethodImpl(MethodImplOptions.AggressiveInlining)|}}] // Trailing comment {3}
    public void M_{3}()
    {{
        var first = 1;
        var second = 2;
    }}
}}";

        private const string FixedTemplate = @"using System.Runtime.CompilerServices;

public class TestClass_{0}
{{
    // Leading comment {1}
    // Trailing comment {1}
    public void M_{1}()
    {{
        var first = 1;
        var second = 2;
    }}

    // Leading comment {2}
    // Trailing comment {2}
    public void M_{2}()
    {{
        var first = 1;
        var second = 2;
    }}

    // Leading comment {3}
    // Trailing comment {3}
    public void M_{3}()
    {{
        var first = 1;
        var second = 2;
    }}
}}";

        [TestMethod]
        public async Task SMA7020_CodeFix_FixAllInSolution()
        {
            var test = new VerifyCS.Test
            {
                TestState =
                {
                    Sources =
                    {
                        ("Test0.cs", string.Format(SourceTemplate.ReplaceLineEndings(), 0, 0, 1, 2)),
                        ("Test1.cs", string.Format(SourceTemplate.ReplaceLineEndings(), 1, 3, 4, 5)),
                        ("Test2.cs", string.Format(SourceTemplate.ReplaceLineEndings(), 2, 6, 7, 8)),
                    },
                },
                FixedState =
                {
                    Sources =
                    {
                        ("Test0.cs", string.Format(FixedTemplate.ReplaceLineEndings(), 0, 0, 1, 2)),
                        ("Test1.cs", string.Format(FixedTemplate.ReplaceLineEndings(), 1, 3, 4, 5)),
                        ("Test2.cs", string.Format(FixedTemplate.ReplaceLineEndings(), 2, 6, 7, 8)),
                    },
                },
                BatchFixedState =
                {
                    Sources =
                    {
                        ("Test0.cs", string.Format(FixedTemplate.ReplaceLineEndings(), 0, 0, 1, 2)),
                        ("Test1.cs", string.Format(FixedTemplate.ReplaceLineEndings(), 1, 3, 4, 5)),
                        ("Test2.cs", string.Format(FixedTemplate.ReplaceLineEndings(), 2, 6, 7, 8)),
                    },
                },
                NumberOfIncrementalIterations = 9,
            };

            for (int i = 0; i < 3; i++)
            {
                test.ExpectedDiagnostics.Add(VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember).WithLocation(markupKey: i * 3 + 0).WithArguments($"M_{i * 3 + 0}"));
                test.ExpectedDiagnostics.Add(VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember).WithLocation(markupKey: i * 3 + 1).WithArguments($"M_{i * 3 + 1}"));
                test.ExpectedDiagnostics.Add(VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember).WithLocation(markupKey: i * 3 + 2).WithArguments($"M_{i * 3 + 2}"));
            }

            // TODO: FixAllProvider test cannot be done with current Roslyn version (3.8.0).
            //         e.g., `FixAllProvider = CodeFixHelpers.BatchFixAllProvider`
            //       It's available in Roslyn version (4.4.0 or later).
            // test.FixAllScope = FixAllScope.Solution;
            await test.RunAsync();
        }
    }
}
