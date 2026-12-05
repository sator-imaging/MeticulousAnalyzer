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

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
            Rule_MissingAwait,
            Rule_NotAllCodePathsAwait
        );

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterOperationAction(AnalyzeVariableDeclarator, OperationKind.VariableDeclarator);
            context.RegisterOperationAction(AnalyzeSimpleAssignment, OperationKind.SimpleAssignment);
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
                if (IsFirstAssignment(context, assignment))
                {
                    return;
                }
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

        private static bool IsFirstAssignment(OperationAnalysisContext context, ISimpleAssignmentOperation assignment)
        {
            if (assignment.Target is not ILocalReferenceOperation localReference)
            {
                return false;
            }

            var enclosingMember = assignment.Syntax.Ancestors().FirstOrDefault(static x => x is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or AnonymousFunctionExpressionSyntax);
            var semanticModel = context.Operation.SemanticModel;
            if (enclosingMember == null || semanticModel == null)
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

            var visited = new HashSet<(int Ordinal, bool HasPreviousAssignment)>();
            var stack = new Stack<(int Ordinal, bool HasPreviousAssignment)>();
            bool foundFirstAssignment = false;
            stack.Push((0, false));

            while (stack.Count > 0)
            {
                var (ordinal, hasPreviousAssignment) = stack.Pop();
                if (!visited.Add((ordinal, hasPreviousAssignment)))
                {
                    continue;
                }

                var block = cfg.Blocks[ordinal];
                var operations = new List<IOperation>(block.Operations.Length + 1);
                foreach (var op in block.Operations)
                {
                    operations.Add(op);
                }

                if (block.BranchValue != null)
                {
                    operations.Add(block.BranchValue);
                }

                bool reachedAssignment = false;
                foreach (var op in operations)
                {
                    foreach (var descendant in op.DescendantsAndSelf())
                    {
                        if (descendant is IVariableDeclaratorOperation declarator
                            && declarator.Initializer != null
                            && SymbolEqualityComparer.Default.Equals(declarator.Symbol, localReference.Local))
                        {
                            hasPreviousAssignment = true;
                        }
                        else if (descendant is ISimpleAssignmentOperation simpleAssignment
                            && simpleAssignment.Target is ILocalReferenceOperation target
                            && SymbolEqualityComparer.Default.Equals(target.Local, localReference.Local))
                        {
                            if (simpleAssignment.Syntax.Span == assignment.Syntax.Span
                                && simpleAssignment.Syntax.SyntaxTree == assignment.Syntax.SyntaxTree)
                            {
                                if (hasPreviousAssignment)
                                {
                                    return false;
                                }

                                reachedAssignment = true;
                                break;
                            }

                            hasPreviousAssignment = true;
                        }
                    }

                    if (reachedAssignment)
                    {
                        break;
                    }
                }

                if (reachedAssignment)
                {
                    foundFirstAssignment = true;
                    continue;
                }

                if (block.FallThroughSuccessor != null)
                {
                    stack.Push((block.FallThroughSuccessor.Destination.Ordinal, hasPreviousAssignment));
                }

                if (block.ConditionalSuccessor != null)
                {
                    stack.Push((block.ConditionalSuccessor.Destination.Ordinal, hasPreviousAssignment));
                }
            }

            return foundFirstAssignment;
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

            if (syntax.Initializer == null)
            {
                return;
            }

            // NOTE: Won't support supressing with discard. e.g. `_ = MyTask();`
            //       --> Declarator -> Declaration -> LocalDeclarationStatement
            if (Core.IsSuppressedByComment(declarator.Parent.Parent.Syntax, SuppressionComment))
            {
                return;
            }

            if (IsTaskAwaitedOrReturned(context, syntax, out var inAllCodePaths))
            {
                if (!inAllCodePaths)
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule_NotAllCodePathsAwait, syntax.Identifier.GetLocation(), local.ToDiagnosticMessageName()));
                }
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule_MissingAwait, syntax.Identifier.GetLocation(), local.ToDiagnosticMessageName()));
        }

        private static bool IsTaskAwaitedOrReturned(OperationAnalysisContext context, VariableDeclaratorSyntax variableDeclarator, out bool inAllCodePaths)
        {
            inAllCodePaths = false;

            var enclosingMember = variableDeclarator.Ancestors().FirstOrDefault(static x => x is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or AnonymousFunctionExpressionSyntax);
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
            var allBlocks = cfg.Blocks;

            for (int i = 0; i < allBlocks.Length; i++)
            {
                var block = allBlocks[i];
                bool isHandled = false;

                var operations = new List<IOperation>(block.Operations.Length + 1);
                foreach (var op in block.Operations)
                {
                    operations.Add(op);
                }

                if (block.BranchValue != null)
                {
                    operations.Add(block.BranchValue);
                }

                foreach (var op in operations)
                {
                    if (declarationBlock == -1 && op.Syntax.AncestorsAndSelf().Contains(variableDeclarator))
                    {
                        declarationBlock = i;
                    }

                    foreach (var desc in op.DescendantsAndSelf())
                    {
                        if (desc is IAwaitOperation awaitOp)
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
                            if (op == block.BranchValue && block.FallThroughSuccessor?.Destination.Kind == BasicBlockKind.Exit)
                            {
                                isHandled = true;
                                break;
                            }
                        }
                    }
                    if (isHandled)
                    {
                        break;
                    }
                }

                if (isHandled)
                {
                    (handledBlocks ??= new()).Add(i);
                }
            }

            if (handledBlocks == null || handledBlocks.Count == 0)
            {
                return false;
            }

            if (declarationBlock == -1)
            {
                return false;
            }

            var visited = new HashSet<int>();
            var stack = new Stack<int>();
            stack.Push(declarationBlock);

            do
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

                if (currentBlock.FallThroughSuccessor != null)
                {
                    stack.Push(currentBlock.FallThroughSuccessor.Destination.Ordinal);
                }

                if (currentBlock.ConditionalSuccessor != null)
                {
                    stack.Push(currentBlock.ConditionalSuccessor.Destination.Ordinal);
                }
            }
            while (stack.Count > 0);

            inAllCodePaths = true;
            return true;
        }
    }
}
