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
    public class LF0001_LinqFusion_ToListTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().Positive(new[] { -1, 2, 3 });
        if (!result.SequenceEqual(new[] { 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> Positive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).ToList()|};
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
        var result = new C().Positive(new[] { -1, 2, 3 });
        if (!result.SequenceEqual(new[] { 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> Positive(int[] values)
    {
        return values.LinqFusion_Where_ToList(value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_Where_ToList<TSource>(this IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
    {
        List<TSource> _list = new List<TSource>();
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                _list.Add(_item);
            }
        }

        return _list;
    }
}
";
            Assert.AreEqual(2, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_ToList_OfType_Where()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().PositiveValues(new object[] { ""x"", -1, 2, 3 });
        if (!result.SequenceEqual(new[] { 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> PositiveValues(object[] values)
    {
        return {|#0:values.OfType<int>().Where(value => value > 0).ToList()|};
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
        var result = new C().PositiveValues(new object[] { ""x"", -1, 2, 3 });
        if (!result.SequenceEqual(new[] { 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> PositiveValues(object[] values)
    {
        return values.LinqFusion_OfType_Where_ToList<object, int>(value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("OfType -> Where -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TResult> LinqFusion_OfType_Where_ToList<TSource, TResult>(this IEnumerable<TSource> source, global::System.Func<TResult, bool> predicate)
    {
        List<TResult> _list = new List<TResult>();
        foreach (var _item in source)
        {
            if (_item is TResult _typed)
            {
                if (predicate(_typed))
                {
                    _list.Add(_typed);
                }
            }
        }

        return _list;
    }
}
";
            Assert.AreEqual(2, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
