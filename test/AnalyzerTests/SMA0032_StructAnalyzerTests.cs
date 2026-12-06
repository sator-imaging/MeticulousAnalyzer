// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System.Threading.Tasks;
using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpCodeFixVerifier<
    SatorImaging.MeticulousAnalyzer.Analysis.Analyzers.StructAnalyzer,
    Microsoft.CodeAnalysis.Testing.EmptyCodeFixProvider>;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    [TestClass]
    public class SMA0032_StructAnalyzerTests
    {
        [TestMethod]
        public async Task SMA0032_Violation_ImplicitBoxing_AssignmentToObject()
        {
            var test = @"
namespace Test
{
    class Program
    {
        void Method()
        {
            object value = {|#0:1|};
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(StructAnalyzer.RuleId_ImplicitBoxing)
                .WithLocation(markupKey: 0)
                .WithArguments("int", "object");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0032_Violation_ImplicitBoxing_MethodArgument()
        {
            var test = @"
namespace Test
{
    class Program
    {
        void Foo(object value) {}
        void Method()
        {
            Foo({|#0:2|});
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(StructAnalyzer.RuleId_ImplicitBoxing)
                .WithLocation(markupKey: 0)
                .WithArguments("int", "object");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0032_Violation_ImplicitBoxing_InterfaceArgument()
        {
            var test = @"
using System;
namespace Test
{
    struct MyStructDisposable : IDisposable
    {
        public void Dispose() {}
    }

    class Program
    {
        void Bar(IDisposable d) {}
        void Method()
        {
            var structDisposable = new MyStructDisposable();
            Bar({|#0:structDisposable|});
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(StructAnalyzer.RuleId_ImplicitBoxing)
                .WithLocation(markupKey: 0)
                .WithArguments("MyStructDisposable", "IDisposable");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0032_Violation_ImplicitBoxing_NullableIntToObject()
        {
            var test = @"
namespace Test
{
    class Program
    {
        void Method()
        {
            int? i = 1;
            object value = {|#0:i|};
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(StructAnalyzer.RuleId_ImplicitBoxing)
                .WithLocation(markupKey: 0)
                .WithArguments("int?", "object");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0032_Compliant_ImplicitBoxing_ReturnStatementSuppressionComment()
        {
            var test = @"
namespace Test
{
    struct MyStruct {}

    class Program
    {
        object Method(MyStruct myStruct)
        {
            // allow boxing
            return myStruct;
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA0032_Compliant_ImplicitBoxing_NestedReturnExpressionSuppressionComment()
        {
            var test = @"
namespace Test
{
    struct MyStruct {}

    class Program
    {
        object Method(MyStruct myStruct, bool condition)
        {
            // allow boxing
            return condition ? myStruct : null;
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA0032_Violation_ImplicitBoxing_ExpressionBodiedMember_ClassComment()
        {
            var test = @"
namespace Test
{
    struct MyStruct {}

    // Allow boxing
    class Program
    {
        object Method() => {|#0:new MyStruct()|};
    }
}
";
            var expected = VerifyCS.Diagnostic(StructAnalyzer.RuleId_ImplicitBoxing)
                .WithLocation(markupKey: 0)
                .WithArguments("MyStruct", "object");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0032_Violation_ImplicitBoxing_ExpressionBodiedMember_MethodComment()
        {
            var test = @"
namespace Test
{
    struct MyStruct {}

    class Program
    {
        // Allow boxing
        object Method() => {|#0:new MyStruct()|};
    }
}
";
            var expected = VerifyCS.Diagnostic(StructAnalyzer.RuleId_ImplicitBoxing)
                .WithLocation(markupKey: 0)
                .WithArguments("MyStruct", "object");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }
    }
}
