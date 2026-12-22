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
    public class LF0001_LinqFusion_AnyTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Any()
        {
            var source = @"
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().Exists(new[] { -1, 2 });
        if (result != true)
        {
            throw new System.Exception();
        }

        return result;
    }

    public bool Exists(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Any()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().Exists(new[] { -1, 2 });
        if (result != true)
        {
            throw new System.Exception();
        }

        return result;
    }

    public bool Exists(int[] values)
    {
        return values.LinqFusion_Where_Any(value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Any");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static bool LinqFusion_Where_Any<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
    {
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                return true;
            }
        }

        return false;
    }
}
";
            Assert.AreEqual(true, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Any_Skip_TakeWhile()
        {
            var source = @"
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().ExistsBeforeLimit(new[] { 0, 5, 12 });
        if (result != true)
        {
            throw new System.Exception();
        }

        return result;
    }

    public bool ExistsBeforeLimit(int[] values)
    {
        return {|#0:values.Skip(1).TakeWhile(value => value < 10).Any()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().ExistsBeforeLimit(new[] { 0, 5, 12 });
        if (result != true)
        {
            throw new System.Exception();
        }

        return result;
    }

    public bool ExistsBeforeLimit(int[] values)
    {
        return values.LinqFusion_Skip_TakeWhile_Any(1, value => value < 10);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> TakeWhile -> Any");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static bool LinqFusion_Skip_TakeWhile_Any<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count, global::System.Func<TSource, bool> predicate)
    {
        int _skip = count;
        foreach (var _item in source)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            if (!(predicate(_item)))
            {
                break;
            }

            return true;
        }

        return false;
    }
}
";
            Assert.AreEqual(true, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
