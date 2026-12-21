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
    public class LF0001_LinqFusion_SkipWhileTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_SkipWhile()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> AfterTen(int[] values)
    {
        return {|#0:values.SkipWhile(value => value < 10).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> AfterTen(int[] values)
    {
        List<int> _list = new List<int>();
        bool _skipping = true;
        foreach (var _item in values)
        {
            if (_skipping)
            {
                if (_item < 10)
                {
                    continue;
                }

                _skipping = false;
            }

            _list.Add(_item);
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("SkipWhile -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_SkipWhile_Take_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> SkipUntilThree(int[] values)
    {
        return {|#0:values.Take(6).SkipWhile(value => value < 3).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> SkipUntilThree(int[] values)
    {
        List<int> _list = new List<int>();
        int _take = 6;
        bool _skipping = true;
        foreach (var _item in values)
        {
            if (_take <= 0)
            {
                break;
            }

            _take--;
            if (_skipping)
            {
                if (_item < 3)
                {
                    continue;
                }

                _skipping = false;
            }

            _list.Add(_item);
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Take -> SkipWhile -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
