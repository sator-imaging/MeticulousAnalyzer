// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using SatorImaging.MeticulousAnalyzer.CodeFixes.Providers;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpCodeFixVerifier<LinqFusionAnalyzer, LinqFusionCodeFixProvider>;

    [TestClass]
    public class LF0001_LinqFusion_SkipWhileTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_SkipWhile()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().AfterTen(new[] { 1, 10, 11, 12 });
        if (!result.SequenceEqual(new[] { 10, 11, 12 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> AfterTen(int[] values)
    {
        return {|#0:values.SkipWhile(value => value < 10).ToList()|};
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
        var result = new C().AfterTen(new[] { 1, 10, 11, 12 });
        if (!result.SequenceEqual(new[] { 10, 11, 12 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> AfterTen(int[] values)
    {
        return values.LinqFusion_SkipWhile_ToList(value => value < 10);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("SkipWhile -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_SkipWhile_ToList<TSource>(this IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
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

            _list.Add(_item);
        }

        return _list;
    }
}
";
            Assert.AreEqual(3, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_SkipWhile_Take_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().SkipUntilThree(new[] { 1, 2, 3, 4, 5, 6, 7 });
        if (!result.SequenceEqual(new[] { 3, 4, 5, 6 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> SkipUntilThree(int[] values)
    {
        return {|#0:values.Take(6).SkipWhile(value => value < 3).ToList()|};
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
        var result = new C().SkipUntilThree(new[] { 1, 2, 3, 4, 5, 6, 7 });
        if (!result.SequenceEqual(new[] { 3, 4, 5, 6 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> SkipUntilThree(int[] values)
    {
        return values.LinqFusion_Take_SkipWhile_ToList(6, value => value < 3);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Take -> SkipWhile -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_Take_SkipWhile_ToList<TSource>(this IEnumerable<TSource> source, int count, global::System.Func<TSource, bool> predicate)
    {
        List<TSource> _list = new List<TSource>();
        int _take = count;
        bool _skipping = true;
        foreach (var _item in source)
        {
            if (_take <= 0)
            {
                break;
            }

            _take--;
            if (_skipping)
            {
                if (predicate(_item))
                {
                    continue;
                }

                _skipping = false;
            }

            _list.Add(_item);
        }

        return _list;
    }
}
";
            Assert.AreEqual(4, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
