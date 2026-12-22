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
    public class LF0001_LinqFusion_AggregateTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Aggregate()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().SumPositive(new[] { -1, 2, 3 });
        if (result == 5)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int SumPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Aggregate(0, (sum, value) => sum + value)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().SumPositive(new[] { -1, 2, 3 });
        if (result == 5)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int SumPositive(int[] values)
    {
        return values.LinqFusion_Where_Aggregate(value => value > 0, 0, (sum, value) => sum + value);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Aggregate");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TAccumulate LinqFusion_Where_Aggregate<TSource, TAccumulate>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate, TAccumulate seed, global::System.Func<TAccumulate, TSource, TAccumulate> func)
    {
        var _acc = seed;
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                _acc = func(_acc, _item);
            }
        }

        return _acc;
    }
}
";
            Assert.AreEqual(5, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Aggregate_Skip_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().SumPositive(new[] { 10, 2, 3 });
        if (result == 5)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int SumPositive(int[] values)
    {
        return {|#0:values.Skip(1).Where(value => value > 0).Aggregate(0, (sum, value) => sum + value)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().SumPositive(new[] { 10, 2, 3 });
        if (result == 5)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int SumPositive(int[] values)
    {
        return values.LinqFusion_Skip_Where_Aggregate(1, value => value > 0, 0, (sum, value) => sum + value);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> Where -> Aggregate");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TAccumulate LinqFusion_Skip_Where_Aggregate<TSource, TAccumulate>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count, global::System.Func<TSource, bool> predicate, TAccumulate seed, global::System.Func<TAccumulate, TSource, TAccumulate> func)
    {
        var _acc = seed;
        int _skip = count;
        foreach (var _item in source)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            if (predicate(_item))
            {
                _acc = func(_acc, _item);
            }
        }

        return _acc;
    }
}
";
            Assert.AreEqual(5, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
