// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using SatorImaging.MeticulousAnalyzer.CodeFixes.Providers;
using System.Threading.Tasks;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpCodeFixVerifier<LinqFusionAnalyzer, LinqFusionCodeFixProvider>;

    [TestClass]
    public class LF0001_LinqFusionGeneratedExtensionMethodTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_DefaultMode_WritesExtensionMethodToNamespaceFile()
        {
            var source = @"
using System.Linq;

namespace Demo
{
    public class Sample
    {
        public int Count(int[] values)
        {
            return {|#0:values.Where(value => value > 0).Count()|};
        }
    }
}
";
            var fixedSource = @"
using System.Linq;

namespace Demo
{
    public class Sample
    {
        public int Count(int[] values)
        {
            return values.LinqFusion_Where_Count(value => value > 0);
        }
    }
}
";
            var generatedSource = @"using System.Linq;

namespace Demo
{
    public static class LinqFusionExtensions
    {
        public static int LinqFusion_Where_Count<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
        {
            int _count = 0;
            foreach (var _item in source)
            {
                if (predicate(_item))
                {
                    _count++;
                }
            }

            return _count;
        }
    }
}
";
            var test = new VerifyCS.Test
            {
                CodeFixTestBehaviors = CodeFixTestBehaviors.SkipFixAllCheck,
                TestState =
                {
                    Sources = { ("Test0.cs", source) },
                    ExpectedDiagnostics =
                    {
                        VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                            .WithLocation(markupKey: 0)
                            .WithArguments("Where -> Count")
                    }
                },
                FixedState =
                {
                    Sources =
                    {
                        ("Test0.cs", fixedSource),
                        ("Demo.LinqFusion.g.cs", generatedSource)
                    }
                }
            };
            await test.RunAsync();
        }

        [TestMethod]
        public async Task LF0001_CodeFix_ConstructorChain_WritesExtensionMethodToContainingNamespaceFile()
        {
            var source = @"
using System.Linq;

namespace ConstructorCase
{
    public class Sample
    {
        public int Count { get; }

        public Sample(int[] values)
        {
            Count = {|#0:values.Where(value => value > 0).Count()|};
        }
    }
}
";
            var fixedSource = @"
using System.Linq;

namespace ConstructorCase
{
    public class Sample
    {
        public int Count { get; }

        public Sample(int[] values)
        {
            Count = values.LinqFusion_Where_Count(value => value > 0);
        }
    }
}
";
            var generatedSource = @"using System.Linq;

namespace ConstructorCase
{
    public static class LinqFusionExtensions
    {
        public static int LinqFusion_Where_Count<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
        {
            int _count = 0;
            foreach (var _item in source)
            {
                if (predicate(_item))
                {
                    _count++;
                }
            }

            return _count;
        }
    }
}
";
            var test = new VerifyCS.Test
            {
                CodeFixTestBehaviors = CodeFixTestBehaviors.SkipFixAllCheck,
                TestState =
                {
                    Sources = { ("Test0.cs", source) },
                    ExpectedDiagnostics =
                    {
                        VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                            .WithLocation(markupKey: 0)
                            .WithArguments("Where -> Count")
                    }
                },
                FixedState =
                {
                    Sources =
                    {
                        ("Test0.cs", fixedSource),
                        ("ConstructorCase.LinqFusion.g.cs", generatedSource)
                    }
                }
            };
            await test.RunAsync();
        }

        [TestMethod]
        public async Task LF0001_CodeFix_PropertyChain_WritesExtensionMethodToContainingNamespaceFile()
        {
            var source = @"
using System.Linq;

namespace PropertyCase
{
    public class Sample
    {
        public int PositiveCount => {|#0:new[] { 1, -1 }.Where(value => value > 0).Count()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

namespace PropertyCase
{
    public class Sample
    {
        public int PositiveCount => new[] { 1, -1 }.LinqFusion_Where_Count(value => value > 0);
    }
}
";
            var generatedSource = @"using System.Linq;

namespace PropertyCase
{
    public static class LinqFusionExtensions
    {
        public static int LinqFusion_Where_Count<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
        {
            int _count = 0;
            foreach (var _item in source)
            {
                if (predicate(_item))
                {
                    _count++;
                }
            }

            return _count;
        }
    }
}
";
            var test = new VerifyCS.Test
            {
                CodeFixTestBehaviors = CodeFixTestBehaviors.SkipFixAllCheck,
                TestState =
                {
                    Sources = { ("Test0.cs", source) },
                    ExpectedDiagnostics =
                    {
                        VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                            .WithLocation(markupKey: 0)
                            .WithArguments("Where -> Count")
                    }
                },
                FixedState =
                {
                    Sources =
                    {
                        ("Test0.cs", fixedSource),
                        ("PropertyCase.LinqFusion.g.cs", generatedSource)
                    }
                }
            };
            await test.RunAsync();
        }
    }
}
