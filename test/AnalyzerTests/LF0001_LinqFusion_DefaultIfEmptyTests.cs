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
    public class LF0001_LinqFusion_DefaultIfEmptyTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_DefaultIfEmpty()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> WithFallback(int[] values)
    {
        return {|#0:values.Where(value => value > 0).DefaultIfEmpty(1).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> WithFallback(int[] values)
    {
        List<int> _list = new List<int>();
        bool _hasAny = false;
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                _hasAny = true;
                _list.Add(_item);
            }
        }

        if (!_hasAny)
        {
            _list.Add(1);
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> DefaultIfEmpty -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_DefaultIfEmpty_Where_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> PositiveOrDefault(int[] values)
    {
        return {|#0:values.Where(value => value > 0).DefaultIfEmpty(9).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> PositiveOrDefault(int[] values)
    {
        List<int> _list = new List<int>();
        bool _hasAny = false;
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                _hasAny = true;
                _list.Add(_item);
            }
        }

        if (!_hasAny)
        {
            _list.Add(9);
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> DefaultIfEmpty -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
