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
    public class LF0001_LinqFusion_LastTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Last()
        {
            var source = @"
using System.Linq;

public class C
{
    public int LastPositive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Last()|};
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

        if (!_found)
        {
            throw new global::System.InvalidOperationException(""Sequence contains no matching element"");
        }

        return _result1;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Last");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Last_OfType_Take()
        {
            var source = @"
using System.Linq;

public class C
{
    public int FindLast(object[] values)
    {
        return {|#0:values.OfType<int>().Take(3).Last()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int FindLast(object[] values)
    {
        int _result1 = default;
        bool _found = false;
        int _take = 3;
        foreach (var _item in values)
        {
            if (_item is int _typed)
            {
                if (_take <= 0)
                {
                    break;
                }

                _take--;
                _result1 = _typed;
                _found = true;
            }
        }

        if (!_found)
        {
            throw new global::System.InvalidOperationException(""Sequence contains no matching element"");
        }

        return _result1;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("OfType -> Take -> Last");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
