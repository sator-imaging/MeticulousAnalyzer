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
    public class LF0001_LinqFusion_ContainsTests
    {
        [TestMethod]
        public async Task LF0001_CodeFix_Contains()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().ContainsFive(new[] { -1, 5, 0 });
        if (result != true)
        {
            throw new System.Exception();
        }

        return result;
    }

    public bool ContainsFive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Contains(5)|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().ContainsFive(new[] { -1, 5, 0 });
        if (result != true)
        {
            throw new System.Exception();
        }

        return result;
    }

    public bool ContainsFive(int[] values)
    {
        return values.LinqFusion_Where_Contains(value => value > 0, 5);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Contains");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static bool LinqFusion_Where_Contains<TSource>(this IEnumerable<TSource> source, global::System.Func<TSource, bool> predicate, TSource value)
    {
        foreach (var _item in source)
        {
            if (predicate(_item))
            {
                if (EqualityComparer<TSource>.Default.Equals(_item, value))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
";
            Assert.AreEqual(true, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Contains_OfType_Skip()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().ContainsThree(new object[] { 1, 2, 3 });
        if (result != true)
        {
            throw new System.Exception();
        }

        return result;
    }

    public bool ContainsThree(object[] values)
    {
        return {|#0:values.OfType<int>().Skip(1).Contains(3)|};
    }
}
";
            var fixedSource = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static bool Run()
    {
        var result = new C().ContainsThree(new object[] { 1, 2, 3 });
        if (result != true)
        {
            throw new System.Exception();
        }

        return result;
    }

    public bool ContainsThree(object[] values)
    {
        return values.LinqFusion_OfType_Skip_Contains<object, int>(1, 3);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("OfType -> Skip -> Contains");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static bool LinqFusion_OfType_Skip_Contains<TSource, TResult>(this IEnumerable<TSource> source, int count, TResult value)
    {
        int _skip = count;
        foreach (var _item in source)
        {
            if (_item is TResult _typed)
            {
                if (_skip > 0)
                {
                    _skip--;
                    continue;
                }

                if (EqualityComparer<TResult>.Default.Equals(_typed, value))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
";
            Assert.AreEqual(true, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
