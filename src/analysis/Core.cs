// Licensed under the MIT License
// https://github.com/sator-imaging/MeticulousAnalyzer

#define STMG_DEBUG_MESSAGE
#if DEBUG == false
#undef STMG_DEBUG_MESSAGE
#endif

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace SatorImaging.MeticulousAnalyzer.Analysis
{
    public static class Core
    {
        internal const string CategoryPrefix = nameof(SatorImaging) + "_";

        const string ConfigPrefix = "sator_imaging.";
        public const string Config_EnableImmutableVariable = ConfigPrefix + "immutable_variable";
        public const string Config_EnableDuckTypingRecognition = ConfigPrefix + "duck_typing_recognition";
        public const string Config_VisibleInternalNamespaces = ConfigPrefix + "visible_internal_namespaces";
        public const string Config_VisibleInternalTypes = ConfigPrefix + "visible_internal_types";

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsTestProject(Compilation compilation)
        {
            return compilation.AssemblyName?.IndexOf("Test", StringComparison.Ordinal) >= 0;
        }

        public static bool GetGlobalConfigurationBoolean(CompilationStartAnalysisContext context, string key)
        {
            // GlobalOptions is NOT .editorconfig. Just check falsy.
            return context.Options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(key, out var value)
                && value.Equals("enable", StringComparison.OrdinalIgnoreCase);
        }

        static readonly char[] cache_splitCommaSeparatedValues = new char[] { ',', ' ' };
        static readonly Dictionary<string, string[]?> cache_globalArrayConfig = new();

        public static string[]? GetGlobalConfigurationArray(CompilationStartAnalysisContext context, string key)
        {
            if (context.Options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(key, out var value)
                && !string.IsNullOrWhiteSpace(value))
            {
                // For ConfigTest, don't cache by 'key'.
                if (cache_globalArrayConfig.TryGetValue(value, out var cache))
                {
                    return cache;
                }

                // TODO: StringSplitOptions.TrimEntries is not available in netstandard2.0
                var result = value.Split(cache_splitCommaSeparatedValues, StringSplitOptions.RemoveEmptyEntries);

                if (result.Length == 0 ||
                    (result.Length == 1 && string.IsNullOrWhiteSpace(result[0])))
                {
                    result = null;
                }

                cache_globalArrayConfig[value] = result;
                return result;
            }

            return null;
        }


        /*  Debug Reporter  ================================================================ */

        // You can change these strings in the Resources.resx file. If you do not want your analyzer to be localize-able, you can use regular strings for Title and MessageFormat.
        // See https://github.com/dotnet/roslyn/blob/main/docs/analyzers/Localizing%20Analyzers.md for more on localization

        // NOTE: define in any case to avoid error.
        //       but this is not registered to analyzer when debug message flag is not set.
        const string RuleId_DebugError = "DEBUGxERROR";  // no hyphens!
        internal static readonly DiagnosticDescriptor Rule_DebugError = new(
            RuleId_DebugError,
            RuleId_DebugError,
            messageFormat: "{0}",
            CategoryPrefix,
            DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: RuleId_DebugError);

        const string RuleId_DebugWarn = "DEBUGxWARN";  // no hyphens!
        internal static readonly DiagnosticDescriptor Rule_DebugWarn = new(
            RuleId_DebugWarn,
            RuleId_DebugWarn,
            messageFormat: "{0}",
            CategoryPrefix,
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: RuleId_DebugWarn);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Report(Action<Diagnostic> reportMethod,
                                    DiagnosticDescriptor descriptor,
                                    Location location,
                                    object[]? messageFormatArgs
#if STMG_DEBUG_MESSAGE
                                    ,
                                    [CallerMemberName] string? memberName = null,
                                    [CallerLineNumber] int lineNumber = -1
#endif
            )
        {
#pragma warning disable CS0162

            // to allow Visual Studio refactoring features work in release code path
            if (
#if STMG_DEBUG_MESSAGE
                true
#else
                false
#endif
            )
            {
#if STMG_DEBUG_MESSAGE
                reportMethod.Invoke(Diagnostic.Create(
                    Rule_DebugWarn,
                    location,
                    $"\n{memberName} (#{lineNumber})\n{string.Format(descriptor.MessageFormat.ToString(), messageFormatArgs ?? Array.Empty<object>())}"
                    ));
#endif
            }
            else
            {
                reportMethod.Invoke(Diagnostic.Create(
                    descriptor,
                    location,
                    messageFormatArgs ?? Array.Empty<object>()
                    ));
            }
#pragma warning restore
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static string NormalizeTextWithEllipsis(string? input)
        {
            return input?.Length > 72
                ? input.Substring(0, 72) + "..."
                : input ?? "<NULL TEXT>";
        }

        [Conditional(conditionString: "STMG_DEBUG_MESSAGE")]
        internal static void ReportDebugMessage(Action<Diagnostic> reportMethod, ISymbol symbol, Location location,
            [CallerMemberName] string? callerMember = null,
            [CallerLineNumber] int lineNumber = -1
            )
        {
            ReportDebugMessage(reportMethod, $"{callerMember}\n#{lineNumber}", ImmutableArray.Create(location),
                $"Symbol: {symbol.Name} ({symbol})",
                "> " + NormalizeTextWithEllipsis(symbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax().ToString())
                );
        }


        [Conditional(conditionString: "STMG_DEBUG_MESSAGE")]
        internal static void ReportDebugMessage(Action<Diagnostic> reportMethod, IOperation op,
            [CallerMemberName] string? callerMember = null,
            [CallerLineNumber] int lineNumber = -1
            )
        {
            ReportDebugMessage(reportMethod, op, op.Syntax.GetLocation(), callerMember, lineNumber);
        }

        [Conditional(conditionString: "STMG_DEBUG_MESSAGE")]
        internal static void ReportDebugMessage(Action<Diagnostic> reportMethod, IOperation op, Location location,
            [CallerMemberName] string? callerMember = null,
            [CallerLineNumber] int lineNumber = -1
            )
        {
            op = UnwrapAllNullCoalesceOperation(op);

            var firstChildOp = op.Children?.FirstOrDefault();

            ReportDebugMessage(reportMethod, $"{callerMember}\n#{lineNumber}", ImmutableArray.Create(location),
                $"Op: {op.Kind} ({op.Type?.Name})",
                $"Parent: {op.Parent?.UnwrapAllNullCoalesceOperation().Kind} ({op.Parent?.Type?.Name})",
                $"Grand Parent: {op.Parent?.Parent?.UnwrapAllNullCoalesceOperation().Kind} ({op.Parent?.Parent?.Type?.Name})",
                "> " + NormalizeTextWithEllipsis(op.Syntax?.ToString()),
                $"Child: {firstChildOp?.UnwrapAllNullCoalesceOperation().Kind} ({firstChildOp?.Type?.Name})"
                );
        }


        [Conditional(conditionString: "STMG_DEBUG_MESSAGE")]
        internal static void ReportDebugMessage(Action<Diagnostic> reportMethod, SyntaxNode syntax,
            [CallerMemberName] string? callerMember = null,
            [CallerLineNumber] int lineNumber = -1
            )
        {
            ReportDebugMessage(reportMethod, syntax, syntax.GetLocation(), callerMember, lineNumber);
        }

        [Conditional(conditionString: "STMG_DEBUG_MESSAGE")]
        internal static void ReportDebugMessage(Action<Diagnostic> reportMethod, SyntaxNode syntax, Location location,
            [CallerMemberName] string? callerMember = null,
            [CallerLineNumber] int lineNumber = -1
            )
        {
            var sb = new StringBuilder(capacity: 128);
            foreach (var child in syntax.ChildNodes())
            {
                if (sb.Length > 0)
                {
                    sb.Append(", ");
                }

                sb.Append(child.Kind().ToString());
            }

            ReportDebugMessage(reportMethod, $"{callerMember}\n#{lineNumber}", ImmutableArray.Create(syntax.GetLocation()),
                $"Syntax: {syntax.Kind()}",
                $"Parent: {syntax.Parent?.Kind()}",
                $"Grand Parent: {syntax.Parent?.Parent?.Kind()}",
                "> " + NormalizeTextWithEllipsis(syntax.ToString()),
                $"Children: {sb}"
                );
        }


        /* =====  internal  ===== */

        [Obsolete]
        [Conditional(conditionString: "STMG_DEBUG_MESSAGE")]
        internal static void ReportDebugMessage(Action<Diagnostic> reportMethod, string title, Location location, params string[]? messages)
        {
            ReportDebugMessage(reportMethod, title, ImmutableArray.Create(location), messages);
        }

        [Conditional(conditionString: "STMG_DEBUG_MESSAGE")]
        internal static void ReportDebugMessage<T>(Action<Diagnostic> reportMethod, string title, T locations, params string[]? messages)
            where T : IEnumerable<Location>
        {
            if (locations == null)
                return;

            messages ??= Array.Empty<string>();
            var message = messages.Length > 0 ? title + "\n" + string.Join(separator: "\n", messages) : title;

            foreach (var loc in locations)
            {
                reportMethod(Diagnostic.Create(Rule_DebugError, loc, message));
            }
        }


        [Obsolete]
        [Conditional(conditionString: "STMG_DEBUG_MESSAGE")]
        internal static void ReportDebugMessage(Action<Diagnostic> reportMethod, string title, string? message, Location location)
        {
            ReportDebugMessage(reportMethod, title, message, ImmutableArray.Create(location));
        }

        [Obsolete]
        [Conditional(conditionString: "STMG_DEBUG_MESSAGE")]
        internal static void ReportDebugMessage<T>(Action<Diagnostic> reportMethod, string title, string? message, T locations)
            where T : IEnumerable<Location>
        {
            if (locations == null)
                return;

            message = message != null ? title + "\n" + message : title;
            foreach (var loc in locations)
            {
                reportMethod(Diagnostic.Create(Rule_DebugError, loc, message));
            }
        }


        /*  node & operation  ================================================================ */

        internal static IOperation UnwrapAllNullCoalesceOperation(this IOperation op)
        {
            // NOTE: IConditionalAccessOperation returns entire conditional access chain operation.
            return (op as IConditionalAccessOperation)?.Operation ?? op;
        }

        public static IOperation UnwrapConversion(this IOperation op)
        {
            var value = op;
            while (value is IConversionOperation conversion)
            {
                value = conversion.Operand;
            }

            // .Operand doesn't return null
            return value;
        }

        public static bool TryUnwrapConversion(this IOperation? op, out IOperation unwrapped)
        {
            if (op == null)
            {
                // [NotNullWhen] cannot be used in Roslyn analyzer project
                unwrapped = (((null)))!;
                return false;
            }

            unwrapped = op.UnwrapConversion();
            return true;
        }

        public static ExpressionSyntax UnwrapParentheses(this ExpressionSyntax expression)
        {
            var value = expression;
            while (value is ParenthesizedExpressionSyntax parenthesized)
            {
                value = parenthesized.Expression;
            }

            return value;
        }

        public static bool TryUnwrapParentheses(this ExpressionSyntax? expression, out ExpressionSyntax unwrapped)
        {
            if (expression == null)
            {
                unwrapped = (((null)))!;
                return false;
            }

            unwrapped = expression.UnwrapParentheses();
            return true;
        }


        /*  string op  ================================================================ */

        internal static string GetMemberNamePrefix(SyntaxNode? node)
        {
            var sb = new StringBuilder(capacity: 128);

            var parent = node?.Parent;
            while (parent != null)
            {
                switch (parent)
                {
                    case BaseTypeDeclarationSyntax type:
                        sb.Insert(index: 0, type.Identifier.Text);
                        break;
                    // TODO: Use BaseNamespaceDeclarationSyntax in future version of Roslyn
                    case NamespaceDeclarationSyntax ns:
                        sb.Insert(index: 0, ns.Name.ToString());
                        break;

                    default:
                        break;
                }
                parent = parent.Parent;
            }

            return sb.ToString();
        }


        static readonly SymbolDisplayFormat s_diagnosticMessageFormat = new SymbolDisplayFormat(
            globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Omitted,
            typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
            genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
            memberOptions: SymbolDisplayMemberOptions.None,
            delegateStyle: SymbolDisplayDelegateStyle.NameOnly,
            extensionMethodStyle: SymbolDisplayExtensionMethodStyle.Default,
            parameterOptions: SymbolDisplayParameterOptions.IncludeName,
            propertyStyle: SymbolDisplayPropertyStyle.NameOnly,
            localOptions: SymbolDisplayLocalOptions.None,
            kindOptions: SymbolDisplayKindOptions.None,
            miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes
        );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static string ToDiagnosticMessageName(this ISymbol symbol)
        {
            return symbol switch
            {
                INamespaceSymbol ns => ns.IsGlobalNamespace ? "global::" : ns.ToDisplayString(),
                _ => symbol.ToDisplayString(s_diagnosticMessageFormat),
            };
        }

        // string.Create and Concat(ReadOnlySpan) cannot be used in .net standard 2.0
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static string SpanConcat(ReadOnlySpan<char> left, ReadOnlySpan<char> right)
        {
            Span<char> buffer = stackalloc char[left.Length + right.Length];
            left.CopyTo(buffer);
            right.CopyTo(buffer.Slice(left.Length));

            return buffer.ToString();
        }


        /*  Suppression  ================================================================ */

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool HasSuppressionComment(SyntaxNode node, string suppressionComment)
        {
            var comment = GetFirstSingleLineCommentTrivia(node);

            // SyntaxTrivia and TextSpan are struct. `!= default` invokes Equals including nested structs' Equals.
            // Checking Length is enough and efficient.
            Debug.Assert(suppressionComment.Length > 0);
            return comment.Span.Length >= suppressionComment.Length
                && comment.ToString().StartsWith(suppressionComment, StringComparison.OrdinalIgnoreCase);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool CheckLeadingCommentOrContainingInvocation(SyntaxNode syntaxNode, string suppressionComment)
        {
            if (HasSuppressionComment(syntaxNode, suppressionComment))
            {
                return true;
            }

            var invocation = syntaxNode.FirstAncestorOrSelf<InvocationExpressionSyntax>(ascendOutOfTrivia: false);
            return invocation != null && HasSuppressionComment(invocation, suppressionComment);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool IsSuppressedByComment(IOperation operation, string suppressionComment)
        {
            if (suppressionComment == Analyzers.StructAnalyzer.SuppressionComment
                || suppressionComment == Analyzers.EnumAnalyzer.SuppressionComment)
            {
                var syntax = operation.Syntax;
                if (syntax != null && CheckLeadingCommentOrContainingInvocation(syntax, suppressionComment))
                {
                    return true;
                }
            }

            var parentOp = operation.Parent;

            return (parentOp is ISimpleAssignmentOperation assignOp && IsSuppressedByComment(assignOp.Syntax, suppressionComment, isDiscardOperation: assignOp.Target is IDiscardOperation))
                // NOTE: Null check is not required.
                //       Always not null if code is valid, otherwise compile error.
                //       --> Initializer -> Declarator -> Declaration -> LocalDeclaration
                || (parentOp is IVariableInitializerOperation initOp && IsSuppressedByComment(initOp.Parent.Parent.Parent.Syntax, suppressionComment))
                ;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool IsSuppressedByCommentIncludingContainingInvocation(IOperation operation, string suppressionComment)
        {
            if (suppressionComment == Analyzers.StructAnalyzer.SuppressionComment
                || suppressionComment == Analyzers.EnumAnalyzer.SuppressionComment)
            {
                var syntax = operation.Syntax;
                if (syntax != null && CheckLeadingCommentOrContainingInvocation(syntax, suppressionComment))
                {
                    return true;
                }
            }

            return IsSuppressedByComment(operation, suppressionComment);
        }

        internal static SyntaxTrivia GetFirstSingleLineCommentTrivia(SyntaxNode node)
        {
            foreach (var trivia in node.GetFirstToken().LeadingTrivia)
            {
                if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia))
                {
                    return trivia;
                }
            }

            return default;
        }

        /// <param name="isDiscardOperation">
        /// Discard assignment is only allowed to be suppressed. e.g. `_ = Foo()`
        /// </param>
        internal static bool IsSuppressedByComment(SyntaxNode? node, string suppressionComment, bool isDiscardOperation = false)
        {
            if (node == null)
            {
                return false;
            }

            if (node is LocalDeclarationStatementSyntax
                     // Allow suppression comment "Don't dispose" on field declaration
                     or BaseFieldDeclarationSyntax
                     // Allow suppression comment "Allow allocation" on lambda declaration
                     or LambdaExpressionSyntax
                     // Allow suppression comment on catch clause
                     or CatchClauseSyntax
                     // Allow suppression comment on using directive
                     or UsingDirectiveSyntax
                     // Allow suppression comment on type declaration
                     or BaseTypeDeclarationSyntax
                     // Allow suppression comment on return statement
                     or ReturnStatementSyntax
                // Discard assignment is only allowed. e.g. _ = Foo;
                || (isDiscardOperation && node is AssignmentExpressionSyntax))
            {
                return HasSuppressionComment(node, suppressionComment);
            }

            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool IsSuppressedByCommentIncludingContainingInvocation(SyntaxNode? node, string suppressionComment, bool isDiscardOperation = false)
        {
            if (node != null
                && (suppressionComment == Analyzers.StructAnalyzer.SuppressionComment
                    || suppressionComment == Analyzers.EnumAnalyzer.SuppressionComment)
                && CheckLeadingCommentOrContainingInvocation(node, suppressionComment))
            {
                return true;
            }

            return IsSuppressedByComment(node, suppressionComment, isDiscardOperation);
        }

        internal static string GetPrecedingComments(SyntaxNode? node)
        {
            if (node == null) return string.Empty;

            StringBuilder? sb = null;
            foreach (var trivia in node.GetFirstToken().LeadingTrivia)
            {
                if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia))
                {
                    sb ??= new(capacity: 256);

                    var comment = trivia.ToString();
                    if (sb.Length > 0)
                    {
                        sb.Append("\n");
                    }

                    // Trim first whitespace only.
                    if (comment.Length > 2 && char.IsWhiteSpace(comment[2]))
                    {
                        sb.Append(comment, 3, comment.Length - 3);
                    }
                    else
                    {
                        sb.Append(comment, 2, comment.Length - 2);
                    }
                }
            }

            if (sb == null)
            {
                return string.Empty;
            }

            int end = sb.Length - 1;
            while (end >= 0 && char.IsWhiteSpace(sb[end]))
            {
                end--;
            }

            // NOTE: TrimStart feature is not required.
            //       This method trims only a whitespace at the beginning in the loop above and returns remaining as-is.
            /*
            // Trimming end first, so the end index is non-whitespace or
            // -1 if empty or whitespace only.
            int start = 0;
            while (start < end && char.IsWhiteSpace(sb[start]))
            {
                start++;
            }
            */

            return end < 0
                ? string.Empty
                : sb.ToString(0, end + 1);
        }


        /*  Polyfill  ================================================================ */

        public static bool IsTaskLikeType(this ITypeSymbol? type)
        {
            if (type == null)
            {
                return false;
            }

            var typeName = type.Name;
            if (typeName is "Task" or "ValueTask" &&
                type.ContainingNamespace is INamespaceSymbol
                {
                    Name: "Tasks", ContainingNamespace: INamespaceSymbol
                    {
                        Name: "Threading", ContainingNamespace: INamespaceSymbol
                        {
                            Name: "System", ContainingNamespace: INamespaceSymbol
                            {
                                IsGlobalNamespace: true
                            }
                        }
                    }
                })
            {
                return true;
            }

            if (typeName.StartsWith("UniTask", StringComparison.Ordinal))
            {
                return true;
            }

            return IsTaskLikeType(type.BaseType);
        }

        public static bool IsKnownImmutableType(ITypeSymbol? symbol)
        {
            return symbol != null && symbol.SpecialType switch
            {
                SpecialType.System_String => true,

                _ => symbol.IsReadOnly
                  || symbol.TypeKind is TypeKind.Enum
                  || symbol.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_IEnumerable_T
                                                           or SpecialType.System_Collections_Generic_IReadOnlyList_T
                                                           or SpecialType.System_Collections_Generic_IReadOnlyCollection_T
                                                           or SpecialType.System_Collections_IEnumerable
                  || (
                        symbol.ContainingNamespace is INamespaceSymbol
                        {
                            Name: "System", ContainingNamespace: INamespaceSymbol
                            {
                                IsGlobalNamespace: true,
                            }
                        }
                        && (
                            // NOTE: int or other primitive types are NOT readonly struct.
                            //       Instead, assumes system value types are immutable.
                            symbol.IsValueType ||

                            // Known readonly reference types from System (don't include struct)
                            symbol.Name is "Uri" or "Version" or "Type"
                        )
                     ),
            };
        }
    }
}
