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
    public class LF0001_LinqFusion_UnionTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Union()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().Combine(new[] { 1, 2, 2 }, new[] { 2, 3 });
        if (!result.SequenceEqual(new[] { 1, 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> Combine(int[] left, int[] right)
    {
        return {|#0:left.Union(right).ToList()|};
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
        var result = new C().Combine(new[] { 1, 2, 2 }, new[] { 2, 3 });
        if (!result.SequenceEqual(new[] { 1, 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> Combine(int[] left, int[] right)
    {
        return left.LinqFusion_Union_ToList(right);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Union -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_Union_ToList<TSource>(this IEnumerable<TSource> source, IEnumerable<TSource> second)
    {
        List<TSource> _list = new List<TSource>();
        var _seen = new HashSet<TSource>();
        foreach (var _item in source)
        {
            if (_seen.Add(_item))
            {
                _list.Add(_item);
            }
        }

        foreach (var _item1 in second)
        {
            if (_seen.Add(_item1))
            {
                _list.Add(_item1);
            }
        }

        return _list;
    }
}
";
            Assert.AreEqual(3, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Union_Where_Count()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().CountPositive(new[] { -1, 2, 2 }, new[] { 3, -4 });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int CountPositive(int[] left, int[] right)
    {
        return {|#0:left.Union(right).Where(value => value > 0).Count()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().CountPositive(new[] { -1, 2, 2 }, new[] { 3, -4 });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int CountPositive(int[] left, int[] right)
    {
        return left.LinqFusion_Union_Where_Count(right, value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Union -> Where -> Count");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static int LinqFusion_Union_Where_Count<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Collections.Generic.IEnumerable<TSource> second, global::System.Func<TSource, bool> predicate)
    {
        int _count = 0;
        var _seen = new global::System.Collections.Generic.HashSet<TSource>();
        foreach (var _item in source)
        {
            if (_seen.Add(_item))
            {
                if (predicate(_item))
                {
                    _count++;
                }
            }
        }

        foreach (var _item1 in second)
        {
            if (_seen.Add(_item1))
            {
                if (predicate(_item1))
                {
                    _count++;
                }
            }
        }

        return _count;
    }
}
";
            Assert.AreEqual(2, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
