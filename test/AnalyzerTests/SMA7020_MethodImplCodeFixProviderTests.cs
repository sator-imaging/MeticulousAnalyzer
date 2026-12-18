// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using SatorImaging.MeticulousAnalyzer.CodeFixes.Providers;
using System.Threading.Tasks;
using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpCodeFixVerifier<
    SatorImaging.MeticulousAnalyzer.Analysis.Analyzers.MethodImplAnalyzer,
    SatorImaging.MeticulousAnalyzer.CodeFixes.Providers.MethodImplCodeFixProvider>;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    [TestClass]
    public class SMA7020_MethodImplCodeFixProviderTests
    {
        [TestMethod]
        public async Task SMA7020_CodeFix_MethodAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var fixtest = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyCodeFixAsync(test, expected, fixtest);
        }

        [TestMethod]
        public async Task SMA7020_CodeFix_MethodImplInSharedAttributeList()
        {
            var test = @"
using System;
using System.Runtime.CompilerServices;

public class TestClass
{
    [Obsolete, {|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var fixtest = @"
using System;
using System.Runtime.CompilerServices;

public class TestClass
{
    [Obsolete]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyCodeFixAsync(test, expected, fixtest);
        }

        [TestMethod]
        public async Task SMA7020_CodeFix_MethodImplInSharedAttributeListWithOtherFlags()
        {
            var test = @"
using System;
using System.Runtime.CompilerServices;

public class TestClass
{
    [Obsolete, {|#0:MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.Synchronized)|}]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var fixtest = @"
using System;
using System.Runtime.CompilerServices;

public class TestClass
{
    [Obsolete, MethodImpl(MethodImplOptions.Synchronized)]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyCodeFixAsync(test, expected, fixtest);
        }

        [TestMethod]
        public async Task SMA7020_CodeFix_PropertyAccessorAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    private int _value;

    public int MyProperty
    {
        [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
        get
        {
            var first = _value;
            return first;
        }
    }
}
";
            var fixtest = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    private int _value;

    public int MyProperty
    {
        get
        {
            var first = _value;
            return first;
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyProperty.get");
            await VerifyCS.VerifyCodeFixAsync(test, expected, fixtest);
        }

        [TestMethod]
        public async Task SMA7020_CodeFix_MethodAggressiveInlining_PreservesLeadingComment()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    // Keep this comment.
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var fixtest = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    // Keep this comment.
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyCodeFixAsync(test, expected, fixtest);
        }

        [TestMethod]
        public async Task SMA7020_CodeFix_MethodCombinedInliningFlags()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.NoOptimization)|}]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var fixtest = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [MethodImpl(MethodImplOptions.NoOptimization)]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyCodeFixAsync(test, expected, fixtest);
        }

        [TestMethod]
        public async Task SMA7020_CodeFix_MethodAggressiveInliningWithSynchronized()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.Synchronized)|}]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var fixtest = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyCodeFixAsync(test, expected, fixtest);
        }

        [TestMethod]
        public async Task SMA7020_CodeFix_MethodAggressiveInliningWithIntegerFlags()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl((MethodImplOptions)256 | (MethodImplOptions)64)|}]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var fixtest = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [MethodImpl(MethodImplOptions.NoOptimization)]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyCodeFixAsync(test, expected, fixtest);
        }

        [TestMethod]
        public async Task SMA7020_CodeFix_MethodAggressiveInliningWithMultipleFlags()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.Synchronized | MethodImplOptions.NoOptimization)|}]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var fixtest = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [MethodImpl((MethodImplOptions)96)]
    public void MyMethod()
    {
        var first = 1;
        var second = 2;
    }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyCodeFixAsync(test, expected, fixtest);
        }
    }
}
