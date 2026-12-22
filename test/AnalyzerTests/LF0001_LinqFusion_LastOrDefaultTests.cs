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
    public class LF0001_LinqFusion_LastOrDefaultTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_LastOrDefault()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().LastPositive(new[] { -1, 2, 3 });
        if (result != 3)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int LastPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).LastOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().LastPositive(new[] { -1, 2, 3 });
        if (result != 3)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int LastPositive(int[] values)
    {
        return values.LinqFusion_Where_LastOrDefault(value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> LastOrDefault");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Where_LastOrDefault<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
    {
        TSource _result1 = default;
        bool _found = false;
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                _result1 = _item;
                _found = true;
            }
        }

        return _result1;
    }
}
";
            Assert.AreEqual(3, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_LastOrDefault_Skip_TakeWhile()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindLastBeforeLimit(new[] { 10, 2, 3, 10, 5 });
        if (result != 3)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int FindLastBeforeLimit(int[] values)
    {
        return {|#0:values.Skip(1).TakeWhile(value => value < 10).LastOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindLastBeforeLimit(new[] { 10, 2, 3, 10, 5 });
        if (result != 3)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int FindLastBeforeLimit(int[] values)
    {
        return values.LinqFusion_Skip_TakeWhile_LastOrDefault(1, value => value < 10);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> TakeWhile -> LastOrDefault");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Skip_TakeWhile_LastOrDefault<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count, global::System.Func<TSource, bool> predicate)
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

            if (!(predicate(_item)))
            {
                break;
            }

            _result1 = _item;
            _found = true;
        }

        return _result1;
    }
}
";
            Assert.AreEqual(3, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
