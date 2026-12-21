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
    public void BuildLookup(int[] values)
    {
        var lookup = {|#0:values.Where(value => value > 0).ToLookup(value => value)|};
    }
}

public class LookupWrapper<TKey, TValue>
{
    public LookupWrapper(Dictionary<TKey, List<TValue>> values)
    {
    }
}
";
            var fixedSource = @"
using System.Linq;
using System.Collections.Generic;

public class C
{
    public void BuildLookup(int[] values)
    {
        Dictionary<int, List<int>> _dict = new Dictionary<int, List<int>>();
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                var _key = _item;
                if (!_dict.TryGetValue(_key, out var _bucket))
                {
                    _bucket = new List<int>();
                    _dict[_key] = _bucket;
                }

                _bucket.Add(_item);
            }
        }

        var lookup = new LookupWrapper<int, int>(_dict);
    }
}

public class LookupWrapper<TKey, TValue>
{
    public LookupWrapper(Dictionary<TKey, List<TValue>> values)
    {
    }
}
";
            var test = new VerifyCS.Test
            {
                TestState =
                {
                    Sources = { ("Test0.cs", source) },
                    AnalyzerConfigFiles =
                    {
                        ("/.globalconfig", @"
is_global = true
linq_fusion.output_mode = inline
linq_fusion.lookup_wrapper_type = LookupWrapper
")
                    },
                    ExpectedDiagnostics =
                    {
                        VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                            .WithLocation(markupKey: 0)
                            .WithArguments("Where -> ToLookup")
                    }
                },
                FixedState =
                {
                    Sources = { ("Test0.cs", fixedSource) }
                }
            };
            await test.RunAsync();
        }

        [TestMethod]
        public async Task LF0001_CodeFix_ToLookup_Skip_Select()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public void BuildLookup(int[] values)
    {
        var lookup = {|#0:values.Skip(1).Select(value => value % 2).ToLookup(value => value)|};
    }
}

public class LookupWrapper<TKey, TValue>
{
    public LookupWrapper(Dictionary<TKey, List<TValue>> values)
    {
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public void BuildLookup(int[] values)
    {
        Dictionary<int, List<int>> _dict = new Dictionary<int, List<int>>();
        int _skip = 1;
        foreach (var _item in values)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            var _proj = _item % 2;
            var _key = _proj;
            if (!_dict.TryGetValue(_key, out var _bucket))
            {
                _bucket = new List<int>();
                _dict[_key] = _bucket;
            }

            _bucket.Add(_proj);
        }

        var lookup = new LookupWrapper<int, int>(_dict);
    }
}

public class LookupWrapper<TKey, TValue>
{
    public LookupWrapper(Dictionary<TKey, List<TValue>> values)
    {
    }
}
";
            var test = new VerifyCS.Test
            {
                TestState =
                {
                    Sources = { ("Test0.cs", source) },
                    AnalyzerConfigFiles =
                    {
                        ("/.globalconfig", @"
is_global = true
linq_fusion.output_mode = inline
linq_fusion.lookup_wrapper_type = LookupWrapper
")
                    },
                    ExpectedDiagnostics =
                    {
                        VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                            .WithLocation(markupKey: 0)
                            .WithArguments("Skip -> Select -> ToLookup")
                    }
                },
                FixedState =
                {
                    Sources = { ("Test0.cs", fixedSource) }
                }
            };
            await test.RunAsync();
        }
    }
}
