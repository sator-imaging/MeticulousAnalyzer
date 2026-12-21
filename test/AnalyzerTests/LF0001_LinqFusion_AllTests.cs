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
    public class LF0001_LinqFusion_AllTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_All()
        {
            var source = @"
using System.Linq;

public class C
{
    public bool AllBelowLimit(int[] values)
    {
        return {|#0:values.Where(value => value > 0).All(value => value < 100)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public bool AllBelowLimit(int[] values)
    {
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                if (!(_item < 100))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> All");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
