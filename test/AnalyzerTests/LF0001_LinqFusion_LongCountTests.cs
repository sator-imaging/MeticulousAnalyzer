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

        [TestMethod]
        public async Task LF0001_CodeFix_LongCount_Skip_Take()
        {
            var source = @"
using System.Linq;

public class C
{
    public long CountMiddle(int[] values)
    {
        return {|#0:values.Skip(1).Take(4).LongCount()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public long CountMiddle(int[] values)
    {
        long _count = 0L;
        int _skip = 1;
        int _take = 4;
        foreach (var _item in values)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            if (_take <= 0)
            {
                break;
            }

            _take--;
            _count++;
        }

        return _count;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> Take -> LongCount");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
