// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace SatorImaging.MeticulousAnalyzer.Analysis.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TaskAnalyzer : DiagnosticAnalyzer
    {
        private const string SuppressionComment = "// Don't await";

        public const string RuleId_MissingAwait = "SMA0070";
        private static readonly DiagnosticDescriptor Rule_MissingAwait = new(
            RuleId_MissingAwait,
            new LocalizableResourceString(nameof(Resources.SMA0070_Title), Resources.ResourceManager, typeof(Resources)),
            new LocalizableResourceString(nameof(Resources.SMA0070_MessageFormat), Resources.ResourceManager, typeof(Resources)),
            Core.CategoryPrefix + nameof(TaskAnalyzer),
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: new LocalizableResourceString(nameof(Resources.SMA0070_MessageFormat), Resources.ResourceManager, typeof(Resources), "$type"));

        public const string RuleId_NotAllCodePathsAwait = "SMA0071";
        private static readonly DiagnosticDescriptor Rule_NotAllCodePathsAwait = new(
            RuleId_NotAllCodePathsAwait,
            new LocalizableResourceString(nameof(Resources.SMA0071_Title), Resources.ResourceManager, typeof(Resources)),
            new LocalizableResourceString(nameof(Resources.SMA0071_MessageFormat), Resources.ResourceManager, typeof(Resources)),
            Core.CategoryPrefix + nameof(TaskAnalyzer),
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: new LocalizableResourceString(nameof(Resources.SMA0071_MessageFormat), Resources.ResourceManager, typeof(Resources), "$type"));

        public const string RuleId_ReassignmentMayLoseTask = "SMA0072";
        private static readonly DiagnosticDescriptor Rule_ReassignmentMayLoseTask = new(
            RuleId_ReassignmentMayLoseTask,
            new LocalizableResourceString("SMA0072_Title", Resources.ResourceManager, typeof(Resources)),
            new LocalizableResourceString("SMA0072_MessageFormat", Resources.ResourceManager, typeof(Resources)),
            Core.CategoryPrefix + nameof(TaskAnalyzer),
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: new LocalizableResourceString("SMA0072_MessageFormat", Resources.ResourceManager, typeof(Resources), "$type"));

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
            Rule_MissingAwait,
            Rule_NotAllCodePathsAwait,
            Rule_ReassignmentMayLoseTask
        );

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterOperationAction(AnalyzeVariableDeclarator, OperationKind.VariableDeclarator);
            context.RegisterOperationAction(AnalyzeSimpleAssignment, OperationKind.SimpleAssignment);
            context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
        }

        private static void AnalyzeInvocation(OperationAnalysisContext context)
        {
            if (context.Operation is not IInvocationOperation invocation
                || invocation.Parent is not IExpressionStatementOperation
                || !invocation.Type.IsTaskLikeType())
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                Rule_MissingAwait,
                invocation.Syntax.GetLocation(),
                invocation.Type.ToDiagnosticMessageName()));
        }

        private static void AnalyzeSimpleAssignment(OperationAnalysisContext context)
        {
            if (context.Operation is not ISimpleAssignmentOperation assignment)
            {
                return;
            }

            if (!assignment.Value.Type.IsTaskLikeType())
            {
                return;
            }

            // reassignment is checked by CFG analysis
            if (assignment.Target is not IDiscardOperation)
            {
                return;
            }
            else
            {
                // allow suppression comment on discarding
                if (Core.IsSuppressedByCommentIncludingStatement(assignment.Syntax, SuppressionComment))
                {
                    return;
                }
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule_MissingAwait, assignment.Value.Syntax.GetLocation(), assignment.Target.Syntax.ToString()));
        }

        private static void AnalyzeVariableDeclarator(OperationAnalysisContext context)
        {
            if (context.Operation is not IVariableDeclaratorOperation declarator)
            {
                return;
            }

            var local = declarator.Symbol;
            if (!local.Type.IsTaskLikeType())
            {
                return;
            }

            if (declarator.Syntax is not VariableDeclaratorSyntax syntax)
            {
                return;
            }

            // NOTE: Won't support supressing with discard. e.g. `_ = MyTask();`
            //       --> Declarator -> Declaration -> LocalDeclarationStatement
            if (Core.IsSuppressedByComment(declarator.Parent.Parent.Syntax, SuppressionComment))
            {
                return;
            }

            if (IsTaskAwaitedOrReturned(context, syntax, out var inAllCodePaths, out var repeatedAssignmentLocation))
            {
                if (!inAllCodePaths)
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule_NotAllCodePathsAwait, syntax.Identifier.GetLocation(), local.ToDiagnosticMessageName()));
                }
                return;
            }

            if (repeatedAssignmentLocation != null)
            {
                // Reassignment can lose the previous task, so report it separately from a missing await.
                context.ReportDiagnostic(Diagnostic.Create(Rule_ReassignmentMayLoseTask, repeatedAssignmentLocation, local.ToDiagnosticMessageName()));
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule_MissingAwait, syntax.Identifier.GetLocation(), local.ToDiagnosticMessageName()));
        }

        private static bool IsTaskAwaitedOrReturned(OperationAnalysisContext context, VariableDeclaratorSyntax variableDeclarator, out bool inAllCodePaths, out Location? repeatedAssignmentLocation)
        {
            inAllCodePaths = false;
            repeatedAssignmentLocation = null;

            var enclosingMember = variableDeclarator.Ancestors(ascendOutOfTrivia: false).FirstOrDefault(static x => x is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or AnonymousFunctionExpressionSyntax);
            if (enclosingMember == null)
            {
                return false;
            }

            var semanticModel = context.Operation.SemanticModel;
            if (semanticModel == null)
            {
                return false;
            }

            var localSymbol = (ILocalSymbol?)semanticModel.GetDeclaredSymbol(variableDeclarator);
            if (localSymbol == null)
            {
                return false;
            }

            ControlFlowGraph cfg;
            try
            {
                cfg = ControlFlowGraph.Create(enclosingMember, semanticModel);
            }
            catch
            {
                return false;
            }

            HashSet<int>? handledBlocks = null;
            int declarationBlock = -1;
            int firstAssignmentBlock = -1;
            int assignmentCount = 0;
            int singleAssignmentBlock = -1;
            Location? singleAssignmentLocation = null;
            List<AssignmentExpressionSyntax>? taskAssignments = null;
            var allBlocks = cfg.Blocks;

            for (int i = 0; i < allBlocks.Length; i++)
            {
                var block = allBlocks[i];
                bool isHandled = false;

                int blockOperationCount = block.Operations.Length;
                int operationCount = blockOperationCount;
                if (block.BranchValue != null)
                {
                    operationCount++;
                }

                for (int operationIndex = 0; operationIndex < operationCount; operationIndex++)
                {
                    IOperation op = operationIndex < blockOperationCount
                        ? block.Operations[operationIndex]
                        : block.BranchValue!;
                    if (declarationBlock == -1 && op.Syntax.AncestorsAndSelf().Contains(variableDeclarator))
                    {
                        declarationBlock = i;
                    }

                    foreach (var desc in op.DescendantsAndSelf())
                    {
                        if (declarationBlock == -1
                            && desc is IVariableDeclaratorOperation declaredVariable
                            && SymbolEqualityComparer.Default.Equals(declaredVariable.Symbol, localSymbol))
                        {
                            declarationBlock = i;
                        }

                        if (desc is ISimpleAssignmentOperation assignment
                            && assignment.Target is ILocalReferenceOperation target
                            && SymbolEqualityComparer.Default.Equals(target.Local, localSymbol))
                        {
                            var assignmentSyntax = assignment.Syntax as AssignmentExpressionSyntax;
                            bool canOverwritePreviousTask = false;
                            for (int j = 0, count = taskAssignments?.Count ?? 0; j < count; j++)
                            {
                                if (assignmentSyntax == null
                                    || !AreMutuallyExclusiveAssignments(taskAssignments[j], assignmentSyntax))
                                {
                                    canOverwritePreviousTask = true;
                                    break;
                                }
                            }

                            if (assignmentCount == 0)
                            {
                                firstAssignmentBlock = i;
                            }

                            assignmentCount++;
                            singleAssignmentBlock = i;
                            singleAssignmentLocation = target.Syntax.GetLocation();
                            if (canOverwritePreviousTask)
                            {
                                repeatedAssignmentLocation = singleAssignmentLocation;
                                return false;
                            }

                            if (assignmentSyntax != null)
                            {
                                (taskAssignments ??= new()).Add(assignmentSyntax);
                            }
                        }
                        else if (desc is IAwaitOperation awaitOp)
                        {
                            var operand = awaitOp.Operation.UnwrapConversion();

                            if (operand is ILocalReferenceOperation lr && SymbolEqualityComparer.Default.Equals(lr.Local, localSymbol))
                            {
                                isHandled = true;
                                break;
                            }
                        }
                        else if (desc is IReturnOperation returnOp && returnOp.ReturnedValue != null)
                        {
                            var val = returnOp.ReturnedValue.UnwrapConversion();

                            if (val is ILocalReferenceOperation lr && SymbolEqualityComparer.Default.Equals(lr.Local, localSymbol))
                            {
                                isHandled = true;
                                break;
                            }
                        }
                        else if (desc is ILocalReferenceOperation lr && SymbolEqualityComparer.Default.Equals(lr.Local, localSymbol))
                        {
                            if (op == block.BranchValue && block.FallThroughSuccessor?.Destination?.Kind == BasicBlockKind.Exit)
                            {
                                isHandled = true;
                                break;
                            }
                        }
                    }
                }

                if (isHandled)
                {
                    (handledBlocks ??= new()).Add(i);
                }
            }

            if (singleAssignmentBlock != -1
                && handledBlocks?.Contains(singleAssignmentBlock) != true
                && CanReachAssignmentBeforeHandling(singleAssignmentBlock, allBlocks, handledBlocks))
            {
                repeatedAssignmentLocation = singleAssignmentLocation;
                return false;
            }

            if (variableDeclarator.Initializer == null && assignmentCount == 0)
            {
                inAllCodePaths = true;
                return true;
            }

            if (handledBlocks == null || handledBlocks.Count == 0)
            {
                return false;
            }

            var visited = new HashSet<int>();
            Stack<int>? stack = null;
            if (declarationBlock != -1)
            {
                (stack ??= new()).Push(declarationBlock);
            }
            else if (variableDeclarator.Initializer == null)
            {
                for (int i = 0, count = allBlocks.Length; i < count; i++)
                {
                    var block = allBlocks[i];
                    if (block.FallThroughSuccessor?.Destination?.Ordinal == firstAssignmentBlock
                        || block.ConditionalSuccessor?.Destination?.Ordinal == firstAssignmentBlock)
                    {
                        (stack ??= new()).Push(i);
                    }
                }

                if (stack == null || stack.Count == 0)
                {
                    (stack ??= new()).Push(firstAssignmentBlock);
                }
            }
            else
            {
                return false;
            }

            while (stack != null && stack.Count > 0)
            {
                int currentOrdinal = stack.Pop();
                if (visited.Contains(currentOrdinal))
                {
                    continue;
                }

                if (handledBlocks.Contains(currentOrdinal))
                {
                    continue;
                }

                visited.Add(currentOrdinal);
                var currentBlock = allBlocks[currentOrdinal];

                if (currentBlock.Kind == BasicBlockKind.Exit)
                {
                    inAllCodePaths = false;
                    return true;
                }

                if (currentBlock.FallThroughSuccessor?.Destination != null)
                {
                    stack.Push(currentBlock.FallThroughSuccessor.Destination.Ordinal);
                }

                if (currentBlock.ConditionalSuccessor?.Destination != null)
                {
                    stack.Push(currentBlock.ConditionalSuccessor.Destination.Ordinal);
                }
            }

            inAllCodePaths = true;
            return true;
        }

        private static bool CanReachAssignmentBeforeHandling(int assignmentBlock, ImmutableArray<BasicBlock> blocks, HashSet<int>? handledBlocks)
        {
            var visited = new HashSet<int>();
            Stack<int>? stack = null;
            PushSuccessors(blocks[assignmentBlock], ref stack, handledBlocks);

            while (stack != null && stack.Count > 0)
            {
                int currentOrdinal = stack.Pop();
                if (currentOrdinal == assignmentBlock)
                {
                    return true;
                }

                if (handledBlocks?.Contains(currentOrdinal) == true || !visited.Add(currentOrdinal))
                {
                    continue;
                }

                var currentBlock = blocks[currentOrdinal];
                PushSuccessors(currentBlock, ref stack, handledBlocks);
            }

            return false;
        }

        private static bool AreMutuallyExclusiveAssignments(AssignmentExpressionSyntax first, AssignmentExpressionSyntax second)
        {
            foreach (var ifStatement in first.Ancestors(ascendOutOfTrivia: false).OfType<IfStatementSyntax>())
            {
                bool firstInThen = ifStatement.Statement.Span.Contains(first.Span);
                bool firstInElse = ifStatement.Else?.Statement.Span.Contains(first.Span) == true;
                bool secondInThen = ifStatement.Statement.Span.Contains(second.Span);
                bool secondInElse = ifStatement.Else?.Statement.Span.Contains(second.Span) == true;

                if ((firstInThen && secondInElse) || (firstInElse && secondInThen))
                {
                    return true;
                }
            }

            return false;
        }

        private static void PushSuccessors(BasicBlock block, ref Stack<int>? stack, HashSet<int>? handledBlocks)
        {
            // Constant-condition loops such as do/while(false) are intentionally treated as repeatable.
            PushBranch(block.FallThroughSuccessor, ref stack, handledBlocks);
            PushBranch(block.ConditionalSuccessor, ref stack, handledBlocks);
        }

        private static void PushBranch(ControlFlowBranch? branch, ref Stack<int>? stack, HashSet<int>? handledBlocks)
        {
            if (branch == null)
            {
                return;
            }

            bool isHandledInFinally = false;
            foreach (var finallyRegion in branch.FinallyRegions)
            {
                for (int i = finallyRegion.FirstBlockOrdinal; i <= finallyRegion.LastBlockOrdinal; i++)
                {
                    if (handledBlocks?.Contains(i) == true)
                    {
                        isHandledInFinally = true;
                        break;
                    }
                }

                if (isHandledInFinally)
                {
                    break;
                }
            }

            if (!isHandledInFinally && branch.Destination != null)
            {
                (stack ??= new()).Push(branch.Destination.Ordinal);
            }

            for (int i = branch.FinallyRegions.Length - 1; i >= 0; i--)
            {
                (stack ??= new()).Push(branch.FinallyRegions[i].FirstBlockOrdinal);
            }
        }
    }
}
