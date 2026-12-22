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
    public class LF0001_LinqFusion_WhereTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().Count(new[] { -1, 2, 101 });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int Count(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Where(value => value < 100).FirstOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().Count(new[] { -1, 2, 101 });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int Count(int[] values)
    {
        return values.LinqFusion_Where_Where_FirstOrDefault(value => value > 0, value => value < 100);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Where -> FirstOrDefault");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Where_Where_FirstOrDefault<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate, global::System.Func<TSource, bool> predicate1)
    {
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                if (predicate1(_item))
                {
                    return _item;
                }
            }
        }

        return default;
    }
}
";
            Assert.AreEqual(2, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Where_SkipWhile_TakeWhile()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().EvenValues(new[] { 1, 2, 3, 4, 8, 9 });
        if (!result.SequenceEqual(new[] { 2, 4 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> EvenValues(int[] values)
    {
        return {|#0:values.SkipWhile(value => value < 2).TakeWhile(value => value < 8).Where(value => value % 2 == 0).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().EvenValues(new[] { 1, 2, 3, 4, 8, 9 });
        if (!result.SequenceEqual(new[] { 2, 4 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> EvenValues(int[] values)
    {
        return values.LinqFusion_SkipWhile_TakeWhile_Where_ToList(value => value < 2, value => value < 8, value => value % 2 == 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("SkipWhile -> TakeWhile -> Where -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_SkipWhile_TakeWhile_Where_ToList<TSource>(this IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate, global::System.Func<TSource, bool> predicate1, global::System.Func<TSource, bool> predicate2)
    {
        List<TSource> _list = new List<TSource>();
        bool _skipping = true;
        foreach (var _item in source)
        {
            if (_skipping)
            {
                if (predicate(_item))
                {
                    continue;
                }

                _skipping = false;
            }

            if (!(predicate1(_item)))
            {
                break;
            }

            if (predicate2(_item))
            {
                _list.Add(_item);
            }
        }

        return _list;
    }
}
";
            Assert.AreEqual(2, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
