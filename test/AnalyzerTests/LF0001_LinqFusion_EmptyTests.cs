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
    public class LF0001_LinqFusion_EmptyTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Empty()
        {
            var source = @"
using System.Linq;

public class C
{
    public int FirstOrDefault()
    {
        return {|#0:Enumerable.Empty<int>().Where(value => value > 0).FirstOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int FirstOrDefault()
    {
        return default;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Empty -> Where -> FirstOrDefault");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Empty_Select_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> EmptyValues()
    {
        return {|#0:Enumerable.Empty<int>().Select(value => value + 1).ToList()|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public List<int> EmptyValues()
    {
        List<int> _list = new List<int>();
        return _list;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Empty -> Select -> ToList");
            await VerifyCS.VerifyCodeFixAsync(source, expected, fixedSource);
        }
    }
}
