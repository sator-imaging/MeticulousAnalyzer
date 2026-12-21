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
    public class LF0001_LinqFusion_CountTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Count()
        {
            var source = @"
using System.Linq;

public class C
{
    public int CountPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Count()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int CountPositive(int[] values)
    {
        int _count = 0;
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
                .WithArguments("Where -> Count");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Count_Take_Skip()
        {
            var source = @"
using System.Linq;

public class C
{
    public int CountMiddle(int[] values)
    {
        return {|#0:values.Take(5).Skip(1).Count()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int CountMiddle(int[] values)
    {
        int _count = 0;
        int _take = 5;
        int _skip = 1;
        foreach (var _item in values)
        {
            if (_take <= 0)
            {
                break;
            }

            _take--;
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            _count++;
        }

        return _count;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Take -> Skip -> Count");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
