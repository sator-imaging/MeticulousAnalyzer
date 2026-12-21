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
    public class LF0001_LinqFusion_ToLookupTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_ToLookup()
        {
            var source = @"
using System.Linq;

public class C
{
    public void BuildLookup(int[] values)
    {
        var lookup = {|#0:values.Where(value => value > 0).ToLookup(value => value)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public void BuildLookup(int[] values)
    {
        System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<int>> _dict = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<int>>();
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                var _key = _item;
                if (!_dict.TryGetValue(_key, out var _bucket))
                {
                    _bucket = new System.Collections.Generic.List<int>();
                    _dict[_key] = _bucket;
                }

                _bucket.Add(_item);
            }
        }

        var lookup = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<int>>(_dict);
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
linq_fusion.lookup_wrapper_type = System.Collections.Generic.Dictionary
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
    }
}
