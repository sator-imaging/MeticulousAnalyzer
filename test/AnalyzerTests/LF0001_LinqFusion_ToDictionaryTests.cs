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
    public class LF0001_LinqFusion_ToDictionaryTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_ToDictionary()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().PositiveByValue(new[] { -1, 2, 3 });
        var expected = new Dictionary<int, int>
        {
            { 2, 2 },
            { 3, 3 }
        };
        if (result.OrderBy(pair => pair.Key).SequenceEqual(expected.OrderBy(pair => pair.Key)))
        {
            return result.Count;
        }

        throw new System.Exception();
    }

    public Dictionary<int, int> PositiveByValue(int[] values)
    {
        return {|#0:values.Where(value => value > 0).ToDictionary(value => value)|};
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
        var result = new C().PositiveByValue(new[] { -1, 2, 3 });
        var expected = new Dictionary<int, int>
        {
            { 2, 2 },
            { 3, 3 }
        };
        if (result.OrderBy(pair => pair.Key).SequenceEqual(expected.OrderBy(pair => pair.Key)))
        {
            return result.Count;
        }

        throw new System.Exception();
    }

    public Dictionary<int, int> PositiveByValue(int[] values)
    {
        return values.LinqFusion_Where_ToDictionary(value => value > 0, value => value);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> ToDictionary");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static Dictionary<TKey, TSource> LinqFusion_Where_ToDictionary<TSource, TKey>(this IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate, global::System.Func<TSource, TKey> keySelector)
    {
        Dictionary<TKey, TSource> _dict = new Dictionary<TKey, TSource>();
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                _dict.Add(keySelector(_item), _item);
            }
        }

        return _dict;
    }
}
";
            Assert.AreEqual(2, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_ToDictionary_Skip_Where()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().MapPositive(new[] { -1, 2, 3 });
        var expected = new Dictionary<int, int>
        {
            { 2, 2 },
            { 3, 3 }
        };
        if (result.OrderBy(pair => pair.Key).SequenceEqual(expected.OrderBy(pair => pair.Key)))
        {
            return result.Count;
        }

        throw new System.Exception();
    }

    public Dictionary<int, int> MapPositive(int[] values)
    {
        return {|#0:values.Skip(1).Where(value => value > 0).ToDictionary(value => value)|};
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
        var result = new C().MapPositive(new[] { -1, 2, 3 });
        var expected = new Dictionary<int, int>
        {
            { 2, 2 },
            { 3, 3 }
        };
        if (result.OrderBy(pair => pair.Key).SequenceEqual(expected.OrderBy(pair => pair.Key)))
        {
            return result.Count;
        }

        throw new System.Exception();
    }

    public Dictionary<int, int> MapPositive(int[] values)
    {
        return values.LinqFusion_Skip_Where_ToDictionary(1, value => value > 0, value => value);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> Where -> ToDictionary");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static Dictionary<TKey, TSource> LinqFusion_Skip_Where_ToDictionary<TSource, TKey>(this IEnumerable<TSource> source, int count, global::System.Func<TSource, bool> predicate, global::System.Func<TSource, TKey> keySelector)
    {
        Dictionary<TKey, TSource> _dict = new Dictionary<TKey, TSource>();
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
                _dict.Add(keySelector(_item), _item);
            }
        }

        return _dict;
    }
}
";
            Assert.AreEqual(2, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
