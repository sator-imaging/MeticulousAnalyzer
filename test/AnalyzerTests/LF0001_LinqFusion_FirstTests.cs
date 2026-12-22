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
    public class LF0001_LinqFusion_FirstTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_First()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().Find(new[] { -1, 2, 3 });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int Find(int[] values)
    {
        return {|#0:values.Where(value => value > 0).First()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().Find(new[] { -1, 2, 3 });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int Find(int[] values)
    {
        return values.LinqFusion_Where_First(value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> First");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Where_First<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
    {
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                return _item;
            }
        }

        throw new global::System.InvalidOperationException(""Sequence contains no matching element"");
    }
}
";
            Assert.AreEqual(2, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_First_Take_Select()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FirstDouble(new[] { 2, 3, 4 });
        if (result != 4)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int FirstDouble(int[] values)
    {
        return {|#0:values.Take(5).Select(value => value * 2).First()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FirstDouble(new[] { 2, 3, 4 });
        if (result != 4)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int FirstDouble(int[] values)
    {
        return values.LinqFusion_Take_Select_First(5, value => value * 2);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Take -> Select -> First");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TResult LinqFusion_Take_Select_First<TSource, TResult>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count, global::System.Func<TSource, TResult> selector)
    {
        int _take = count;
        foreach (var _item in source)
        {
            if (_take <= 0)
            {
                break;
            }

            _take--;
            var _proj = selector(_item);
            return _proj;
        }

        throw new global::System.InvalidOperationException(""Sequence contains no matching element"");
    }
}
";
            Assert.AreEqual(4, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
