// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System.Threading.Tasks;
using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpAnalyzerVerifier<
    SatorImaging.MeticulousAnalyzer.Analysis.Analyzers.MethodImplAnalyzer>;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    [TestClass]
    public class SMA7020_MethodImplAnalyzerTests
    {
        [TestMethod]
        public async Task SMA7020_Violation_Method_WithAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    public void MyMethod()
    {
        Some();
        Some();
    }

    private void Some() { }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_Methods_WithSmallBodies()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ExpressionMethod() => 42;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int MultilineExpressionMethod() =>
        42;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int SingleStatementMethod()
    {
        return 42;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void InlineBlockMethod() { Some(); }

    private void Some() { }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_Method_WithTwoStatementsAndReturnValue()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int TwoStatementMethod()
    {
        var result = 42;
        return result;
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Violation_Method_WithTwoStatementsAndNoReturnValue()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    public void MyMethod()
    {
        Initialize();
        Initialize();
    }

    private void Initialize() { }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA7020_Violation_Method_WithNestedIfStatement()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    public void MyMethod(bool condition)
    {
        if (condition)
        {
            Some(); // void method budget is 1
        }
    }

    private void Some() { }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_Method_WithOneStatementOnSeparateLine()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MyMethod()
    {
        Some();
    }

    private void Some() { }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_Method_WithSingleLineIfStatement()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MyMethod(bool condition)
    {
        if (condition) Some();
    }

    private void Some() { }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Violation_Method_WithNestedIfStatementAndNonVoidReturnType()
        {
            var test = @"
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    public async Task MyMethod(bool condition)
    {
        if (condition)
        {
            Some(); // non-void method budget is 2
        }
    }

    private void Some() { }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA7020_Violation_VoidExpressionBodyWithLineBreak()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    public void MyMethod() =>
        Some();

    private void Some() { }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA7020_Violation_Method_WithNestedIfReturnStatement()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    private const bool condition = true;

    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    public int MyMethod()
    {
        if (condition)
        {
            return Some(); // non-void method budget is 2
        }
    }

    private int Some() => 42;
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA7020_Violation_Method_WithMoreThanTwoNestedStatements()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    public int MyMethod(bool condition)
    {
        if (condition)
        {
            return 42;
        }

        return 0;
    }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA7020_Violation_Constructor_WithAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    public TestClass()
    {
        Some();
        Some();
    }

    private void Some() { }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("TestClass");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_Constructors_WithSmallBodies()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TestClass() => Initialize();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TestClass(int value)
    {
        Initialize();
    }

    private void Initialize() { }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Violation_PropertyAccessors_WithAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    private int _val;
    public int MyProp
    {
        [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
        get
        {
            var result = _val;
            _ = result; // Keep the accessor above the aggressive-inlining statement limit.
            return result;
        }
        [{|#1:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
        set
        {
            var newValue = value;
            _val = newValue;
        }
    }
}
";
            var expectedGet = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyProp.get");
            var expectedSet = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 1)
                .WithArguments("MyProp.set");
            await VerifyCS.VerifyAnalyzerAsync(test, expectedGet, expectedSet);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_Properties_WithSmallBodies()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    private int _value;

    public int ExpressionProperty
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _value;
    }

    public int SingleStatementProperty
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return _value;
        }
    }

    public int TwoStatementProperty
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            var result = _value;
            return result;
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Violation_IndexerAccessors_WithAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    public int this[int index]
    {
        [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
        get
        {
            var result = index;
            _ = result; // Keep the accessor above the aggressive-inlining statement limit.
            return result;
        }
        [{|#1:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
        set
        {
            Some();
            Some();
        }
    }

    private void Some() { }
}
";
            var expectedGet = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("this.get");
            var expectedSet = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 1)
                .WithArguments("this.set");
            await VerifyCS.VerifyAnalyzerAsync(test, expectedGet, expectedSet);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_Indexers_WithSmallBodies()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    public int this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => index;
    }

    public int this[string index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            return index.Length;
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Violation_EventAccessors_WithAggressiveInlining()
        {
            var test = @"
using System;
using System.Runtime.CompilerServices;

public class TestClass
{
    private EventHandler _myEvent;
    public event EventHandler MyEvent
    {
        [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
        add
        {
            var handler = _myEvent;
            handler += value;
            _myEvent = handler;
        }
        [{|#1:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
        remove
        {
            var handler = _myEvent;
            handler -= value;
            _myEvent = handler;
        }
    }
}
";
            var expectedAdd = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyEvent.add");
            var expectedRemove = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 1)
                .WithArguments("MyEvent.remove");
            await VerifyCS.VerifyAnalyzerAsync(test, expectedAdd, expectedRemove);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_Events_WithSmallBodies()
        {
            var test = @"
using System;
using System.Runtime.CompilerServices;

public class TestClass
{
    private EventHandler _handler;

    public event EventHandler ExpressionEvent
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        add => _handler += value;
        remove => _handler -= value;
    }

    public event EventHandler SingleStatementEvent
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        add
        {
            _handler += value;
        }
        remove
        {
            _handler -= value;
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Violation_ProtectedMethod_WithAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    protected void MyMethod()
    {
        Some();
        Some();
    }

    private void Some() { }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA7020_Violation_ProtectedInternalMethod_WithAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
    protected internal void MyMethod()
    {
        Some();
        Some();
    }

    private void Some() { }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA7020_Violation_Method_WithCombinedInliningFlags()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.NoOptimization)|}]
    public void MyMethod()
    {
        Some();
        Some();
    }

    private void Some() { }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyMethod");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_Method_WithoutAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void MyMethod()
    {
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_PublicMethod_InInternalClass_WithAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

internal class TestClass
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MyMethod()
    {
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_InternalMethod_WithAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

internal class TestClass
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void MyMethod()
    {
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_PublicProperty_WithInternalAccessor()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    public int MyProp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal get => 42;
        set { }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Compliant_PublicProperty_WithInternalSetter()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    public int MyProp
    {
        get => 42;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal set { }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA7020_Violation_ProtectedPropertyAccessor_WithAggressiveInlining()
        {
            var test = @"
using System.Runtime.CompilerServices;

public class TestClass
{
    public int MyProp
    {
        [{|#0:MethodImpl(MethodImplOptions.AggressiveInlining)|}]
        protected get
        {
            var result = 42;
            _ = result; // Keep the accessor above the aggressive-inlining statement limit.
            return result;
        }
        set { }
    }
}
";
            var expected = VerifyCS.Diagnostic(MethodImplAnalyzer.RuleId_AggressiveInliningOnPublicMember)
                .WithLocation(markupKey: 0)
                .WithArguments("MyProp.get");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        // Unlikely scenario in practice; added to cover the zero-argument attribute branch for coverage metrics.
        [TestMethod]
        public async Task SMA7020_Compliant_MethodImplWithoutArguments()
        {
            var test = @"
using System;

[AttributeUsage(AttributeTargets.Method)]
public class MethodImplAttribute : Attribute
{
    public MethodImplAttribute() {}
}

public class TestClass
{
    [MethodImpl]
    public void MyMethod() {}
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }
    }
}
