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
    public class LF0001_LinqFusion_FirstOrDefaultTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_FirstOrDefault()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().Find(new[] { -1, 2, 3 });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int Find(int[] values)
    {
        return {|#0:values.Where(value => value > 0).FirstOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().Find(new[] { -1, 2, 3 });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int Find(int[] values)
    {
        return values.LinqFusion_Where_FirstOrDefault(value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> FirstOrDefault");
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
            Assert.AreEqual(2, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_FirstOrDefault_Skip_Where()
        {
            var source = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindPositive(new[] { 10, -1, 3 });
        if (result != 3)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int FindPositive(int[] values)
    {
        return {|#0:values.Skip(1).Where(value => value > 0).FirstOrDefault()|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().FindPositive(new[] { 10, -1, 3 });
        if (result != 3)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int FindPositive(int[] values)
    {
        return values.LinqFusion_Skip_Where_FirstOrDefault(1, value => value > 0);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Skip -> Where -> FirstOrDefault");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static TSource LinqFusion_Skip_Where_FirstOrDefault<TSource>(this global::System.Collections.Generic.IEnumerable<TSource> source, int count, global::System.Func<TSource, bool> predicate)
    {
        int _skip = count;
        foreach (var _item in source)
        {
            if (_skip > 0)
            {
                _skip--;
                continue;
            }

            if (predicate(_item))
            {
                return _item;
            }
        }

        return default;
    }
}
";
            Assert.AreEqual(3, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
