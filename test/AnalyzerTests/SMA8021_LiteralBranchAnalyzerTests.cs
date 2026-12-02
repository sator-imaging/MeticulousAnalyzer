// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System.Threading.Tasks;
using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpAnalyzerVerifier<
    SatorImaging.MeticulousAnalyzer.Analysis.Analyzers.LiteralBranchAnalyzer>;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    [TestClass]
    public class SMA8021_LiteralBranchAnalyzerTests
    {
        [TestMethod]
        public async Task SMA8021_Violation_BinaryEquals_ZeroLiteral()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public void M(int some)
        {
            if (some == {|#0:0|})
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Violation_SwitchCase_ZeroLiteral()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public void M(int some)
        {
            switch (some)
            {
                case {|#0:0|}:
                    break;
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Violation_SwitchArm_ZeroFloatLiteral()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public string M(float some) => some switch
        {
            {|#0:0.0f|} => ""zero"",
            _ => ""other""
        };
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0.0f")
            );
        }

        [TestMethod]
        public async Task SMA8021_Compliant_BinaryEquals_BooleanLiteral()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public void M(bool? some)
        {
            if (some == true)
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_EnumAndConstants()
        {
            var test = @"
namespace Test
{
    public enum MyEnum { Value1 = 0, Value2 = 1 }

    public class C
    {
        private const int MyConstInt = 0;

        public void M(MyEnum e, int i)
        {
            if (e == MyEnum.Value1)
            {
            }

            if (i == MyConstInt)
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_SwitchArmCase_EnumAndConstants()
        {
            var test = @"
namespace Test
{
    public enum MyEnum { Value1 = 0, Value2 = 1 }

    public class C
    {
        private const int MyConstInt = 0;

        public void M(MyEnum e, int i)
        {
            switch (e)
            {
                case MyEnum.Value1:
                    break;
            }

            switch (i)
            {
                case MyConstInt:
                    break;
            }

            var res1 = e switch
            {
                MyEnum.Value1 => 1,
                _ => 2
            };

            var res2 = i switch
            {
                MyConstInt => 1,
                _ => 2
            };
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Violation_SwitchStatement_RelationalPatternZero()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public void M(int value)
        {
            switch (value)
            {
                case > {|#0:0|}:
                    break;
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Violation_SwitchStatement_PropertyPatternZero()
        {
            var test = @"
namespace Test
{
    public class Person { public int Age { get; set; } }

    public class C
    {
        public void M(Person person)
        {
            switch (person)
            {
                case { Age: {|#0:0|} }:
                    break;
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Violation_SwitchStatement_WhenClauseZero()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public void M(object obj, int val)
        {
            switch (obj)
            {
                case string s when val == {|#0:0|}:
                    break;
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Violation_SwitchExpression_RelationalPatternZero()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public string M(int value) => value switch
        {
            > {|#0:0|} => ""positive"",
            _ => ""other""
        };
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Violation_SwitchExpression_PropertyPatternZero()
        {
            var test = @"
namespace Test
{
    public class Person { public int Age { get; set; } }

    public class C
    {
        public string M(Person person) => person switch
        {
            { Age: {|#0:0|} } => ""baby"",
            _ => ""other""
        };
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Violation_SwitchExpression_PositionalPatternZero()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public string M((int X, int Y) point) => point switch
        {
            ({|#0:0|}, {|#1:0|}) => ""origin"",
            _ => ""other""
        };
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0"),
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 1).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Violation_SwitchExpression_WhenClauseZero()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public string M(object obj, int val) => obj switch
        {
            string s when val == {|#0:0|} => ""zero"",
            _ => ""other""
        };
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0")
            );
        }


        [TestMethod]
        public async Task SMA8021_Compliant_LoopConditions_ZeroLiteral()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public void M(int length)
        {
            for (int i = length - 1; i >= 0; i--)
            {
            }

            while (length > 0)
            {
            }

            do
            {
            } while (length > 0);
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Violation_TernaryCondition_ZeroLiteral()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public int M(int some)
        {
            return some == {|#0:0|} ? 1 : 0;
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Violation_CannotSuppressByOtherComments()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public void M(int some)
        {
            if (some == /* cannot suppress by leading comment */ {|#0:0|}) /* cannot suppress by outside comment */
            {
            }

            if (some == {|#1:0|} /**/)
            {
            }

            if (some == {|#2:0|} /* missing why prefix */)
            {
            }

            if (some == {|#3:0|} /* Why: */)
            {
            }

            if (some == {|#4:0|} /*Why: missing leading space is not allowed */)
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0"),
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 1).WithArguments(arguments: "0"),
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 2).WithArguments(arguments: "0"),
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 3).WithArguments(arguments: "0"),
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 4).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Compliant_TrailingTriviaComment_ZeroLiteral()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public string M(int some)
        {
            if (some == 0 /* Why: this is suppression comment */)
            {
            }
            else if (some == 00 /* why: lower case suppression */)
            {
            }
            else if (some < 0 /* Why: suppression for else-if */)
            {
            }

            while (some is > 0 /* Why: suppression */) { }

            do { }
            while (some > 0 /* Why: suppression */);

            for (int i = 0; i < 0 /* Why: suppression */; i++) { }

            var ternary = some < 0 /* Why: suppression */ ? ""Foo"" : ""Bar"";

            switch (some)
            {
                case 0 /* Why: suppression */:
                    break;
            }

            return some switch
            {
                0 /* Why: suppression */ => ""Ok"",
                _ => ""Default""
            };
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_MemberAccess_CountLengthIndexOf()
        {
            var test = @"
using System.Collections.Generic;

namespace Test
{
    public class Container
    {
        public int GetCount() => 0;
        public int GetLength() => 0;
    }

    public class C
    {
        public void M(List<int> list, string str, int[] arr, Container container)
        {
            if (list.Count > 0)
            {
            }

            if (arr.Length == 0)
            {
            }

            if (container.GetCount() < 0)
            {
            }

            if (container.GetLength() <= 0)
            {
            }

            if (str.IndexOf('a') >= 0)
            {
            }

            if (str.LastIndexOf('z') >= 0)
            {
            }

            int pos;
            if ((pos = str.IndexOf('a')) > 0)
            {
            }

            int count;
            if ((count = list.Count) == 0)
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Violation_LocalReference_NoMemberAccess()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public void M(string some)
        {
            int cursor = some.IndexOf('a');
            if (cursor < {|#0:0|})
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Compliant_PatternMatch_LengthCountIndexOf()
        {
            var test = @"
using System.Collections.Generic;

namespace Test
{
    public class Container
    {
        public int? Length { get; set; }
    }

    public class C
    {
        public void M(int[] arr, List<int> list, string str, Container container)
        {
            if (arr?.Length is null or 0)
            {
            }

            if (arr.Length is >= 0)
            {
            }

            if (arr.Length is 0)
            {
            }

            if (list.Count is not 0)
            {
            }

            if (str.IndexOf('a') is >= 0)
            {
            }

            if (container is { Length: 0 })
            {
            }

            if (container is { Length: null or 0 })
            {
            }

            if (container is { Length: >= 0 })
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Violation_PatternMatch_NoMatchingMember()
        {
            var test = @"
namespace Test
{
    public class Person
    {
        public int Age { get; set; }
    }

    public class C
    {
        public bool M(int? val, Person person)
        {
            if (val is null or {|#0:0|})
            {
            }

            if (person is { Age: {|#1:0|} })
            {
            }

            var res = val switch
            {
                null or {|#2:0|} => true,
                _ => false
            };

            return res;
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0"),
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 1).WithArguments(arguments: "0"),
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 2).WithArguments(arguments: "0")
            );
        }
        [TestMethod]
        public async Task SMA8021_Violation_PropertySubpattern_ZeroLiteral()
        {
            var test = @"
namespace Test
{
    public class Target
    {
        public int Value { get; set; }
    }

    public class C
    {
        public void M(Target some)
        {
            if (some is { Value: {|#0:0|} })
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Compliant_PropertySubpattern_ZeroLiteralWithMatchingMemberOrSuppression()
        {
            var test = @"
namespace Test
{
    public class Target
    {
        public int Length { get; set; }
        public int Value { get; set; }
    }

    public class C
    {
        private const int ZeroConst = 0;

        public void M(Target some)
        {
            if (some is { Length: 0 })
            {
            }

            if (some is { Value: ZeroConst })
            {
            }

            if (some is { Value: 0 /* Why: test */ })
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_MemberAccess_AddRemoveSearch()
        {
            var test = @"
using System.Collections.Generic;

namespace Test
{
    public class Container
    {
        public int AddRange(IEnumerable<int> items) => 0;
        public int RemoveAll(System.Predicate<int> match) => 0;
        public int BinarySearch(int item) => 0;
    }

    public class C
    {
        public void M(Container container)
        {
            if (container.AddRange(new int[] { 1 }) == 0)
            {
            }

            if (container.RemoveAll(_ => true) > 0)
            {
            }

            if (container.BinarySearch(5) >= 0)
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_PatternMatch_AddRemoveSearch()
        {
            var test = @"
namespace Test
{
    public class Container
    {
        public int AddedCount { get; set; }
        public int RemovedItems { get; set; }
        public int SearchResult { get; set; }
    }

    public class C
    {
        public void M(Container container)
        {
            if (container is { AddedCount: 0 })
            {
            }

            if (container is { RemovedItems: >= 0 })
            {
            }

            if (container is { SearchResult: not 0 })
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_MemberAccess_ExchangeDecrementIncrement()
        {
            var test = @"
using System.Threading;

namespace Test
{
    public class C
    {
        private int _value;

        public void M()
        {
            if (Interlocked.Exchange(ref _value, 1) == 0)
            {
            }

            if (Interlocked.CompareExchange(ref _value, 1, 0) == 0)
            {
            }

            if (Interlocked.Decrement(ref _value) == 0)
            {
            }

            if (Interlocked.Increment(ref _value) == 0)
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_PatternMatch_ExchangeDecrementIncrement()
        {
            var test = @"
namespace Test
{
    public class Container
    {
        public int ExchangeValue { get; set; }
        public int DecrementCount { get; set; }
        public int IncrementCount { get; set; }
    }

    public class C
    {
        public void M(Container container)
        {
            if (container is { ExchangeValue: 0 })
            {
            }

            if (container is { DecrementCount: 0 })
            {
            }

            if (container is { IncrementCount: 0 })
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_MemberAccess_WidthHeightDepthSizeCapacity()
        {
            var test = @"
namespace Test
{
    public class Container
    {
        public int Index => 0;
        public int Count => 0;
        public int Length => 0;
        public int Remove => 0;
        public int Search => 0;
        public int Add => 0;
        public int Exchange => 0;
        public int Decrement => 0;
        public int Increment => 0;
        public int Width => 0;
        public int Height => 0;
        public int Depth => 0;
        public int Size => 0;
        public int Capacity => 0;
        public int Threshold => 0;
    }

    public class C
    {
        public void M(Container container)
        {
            if (container.Index == 0)
            {
            }

            if (container.Count == 0)
            {
            }

            if (container.Length == 0)
            {
            }

            if (container.Remove == 0)
            {
            }

            if (container.Search == 0)
            {
            }

            if (container.Add == 0)
            {
            }

            if (container.Exchange == 0)
            {
            }

            if (container.Decrement == 0)
            {
            }

            if (container.Increment == 0)
            {
            }

            if (container.Width == 0)
            {
            }

            if (container.Height > 0)
            {
            }

            if (container.Depth >= 0)
            {
            }

            if (container.Size == 0)
            {
            }

            if (container.Capacity == 0)
            {
            }

            if (container.Threshold == 0)
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_PatternMatch_WidthHeightDepthSizeCapacity()
        {
            var test = @"
namespace Test
{
    public class Container
    {
        public int Index { get; set; }
        public int Count { get; set; }
        public int Length { get; set; }
        public int Remove { get; set; }
        public int Search { get; set; }
        public int Add { get; set; }
        public int Exchange { get; set; }
        public int Decrement { get; set; }
        public int Increment { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int Depth { get; set; }
        public int Size { get; set; }
        public int Capacity { get; set; }
        public int Threshold { get; set; }
    }

    public class C
    {
        public void M(Container container)
        {
            if (container is { Index: 0 })
            {
            }

            if (container is { Count: 0 })
            {
            }

            if (container is { Length: 0 })
            {
            }

            if (container is { Remove: 0 })
            {
            }

            if (container is { Search: 0 })
            {
            }

            if (container is { Add: 0 })
            {
            }

            if (container is { Exchange: 0 })
            {
            }

            if (container is { Decrement: 0 })
            {
            }

            if (container is { Increment: 0 })
            {
            }

            if (container is { Width: 0 })
            {
            }

            if (container is { Height: >= 0 })
            {
            }

            if (container is { Depth: not 0 })
            {
            }

            if (container is { Size: 0 })
            {
            }

            if (container is { Capacity: 0 })
            {
            }

            if (container is { Threshold: 0 })
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_LocalAndParameter_MatchingName()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public void M(int index, int count, int length, int remove, int search, int add, int exchange, int decrement, int increment, int width, int height, int depth, int size, int capacity, int threshold, int i, int j, int k)
        {
            if (i == 0)
            {
            }

            if (j == 0)
            {
            }

            if (k == 0)
            {
            }

            if (index >= 0)
            {
            }

            if (count == 0)
            {
            }

            if (length == 0)
            {
            }

            if (remove == 0)
            {
            }

            if (search == 0)
            {
            }

            if (add == 0)
            {
            }

            if (exchange == 0)
            {
            }

            if (decrement == 0)
            {
            }

            if (increment == 0)
            {
            }

            if (width == 0)
            {
            }

            if (height == 0)
            {
            }

            if (depth == 0)
            {
            }

            if (size == 0)
            {
            }

            if (capacity == 0)
            {
            }

            if (threshold == 0)
            {
            }

            int charIndex = 5;
            if (charIndex > 0)
            {
            }

            int totalLength = 10;
            if (totalLength is 0)
            {
            }

            int maxThreshold = 100;
            if (maxThreshold > 0)
            {
            }

            int num = 1;
            if (num > 0)
            {
            }

            int numItems = 1;
            if (numItems == 0)
            {
            }

            int numberOfLines = 2;
            if (numberOfLines is 0)
            {
            }

            int NUM_ENTRIES = 3;
            if (NUM_ENTRIES != 0)
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_LocalAndParameter_TimePositionTransforms()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public void M(int time, int position, int translate, int translation, int rotate, int rotation, int scale, int scaling)
        {
            if (time == 0)
            {
            }

            if (position == 0)
            {
            }

            if (translate == 0)
            {
            }

            if (translation == 0)
            {
            }

            if (rotate == 0)
            {
            }

            if (rotation == 0)
            {
            }

            if (scale == 0)
            {
            }

            if (scaling == 0)
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Violation_LocalAndParameter_IncompleteTransformName()
        {
            var test = @"
namespace Test
{
    public class C
    {
        public void M(int translat, int rotat, int scal)
        {
            if (translat == {|#0:0|})
            {
            }

            if (rotat == {|#1:0|})
            {
            }

            if (scal == {|#2:0|})
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test,
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments(arguments: "0"),
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 1).WithArguments(arguments: "0"),
                VerifyCS.Diagnostic(diagnosticId: LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 2).WithArguments(arguments: "0")
            );
        }

        [TestMethod]
        public async Task SMA8021_Compliant_StartEnd_MembersAndPatterns()
        {
            var test = @"
namespace Test
{
    public class Container
    {
        public int Start => 0;
        public int StartIndex { get; set; }
        public int GetEnd() => 0;
        public int EndPos { get; set; }
    }

    public class C
    {
        public void M(Container container, int start, int end, int startPos, int endPos)
        {
            if (start == 0)
            {
            }

            if (end == 0)
            {
            }

            if (startPos == 0)
            {
            }

            if (endPos == 0)
            {
            }

            if (container.Start == 0)
            {
            }

            if (container.StartIndex == 0)
            {
            }

            if (container.GetEnd() == 0)
            {
            }

            if (container.EndPos == 0)
            {
            }

            if (container is { Start: 0 })
            {
            }

            if (container is { EndPos: 0 })
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_Code_MembersAndPatterns()
        {
            var test = @"
namespace Test
{
    public class Container
    {
        public int Code => 0;
        public int ExitCode { get; set; }
        public int GetStatusCode() => 0;
    }

    public class C
    {
        public void M(Container container, int code, int returnCode)
        {
            if (code == 0)
            {
            }

            if (returnCode == 0)
            {
            }

            if (container.Code == 0)
            {
            }

            if (container.ExitCode == 0)
            {
            }

            if (container.GetStatusCode() == 0)
            {
            }

            if (container is { Code: 0 })
            {
            }

            if (container is { ExitCode: 0 })
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_LenPrefix_MembersAndPatterns()
        {
            var test = @"
namespace Test
{
    public class Container
    {
        public int len => 0;
        public int LenItems { get; set; }
        public int LenElements() => 0;
    }

    public class C
    {
        public void M(Container container, int len, int lenStr)
        {
            if (len == 0)
            {
            }

            if (lenStr == 0)
            {
            }

            if (container.len == 0)
            {
            }

            if (container.LenItems == 0)
            {
            }

            if (container.LenElements() == 0)
            {
            }

            if (container is { len: 0 })
            {
            }

            if (container is { LenItems: 0 })
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Compliant_NumPrefix_MembersAndPatterns()
        {
            var test = @"
namespace Test
{
    public class Container
    {
        public int num => 0;
        public int NumItems { get; set; }
        public int NumElements() => 0;
    }

    public class C
    {
        public void M(Container container, int num, int numItems)
        {
            if (num == 0)
            {
            }

            if (numItems == 0)
            {
            }

            if (container.num == 0)
            {
            }

            if (container.NumItems == 0)
            {
            }

            if (container.NumElements() == 0)
            {
            }

            if (container is { num: 0 })
            {
            }

            if (container is { NumItems: 0 })
            {
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA8021_Violation_LenNotAtStart()
        {
            var test = @"
namespace Test
{
    public class Container
    {
        public int myLen => 0;
        public int itemLen { get; set; }
    }

    public class C
    {
        public void M(Container container, int myLen)
        {
            if (myLen == {|#0:0|})
            {
            }

            if (container.itemLen == {|#1:0|})
            {
            }

            if (container is { myLen: {|#2:0|} })
            {
            }
        }
    }
}
";
            var expected0 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(0).WithArguments("0");
            var expected1 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(1).WithArguments("0");
            var expected2 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(2).WithArguments("0");
            await VerifyCS.VerifyAnalyzerAsync(test, expected0, expected1, expected2);
        }

        [TestMethod]
        public async Task SMA8021_Violation_NumNotAtStart()
        {
            var test = @"
namespace Test
{
    public class Container
    {
        public int myNum => 0;
        public int itemNum { get; set; }
    }

    public class C
    {
        public void M(Container container, int myNum)
        {
            if (myNum == {|#0:0|})
            {
            }

            if (container.itemNum == {|#1:0|})
            {
            }

            if (container is { myNum: {|#2:0|} })
            {
            }
        }
    }
}
";
            var expected0 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(0).WithArguments("0");
            var expected1 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(1).WithArguments("0");
            var expected2 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(2).WithArguments("0");
            await VerifyCS.VerifyAnalyzerAsync(test, expected0, expected1, expected2);
        }

        [TestMethod]
        public async Task SMA8021_Violation_BinaryEquals_ZeroLiteralsOfVariousNumericTypes()
        {
            var test = @"
namespace Test
{
    public class CTest
    {
        public void Test(
            double d,
            long l,
            short s,
            byte b,
            uint u,
            ulong ul,
            ushort us,
            sbyte sb,
            decimal m)
        {
            if (d == {|#0:0.0|}) {}
            if (l == {|#1:0L|}) {}
            if (s == (short){|#2:0|}) {}
            if (b == (byte){|#3:0|}) {}
            if (u == {|#4:0U|}) {}
            if (ul == {|#5:0UL|}) {}
            if (us == (ushort){|#6:0|}) {}
            if (sb == (sbyte){|#7:0|}) {}
            if (m == {|#8:0m|}) {}
        }
    }
}
";
            var expected0 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 0).WithArguments("0.0");
            var expected1 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 1).WithArguments("0L");
            var expected2 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 2).WithArguments("0");
            var expected3 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 3).WithArguments("0");
            var expected4 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 4).WithArguments("0U");
            var expected5 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 5).WithArguments("0UL");
            var expected6 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 6).WithArguments("0");
            var expected7 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 7).WithArguments("0");
            var expected8 = VerifyCS.Diagnostic(LiteralBranchAnalyzer.RuleId_LiteralBranchZero).WithLocation(markupKey: 8).WithArguments("0m");

            await VerifyCS.VerifyAnalyzerAsync(test, expected0, expected1, expected2, expected3, expected4, expected5, expected6, expected7, expected8);
        }
    }
}
