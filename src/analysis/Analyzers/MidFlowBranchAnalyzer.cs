// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using System;
using System.Collections.Immutable;

namespace SatorImaging.MeticulousAnalyzer.Analysis.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class MidFlowBranchAnalyzer : DiagnosticAnalyzer
    {
        public const string RuleId_MidFlowBranch = "SMA8030";
        public const string RuleId_StateChangeInEarlyReturn = "SMA8031";
        public const string RuleId_NonLocalExitFromLoop = "SMA8032";

        public const string MarkerComment = "// Early exit";
        private const string SuppressionComment_NonLocalExitFromLoop = "// Allow non-local exit from loop";

        private static readonly DiagnosticDescriptor Rule = new(
            RuleId_MidFlowBranch,
            new LocalizableResourceString(nameof(Resources.SMA8030_Title), Resources.ResourceManager, typeof(Resources)),
            new LocalizableResourceString(nameof(Resources.SMA8030_MessageFormat), Resources.ResourceManager, typeof(Resources)),
            Core.CategoryPrefix + nameof(MidFlowBranchAnalyzer),
            DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: new LocalizableResourceString(nameof(Resources.SMA8030_MessageFormat), Resources.ResourceManager, typeof(Resources)));

        private static readonly DiagnosticDescriptor Rule_StateChangeInEarlyReturn = new(
            RuleId_StateChangeInEarlyReturn,
            new LocalizableResourceString(nameof(Resources.SMA8031_Title), Resources.ResourceManager, typeof(Resources)),
            new LocalizableResourceString(nameof(Resources.SMA8031_MessageFormat), Resources.ResourceManager, typeof(Resources)),
            Core.CategoryPrefix + nameof(MidFlowBranchAnalyzer),
            DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: new LocalizableResourceString(nameof(Resources.SMA8031_MessageFormat), Resources.ResourceManager, typeof(Resources)));

        private static readonly DiagnosticDescriptor Rule_NonLocalExitFromLoop = new(
            RuleId_NonLocalExitFromLoop,
            new LocalizableResourceString(nameof(Resources.SMA8032_Title), Resources.ResourceManager, typeof(Resources)),
            new LocalizableResourceString(nameof(Resources.SMA8032_MessageFormat), Resources.ResourceManager, typeof(Resources)),
            Core.CategoryPrefix + nameof(MidFlowBranchAnalyzer),
            DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: new LocalizableResourceString(nameof(Resources.SMA8032_MessageFormat), Resources.ResourceManager, typeof(Resources)));

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule, Rule_StateChangeInEarlyReturn, Rule_NonLocalExitFromLoop);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterSyntaxNodeAction(AnalyzeBlock, SyntaxKind.Block);

            // Yield statements are exempted. Yielding in the loop is natural.
            context.RegisterSyntaxNodeAction(AnalyzeNonLocalExitInLoop,
                SyntaxKind.ReturnStatement,
                SyntaxKind.ThrowStatement,
                SyntaxKind.ThrowExpression);
        }

        private static void AnalyzeBlock(SyntaxNodeAnalysisContext context)
        {
            if (context.Node is not BlockSyntax block)
                return;

            bool isRootBlockComputed = false;
            bool isRootBlock = false;
            bool isMainFlowStarted = false;
            bool hasDeclarationInCurrentSequence = false;
            bool hasSeenIf = false;

            for (int i = 0, count = block.Statements.Count; i < count; i++)
            {
                var statement = block.Statements[i];

                // Empty labeled statements do not participate in early-exit block detection.
                if (statement is LabeledStatementSyntax labeledStatement &&
                    labeledStatement.Statement is EmptyStatementSyntax)
                {
                    continue;
                }

                if (statement is EmptyStatementSyntax)
                {
                    continue;
                }

                if (statement is LocalDeclarationStatementSyntax ||
                    (statement is ExpressionStatementSyntax exprStmt && exprStmt.Expression is AssignmentExpressionSyntax assign && IsTupleDeclaration(assign)))
                {
                    if (isMainFlowStarted)
                    {
                        continue;
                    }

                    if (hasDeclarationInCurrentSequence && hasSeenIf)
                    {
                        isMainFlowStarted = true;
                    }
                    else
                    {
                        hasDeclarationInCurrentSequence = true;
                    }
                    continue;
                }

                if (!hasSeenIf &&
                    statement is ExpressionStatementSyntax earlyExitExprStmt &&
                    earlyExitExprStmt.Expression is InvocationExpressionSyntax earlyExitInvocation &&
                    IsEarlyExitInvocation(earlyExitInvocation))
                {
                    continue;
                }

                if (statement is IfStatementSyntax ifStmt)
                {
                    hasSeenIf = true;
                    if (ifStmt.Else != null)
                    {
                        isMainFlowStarted = true;
                    }
                    else if (HasEarlyExitMarker(ifStmt))  // Marker is valid only on else-less statement
                    {
                        isMainFlowStarted = false;
                    }

                    if (!isRootBlockComputed)
                    {
                        isRootBlockComputed = true;
                        isRootBlock = IsMethodLikeOrLoopSyntax(block.Parent) || IsLastTryStatementBlock(block);
                    }

                    bool isLastInRootBlock = isRootBlock && i == count - 1;

                    if (isMainFlowStarted && !isLastInRootBlock)
                    {
                        CheckAndReportMidFlowBranches(context, ifStmt);
                    }
                    else if (!isLastInRootBlock)
                    {
                        CheckStateChangeInEarlyReturnIf(context, ifStmt);

                        if (ContainsBranch(ifStmt))
                        {
                            hasDeclarationInCurrentSequence = false;
                        }
                    }
                }
                else
                {
                    isMainFlowStarted = true;
                }
            }
        }

        private static bool IsEarlyExitInvocation(InvocationExpressionSyntax invocation)
        {
            var name = invocation.Expression switch
            {
                SimpleNameSyntax simpleName => simpleName.Identifier.ValueText,
                MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
                MemberBindingExpressionSyntax memberBinding => memberBinding.Name.Identifier.ValueText,
                _ => null,
            };

            return name != null
                && (
                    name.StartsWith("Throw", StringComparison.Ordinal) ||
                    name.StartsWith("Assert", StringComparison.Ordinal)
                );
        }

        private static void AnalyzeNonLocalExitInLoop(SyntaxNodeAnalysisContext context)
        {
            if (!IsInsideLoop(context.Node, out bool isLastStatement, out var loopStatement))
                return;

            if (isLastStatement && IsFollowedByNonLocalExitOrLastStatement(loopStatement))
                return;

            if (HasNonLocalExitSuppression(context.Node))
                return;

            var location = GetBranchLocation(context.Node) ?? context.Node.GetLocation();
            context.ReportDiagnostic(Diagnostic.Create(Rule_NonLocalExitFromLoop, location));
        }

        private static bool IsInsideLoop(SyntaxNode node, out bool isLastStatement, out StatementSyntax? loopStatement)
        {
            isLastStatement = true;
            loopStatement = null;

            var current = node;
            do
            {
                var parent = current.Parent;

                if (parent is BlockSyntax block)
                {
                    if (block.Statements[block.Statements.Count - 1] != current)
                    {
                        isLastStatement = false;
                    }
                }

                if (IsMethodLikeSyntax(parent))
                {
                    return false;
                }

                if (IsLoopSyntax(parent))
                {
                    loopStatement = parent as StatementSyntax;
                    return true;
                }

                current = parent;
            }
            while (current != null);

            return false;
        }

        private static bool IsFollowedByNonLocalExitOrLastStatement(StatementSyntax? loopStatement)
        {
            if (loopStatement?.Parent is not BlockSyntax parentBlock)
                return false;

            int count = parentBlock.Statements.Count;
            if (count < 2 || parentBlock.Statements[count - 2] != loopStatement)
            {
                if (count != 0 && parentBlock.Statements[count - 1] == loopStatement && IsMethodLikeSyntax(parentBlock.Parent))
                    return true;

                return false;
            }

            var nextStatement = parentBlock.Statements[count - 1];

            // Don't support throw expression (`?? throw`) as it may or may not throw.
            return nextStatement is ReturnStatementSyntax or ThrowStatementSyntax;
        }

        private static bool IsLoopSyntax(SyntaxNode? node)
        {
            return node is ForStatementSyntax
                or ForEachStatementSyntax
                or ForEachVariableStatementSyntax
                or WhileStatementSyntax
                or DoStatementSyntax;
        }

        private static bool IsMethodLikeSyntax(SyntaxNode? node)
        {
            return node is BaseMethodDeclarationSyntax
                or LocalFunctionStatementSyntax
                or AccessorDeclarationSyntax
                or AnonymousFunctionExpressionSyntax;
        }

        private static bool HasNonLocalExitSuppression(SyntaxNode node)
        {
            SyntaxNode targetNode = node is ThrowExpressionSyntax throwExpr
                ? throwExpr.FirstAncestorOrSelf<StatementSyntax>(ascendOutOfTrivia: false) ?? node
                : node;

            var comment = Core.GetFirstSingleLineCommentTrivia(targetNode);

            return comment.Span.Length >= SuppressionComment_NonLocalExitFromLoop.Length
                && comment.ToString().StartsWith(SuppressionComment_NonLocalExitFromLoop, System.StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasEarlyExitMarker(IfStatementSyntax ifStmt)
        {
            var comment = Core.GetFirstSingleLineCommentTrivia(ifStmt);

            // SyntaxTrivia and TextSpan are struct. `!= default` invokes Equals including nested structs' Equals.
            // Checking Length is enough and efficient.
            return comment.Span.Length >= MarkerComment.Length
                && comment.ToString().StartsWith(MarkerComment, System.StringComparison.OrdinalIgnoreCase);
        }

        private static void CheckStateChangeInEarlyReturnIf(SyntaxNodeAnalysisContext context, IfStatementSyntax ifStmt)
        {
            if (ifStmt.Statement is BlockSyntax ifBlock)
            {
                CheckEarlyReturnBlock(context, ifBlock);
            }

            if (ifStmt.Else != null)
            {
                if (ifStmt.Else.Statement is IfStatementSyntax elseIf)
                {
                    CheckStateChangeInEarlyReturnIf(context, elseIf);
                }
                else if (ifStmt.Else.Statement is BlockSyntax elseBlock)
                {
                    CheckEarlyReturnBlock(context, elseBlock);
                }
            }
        }

        private static void CheckEarlyReturnBlock(SyntaxNodeAnalysisContext context, BlockSyntax block)
        {
            bool hasDisallowedStatement = false;
            int methodCallCount = 0;

            foreach (var statement in block.Statements)
            {
                // An if directive without an exit or branching statement is an allowed early-exit-block declaration.
                if (statement is IfStatementSyntax ifStmt && !ContainsBranch(ifStmt))
                {
                    continue;
                }

                var branchLoc = GetBranchLocation(statement);
                if (branchLoc != null)
                {
                    if (hasDisallowedStatement)
                    {
                        context.ReportDiagnostic(Diagnostic.Create(Rule_StateChangeInEarlyReturn, branchLoc));
                    }
                    break;
                }

                if (hasDisallowedStatement)
                {
                    continue;
                }

                if (statement is EmptyStatementSyntax)
                {
                    continue;
                }
                else if (statement is LocalDeclarationStatementSyntax)
                {
                    continue;
                }
                else if (statement is ExpressionStatementSyntax exprStmt)
                {
                    if (exprStmt.Expression is AssignmentExpressionSyntax assign)
                    {
                        if (IsMethodCall(assign.Right))
                        {
                            methodCallCount++;
                            if (methodCallCount > 1)
                            {
                                hasDisallowedStatement = true;
                            }
                        }

                        if (hasDisallowedStatement)
                        {
                            continue;
                        }

                        if (context.SemanticModel.GetOperation(assign) is ISimpleAssignmentOperation { Target: IDiscardOperation })
                        {
                            continue;
                        }

                        if (IsTupleDeclaration(assign) || IsOutParameterAssignment(context, assign))
                        {
                            continue;
                        }
                    }

                    if (IsMethodCall(exprStmt.Expression))
                    {
                        methodCallCount++;
                        if (methodCallCount > 1)
                        {
                            hasDisallowedStatement = true;
                        }
                        continue;
                    }
                }

                hasDisallowedStatement = true;
            }
        }

        private static bool IsMethodCall(ExpressionSyntax expression)
        {
            // Only simple invocation, conditional-access, and await forms are supported intentionally.
            if (expression is InvocationExpressionSyntax)
            {
                return true;
            }

            if (expression is ConditionalAccessExpressionSyntax conditionalAccess)
            {
                return IsMethodCall(conditionalAccess.WhenNotNull);
            }

            if (expression is AwaitExpressionSyntax awaitExpr)
            {
                return IsMethodCall(awaitExpr.Expression);
            }

            return false;
        }

        private static Location? GetBranchLocation(SyntaxNode node)
        {
            return node switch
            {
                ReturnStatementSyntax returnStmt => returnStmt.ReturnKeyword.GetLocation(),
                ThrowStatementSyntax throwStmt => throwStmt.ThrowKeyword.GetLocation(),
                ThrowExpressionSyntax throwExpr => throwExpr.ThrowKeyword.GetLocation(),
                ContinueStatementSyntax continueStmt => continueStmt.ContinueKeyword.GetLocation(),
                BreakStatementSyntax breakStmt => breakStmt.BreakKeyword.GetLocation(),
                GotoStatementSyntax gotoStmt => gotoStmt.GotoKeyword.GetLocation(),
                YieldStatementSyntax yieldStmt => yieldStmt.YieldKeyword.GetLocation(),
                _ => null,
            };
        }

        private static bool IsOutParameterAssignment(SyntaxNodeAnalysisContext context, AssignmentExpressionSyntax assign)
        {
            if (assign.Left is TupleExpressionSyntax)
            {
                return false;
            }

            var symbol = context.SemanticModel.GetSymbolInfo(assign.Left).Symbol;
            return symbol is IParameterSymbol param && param.RefKind == RefKind.Out;
        }

        private static bool IsTupleDeclaration(AssignmentExpressionSyntax syntax)
        {
            if (syntax.Left is TupleExpressionSyntax tuple)
            {
                foreach (var arg in tuple.Arguments)
                {
                    if (arg.Expression is not DeclarationExpressionSyntax)
                    {
                        return false;
                    }
                }

                return true;
            }

            return syntax.Left is DeclarationExpressionSyntax;
        }

        private static bool ShouldDescendInto(SyntaxNode node)
        {
            return !IsMethodLikeSyntax(node) && !IsLoopSyntax(node);
        }

        private static bool ContainsBranch(SyntaxNode node)
        {
            if (node is ReturnStatementSyntax or ThrowStatementSyntax or ThrowExpressionSyntax or ContinueStatementSyntax or BreakStatementSyntax or GotoStatementSyntax or YieldStatementSyntax)
                return true;

            foreach (var descendant in node.DescendantNodes(static x => ShouldDescendInto(x)))
            {
                if (descendant is ReturnStatementSyntax or ThrowStatementSyntax or ThrowExpressionSyntax or ContinueStatementSyntax or BreakStatementSyntax or GotoStatementSyntax or YieldStatementSyntax)
                {
                    return true;
                }
            }
            return false;
        }

        private static void CheckAndReportMidFlowBranches(SyntaxNodeAnalysisContext context, IfStatementSyntax ifStmt)
        {
            if (AllBranchesBranch(ifStmt))
            {
                return;
            }

            CollectAndReportBranchesInIfBranch(context, ifStmt);
        }

        private static bool IsMethodLikeOrLoopSyntax(SyntaxNode? node)
        {
            return IsMethodLikeSyntax(node) || IsLoopSyntax(node);
        }

        private static bool IsLastTryStatementBlock(BlockSyntax block)
        {
            TryStatementSyntax? tryStmt = block.Parent switch
            {
                TryStatementSyntax t => t,
                CatchClauseSyntax c => c.Parent as TryStatementSyntax,
                FinallyClauseSyntax f => f.Parent as TryStatementSyntax,
                _ => null,
            };

            if (tryStmt?.Parent is not BlockSyntax parentBlock)
                return false;

            if (!IsMethodLikeSyntax(parentBlock.Parent))
                return false;

            return parentBlock.Statements[parentBlock.Statements.Count - 1] == tryStmt;
        }

        private static void CollectAndReportBranchesInIfBranch(SyntaxNodeAnalysisContext context, IfStatementSyntax ifStmt)
        {
            IfStatementSyntax? currentIf = ifStmt;
            do
            {
                ReportBranchesInStatement(context, currentIf.Statement);

                if (currentIf.Else != null)
                {
                    if (currentIf.Else.Statement is IfStatementSyntax elseIf)
                    {
                        currentIf = elseIf;
                    }
                    else
                    {
                        ReportBranchesInStatement(context, currentIf.Else.Statement);
                        currentIf = null;
                    }
                }
                else
                {
                    currentIf = null;
                }
            }
            while (currentIf != null);
        }

        private static void ReportBranchesInStatement(SyntaxNodeAnalysisContext context, StatementSyntax branchStatement)
        {
            CheckAndReportNode(context, branchStatement);
            foreach (var node in branchStatement.DescendantNodes(static x => ShouldDescendInto(x)))
            {
                CheckAndReportNode(context, node);
            }
        }

        private static void CheckAndReportNode(SyntaxNodeAnalysisContext context, SyntaxNode node)
        {
            if (node is ReturnStatementSyntax returnStmt)
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, returnStmt.ReturnKeyword.GetLocation()));
            }
            else if (node is ThrowStatementSyntax throwStmt)
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, throwStmt.ThrowKeyword.GetLocation()));
            }
            else if (node is ThrowExpressionSyntax throwExpr)
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, throwExpr.ThrowKeyword.GetLocation()));
            }
            else if (node is ContinueStatementSyntax continueStmt)
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, continueStmt.ContinueKeyword.GetLocation()));
            }
            else if (node is BreakStatementSyntax breakStmt)
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, breakStmt.BreakKeyword.GetLocation()));
            }
            else if (node is GotoStatementSyntax gotoStmt)
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, gotoStmt.GotoKeyword.GetLocation()));
            }
            else if (node is YieldStatementSyntax yieldStmt)
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, yieldStmt.YieldKeyword.GetLocation()));
            }
        }

        private static bool AllBranchesBranch(IfStatementSyntax ifStmt)
        {
            IfStatementSyntax? current = ifStmt;
            do
            {
                if (!BranchGuaranteesBranch(current.Statement))
                    return false;

                if (current.Else == null)
                    return false;

                if (current.Else.Statement is IfStatementSyntax elseIf)
                {
                    current = elseIf;
                }
                else
                {
                    return BranchGuaranteesBranch(current.Else.Statement);
                }
            }
            while (current != null);

            return false;
        }

        private static bool BranchGuaranteesBranch(StatementSyntax statement)
        {
            if (statement is BlockSyntax block)
            {
                foreach (var stmt in block.Statements)
                {
                    if (StatementGuaranteesBranch(stmt))
                        return true;
                }
                return false;
            }

            return StatementGuaranteesBranch(statement);
        }

        private static bool StatementGuaranteesBranch(StatementSyntax statement)
        {
            if (statement is ReturnStatementSyntax or ThrowStatementSyntax or ContinueStatementSyntax or BreakStatementSyntax or GotoStatementSyntax or YieldStatementSyntax)
                return true;

            if (statement.DescendantNodes(static x => ShouldDescendInto(x)).Any(d => d is ThrowExpressionSyntax))
                return true;

            if (statement is IfStatementSyntax innerIf)
            {
                return AllBranchesBranch(innerIf);
            }

            if (statement is BlockSyntax block)
            {
                return BranchGuaranteesBranch(block);
            }

            return false;
        }
    }
}
