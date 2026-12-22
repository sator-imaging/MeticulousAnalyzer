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
    public class LF0001_LinqFusion_TakeTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Take()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FirstThree(new[] { -1, 2, 3, 4 });
        if (!result.SequenceEqual(new[] { 2, 3, 4 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> FirstThree(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Take(3).ToList()|};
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
        var result = new C().FirstThree(new[] { -1, 2, 3, 4 });
        if (!result.SequenceEqual(new[] { 2, 3, 4 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> FirstThree(int[] values)
    {
        return values.LinqFusion_Where_Take_ToList(value => value > 0, 3);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Take -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_Where_Take_ToList<TSource>(this IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate, int count)
    {
        List<TSource> _list = new List<TSource>();
        int _take = count;
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                if (_take <= 0)
                {
                    break;
                }

                _take--;
                _list.Add(_item);
            }
        }

        return _list;
    }
}
";
            Assert.AreEqual(3, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Take_Skip_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().TakeAfterFirst(new[] { 1, 2, 3, 4, 5 });
        if (!result.SequenceEqual(new[] { 2, 3, 4 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> TakeAfterFirst(int[] values)
    {
        return {|#0:values.Skip(1).Take(3).ToList()|};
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
        var result = new C().TakeAfterFirst(new[] { 1, 2, 3, 4, 5 });
        if (!result.SequenceEqual(new[] { 2, 3, 4 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> TakeAfterFirst(int[] values)
    {
        return values.LinqFusion_Skip_Take_ToList(1, 3);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> Take -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TSource> LinqFusion_Skip_Take_ToList<TSource>(this IEnumerable<TSource> source, int count, int count1)
    {
        List<TSource> _list = new List<TSource>();
        int _skip = count;
        int _take = count1;
        foreach (var _item in source)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            if (_take <= 0)
            {
                break;
            }

            _take--;
            _list.Add(_item);
        }

        return _list;
    }
}
";
            Assert.AreEqual(3, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
