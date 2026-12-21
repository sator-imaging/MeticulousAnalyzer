// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using SatorImaging.MeticulousAnalyzer.CodeFixes.Providers;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpCodeFixVerifier<LinqFusionAnalyzer, LinqFusionCodeFixProvider>;

    [TestClass]
    public class LF0001_LinqFusion_TakeWhileTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_TakeWhile()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> BeforeTen(int[] values)
    {
        return {|#0:values.TakeWhile(value => value < 10).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> BeforeTen(int[] values)
    {
        List<int> _list = new List<int>();
        foreach (var _item in values)
        {
            if (!(_item < 10))
            {
                break;
            }

            _list.Add(_item);
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("TakeWhile -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_TakeWhile_Skip_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> TakeUntilLimit(int[] values)
    {
        return {|#0:values.Skip(1).TakeWhile(value => value < 5).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> TakeUntilLimit(int[] values)
    {
        List<int> _list = new List<int>();
        int _skip = 1;
        foreach (var _item in values)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            if (!(_item < 5))
            {
                break;
            }

            _list.Add(_item);
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> TakeWhile -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
