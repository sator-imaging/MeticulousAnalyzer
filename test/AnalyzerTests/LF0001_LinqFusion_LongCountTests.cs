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
    public class LF0001_LinqFusion_LongCountTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_LongCount()
        {
            var source = @"
using System.Linq;

public class C
{
    public static long Run()
    {
        var result = new C().CountPositive(new[] { -1, 2, 3 });
        if (result != 2L)
        {
            throw new System.Exception();
        }

        return result;
    }

    public long CountPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).LongCount()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static long Run()
    {
        var result = new C().CountPositive(new[] { -1, 2, 3 });
        if (result != 2L)
        {
            throw new System.Exception();
        }

        return result;
    }

    public long CountPositive(int[] values)
    {
        return values.LinqFusion_Where_LongCount(value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> LongCount");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static long LinqFusion_Where_LongCount<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
    {
        long _count = 0L;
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
";
            Assert.AreEqual(2L, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_LongCount_Skip_Take()
        {
            var source = @"
using System.Linq;

public class C
{
    public static long Run()
    {
        var result = new C().CountMiddle(new[] { 1, 2, 3, 4, 5, 6 });
        if (result != 4L)
        {
            throw new System.Exception();
        }

        return result;
    }

    public long CountMiddle(int[] values)
    {
        return {|#0:values.Skip(1).Take(4).LongCount()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static long Run()
    {
        var result = new C().CountMiddle(new[] { 1, 2, 3, 4, 5, 6 });
        if (result != 4L)
        {
            throw new System.Exception();
        }

        return result;
    }

    public long CountMiddle(int[] values)
    {
        return values.LinqFusion_Skip_Take_LongCount(1, 4);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> Take -> LongCount");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static long LinqFusion_Skip_Take_LongCount<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count, int count1)
    {
        long _count = 0L;
        int _skip = count;
        int _take = count1;
        foreach (var _item in source)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            if (_take <= 0)
            {
                break;
            }

            _take--;
            _count++;
        }

        return _count;
    }
}
";
            Assert.AreEqual(4L, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
