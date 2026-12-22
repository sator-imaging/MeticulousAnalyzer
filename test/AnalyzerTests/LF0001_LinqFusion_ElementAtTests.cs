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
    public class LF0001_LinqFusion_ElementAtTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_ElementAt()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().AtFirstPositive(new[] { -1, 2, 3 });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int AtFirstPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).ElementAt(0)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().AtFirstPositive(new[] { -1, 2, 3 });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int AtFirstPositive(int[] values)
    {
        return values.LinqFusion_Where_ElementAt(value => value > 0, 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> ElementAt");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Where_ElementAt<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate, int index)
    {
        int _targetIndex = index;
        int _currentIndex = 0;
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                if (_currentIndex == _targetIndex)
                {
                    return _item;
                }

                _currentIndex++;
            }
        }

        throw new global::System.ArgumentOutOfRangeException(""index"");
    }
}
";
            Assert.AreEqual(2, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_ElementAt_Take_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().ValueAt(new[] { -1, 2, 3 });
        if (result != 3)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int ValueAt(int[] values)
    {
        return {|#0:values.Take(5).Where(value => value > 0).ElementAt(1)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().ValueAt(new[] { -1, 2, 3 });
        if (result != 3)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int ValueAt(int[] values)
    {
        return values.LinqFusion_Take_Where_ElementAt(5, value => value > 0, 1);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Take -> Where -> ElementAt");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Take_Where_ElementAt<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count, global::System.Func<TSource, bool> predicate, int index)
    {
        int _targetIndex = index;
        int _currentIndex = 0;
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
                if (_currentIndex == _targetIndex)
                {
                    return _item;
                }

                _currentIndex++;
            }
        }

        throw new global::System.ArgumentOutOfRangeException(""index"");
    }
}
";
            Assert.AreEqual(3, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
