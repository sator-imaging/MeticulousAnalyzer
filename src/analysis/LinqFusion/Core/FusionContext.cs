using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SatorImaging.MeticulousAnalyzer.Analysis.LinqFusion
{
    public enum FusionTargetKind
    {
        /// <summary>LINQ chain is the entire expression of a ReturnStatementSyntax.</summary>
        ReturnStatement,

        /// <summary>LINQ chain initializes a LocalDeclarationStatementSyntax (e.g. var x = ...;).</summary>
        LocalDeclaration,

        /// <summary>LINQ chain is the RHS of a simple AssignmentExpressionSyntax statement (x = ...;).</summary>
        AssignmentStatement,

        /// <summary>LINQ chain appears inside another expression (e.g., if (src.Any(...))), emitted via local function or hoisted block.</summary>
        NestedExpression
    }

    /// <summary>
    /// Tracks lexical scope, target lowering mode, and collision-free identifier allocation
    /// for a single LINQ fusion transformation.
    /// </summary>
    public sealed class FusionContext
    {
        private readonly HashSet<string> _usedNames;

        public SemanticModel SemanticModel { get; }
        public int Position { get; }
        public FusionTargetKind TargetKind { get; }
        public string? TargetVariableName { get; }
        public TypeSyntax? TargetVariableType { get; }
        public ITypeSymbol? ResultTypeSymbol { get; }
        public LinqFusionOptions Options { get; }

        public FusionContext(
            SemanticModel semanticModel,
            int position,
            FusionTargetKind targetKind,
            LinqFusionOptions? options = null,
            string? targetVariableName = null,
            TypeSyntax? targetVariableType = null,
            ITypeSymbol? resultTypeSymbol = null)
        {
            SemanticModel = semanticModel ?? throw new ArgumentNullException(nameof(semanticModel));
            Position = position;
            TargetKind = targetKind;
            Options = options ?? LinqFusionOptions.AllSupported();
            TargetVariableName = targetVariableName;
            TargetVariableType = targetVariableType;
            ResultTypeSymbol = resultTypeSymbol;
            _usedNames = new HashSet<string>(StringComparer.Ordinal);

            // Seed with all symbols visible at the insertion point to prevent shadowing or CS0136 errors.
            foreach (ISymbol symbol in semanticModel.LookupSymbols(position))
            {
                if (!string.IsNullOrEmpty(symbol.Name))
                {
                    _usedNames.Add(symbol.Name);
                }
            }

            if (!string.IsNullOrEmpty(targetVariableName))
            {
                _usedNames.Add(targetVariableName!);
            }
        }

        /// <summary>
        /// Reserves an identifier name so subsequent AllocateIdentifier calls will not reuse it.
        /// </summary>
        public void ReserveIdentifier(string name)
        {
            if (!string.IsNullOrEmpty(name))
            {
                _usedNames.Add(name);
            }
        }

        /// <summary>
        /// Allocates a collision-free identifier based on the preferred base name.
        /// </summary>
        public string AllocateIdentifier(string preferredBaseName)
        {
            string sanitized = string.IsNullOrEmpty(preferredBaseName) ? "_v" : preferredBaseName;
            if (_usedNames.Add(sanitized))
            {
                return sanitized;
            }

            int suffix = 1;
            while (true)
            {
                string candidate = sanitized + suffix;
                if (_usedNames.Add(candidate))
                {
                    return candidate;
                }

                suffix++;
            }
        }
    }
}
