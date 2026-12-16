// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System.Threading.Tasks;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpAnalyzerVerifier<CollectionAllocationAnalyzer>;

    [TestClass]
    public class SMA7051_CollectionAllocationAnalyzerTests
    {
        [TestMethod]
        public async Task SMA7051_Violation_CollectionMethodNamePrefixes()
        {
            var source = @"
public class C
{
    public static void ToArray() { }
    public static void ToDictionary() { }
    public static void ToHashSet() { }
    public static void ToList() { }
    public static void ToArraySegment() { }

    public void M()
    {
        {|#0:ToArray()|};
        {|#1:ToDictionary()|};
        {|#2:ToHashSet()|};
        {|#3:ToList()|};
        {|#4:ToArraySegment()|};
    }
}
";
            var expected = new[]
            {
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(0).WithArguments("ToArray"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(1).WithArguments("ToDictionary"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(2).WithArguments("ToHashSet"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(3).WithArguments("ToList"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(4).WithArguments("ToArraySegment"),
            };
            await VerifyCS.VerifyAnalyzerAsync(source, expected);
        }

        [TestMethod]
        public async Task SMA7051_Violation_StaticCollectionMethodCalls()
        {
            var source = @"
using System.Linq;

public static class CollectionConversions
{
    public static void ToArraySegment<T>(T[] source) { }
}

public class C
{
    public void M()
    {
        var source = new[] { 1 };

        {|#0:Enumerable.ToArray(source)|};
        {|#1:Enumerable.ToDictionary(source, value => value)|};
        {|#2:Enumerable.ToHashSet(source)|};
        {|#3:Enumerable.ToList(source)|};

        {|#4:CollectionConversions.ToArraySegment(source)|};

        {|#5:source.ToArray()|};
        {|#6:source.ToDictionary(value => value)|};
        {|#7:source.ToHashSet()|};
        {|#8:source.ToList()|};
    }
}
";
            var expected = new[]
            {
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(0).WithArguments("ToArray"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(1).WithArguments("ToDictionary"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(2).WithArguments("ToHashSet"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(3).WithArguments("ToList"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(4).WithArguments("ToArraySegment"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(5).WithArguments("ToArray"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(6).WithArguments("ToDictionary"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(7).WithArguments("ToHashSet"),
                VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation).WithLocation(8).WithArguments("ToList"),
            };
            await VerifyCS.VerifyAnalyzerAsync(source, expected);
        }

        [TestMethod]
        public async Task SMA7051_Compliant_SuppressionComment()
        {
            var source = @"
public class C
{
    public static object[] ToList() => new object[0];

    public void M()
    {
        // Allow allocation
        ToList();

        // Allow allocation
        _ = ToList();
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(source);
        }

        [TestMethod]
        public async Task SMA7051_Compliant_NonmatchingMethodName()
        {
            var source = @"
public class C
{
    public static object[] List() => new object[0];

    public void M()
    {
        List();
        _ = List();
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(source);
        }

        [TestMethod]
        public async Task SMA7051_Compliant_InstanceMethodCallWithNonmatchingName()
        {
            var source = @"
public class C
{
    public object[] List() => new object[0];

    public void M()
    {
        var some = new C();
        some.List();
        _ = some.List();
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(source);
        }

        [TestMethod]
        public async Task SMA7051_Violation_InstanceMethodCall()
        {
            var source = @"
public class C
{
    public object[] ToList() => new object[0];

    public void M()
    {
        var some = new C();
        {|#0:some.ToList()|};

        // Allow allocation
        some.ToList();

        // Allow allocation
        _ = some.ToList();
    }
}
";
            var expected = VerifyCS.Diagnostic(CollectionAllocationAnalyzer.RuleId_CollectionAllocation)
                .WithLocation(0)
                .WithArguments("ToList");
            await VerifyCS.VerifyAnalyzerAsync(source, expected);
        }
    }
}
