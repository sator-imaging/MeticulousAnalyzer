// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.VisualStudio.TestTools.UnitTesting;
using SatorImaging.MeticulousAnalyzer.Analysis.Analyzers;
using System.Threading.Tasks;
using VerifyCS = SatorImaging.MeticulousAnalyzer.Tests.CSharpCodeFixVerifier<
    SatorImaging.MeticulousAnalyzer.Analysis.Analyzers.TaskAnalyzer,
    Microsoft.CodeAnalysis.Testing.EmptyCodeFixProvider>;

namespace SatorImaging.MeticulousAnalyzer.Tests.AnalyzerTests
{
    [TestClass]
    public class SMA0070_TaskAnalyzerTests_ControlFlowGraph
    {
        [TestMethod]
        public async Task SMA0070_Compliant_Task_Unassigned()
        {
            var test = @"
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        void Method()
        {
            Task t;
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA0071_Violation_Task_AwaitedOnSomeAssignmentPaths()
        {
            var test = @"
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        async Task Method(bool condition)
        {
            Task {|#0:t|};
            if (condition)
            {
                t = Task.Run(() => {});
                await t;
            }
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(TaskAnalyzer.RuleId_NotAllCodePathsAwait)
                .WithLocation(markupKey: 0)
                .WithArguments("t");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0070_Compliant_Task_NoInitializer()
        {
            var test = @"
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        async Task Method()
        {
            Task t;
            t = Task.Run(() => {});
            await t;
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA0070_Compliant_Task_AssignedInMutuallyExclusiveBranches()
        {
            var test = @"
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        Task Method(bool condition)
        {
            Task t;
            if (condition)
            {
                t = Task.Run(() => {});
            }
            else
            {
                t = Task.Run(() => {});
            }

            return t;
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA0072_Violation_Task_ReassignedAfterAwait()
        {
            var test = @"
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        async Task Method()
        {
            Task t;
            t = Task.Run(() => {});
            await t;
            {|#0:t|} = Task.Run(() => {});
            await t;
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(TaskAnalyzer.RuleId_ReassignmentMayLoseTask)
                .WithLocation(markupKey: 0)
                .WithArguments("t");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0072_Violation_Task_ReassignedAfterAwait_SuppressionComment()
        {
            var test = @"
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        async Task Method()
        {
            Task t;
            t = Task.Run(() => {});
            await t;
            // Don't await
            {|#0:t|} = Task.Run(() => {});
            await t;
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(TaskAnalyzer.RuleId_ReassignmentMayLoseTask)
                .WithLocation(markupKey: 0)
                .WithArguments("t");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0072_Compliant_TaskDeclaredInsideLoop()
        {
            var test = @"
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        async Task Method(bool condition)
        {
            while (condition)
            {
                Task t = Task.Run(() => {});
                await t;
            }
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA0072_Violation_TaskReassignedInsideLoop()
        {
            var test = @"
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        async Task Method(bool condition)
        {
            while (condition)
            {
                Task t;
                t = Task.Run(() => {});
                {|#0:t|} = Task.Run(() => {});
                await t;
            }
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(TaskAnalyzer.RuleId_ReassignmentMayLoseTask)
                .WithLocation(markupKey: 0)
                .WithArguments("t");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0072_Violation_Task_ReassignedInLoopBeforeReturn()
        {
            var test = @"
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        Task Method(int count)
        {
            Task t;
            do
            {
                {|#0:t|} = Task.Run(() => {});
            } while (--count > 0);
            return t;
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(TaskAnalyzer.RuleId_ReassignmentMayLoseTask)
                .WithLocation(markupKey: 0)
                .WithArguments("t");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0072_Violation_Task_ReassignedInConstantFalseLoop()
        {
            // Constant-false loops are intentionally treated as repeatable rather than specially analyzed.
            var test = @"
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        Task Method()
        {
            Task t;
            do
            {
                {|#0:t|} = Task.Run(() => {});
            } while (false);
            return t;
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(TaskAnalyzer.RuleId_ReassignmentMayLoseTask)
                .WithLocation(markupKey: 0)
                .WithArguments("t");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0070_Compliant_Task_AwaitedInFinallyBeforeLoopReassignment()
        {
            var test = @"
using System;
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        async Task Method(bool condition)
        {
            Task t;
            do
            {
                t = Task.Run(() => {});
                try
                {
                    Console.WriteLine();
                }
                finally
                {
                    await t;
                }
            } while (condition);
            await t;
        }
    }
}
";
            await VerifyCS.VerifyAnalyzerAsync(test);
        }

        [TestMethod]
        public async Task SMA0072_Violation_Task_ReassignedAfterFinallyWithoutAwait()
        {
            var test = @"
using System;
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        Task Method(bool condition)
        {
            Task t;
            do
            {
                {|#0:t|} = Task.Run(() => {});
                try
                {
                    Console.WriteLine();
                }
                finally
                {
                    Console.WriteLine();
                }
            } while (condition);
            return t;
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(TaskAnalyzer.RuleId_ReassignmentMayLoseTask)
                .WithLocation(markupKey: 0)
                .WithArguments("t");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }

        [TestMethod]
        public async Task SMA0070_Violation_Task_AssignmentBeforeThrow()
        {
            var test = @"
using System;
using System.Threading.Tasks;

namespace Test
{
    class Program
    {
        Task Method()
        {
            Task {|#0:t|};
            t = Task.Run(() => {});
            throw new Exception();
        }
    }
}
";
            var expected = VerifyCS.Diagnostic(TaskAnalyzer.RuleId_MissingAwait)
                .WithLocation(markupKey: 0)
                .WithArguments("t");
            await VerifyCS.VerifyAnalyzerAsync(test, expected);
        }
    }
}
