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
    public class LF0001_LinqFusion_ElementAtOrDefaultTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_ElementAtOrDefault()
        {
            var source = @"
using System.Linq;

public class C
{
    public int AtFirstPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).ElementAtOrDefault(0)|};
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

        return default;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> ElementAtOrDefault");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_ElementAtOrDefault_Skip_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public int ValueAt(int[] values)
    {
        return {|#0:values.Skip(1).Where(value => value > 0).ElementAtOrDefault(1)|};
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
                if (_currentIndex == _targetIndex)
                {
                    return _item;
                }

                _currentIndex++;
            }
        }

        return default;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> Where -> ElementAtOrDefault");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
