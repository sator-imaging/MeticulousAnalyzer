// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using SatorImaging.MeticulousAnalyzer.CodeFixes.Providers;
using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpCodeFixVerifier<
    SatorImaging.MeticulousAnalyzer.Analysis.Analyzers.ExplicitNumberDeclarationAnalyzer,
    SatorImaging.MeticulousAnalyzer.CodeFixes.Providers.ExplicitNumberDeclarationCodeFixProvider>;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    [TestClass]
    public class SMA8001_ExplicitNumberDeclarationCodeFixProviderTests
    {
        [TestMethod]
        public async Task SMA8001_CodeFix_VariableDeclaration_PreservesTrivia()
        {
            var test = @"
class C
{
    void M()
    {
        /* leading */ {|#0:var|} number = 1; // trailing
    }
}
";
            var fixedSource = @"
class C
{
    void M()
    {
        /* leading */ int number = 1; // trailing
    }
}
";
            var expected = VerifyCS.Diagnostic(ExplicitNumberDeclarationAnalyzer.RuleId_ExplicitNumber)
                .WithLocation(0)
                .WithArguments("number", "int");

            await VerifyCS.VerifyCodeFixAsync(test, expected, fixedSource);
        }

        [TestMethod]
        public async Task SMA8001_CodeFix_OutVarDeclaration()
        {
            var test = @"
using System.Collections.Generic;

class C
{
    void M(Dictionary<string, int> values)
    {
        values.TryGetValue(""key"", out {|#0:var|} value);
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;

class C
{
    void M(Dictionary<string, int> values)
    {
        values.TryGetValue(""key"", out int value);
    }
}
";
            var expected = VerifyCS.Diagnostic(ExplicitNumberDeclarationAnalyzer.RuleId_ExplicitNumber)
                .WithLocation(0)
                .WithArguments("value", "int");

            await VerifyCS.VerifyCodeFixAsync(test, expected, fixedSource);
        }

        [TestMethod]
        public async Task SMA8001_CodeFix_DeconstructionDeclaration()
        {
            var test = @"
class C
{
    void M()
    {
        {|#0:var|} (number, text) = (1, ""value"");
    }
}
";
            var fixedSource = @"
class C
{
    void M()
    {
        (int number, var text) = (1, ""value"");
    }
}
";
            var expected = VerifyCS.Diagnostic(ExplicitNumberDeclarationAnalyzer.RuleId_ExplicitNumber)
                .WithLocation(0)
                .WithArguments("number", "int");

            await VerifyCS.VerifyCodeFixAsync(test, expected, fixedSource);
        }

        [TestMethod]
        public async Task SMA8001_CodeFix_DeconstructionDeclarationWithDiscard()
        {
            var test = @"
class C
{
    void M()
    {
        {|#0:var|} (_, number, text) = (1, 2, ""value"");
    }
}
";
            var fixedSource = @"
class C
{
    void M()
    {
        (int _, int number, var text) = (1, 2, ""value"");
    }
}
";
            var expected = VerifyCS.Diagnostic(ExplicitNumberDeclarationAnalyzer.RuleId_ExplicitNumber)
                .WithLocation(0)
                .WithArguments("_", "int");
            var expectedNumber = VerifyCS.Diagnostic(ExplicitNumberDeclarationAnalyzer.RuleId_ExplicitNumber)
                .WithLocation(0)
                .WithArguments("number", "int");

            await VerifyCS.VerifyCodeFixAsync(test, new[] { expected, expectedNumber }, fixedSource);
        }

        [TestMethod]
        public async Task SMA8001_CodeFix_ForEachDeclaration()
        {
            var test = @"
class C
{
    void M()
    {
        foreach ({|#0:var|} number in new[] { 1 })
        {
        }
    }
}
";
            var fixedSource = @"
class C
{
    void M()
    {
        foreach (int number in new[] { 1 })
        {
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(ExplicitNumberDeclarationAnalyzer.RuleId_ExplicitNumber)
                .WithLocation(0)
                .WithArguments("number", "int");

            await VerifyCS.VerifyCodeFixAsync(test, expected, fixedSource);
        }
    }
}
