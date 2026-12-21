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
    public class LF0001_LinqFusion_SelectManyTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_SelectMany()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> Flatten(int[][] groups)
    {
        return {|#0:groups.SelectMany(group => group).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> Flatten(int[][] groups)
    {
        List<int> _list = new List<int>();
        foreach (var _item in groups)
        {
            foreach (var _inner in _item)
            {
                _list.Add(_inner);
            }
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("SelectMany -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_SelectMany_Skip_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> SkipFirst(int[][] groups)
    {
        return {|#0:groups.SelectMany(group => group).Skip(1).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> SkipFirst(int[][] groups)
    {
        List<int> _list = new List<int>();
        int _skip = 1;
        foreach (var _item in groups)
        {
            foreach (var _inner in _item)
            {
                if (_skip > 0)
                {
                    _skip--;
                }
                else
                {
                    _list.Add(_inner);
                }
            }
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("SelectMany -> Skip -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
