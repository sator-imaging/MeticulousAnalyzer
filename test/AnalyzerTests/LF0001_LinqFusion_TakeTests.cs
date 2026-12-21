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
    public class LF0001_LinqFusion_TakeTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Take()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> FirstThree(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Take(3).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> FirstThree(int[] values)
    {
        List<int> _list = new List<int>();
        int _take = 3;
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                if (_take <= 0)
                {
                    break;
                }

                _take--;
                _list.Add(_item);
            }
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Take -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
