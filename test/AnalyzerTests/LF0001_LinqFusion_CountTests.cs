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
    public class LF0001_LinqFusion_CountTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Count()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().CountPositive(new[] { -1, 2, 3 });
        if (result == 2)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int CountPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Count()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().CountPositive(new[] { -1, 2, 3 });
        if (result == 2)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int CountPositive(int[] values)
    {
        return values.LinqFusion_Where_Count(value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Count");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static int LinqFusion_Where_Count<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
    {
        int _count = 0;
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
            Assert.AreEqual(2, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Count_Take_Skip()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().CountMiddle(new[] { 1, 2, 3, 4, 5, 6 });
        if (result == 4)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int CountMiddle(int[] values)
    {
        return {|#0:values.Take(5).Skip(1).Count()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().CountMiddle(new[] { 1, 2, 3, 4, 5, 6 });
        if (result == 4)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int CountMiddle(int[] values)
    {
        return values.LinqFusion_Take_Skip_Count(5, 1);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Take -> Skip -> Count");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static int LinqFusion_Take_Skip_Count<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count, int count1)
    {
        int _count = 0;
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

            _count++;
        }

        return _count;
    }
}
";
            Assert.AreEqual(4, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
