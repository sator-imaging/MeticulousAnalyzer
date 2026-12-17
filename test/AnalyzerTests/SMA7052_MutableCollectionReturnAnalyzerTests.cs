// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System.Threading.Tasks;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpAnalyzerVerifier<MutableCollectionReturnAnalyzer>;

    [TestClass]
    public class SMA7052_MutableCollectionReturnAnalyzerTests
    {
        [TestMethod]
        public async Task SMA7052_Violation_PublicMethodPropertyAndIndexer()
        {
            var source = @"
using System.Collections.Generic;

public class C
{
    public {|#0:List|}<int> Method() => null;
    public {|#1:List|}<int> Property => null;
    public {|#2:List|}<int> this[int index] => null;
}
";
            var expected = new[]
            {
                VerifyCS.Diagnostic(MutableCollectionReturnAnalyzer.RuleId_AvoidExposingMutableCollection).WithLocation(0),
                VerifyCS.Diagnostic(MutableCollectionReturnAnalyzer.RuleId_AvoidExposingMutableCollection).WithLocation(1),
                VerifyCS.Diagnostic(MutableCollectionReturnAnalyzer.RuleId_AvoidExposingMutableCollection).WithLocation(2),
            };
            await VerifyCS.VerifyAnalyzerAsync(source, expected);
        }

        [TestMethod]
        public async Task SMA7052_Violation_TupleElementAndUserDefinedCollection()
        {
            var source = @"
using System.Collections.Generic;

public class CustomCollection : List<int> { }

public class C
{
    public ({|#0:List|}<int> list, bool condition) Method() => (null, false);
    public {|#1:CustomCollection|} Property => null;
}
";
            var expected = new[]
            {
                VerifyCS.Diagnostic(MutableCollectionReturnAnalyzer.RuleId_AvoidExposingMutableCollection).WithLocation(0),
                VerifyCS.Diagnostic(MutableCollectionReturnAnalyzer.RuleId_AvoidExposingMutableCollection).WithLocation(1),
            };
            await VerifyCS.VerifyAnalyzerAsync(source, expected);
        }

        [TestMethod]
        public async Task SMA7052_Violation_NonGenericCollection()
        {
            var source = @"
using System.Collections;

public class C
{
    public {|#0:ICollection|} Method() => null;
    public {|#1:ArrayList|} Property => null;
}
";
            var expected = new[]
            {
                VerifyCS.Diagnostic(MutableCollectionReturnAnalyzer.RuleId_AvoidExposingMutableCollection).WithLocation(0),
                VerifyCS.Diagnostic(MutableCollectionReturnAnalyzer.RuleId_AvoidExposingMutableCollection).WithLocation(1),
            };
            await VerifyCS.VerifyAnalyzerAsync(source, expected);
        }

        [TestMethod]
        public async Task SMA7052_Compliant_SuppressionCommentAndReadOnlyReturnType()
        {
            var source = @"
using System.Collections.Generic;

public class C
{
    // Allow exposing mutable collection
    public List<int> Suppressed() => null;

    public IReadOnlyList<int> ReadOnly() => null;

    private List<int> Private() => null;
}
";
            await VerifyCS.VerifyAnalyzerAsync(source);
        }
    }
}
