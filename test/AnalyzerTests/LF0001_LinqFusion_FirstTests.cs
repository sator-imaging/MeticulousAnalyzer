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
    public class LF0001_LinqFusion_FirstTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_First()
        {
            var source = @"
using System.Linq;

public class C
{
    public int Find(int[] values)
    {
        return {|#0:values.Where(value => value > 0).First()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int Find(int[] values)
    {
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                return _item;
            }
        }

        throw new global::System.InvalidOperationException(""Sequence contains no matching element"");
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> First");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_First_Take_Select()
        {
            var source = @"
using System.Linq;

public class C
{
    public int FirstDouble(int[] values)
    {
        return {|#0:values.Take(5).Select(value => value * 2).First()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int FirstDouble(int[] values)
    {
        int _take = 5;
        foreach (var _item in values)
        {
            if (_take <= 0)
            {
                break;
            }

            _take--;
            var _proj = _item * 2;
            return _proj;
        }

        throw new global::System.InvalidOperationException(""Sequence contains no matching element"");
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Take -> Select -> First");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
