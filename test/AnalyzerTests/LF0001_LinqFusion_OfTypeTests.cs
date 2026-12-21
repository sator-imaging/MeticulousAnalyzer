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
    public class LF0001_LinqFusion_OfTypeTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_OfType()
        {
            var source = @"
using System.Linq;

public class C
{
    public int Count(object[] values)
    {
        return {|#0:values.OfType<string>().Count()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int Count(object[] values)
    {
        int _count = 0;
        foreach (var _item in values)
        {
            if (_item is string _typed)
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
                .WithArguments("OfType -> Count");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_OfType_Skip_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> SkipFirst(object[] values)
    {
        return {|#0:values.OfType<int>().Skip(1).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> SkipFirst(object[] values)
    {
        List<int> _list = new List<int>();
        int _skip = 1;
        foreach (var _item in values)
        {
            if (_item is int _typed)
            {
                if (_skip > 0)
                {
                    _skip--;
                    continue;
                }

                _list.Add(_typed);
            }
        }

        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("OfType -> Skip -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
