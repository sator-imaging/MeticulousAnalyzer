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
using System.Linq;

public class C
{
    public bool ContainsFive(int[] values)
    {
        return {|#0:values.Where(value => value > 0).Contains(5)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public bool ContainsFive(int[] values)
    {
        foreach (var _item in values)
        {
            if (_item > 0)
            {
                if (global::System.Collections.Generic.EqualityComparer<int>.Default.Equals(_item, 5))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("Where -> Contains");
            var test = new VerifyCS.Test
            {
                TestCode = source,
                FixedCode = fixedSource,
                CodeActionValidationMode = CodeActionValidationMode.None,
            };
            test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", @"
is_global = true
linq_fusion.output_mode = inline
"));
            test.ExpectedDiagnostics.Add(expected);
            await test.RunAsync();
        }

        [TestMethod]
        public async Task LF0001_CodeFix_Contains_OfType_Skip()
        {
            var source = @"
using System.Linq;

public class C
{
    public bool ContainsThree(object[] values)
    {
        return {|#0:values.OfType<int>().Skip(1).Contains(3)|};
    }
}
";
            var fixedSource = @"
using System.Linq;

public class C
{
    public bool ContainsThree(object[] values)
    {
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

                if (global::System.Collections.Generic.EqualityComparer<int>.Default.Equals(_typed, 3))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
";
            var expected = VerifyCS.Diagnostic(LinqFusionAnalyzer.DiagnosticId)
                .WithLocation(markupKey: 0)
                .WithArguments("OfType -> Skip -> Contains");
            var test = new VerifyCS.Test
            {
                TestCode = source,
                FixedCode = fixedSource,
                CodeActionValidationMode = CodeActionValidationMode.None,
            };
            test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", @"
is_global = true
linq_fusion.output_mode = inline
"));
            test.ExpectedDiagnostics.Add(expected);
            await test.RunAsync();
        }
    }
}
