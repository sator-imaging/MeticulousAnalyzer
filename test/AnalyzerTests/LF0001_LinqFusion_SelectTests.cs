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
    public class LF0001_LinqFusion_SelectTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Select()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().Double(new[] { 1, 2, 3 });
        if (!result.SequenceEqual(new[] { 2, 4, 6 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> Double(int[] values)
    {
        return {|#0:values.Select(value => value * 2).ToList()|};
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
        var result = new C().Double(new[] { 1, 2, 3 });
        if (!result.SequenceEqual(new[] { 2, 4, 6 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> Double(int[] values)
    {
        return values.LinqFusion_Select_ToList(value => value * 2);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Select -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TResult> LinqFusion_Select_ToList<TSource, TResult>(this IEnumerable<TSource> source, global::System.Func<TSource, TResult> selector)
    {
        List<TResult> _list = new List<TResult>();
        foreach (var _item in source)
        {
            var _proj = selector(_item);
            _list.Add(_proj);
        }

        return _list;
    }
}
";
            Assert.AreEqual(3, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Select_Skip_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().DoubleAfterFirst(new[] { 1, 2, 3 });
        if (!result.SequenceEqual(new[] { 4, 6 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> DoubleAfterFirst(int[] values)
    {
        return {|#0:values.Select(value => value * 2).Skip(1).ToList()|};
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
        var result = new C().DoubleAfterFirst(new[] { 1, 2, 3 });
        if (!result.SequenceEqual(new[] { 4, 6 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> DoubleAfterFirst(int[] values)
    {
        return values.LinqFusion_Select_Skip_ToList(value => value * 2, 1);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Select -> Skip -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TResult> LinqFusion_Select_Skip_ToList<TSource, TResult>(this IEnumerable<TSource> source, global::System.Func<TSource, TResult> selector, int count)
    {
        List<TResult> _list = new List<TResult>();
        int _skip = count;
        foreach (var _item in source)
        {
            var _proj = selector(_item);
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            _list.Add(_proj);
        }

        return _list;
    }
}
";
            Assert.AreEqual(2, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
