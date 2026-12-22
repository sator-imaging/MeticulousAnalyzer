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
    public class LF0001_LinqFusion_SingleOrDefaultTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_SingleOrDefault()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindFive(new[] { 5, 1 });
        if (result != 5)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int FindFive(int[] values)
    {
        return {|#0:values.Where(value => value == 5).SingleOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindFive(new[] { 5, 1 });
        if (result != 5)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int FindFive(int[] values)
    {
        return values.LinqFusion_Where_SingleOrDefault(value => value == 5);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> SingleOrDefault");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Where_SingleOrDefault<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
    {
        TSource _result1 = default;
        bool _found = false;
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                if (_found)
                {
                    throw new global::System.InvalidOperationException(""Sequence contains more than one matching element"");
                }

                _result1 = _item;
                _found = true;
            }
        }

        return _result1;
    }
}
";
            Assert.AreEqual(5, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_SingleOrDefault_Take_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindSinglePositive(new[] { 10, -1, -3 });
        if (result != 10)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int FindSinglePositive(int[] values)
    {
        return {|#0:values.Take(5).Where(value => value > 0).SingleOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindSinglePositive(new[] { 10, -1, -3 });
        if (result != 10)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int FindSinglePositive(int[] values)
    {
        return values.LinqFusion_Take_Where_SingleOrDefault(5, value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Take -> Where -> SingleOrDefault");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Take_Where_SingleOrDefault<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count, global::System.Func<TSource, bool> predicate)
    {
        TSource _result1 = default;
        bool _found = false;
        int _take = count;
        foreach (var _item in source)
        {
            if (_take <= 0)
            {
                break;
            }

            _take--;
            if (predicate(_item))
            {
                if (_found)
                {
                    throw new global::System.InvalidOperationException(""Sequence contains more than one matching element"");
                }

                _result1 = _item;
                _found = true;
            }
        }

        return _result1;
    }
}
";
            Assert.AreEqual(10, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
