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
    public class LF0001_LinqFusion_AllTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_All()
        {
            var source = @"
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().AllBelowLimit(new[] { -1, 2, 101 });
        if (result == false)
        {
            return result;
        }

        throw new System.Exception();
    }

    public bool AllBelowLimit(int[] values)
    {
        return {|#0:values.Where(value => value > 0).All(value => value < 100)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().AllBelowLimit(new[] { -1, 2, 101 });
        if (result == false)
        {
            return result;
        }

        throw new System.Exception();
    }

    public bool AllBelowLimit(int[] values)
    {
        return values.LinqFusion_Where_All(value => value > 0, value => value < 100);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> All");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static bool LinqFusion_Where_All<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate, global::System.Func<TSource, bool> predicate1)
    {
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                if (!(predicate1(_item)))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
";
            Assert.AreEqual(false, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_All_Take_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().AllSmallPositive(new[] { -1, 2, 3, 10, 1 });
        if (result == false)
        {
            return result;
        }

        throw new System.Exception();
    }

    public bool AllSmallPositive(int[] values)
    {
        return {|#0:values.Take(4).Where(value => value > 0).All(value => value < 10)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().AllSmallPositive(new[] { -1, 2, 3, 10, 1 });
        if (result == false)
        {
            return result;
        }

        throw new System.Exception();
    }

    public bool AllSmallPositive(int[] values)
    {
        return values.LinqFusion_Take_Where_All(4, value => value > 0, value => value < 10);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Take -> Where -> All");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static bool LinqFusion_Take_Where_All<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count, global::System.Func<TSource, bool> predicate, global::System.Func<TSource, bool> predicate1)
    {
        int _take = count;
        foreach (var _item in source)
        {
            if (_take <= 0)
            {
                break;
            }

            _take--;
            if (predicate(_item))
            {
                if (!(predicate1(_item)))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
";
            Assert.AreEqual(false, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
