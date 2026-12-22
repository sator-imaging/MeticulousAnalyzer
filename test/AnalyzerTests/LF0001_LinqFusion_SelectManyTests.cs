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
    public class LF0001_LinqFusion_SelectManyTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_SelectMany()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().Flatten(new[] { new[] { 1, 2 }, new[] { 3 } });
        if (!result.SequenceEqual(new[] { 1, 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> Flatten(int[][] groups)
    {
        return {|#0:groups.SelectMany(group => group).ToList()|};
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
        var result = new C().Flatten(new[] { new[] { 1, 2 }, new[] { 3 } });
        if (!result.SequenceEqual(new[] { 1, 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> Flatten(int[][] groups)
    {
        return groups.LinqFusion_SelectMany_ToList(group => group);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("SelectMany -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TResult> LinqFusion_SelectMany_ToList<TSource, TResult>(this IEnumerable<TSource> source, global::System.Func<TSource, IEnumerable<TResult>> selector)
    {
        List<TResult> _list = new List<TResult>();
        foreach (var _item in source)
        {
            foreach (var _inner in selector(_item))
            {
                _list.Add(_inner);
            }
        }

        return _list;
    }
}
";
            Assert.AreEqual(3, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_SelectMany_Skip_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().SkipFirst(new[] { new[] { 1, 2 }, new[] { 3 } });
        if (!result.SequenceEqual(new[] { 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> SkipFirst(int[][] groups)
    {
        return {|#0:groups.SelectMany(group => group).Skip(1).ToList()|};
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
        var result = new C().SkipFirst(new[] { new[] { 1, 2 }, new[] { 3 } });
        if (!result.SequenceEqual(new[] { 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> SkipFirst(int[][] groups)
    {
        return groups.LinqFusion_SelectMany_Skip_ToList(group => group, 1);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("SelectMany -> Skip -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TResult> LinqFusion_SelectMany_Skip_ToList<TSource, TResult>(this IEnumerable<TSource> source, global::System.Func<TSource, IEnumerable<TResult>> selector, int count)
    {
        List<TResult> _list = new List<TResult>();
        int _skip = count;
        foreach (var _item in source)
        {
            foreach (var _inner in selector(_item))
            {
                if (_skip > 0)
                {
                    _skip--;
                }
                else
                {
                    _list.Add(_inner);
                }
            }
        }

        return _list;
    }
}
";
            Assert.AreEqual(2, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
