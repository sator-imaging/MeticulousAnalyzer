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
    public class LF0001_LinqFusion_ToDictionaryTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_ToDictionary()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public Dictionary<int, int> PositiveByValue(int[] values)
    {
        return {|#0:values.Where(value => value > 0).ToDictionary(value => value)|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public Dictionary<int, int> PositiveByValue(int[] values)
    {
        Dictionary<int, int> _dict = new Dictionary<int, int>();
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                _dict.Add(_item, _item);
            }
        }

        return _dict;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> ToDictionary");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
