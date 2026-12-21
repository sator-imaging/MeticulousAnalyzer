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
    public class LF0001_LinqFusion_WhereTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public int Count(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Where(value => value < 100).FirstOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int Count(int[] values)
    {
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                if (_item < 100)
                {
                    return _item;
                }
            }
        }

        return default;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Where -> FirstOrDefault");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Where_SkipWhile_TakeWhile()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> EvenValues(int[] values)
    {
        return {|#0:values.SkipWhile(value => value < 2).TakeWhile(value => value < 8).Where(value => value % 2 == 0).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> EvenValues(int[] values)
    {
        List<int> _list = new List<int>();
        bool _skipping = true;
        foreach (var _item in values)
        {
            if (_skipping)
            {
                if (_item < 2)
                {
                    continue;
                }

                _skipping = false;
            }

            if (!(_item < 8))
            {
                break;
            }

            if (_item % 2 == 0)
            {
                _list.Add(_item);
            }
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("SkipWhile -> TakeWhile -> Where -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
