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
    public class LF0001_LinqFusion_TakeWhileTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_TakeWhile()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().BeforeTen(new[] { 1, 5, 10, 11 });
        if (!result.SequenceEqual(new[] { 1, 5 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> BeforeTen(int[] values)
    {
        return {|#0:values.TakeWhile(value => value < 10).ToList()|};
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
        var result = new C().BeforeTen(new[] { 1, 5, 10, 11 });
        if (!result.SequenceEqual(new[] { 1, 5 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> BeforeTen(int[] values)
    {
        return values.LinqFusion_TakeWhile_ToList(value => value < 10);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("TakeWhile -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_TakeWhile_ToList<TSource>(this IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
    {
        List<TSource> _list = new List<TSource>();
        foreach (var _item in source)
        {
            if (!(predicate(_item)))
            {
                break;
            }

            _list.Add(_item);
        }

        return _list;
    }
}
";
            Assert.AreEqual(2, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_TakeWhile_Skip_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().TakeUntilLimit(new[] { 0, 1, 5, 6 });
        if (!result.SequenceEqual(new[] { 1 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> TakeUntilLimit(int[] values)
    {
        return {|#0:values.Skip(1).TakeWhile(value => value < 5).ToList()|};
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
        var result = new C().TakeUntilLimit(new[] { 0, 1, 5, 6 });
        if (!result.SequenceEqual(new[] { 1 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> TakeUntilLimit(int[] values)
    {
        return values.LinqFusion_Skip_TakeWhile_ToList(1, value => value < 5);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> TakeWhile -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_Skip_TakeWhile_ToList<TSource>(this IEnumerable<TSource> source, int count, global::System.Func<TSource, bool> predicate)
    {
        List<TSource> _list = new List<TSource>();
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

            _list.Add(_item);
        }

        return _list;
    }
}
";
            Assert.AreEqual(1, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
