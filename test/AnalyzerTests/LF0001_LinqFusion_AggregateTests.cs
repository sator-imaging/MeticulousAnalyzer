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
    public class LF0001_LinqFusion_AggregateTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Aggregate()
        {
            var source = @"
using System.Linq;

public class C
{
    public int SumPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Aggregate(0, (sum, value) => sum + value)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int SumPositive(int[] values)
    {
        var _acc = 0;
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                _acc = _acc + _item;
            }
        }

        return _acc;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Aggregate");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Aggregate_Skip_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public int SumPositive(int[] values)
    {
        return {|#0:values.Skip(1).Where(value => value > 0).Aggregate(0, (sum, value) => sum + value)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int SumPositive(int[] values)
    {
        var _acc = 0;
        int _skip = 1;
        foreach (var _item in values)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            if (_item > 0)
            {
                _acc = _acc + _item;
            }
        }

        return _acc;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> Where -> Aggregate");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
