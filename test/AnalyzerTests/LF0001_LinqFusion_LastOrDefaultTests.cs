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
    public class LF0001_LinqFusion_LastOrDefaultTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_LastOrDefault()
        {
            var source = @"
using System.Linq;

public class C
{
    public int LastPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).LastOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int LastPositive(int[] values)
    {
        int _result1 = default;
        bool _found = false;
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                _result1 = _item;
                _found = true;
            }
        }

        return _result1;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> LastOrDefault");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_LastOrDefault_Skip_TakeWhile()
        {
            var source = @"
using System.Linq;

public class C
{
    public int FindLastBeforeLimit(int[] values)
    {
        return {|#0:values.Skip(1).TakeWhile(value => value < 10).LastOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int FindLastBeforeLimit(int[] values)
    {
        int _result1 = default;
        bool _found = false;
        int _skip = 1;
        foreach (var _item in values)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            if (!(_item < 10))
            {
                break;
            }

            _result1 = _item;
            _found = true;
        }

        return _result1;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> TakeWhile -> LastOrDefault");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
