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
    public class LF0001_LinqFusion_SingleOrDefaultTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_SingleOrDefault()
        {
            var source = @"
using System.Linq;

public class C
{
    public int FindFive(int[] values)
    {
        return {|#0:values.Where(value => value == 5).SingleOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int FindFive(int[] values)
    {
        int _result1 = default;
        bool _found = false;
        foreach (var _item in values)
        {
            if (_item == 5)
            {
                if (_found)
                {
                    throw new global::System.InvalidOperationException(""Sequence contains more than one matching element"");
                }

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
                .WithArguments("Where -> SingleOrDefault");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_SingleOrDefault_Take_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public int FindSinglePositive(int[] values)
    {
        return {|#0:values.Take(5).Where(value => value > 0).SingleOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int FindSinglePositive(int[] values)
    {
        int _result1 = default;
        bool _found = false;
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
                if (_found)
                {
                    throw new global::System.InvalidOperationException(""Sequence contains more than one matching element"");
                }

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
                .WithArguments("Take -> Where -> SingleOrDefault");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
