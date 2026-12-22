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
    public class LF0001_LinqFusion_DefaultIfEmptyTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_DefaultIfEmpty()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().WithFallback(new[] { -1 });
        if (!result.SequenceEqual(new[] { 1 }))
        {
            throw new System.Exception();
        }

        return result[0];
    }

    public List<int> WithFallback(int[] values)
    {
        return {|#0:values.Where(value => value > 0).DefaultIfEmpty(1).ToList()|};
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
        var result = new C().WithFallback(new[] { -1 });
        if (!result.SequenceEqual(new[] { 1 }))
        {
            throw new System.Exception();
        }

        return result[0];
    }

    public List<int> WithFallback(int[] values)
    {
        return values.LinqFusion_Where_DefaultIfEmpty_ToList(value => value > 0, 1);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> DefaultIfEmpty -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_Where_DefaultIfEmpty_ToList<TSource>(this IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate, TSource defaultValue)
    {
        List<TSource> _list = new List<TSource>();
        bool _hasAny = false;
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                _hasAny = true;
                _list.Add(_item);
            }
        }

        if (!_hasAny)
        {
            _list.Add(defaultValue);
        }

        return _list;
    }
}
";
            Assert.AreEqual(1, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_DefaultIfEmpty_Where_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().PositiveOrDefault(new[] { -1 });
        if (!result.SequenceEqual(new[] { 9 }))
        {
            throw new System.Exception();
        }

        return result[0];
    }

    public List<int> PositiveOrDefault(int[] values)
    {
        return {|#0:values.Where(value => value > 0).DefaultIfEmpty(9).ToList()|};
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
        var result = new C().PositiveOrDefault(new[] { -1 });
        if (!result.SequenceEqual(new[] { 9 }))
        {
            throw new System.Exception();
        }

        return result[0];
    }

    public List<int> PositiveOrDefault(int[] values)
    {
        return values.LinqFusion_Where_DefaultIfEmpty_ToList(value => value > 0, 9);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> DefaultIfEmpty -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_Where_DefaultIfEmpty_ToList<TSource>(this IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate, TSource defaultValue)
    {
        List<TSource> _list = new List<TSource>();
        bool _hasAny = false;
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                _hasAny = true;
                _list.Add(_item);
            }
        }

        if (!_hasAny)
        {
            _list.Add(defaultValue);
        }

        return _list;
    }
}
";
            Assert.AreEqual(9, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
