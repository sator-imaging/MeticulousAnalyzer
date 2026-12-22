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
    public class LF0001_LinqFusion_SkipTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Skip()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().AfterTwo(new[] { 1, 2, 3, 4 });
        if (!result.SequenceEqual(new[] { 3, 4 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> AfterTwo(int[] values)
    {
        return {|#0:values.Skip(2).ToList()|};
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
        var result = new C().AfterTwo(new[] { 1, 2, 3, 4 });
        if (!result.SequenceEqual(new[] { 3, 4 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> AfterTwo(int[] values)
    {
        return values.LinqFusion_Skip_ToList(2);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_Skip_ToList<TSource>(this IEnumerable<TSource> source, int count)
    {
        List<TSource> _list = new List<TSource>();
        int _skip = count;
        foreach (var _item in source)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            _list.Add(_item);
        }

        return _list;
    }
}
";
            Assert.AreEqual(2, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Skip_Take_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().SkipMiddle(new[] { 1, 2, 3, 4, 5, 6, 7 });
        if (!result.SequenceEqual(new[] { 3, 4, 5, 6 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> SkipMiddle(int[] values)
    {
        return {|#0:values.Take(6).Skip(2).ToList()|};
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
        var result = new C().SkipMiddle(new[] { 1, 2, 3, 4, 5, 6, 7 });
        if (!result.SequenceEqual(new[] { 3, 4, 5, 6 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> SkipMiddle(int[] values)
    {
        return values.LinqFusion_Take_Skip_ToList(6, 2);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Take -> Skip -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_Take_Skip_ToList<TSource>(this IEnumerable<TSource> source, int count, int count1)
    {
        List<TSource> _list = new List<TSource>();
        int _take = count;
        int _skip = count1;
        foreach (var _item in source)
        {
            if (_take <= 0)
            {
                break;
            }

            _take--;
            if (_skip > 0)
            {
                _skip--;
                continue;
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
