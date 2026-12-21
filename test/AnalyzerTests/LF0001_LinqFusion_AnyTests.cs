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
    public class LF0001_LinqFusion_AnyTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Any()
        {
            var source = @"
using System.Linq;

public class C
{
    public bool Exists(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Any()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public bool Exists(int[] values)
    {
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                return true;
            }
        }

        return false;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Any");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
