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
    }
}
