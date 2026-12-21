# Roslyn LINQ Fusion

A composable C# Roslyn analyzer and `GenerateLoop(params LinqOp[])` code-fix engine that fuses `System.Linq.Enumerable` chains into allocation-free procedural loops.

## Build & Test

```bash
cd roslyn
dotnet test
```

## Wiring Into Existing Roslyn Libraries

Reference `LinqFusion.Core` (pure `Microsoft.CodeAnalysis.CSharp`, `netstandard2.0`, zero workspace dependencies) or use `ExistingLibraryWiringAdapter` from `LinqFusion.Analyzers`:

```csharp
// 1. Inside your existing DiagnosticAnalyzer:
if (ExistingLibraryWiringAdapter.ShouldReportLinqFusion(invocation, context.SemanticModel, out var chain))
{
    context.ReportDiagnostic(Diagnostic.Create(YourRule, invocation.GetLocation()));
}

// 2. Inside your existing CodeFixProvider or CodeRefactoringProvider:
var updatedDoc = await ExistingLibraryWiringAdapter.FuseInvocationInDocumentAsync(
    context.Document, invocation, LinqFusionOptions.StartSmallTier1(), cancellationToken);

// 2b. Or extract into an extension method (`items.LinqFusion_Where_Any(...)`) or helper method:
var extDoc = await ExistingLibraryWiringAdapter.FuseAsExtensionMethodInDocumentAsync(
    context.Document, invocation, cancellationToken: cancellationToken);

var methodDoc = await ExistingLibraryWiringAdapter.FuseAsMethodInDocumentAsync(
    context.Document, invocation, LoopOutputMode.HelperMethod, cancellationToken: cancellationToken);

// 3. Direct programmatic loop generation from any custom LinqOp[] array:
var loop = LinqLoopGenerator.GenerateLoop(
    new FusionContext(semanticModel, pos, FusionTargetKind.ReturnStatement),
    LinqOp.Source(sourceExpr),
    LinqOp.Where(predicateCallable),
    LinqOp.FirstOrDefault());
```

## Configuration via `.editorconfig`

```ini
# Start small with Tier 1 (Where, Select, OfType, First, FirstOrDefault, Any, All, Count, ToList)
linq_fusion.tier = tier1                    # tier1 | tier1_2 | all
linq_fusion.loop_strategy = foreach         # foreach | indexed_for
linq_fusion.output_mode = inline            # inline | extension_method | helper_method | local_function
linq_fusion.method_prefix = LinqFusion      # prefix for generated LinqFusion_Where_Any methods
linq_fusion.extension_class = LinqFusionExtensions
```
