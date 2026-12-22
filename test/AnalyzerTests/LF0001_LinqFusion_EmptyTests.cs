// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using SatorImaging.MeticulousAnalyzer.CodeFixes.Providers;
using System.Threading.Tasks;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpCodeFixVerifier<LinqFusionAnalyzer, LinqFusionCodeFixProvider>;

    [TestClass]
    public class LF0001_LinqFusion_EmptyTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Empty()
        {
            var source = @"
using System.Linq;

public class C
{
    public int FirstOrDefault()
    {
        return {|#0:Enumerable.Empty<int>().Where(value => value > 0).FirstOrDefault()|};
    }

    public static int Run()
    {
        var result = new C().FirstOrDefault();
        return result == 0 ? result : throw new System.Exception();
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int FirstOrDefault()
    {
        return global::System.Linq.Enumerable.Empty<int>().LinqFusion_Empty_Where_FirstOrDefault(value => value > 0);
    }

    public static int Run()
    {
        var result = new C().FirstOrDefault();
        return result == 0 ? result : throw new System.Exception();
    }
}
";
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Empty_Where_FirstOrDefault<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
    {
        return default;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Empty -> Where -> FirstOrDefault");
            Assert.AreEqual(0, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(
                source,
                fixedSource,
                "LinqFusion.g.cs",
                generatedSource,
                expected,
                "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Empty_Select_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> EmptyValues()
    {
        return {|#0:Enumerable.Empty<int>().Select(value => value + 1).ToList()|};
    }

    public static int Run()
    {
        var result = new C().EmptyValues();
        if (!result.SequenceEqual(new int[] { }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> EmptyValues()
    {
        return global::System.Linq.Enumerable.Empty<int>().LinqFusion_Empty_Select_ToList(value => value + 1);
    }

    public static int Run()
    {
        var result = new C().EmptyValues();
        if (!result.SequenceEqual(new int[] { }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }
}
";
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TResult> LinqFusion_Empty_Select_ToList<TSource, TResult>(this IEnumerable<TSource> source, global::System.Func<TSource, TResult> selector)
    {
        List<TResult> _list = new List<TResult>();
        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Empty -> Select -> ToList");
            Assert.AreEqual(0, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(
                source,
                fixedSource,
                "LinqFusion.g.cs",
                generatedSource,
                expected,
                "C"));
        }
    }
}
