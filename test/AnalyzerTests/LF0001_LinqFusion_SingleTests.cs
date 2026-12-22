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
    public class LF0001_LinqFusion_SingleTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Single()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindFive(new[] { 5, 1 });
        if (result == 5)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int FindFive(int[] values)
    {
        return {|#0:values.Where(value => value == 5).Single()|};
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
        if (result == 5)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int FindFive(int[] values)
    {
        return values.LinqFusion_Where_Single(value => value == 5);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Single");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Where_Single<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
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

        if (!_found)
        {
            throw new global::System.InvalidOperationException(""Sequence contains no matching element"");
        }

        return _result1;
    }
}
";
            Assert.AreEqual(5, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Single_Skip_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindSinglePositive(new[] { -1, 0, 7 });
        if (result == 7)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int FindSinglePositive(int[] values)
    {
        return {|#0:values.Skip(1).Where(value => value > 0).Single()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindSinglePositive(new[] { -1, 0, 7 });
        if (result == 7)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int FindSinglePositive(int[] values)
    {
        return values.LinqFusion_Skip_Where_Single(1, value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> Where -> Single");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Skip_Where_Single<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count, global::System.Func<TSource, bool> predicate)
    {
        TSource _result1 = default;
        bool _found = false;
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
                if (_found)
                {
                    throw new global::System.InvalidOperationException(""Sequence contains more than one matching element"");
                }

                _result1 = _item;
                _found = true;
            }
        }

        if (!_found)
        {
            throw new global::System.InvalidOperationException(""Sequence contains no matching element"");
        }

        return _result1;
    }
}
";
            Assert.AreEqual(7, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
