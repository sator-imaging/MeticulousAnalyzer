// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System.Threading;
using System.Threading.Tasks;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    [TestClass]
    public class TestProjectAnalyzerSuppressionTests
    {
        [TestMethod]
        public async Task SMA002_Compliant_TestProject()
        {
            await VerifyNoDiagnostics<EnumAnalyzer>(@"
using System.Reflection;
[Obfuscation(Exclude = true, ApplyToMembers = true)]
public enum E { Value }
public class C { string M() => E.Value.ToString(); }
");
        }

        [TestMethod]
        public async Task SMA0032_Compliant_TestProjectButSMA0030Remains()
        {
            var test = new CSharpAnalyzerVerifier<StructAnalyzer>.Test
            {
                TestCode = @"
struct S { public S(int value) {} }
class C
{
    void M()
    {
        _ = {|#0:new S()|};
        object boxed = new S(1);
    }
}
",
            };
            CSharpVerifierHelper.SetAssemblyName(test, "TestProject");
            test.ExpectedDiagnostics.Add(
                CSharpAnalyzerVerifier<StructAnalyzer>.Diagnostic(StructAnalyzer.RuleId_InvalidStructCtor)
                    .WithLocation(0)
                    .WithArguments("S"));
            await test.RunAsync(CancellationToken.None);
        }

        [TestMethod]
        public async Task SMA0080_Compliant_TestProject()
        {
            await VerifyNoDiagnostics<InternalNamespaceAccessAnalyzer>(@"
namespace Foo
{
    internal class InternalType { public static int Value; }
}
namespace Foo.Bar
{
    public class Consumer
    {
        public void M() { var x = Foo.InternalType.Value; }
    }
}
");
        }

        [TestMethod]
        public async Task SMA700_Compliant_TestProject()
        {
            await VerifyNoDiagnostics<LambdaAnalyzer>(@"
using System;
class C { void M() { Action action = () => { }; } }
");
        }

        [TestMethod]
        public async Task SMA701_Compliant_TestProject()
        {
            await VerifyNoDiagnostics<ReflectionAnalyzer>(@"
class C { void M() { typeof(int).GetMembers(); } }
");
        }

        [TestMethod]
        public async Task SMA7030_Compliant_TestProject()
        {
            await VerifyNoDiagnostics<ParamsArgumentAnalyzer>(@"
class C
{
    void Foo(params int[] values) {}
    void M() { Foo(1, 2); }
}
");
        }

        [TestMethod]
        public async Task SMA8001_Compliant_TestProject()
        {
            await VerifyNoDiagnostics<ExplicitNumberDeclarationAnalyzer>(@"
class C { void M() { var value = 1; } }
");
        }

        [TestMethod]
        public async Task SMA802_Compliant_TestProject()
        {
            await VerifyNoDiagnostics<LiteralBranchAnalyzer>(@"
class C { void M(int value) { if (value == 5) {} } }
");
        }

        [TestMethod]
        public async Task SMA803_Compliant_TestProject()
        {
            await VerifyNoDiagnostics<MidFlowBranchAnalyzer>(@"
using System;
class C
{
    void RegularCall() {}
    void M(bool invalid)
    {
        RegularCall();
        if (invalid) return;
        Console.WriteLine();
    }
}
");
        }

        private static async Task VerifyNoDiagnostics<TAnalyzer>(string source)
            where TAnalyzer : DiagnosticAnalyzer, new()
        {
            var test = new CSharpAnalyzerVerifier<TAnalyzer>.Test
            {
                TestCode = source,
            };
            CSharpVerifierHelper.SetAssemblyName(test, "TestProject");
            await test.RunAsync(CancellationToken.None);
        }
    }
}
