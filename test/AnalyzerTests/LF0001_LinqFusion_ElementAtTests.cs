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
    public class LF0001_LinqFusion_ElementAtTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_ElementAt()
        {
            var source = @"
using System.Linq;

public class C
{
    public int AtFirstPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).ElementAt(0)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int AtFirstPositive(int[] values)
    {
        int _targetIndex = 0;
        int _currentIndex = 0;
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                if (_currentIndex == _targetIndex)
                {
                    return _item;
                }

                _currentIndex++;
            }
        }

        throw new global::System.ArgumentOutOfRangeException(""index"");
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> ElementAt");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_ElementAt_Take_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public int ValueAt(int[] values)
    {
        return {|#0:values.Take(5).Where(value => value > 0).ElementAt(1)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int ValueAt(int[] values)
    {
        int _targetIndex = 1;
        int _currentIndex = 0;
        int _take = 5;
        foreach (var _item in values)
        {
            if (_take <= 0)
            {
                break;
            }

            _take--;
            if (_item > 0)
            {
                if (_currentIndex == _targetIndex)
                {
                    return _item;
                }

                _currentIndex++;
            }
        }

        throw new global::System.ArgumentOutOfRangeException(""index"");
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Take -> Where -> ElementAt");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
