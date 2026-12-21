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
    public class LF0001_LinqFusion_UnionTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Union()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> Combine(int[] left, int[] right)
    {
        return {|#0:left.Union(right).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> Combine(int[] left, int[] right)
    {
        List<int> _list = new List<int>();
        var _seen = new HashSet<int>();
        foreach (var _item in left)
        {
            if (_seen.Add(_item))
            {
                _list.Add(_item);
            }
        }

        foreach (var _item1 in right)
        {
            if (_seen.Add(_item1))
            {
                _list.Add(_item1);
            }
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Union -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Union_Where_Count()
        {
            var source = @"
using System.Linq;

public class C
{
    public int CountPositive(int[] left, int[] right)
    {
        return {|#0:left.Union(right).Where(value => value > 0).Count()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int CountPositive(int[] left, int[] right)
    {
        int _count = 0;
        var _seen = new global::System.Collections.Generic.HashSet<int>();
        foreach (var _item in left)
        {
            if (_seen.Add(_item))
            {
                if (_item > 0)
                {
                    _count++;
                }
            }
        }

        foreach (var _item1 in right)
        {
            if (_seen.Add(_item1))
            {
                if (_item1 > 0)
                {
                    _count++;
                }
            }
        }

        return _count;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Union -> Where -> Count");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
