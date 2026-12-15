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
        public async Task SMA7051_Compliant_SuppressionComment()
        {
            var source = @"
using System.Linq;

public class C
{
    public void M()
    {
        var source = new[] { 1 };
        // Allow allocation
        Enumerable.ToList(source);
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(source);
        }

        [TestMethod]
        public async Task SMA7051_Compliant_NonmatchingMethodName()
        {
            var source = @"
using System.Linq;

public class C
{
    public void M()
    {
        var source = new[] { 1 };
        Enumerable.Select(source, value => value);
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(source);
        }
    }
}
