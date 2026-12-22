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
    public class LF0001_LinqFusionCodeFixProviderTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_WhereFirstOrDefault()
        {
            var source = @"
using System.Linq;

public class C
{
    public int Find(int[] values)
    {
        return {|#0:values.Where(value => value > 0).FirstOrDefault()|};
    }

    public static int Run()
    {
        var result = new C().Find(new[] { 1, -1, 2 });
        return result == 1 ? result : throw new System.Exception();
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public int Find(int[] values)
    {
        return values.LinqFusion_Where_FirstOrDefault(value => value > 0);
    }

    public static int Run()
    {
        var result = new C().Find(new[] { 1, -1, 2 });
        return result == 1 ? result : throw new System.Exception();
    }
}
";
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Where_FirstOrDefault<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate)
    {
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                return _item;
            }
        }

        return default;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> FirstOrDefault");
            Assert.AreEqual(1, await LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(
                source,
                fixedSource,
                "LinqFusion.g.cs",
                generatedSource,
                expected,
                "C"));
        }
    }
}
