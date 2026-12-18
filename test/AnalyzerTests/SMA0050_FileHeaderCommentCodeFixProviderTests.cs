// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using SatorImaging.MeticulousAnalyzer.CodeFixes.Providers;
using System.Threading;
using System.Threading.Tasks;
using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpCodeFixVerifier<
    SatorImaging.MeticulousAnalyzer.Analysis.Analyzers.FileHeaderCommentAnalyzer,
    SatorImaging.MeticulousAnalyzer.CodeFixes.Providers.FileHeaderCommentCodeFixProvider>;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    [TestClass]
    public class SMA0050_FileHeaderCommentCodeFixProviderTests
    {
        [TestMethod]
        public async Task SMA0050_CodeFix_AddsFileHeaderComment()
        {
            var source = @"
{|#0:using|} System; // trailing trivia

namespace Test
{
    class MyClass { }
}
";
            var fixedSource = @"// TODO: Add file header comment

using System; // trailing trivia

namespace Test
{
    class MyClass { }
}
";
            var expected = VerifyCS.Diagnostic(FileHeaderCommentAnalyzer.RuleId_MissingFileHeaderComment).WithLocation(markupKey: 0);
            var test = new VerifyCS.Test
            {
                TestCode = source,
                FixedCode = fixedSource,
                TestBehaviors = TestBehaviors.SkipSuppressionCheck,
            };
            test.ExpectedDiagnostics.Add(expected);
            await test.RunAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task SMA0050_CodeFix_PreservesShebang()
        {
            var test = new VerifyCS.Test
            {
                TestCode = @"{|CS1024:#|}!/usr/bin/env dotnet-script
{|#0:using System;|}
",
                FixedCode = @"{|CS1024:#|}!/usr/bin/env dotnet-script
// TODO: Add file header comment
using System;
",
                TestBehaviors = TestBehaviors.SkipSuppressionCheck,
            };
            test.ExpectedDiagnostics.Add(VerifyCS.Diagnostic(FileHeaderCommentAnalyzer.RuleId_MissingFileHeaderComment).WithLocation(markupKey: 0));

            await test.RunAsync(CancellationToken.None);
        }
    }
}
