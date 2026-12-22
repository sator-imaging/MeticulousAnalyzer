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
    public class LF0001_LinqFusion_LastTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Last()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().LastPositive(new[] { -1, 2, 3 });
        if (result == 3)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int LastPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Last()|};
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
        if (result == 3)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int LastPositive(int[] values)
    {
        return values.LinqFusion_Where_Last(value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Last");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Where_Last<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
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

        if (!_found)
        {
            throw new global::System.InvalidOperationException(""Sequence contains no matching element"");
        }

        return _result1;
    }
}
";
            Assert.AreEqual(3, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Last_OfType_Take()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindLast(new object[] { 1, 2, 3, 4 });
        if (result == 3)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int FindLast(object[] values)
    {
        return {|#0:values.OfType<int>().Take(3).Last()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindLast(new object[] { 1, 2, 3, 4 });
        if (result == 3)
        {
            return result;
        }

        throw new System.Exception();
    }

    public int FindLast(object[] values)
    {
        return values.LinqFusion_OfType_Take_Last<object, int>(3);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("OfType -> Take -> Last");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TResult LinqFusion_OfType_Take_Last<TSource, TResult>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count)
    {
        TResult _result1 = default;
        bool _found = false;
        int _take = count;
        foreach (var _item in source)
        {
            if (_item is TResult _typed)
            {
                if (_take <= 0)
                {
                    break;
                }

                _take--;
                _result1 = _typed;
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
            Assert.AreEqual(3, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
