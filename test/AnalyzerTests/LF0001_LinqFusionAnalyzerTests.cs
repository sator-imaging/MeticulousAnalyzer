// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System.Threading.Tasks;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpAnalyzerVerifier<LinqFusionAnalyzer>;

    [TestClass]
    public class LF0001_LinqFusionAnalyzerTests
    {
        [TestMethod]
        public async Task LF0001_Violation_WhereFirstOrDefault()
        {
            var source = @"
using System.Linq;

public class C
{
    public int Find(int[] values)
    {
        return {|#0:values.Where(value => value > 0).FirstOrDefault()|};
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> FirstOrDefault");
            await VerifyCS.VerifyAnalyzerAsync(source, expected);
        }
    }
}
