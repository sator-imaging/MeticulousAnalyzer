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
    public class LF0001_LinqFusion_ToLookupTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_ToLookup()
        {
            var source = @"
using System.Linq;
using System.Collections.Generic;

public class C
{
    public static int Run()
    {
        var result = new C().BuildLookup(new[] { -1, 1, 2 });
        if (result.Count == 2
            && result.OrderBy(group => group.Key).Select(group => group.Key).SequenceEqual(new[] { 1, 2 })
            && result[1].SequenceEqual(new[] { 1 })
            && result[2].SequenceEqual(new[] { 2 }))
        {
            return result.Count;
        }

        throw new System.Exception();
    }

    public ILookup<int, int> BuildLookup(int[] values)
    {
        return {|#0:values.Where(value => value > 0).ToLookup(value => value)|};
    }
}

public class LookupWrapper<TKey, TValue> : ILookup<TKey, TValue>
{
    private readonly Dictionary<TKey, List<TValue>> values;

    public LookupWrapper(Dictionary<TKey, List<TValue>> values)
    {
        this.values = values;
    }

    public int Count => values.Count;

    public IEnumerable<TValue> this[TKey key] => values.TryGetValue(key, out List<TValue> result)
        ? result
        : Enumerable.Empty<TValue>();

    public bool Contains(TKey key) => values.ContainsKey(key);

    public IEnumerator<IGrouping<TKey, TValue>> GetEnumerator()
        => values.Select(pair => (IGrouping<TKey, TValue>)new LookupGrouping<TKey, TValue>(pair.Key, pair.Value)).GetEnumerator();

    global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class LookupGrouping<TGroupKey, TElement> : IGrouping<TGroupKey, TElement>
    {
        private readonly IEnumerable<TElement> elements;

        public LookupGrouping(TGroupKey key, IEnumerable<TElement> elements)
        {
            Key = key;
            this.elements = elements;
        }

        public TGroupKey Key { get; }

        public IEnumerator<TElement> GetEnumerator() => elements.GetEnumerator();

        global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
";
            var fixedSource = @"
using System.Linq;
using System.Collections.Generic;

public class C
{
    public static int Run()
    {
        var result = new C().BuildLookup(new[] { -1, 1, 2 });
        if (result.Count == 2
            && result.OrderBy(group => group.Key).Select(group => group.Key).SequenceEqual(new[] { 1, 2 })
            && result[1].SequenceEqual(new[] { 1 })
            && result[2].SequenceEqual(new[] { 2 }))
        {
            return result.Count;
        }

        throw new System.Exception();
    }

    public ILookup<int, int> BuildLookup(int[] values)
    {
        return values.LinqFusion_Where_ToLookup(value => value > 0, value => value);
    }
}

public class LookupWrapper<TKey, TValue> : ILookup<TKey, TValue>
{
    private readonly Dictionary<TKey, List<TValue>> values;

    public LookupWrapper(Dictionary<TKey, List<TValue>> values)
    {
        this.values = values;
    }

    public int Count => values.Count;

    public IEnumerable<TValue> this[TKey key] => values.TryGetValue(key, out List<TValue> result)
        ? result
        : Enumerable.Empty<TValue>();

    public bool Contains(TKey key) => values.ContainsKey(key);

    public IEnumerator<IGrouping<TKey, TValue>> GetEnumerator()
        => values.Select(pair => (IGrouping<TKey, TValue>)new LookupGrouping<TKey, TValue>(pair.Key, pair.Value)).GetEnumerator();

    global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class LookupGrouping<TGroupKey, TElement> : IGrouping<TGroupKey, TElement>
    {
        private readonly IEnumerable<TElement> elements;

        public LookupGrouping(TGroupKey key, IEnumerable<TElement> elements)
        {
            Key = key;
            this.elements = elements;
        }

        public TGroupKey Key { get; }

        public IEnumerator<TElement> GetEnumerator() => elements.GetEnumerator();

        global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
";
            var generatedSource = @"using System.Linq;
using System.Collections.Generic;

public static class LinqFusionExtensions
{
    public static ILookup<TKey, TSource> LinqFusion_Where_ToLookup<TSource, TKey>(this IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate, global::System.Func<TSource, TKey> keySelector)
    {
        Dictionary<TKey, List<TSource>> _dict = new Dictionary<TKey, List<TSource>>();
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                var _key = keySelector(_item);
                if (!_dict.TryGetValue(_key, out var _bucket))
                {
                    _bucket = new List<TSource>();
                    _dict[_key] = _bucket;
                }

                _bucket.Add(_item);
            }
        }

        return new LookupWrapper<TKey, TSource>(_dict);
    }
}
";
            Assert.AreEqual(2, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(
                source,
                fixedSource,
                "LinqFusion.g.cs",
                generatedSource,
                VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                    .WithLocation(markupKey: 0)
                    .WithArguments("Where -> ToLookup"),
                "C",
                "LookupWrapper"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_ToLookup_Skip_Select()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().BuildLookup(new[] { 1, 2, 3, 4 });
        if (result.Count == 2
            && result.OrderBy(group => group.Key).Select(group => group.Key).SequenceEqual(new[] { 0, 1 })
            && result[0].SequenceEqual(new[] { 0, 0 })
            && result[1].SequenceEqual(new[] { 1 }))
        {
            return result.Count;
        }

        throw new System.Exception();
    }

    public ILookup<int, int> BuildLookup(int[] values)
    {
        return {|#0:values.Skip(1).Select(value => value % 2).ToLookup(value => value)|};
    }
}

public class LookupWrapper<TKey, TValue> : ILookup<TKey, TValue>
{
    private readonly Dictionary<TKey, List<TValue>> values;

    public LookupWrapper(Dictionary<TKey, List<TValue>> values)
    {
        this.values = values;
    }

    public int Count => values.Count;

    public IEnumerable<TValue> this[TKey key] => values.TryGetValue(key, out List<TValue> result)
        ? result
        : Enumerable.Empty<TValue>();

    public bool Contains(TKey key) => values.ContainsKey(key);

    public IEnumerator<IGrouping<TKey, TValue>> GetEnumerator()
        => values.Select(pair => (IGrouping<TKey, TValue>)new LookupGrouping<TKey, TValue>(pair.Key, pair.Value)).GetEnumerator();

    global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class LookupGrouping<TGroupKey, TElement> : IGrouping<TGroupKey, TElement>
    {
        private readonly IEnumerable<TElement> elements;

        public LookupGrouping(TGroupKey key, IEnumerable<TElement> elements)
        {
            Key = key;
            this.elements = elements;
        }

        public TGroupKey Key { get; }

        public IEnumerator<TElement> GetEnumerator() => elements.GetEnumerator();

        global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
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
        var result = new C().BuildLookup(new[] { 1, 2, 3, 4 });
        if (result.Count == 2
            && result.OrderBy(group => group.Key).Select(group => group.Key).SequenceEqual(new[] { 0, 1 })
            && result[0].SequenceEqual(new[] { 0, 0 })
            && result[1].SequenceEqual(new[] { 1 }))
        {
            return result.Count;
        }

        throw new System.Exception();
    }

    public ILookup<int, int> BuildLookup(int[] values)
    {
        return values.LinqFusion_Skip_Select_ToLookup(1, value => value % 2, value => value);
    }
}

public class LookupWrapper<TKey, TValue> : ILookup<TKey, TValue>
{
    private readonly Dictionary<TKey, List<TValue>> values;

    public LookupWrapper(Dictionary<TKey, List<TValue>> values)
    {
        this.values = values;
    }

    public int Count => values.Count;

    public IEnumerable<TValue> this[TKey key] => values.TryGetValue(key, out List<TValue> result)
        ? result
        : Enumerable.Empty<TValue>();

    public bool Contains(TKey key) => values.ContainsKey(key);

    public IEnumerator<IGrouping<TKey, TValue>> GetEnumerator()
        => values.Select(pair => (IGrouping<TKey, TValue>)new LookupGrouping<TKey, TValue>(pair.Key, pair.Value)).GetEnumerator();

    global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class LookupGrouping<TGroupKey, TElement> : IGrouping<TGroupKey, TElement>
    {
        private readonly IEnumerable<TElement> elements;

        public LookupGrouping(TGroupKey key, IEnumerable<TElement> elements)
        {
            Key = key;
            this.elements = elements;
        }

        public TGroupKey Key { get; }

        public IEnumerator<TElement> GetEnumerator() => elements.GetEnumerator();

        global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
";
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static ILookup<TKey, TResult> LinqFusion_Skip_Select_ToLookup<TSource, TResult, TKey>(this IEnumerable<TSource> source, int count, global::System.Func<TSource, TResult> selector, global::System.Func<TResult, TKey> keySelector)
    {
        Dictionary<TKey, List<TResult>> _dict = new Dictionary<TKey, List<TResult>>();
        int _skip = count;
        foreach (var _item in source)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            var _proj = selector(_item);
            var _key = keySelector(_proj);
            if (!_dict.TryGetValue(_key, out var _bucket))
            {
                _bucket = new List<TResult>();
                _dict[_key] = _bucket;
            }

            _bucket.Add(_proj);
        }

        return new LookupWrapper<TKey, TResult>(_dict);
    }
}
";
            Assert.AreEqual(2, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(
                source,
                fixedSource,
                "LinqFusion.g.cs",
                generatedSource,
                VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                    .WithLocation(markupKey: 0)
                    .WithArguments("Skip -> Select -> ToLookup"),
                "C",
                "LookupWrapper"));
        }
    }
}
