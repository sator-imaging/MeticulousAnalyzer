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
    public class LF0001_LinqFusion_LongCountTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_LongCount()
        {
            var source = @"
using System.Linq;

public class C
{
    public long CountPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).LongCount()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public long CountPositive(int[] values)
    {
        long _count = 0L;
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                _count++;
            }
        }

        return _count;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> LongCount");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
