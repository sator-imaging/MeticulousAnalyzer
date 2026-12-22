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
    public static int Run()
    {
        var result = new C().Count(new object[] { ""a"", 1, ""b"" });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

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
    public static int Run()
    {
        var result = new C().Count(new object[] { ""a"", 1, ""b"" });
        if (result != 2)
        {
            throw new System.Exception();
        }

        return result;
    }

    public int Count(object[] values)
    {
        return values.LinqFusion_OfType_Count<object, string>();
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("OfType -> Count");
            var generatedSource = @"using System.Linq;

public static class LinqFusionExtensions
{
    public static int LinqFusion_OfType_Count<TSource, TResult>(this global::System.Collections.Generic.IEnumerable<TSource> source)
    {
        int _count = 0;
        foreach (var _item in source)
        {
            if (_item is TResult _typed)
            {
                _count++;
            }
        }

        return _count;
    }
}
";
            Assert.AreEqual(2, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }

        [TestMethod]
        public async Task LF0001_CodeFix_OfType_Skip_ToList()
        {
            var source = @"
using System.Collections.Generic;
using System.Linq;

public class C
{
    public static int Run()
    {
        var result = new C().SkipFirst(new object[] { ""a"", 1, 2, ""b"", 3 });
        if (!result.SequenceEqual(new[] { 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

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
    public static int Run()
    {
        var result = new C().SkipFirst(new object[] { ""a"", 1, 2, ""b"", 3 });
        if (!result.SequenceEqual(new[] { 2, 3 }))
        {
            throw new System.Exception();
        }

        return result.Count;
    }

    public List<int> SkipFirst(object[] values)
    {
        return values.LinqFusion_OfType_Skip_ToList<object, int>(1);
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("OfType -> Skip -> ToList");
            var generatedSource = @"using System.Collections.Generic;
using System.Linq;

public static class LinqFusionExtensions
{
    public static List<TResult> LinqFusion_OfType_Skip_ToList<TSource, TResult>(this IEnumerable<TSource> source, int count)
    {
        List<TResult> _list = new List<TResult>();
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

                _list.Add(_typed);
            }
        }

        return _list;
    }
}
";
            Assert.AreEqual(2, await SatorImaging.MeticulousAnalyzer.Tests.LinqFusionGeneratedExtensionVerifier.VerifyCodeFixAsync(source, fixedSource, "LinqFusion.g.cs", generatedSource, expected, "C"));
        }
    }
}
