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
    public class LF0001_LinqFusion_SelectTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Select()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> Double(int[] values)
    {
        return {|#0:values.Select(value => value * 2).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> Double(int[] values)
    {
        List<int> _list = new List<int>();
        foreach (var _item in values)
        {
            var _proj = _item * 2;
            _list.Add(_proj);
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Select -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
