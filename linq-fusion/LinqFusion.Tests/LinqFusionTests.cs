using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using LinqFusion.Analyzers;
using LinqFusion.Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace LinqFusion.Tests
{
    public sealed class LinqFusionTests
    {
        [Fact]
        public async Task Where_FirstOrDefault_InReturnContext_FusesAndMatchesRuntimeBehavior()
        {
            const string source = @"
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static int FindFirstEvenOverTen(IEnumerable<int> numbers)
    {
        return numbers.Where(x => x > 10 && x % 2 == 0).FirstOrDefault();
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source);

            Assert.Contains("foreach (var _item in numbers)", fixedSource);
            Assert.Contains("return _item;", fixedSource);
            Assert.Contains("return default;", fixedSource);
            Assert.DoesNotContain(".Where(", fixedSource);
            Assert.DoesNotContain(".FirstOrDefault(", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "FindFirstEvenOverTen",
                new object[] { new[] { 3, 11, 14, 18 } },
                new object[] { new[] { 1, 3, 5 } });
        }

        [Fact]
        public async Task Where_Select_ToList_InLocalDeclaration_FusesCorrectly()
        {
            const string source = @"
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static List<string> FormatPositives(int[] values)
    {
        var list = values.Where(v => v > 0).Select(v => v.ToString());
        return list.ToList();
    }
}";
            const string chainedSource = @"
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static List<string> FormatPositives(int[] values)
    {
        var list = values.Where(v => v > 0).Select(v => v.ToString()).ToList();
        return list;
    }
}";
            // First snippet has deferred `.Select()` assigned to var, so it must NOT trigger.
            Assert.Empty(await GetDiagnosticsAsync(source));

            // Second snippet ends with `.ToList()`, so it MUST fuse into a single loop.
            string fixedSource = await ApplyCodeFixAsync(chainedSource);
            Assert.Contains("List<string> list = new List<string>()", fixedSource);
            Assert.Contains("list.Add(_proj);", fixedSource);

            AssertSemanticEquivalence(
                chainedSource,
                fixedSource,
                "Sample",
                "FormatPositives",
                new object[] { new[] { -2, 0, 5, 12 } });
        }

        [Fact]
        public async Task OfType_Where_Any_InsideIfCondition_HoistsLoopCleanly()
        {
            const string source = @"
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static int Check(IEnumerable<object> items)
    {
        if (items.OfType<string>().Where(s => s.Length > 3).Any())
        {
            return 1;
        }
        return 0;
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source);
            Assert.Contains("if (_item is string _typed)", fixedSource);
            Assert.Contains("if (_typed.Length > 3)", fixedSource);
            Assert.DoesNotContain(".Any()", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "Check",
                new object[] { new object[] { 1, "hi", "hello" } },
                new object[] { new object[] { 1, "hi" } });
        }

        [Fact]
        public async Task SelectMany_Where_FirstOrDefault_BreaksBothLoopsInAssignment()
        {
            const string source = @"
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static int FindNested(int[][] groups)
    {
        var hit = groups.SelectMany(g => g).Where(x => x > 50).FirstOrDefault(-1);
        return hit;
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source);
            Assert.Contains("_stopped", fixedSource);
            Assert.DoesNotContain(".SelectMany(", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "FindNested",
                new object[] { new[] { new[] { 1, 2 }, new[] { 60, 70 }, new[] { 99 } } },
                new object[] { new[] { new[] { 1, 2 }, new[] { 3 } } });
        }

        [Fact]
        public async Task Skip_Take_Aggregate_FusesWithCorrectCounters()
        {
            const string source = @"
using System.Linq;

public static class Sample
{
    public static int SumWindow(int[] nums)
    {
        return nums.Skip(1).Take(3).Aggregate(10, (acc, x) => acc + x);
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source);
            Assert.DoesNotContain(".Skip(", fixedSource);
            Assert.DoesNotContain(".Take(", fixedSource);
            Assert.DoesNotContain(".Aggregate(", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "SumWindow",
                new object[] { new[] { 100, 1, 2, 3, 400 } },
                new object[] { new[] { 100 } });
        }

        [Fact]
        public async Task Union_Where_Contains_DeduplicatesAcrossSources()
        {
            const string source = @"
using System.Linq;

public static class Sample
{
    public static bool HasEvenMatch(int[] a, int[] b, int target)
    {
        return a.Union(b).Where(x => x % 2 == 0).Contains(target);
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source);
            Assert.Contains("HashSet<int>", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "HasEvenMatch",
                new object[] { new[] { 1, 2 }, new[] { 3, 4 }, 4 },
                new object[] { new[] { 1, 2 }, new[] { 3, 5 }, 5 });
        }

        [Fact]
        public async Task VariableShadowing_AvoidsCollisionWithExistingLocals()
        {
            const string source = @"
using System.Linq;

public static class Sample
{
    public static int Run(int[] items)
    {
        int _item = 42;
        return items.Where(x => x > _item).FirstOrDefault();
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source);
            Assert.Contains("foreach (var _item1 in items)", fixedSource);
            Assert.Contains("if (_item1 > _item)", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "Run",
                new object[] { new[] { 10, 50, 60 } });
        }

        [Fact]
        public async Task Queryable_IsExcludedFromFusion()
        {
            const string source = @"
using System.Linq;

public static class Sample
{
    public static int? Query(IQueryable<int> q)
    {
        return q.Where(x => x > 0).FirstOrDefault();
    }
}";
            Assert.Empty(await GetDiagnosticsAsync(source));
        }

        [Fact]
        public void Direct_GenerateLoop_ParamsApi_WorksProgrammatically()
        {
            const string source = @"
using System.Collections.Generic;
public static class Host
{
    public static int Run(List<int> numbers)
    {
        return 0;
    }
}";
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
            CSharpCompilation compilation = CreateCompilation(tree);
            SemanticModel model = compilation.GetSemanticModel(tree);
            ReturnStatementSyntax ret = tree.GetRoot().DescendantNodes().OfType<ReturnStatementSyntax>().Single();

            ExpressionSyntax sourceExpr = SyntaxFactory.IdentifierName("numbers");
            var lambda = (SimpleLambdaExpressionSyntax)SyntaxFactory.ParseExpression("x => x > 5");
            // Build context and invoke LinqLoopGenerator.GenerateLoop directly with params LinqOp[]
            var ctx = new FusionContext(model, ret.SpanStart, FusionTargetKind.ReturnStatement);
            var callable = LinqCallable.FromMethodGroup(SyntaxFactory.IdentifierName("IsMatch"));

            LoopGenerationResult result = LinqLoopGenerator.GenerateLoop(
                ctx,
                LinqOp.Source(sourceExpr),
                LinqOp.Where(callable),
                LinqOp.FirstOrDefault());

            string code = string.Join("\n", result.Statements.Select(s => s.NormalizeWhitespace().ToFullString()));
            Assert.Contains("foreach (var _item in numbers)", code);
            Assert.Contains("if (IsMatch(_item))", code);
            Assert.Contains("return _item;", code);
            Assert.Contains("return default;", code);
            Assert.NotNull(lambda);
        }

        [Fact]
        public async Task HelperMethod_Mode_ExtractsNamedMethodWithCapturedLocals()
        {
            const string source = @"
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static List<int> ScaleAboveThreshold(int[] values, int threshold, int factor)
    {
        return values.Where(x => x > threshold).Select(x => x * factor).ToList();
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source, LinqFusionCodeFixProvider.HelperMethodEquivalenceKey);

            Assert.Contains("return LinqFusion_Where_Select_ToList(values, threshold, factor);", fixedSource);
            Assert.Contains("private static List<int> LinqFusion_Where_Select_ToList(int[] values, int threshold, int factor)", fixedSource);
            Assert.DoesNotContain(".Where(", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "ScaleAboveThreshold",
                new object[] { new[] { 1, 5, 10, 20 }, 5, 3 });
        }

        [Fact]
        public async Task LocalFunction_Mode_ExtractsStaticLocalFunction()
        {
            const string source = @"
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static int FirstAbove(IEnumerable<int> numbers, int min)
    {
        return numbers.Where(x => x >= min).FirstOrDefault(-1);
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source, LinqFusionCodeFixProvider.LocalFunctionEquivalenceKey);

            Assert.Contains("return LinqFusion_Where_FirstOrDefault(numbers, min);", fixedSource);
            Assert.Contains("static int LinqFusion_Where_FirstOrDefault(IEnumerable<int> numbers, int min)", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "FirstAbove",
                new object[] { new[] { 1, 4, 9 }, 5 },
                new object[] { new[] { 1, 2 }, 10 });
        }

        [Fact]
        public async Task HelperMethod_Mode_FusesCompoundArithmeticExpressions()
        {
            const string source = @"
using System.Linq;

public static class Sample
{
    public static int CountSum(int[] left, int[] right)
    {
        return left.Where(x => x > 0).Count() + right.Where(x => x < 0).Count();
    }
}";
            using var workspace = new AdhocWorkspace();
            Document doc = CreateTestDocument(workspace, source);
            SyntaxNode? root = await doc.GetSyntaxRootAsync();
            SemanticModel? model = await doc.GetSemanticModelAsync();
            Assert.NotNull(root);
            Assert.NotNull(model);

            // Fuse the first invocation via ExistingLibraryWiringAdapter in HelperMethod mode
            InvocationExpressionSyntax firstInv = root!.DescendantNodes()
                .OfType<InvocationExpressionSyntax>()
                .First(i => i.ToString().StartsWith("left.Where"));

            Document updated = await ExistingLibraryWiringAdapter.FuseAsMethodInDocumentAsync(
                doc,
                firstInv,
                LoopOutputMode.HelperMethod,
                LinqFusionOptions.StartSmallTier1());

            string fixedSource = (await updated.GetSyntaxRootAsync())!.ToFullString();
            Assert.Contains("LinqFusion_Where_Count(left) + right.Where(x => x < 0).Count()", fixedSource);
            Assert.Contains("private static int LinqFusion_Where_Count(int[] left)", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "CountSum",
                new object[] { new[] { -1, 2, 3 }, new[] { -5, 4 } });
        }

        [Fact]
        public async Task ExtensionMethod_Mode_GeneratesGenericIEnumerableExtensionWithPromotedFunc()
        {
            const string source = @"
using System;
using System.Collections.Generic;
using System.Linq;

namespace Demo
{
    public static class Sample
    {
        public static bool HasLargeEven(int[] items, int minVal)
        {
            if (items.Where(x => x > minVal && x % 2 == 0).Any())
            {
                return true;
            }
            return false;
        }
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source, LinqFusionCodeFixProvider.ExtensionMethodEquivalenceKey);

            Assert.Contains("if (items.LinqFusion_Where_Any(x => x > minVal && x % 2 == 0))", fixedSource);
            Assert.Contains("internal static partial class LinqFusionExtensions", fixedSource);
            Assert.Contains("public static bool LinqFusion_Where_Any<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)", fixedSource);
            Assert.DoesNotContain(".Where(", fixedSource);
            Assert.DoesNotContain(".Any()", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Demo.Sample",
                "HasLargeEven",
                new object[] { new[] { 1, 5, 12 }, 10 },
                new object[] { new[] { 1, 5, 11 }, 10 });
        }

        [Fact]
        public async Task ExtensionMethod_Mode_PromotesMultipleFuncsAndGenericReturnTypes()
        {
            const string source = @"
using System;
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static List<int> Run(List<int> items)
    {
        var result = items.Where(x => x > 0).Select(x => x + 1).ToList();
        return result;
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source, LinqFusionCodeFixProvider.ExtensionMethodEquivalenceKey);

            Assert.Contains("var result = items.LinqFusion_Where_Select_ToList(x => x > 0, x => x + 1);", fixedSource);
            Assert.Contains("public static List<TResult> LinqFusion_Where_Select_ToList<TSource, TResult>(this IEnumerable<TSource> source, Func<TSource, bool> predicate, Func<TSource, TResult> selector)", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "Run",
                new object[] { new List<int> { -3, 0, 4, 9 } });
        }

        [Fact]
        public async Task ExtensionMethod_Mode_ReusesSingleGenericMethodAcrossDifferentElementTypes()
        {
            const string source = @"
using System;
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static bool CheckBoth(int[] ints, string[] words, int minVal)
    {
        bool hasInt = ints.Where(x => x > minVal).Any();
        bool hasWord = words.Where(w => w.Length > 3).Any();
        return hasInt && hasWord;
    }
}";
            string afterFirst = await ApplyCodeFixAsync(source, LinqFusionCodeFixProvider.ExtensionMethodEquivalenceKey);
            string afterSecond = await ApplyCodeFixAsync(afterFirst, LinqFusionCodeFixProvider.ExtensionMethodEquivalenceKey);

            Assert.Contains("ints.LinqFusion_Where_Any(x => x > minVal)", afterSecond);
            Assert.Contains("words.LinqFusion_Where_Any(w => w.Length > 3)", afterSecond);

            int declCount = afterSecond.Split(new[] { "public static bool LinqFusion_Where_Any<TSource>" }, StringSplitOptions.None).Length - 1;
            Assert.Equal(1, declCount);

            AssertSemanticEquivalence(
                source,
                afterSecond,
                "Sample",
                "CheckBoth",
                new object[] { new[] { 1, 5, 12 }, new[] { "hi", "hello" }, 10 },
                new object[] { new[] { 1, 5, 12 }, new[] { "hi", "ok" }, 10 });
        }

        [Fact]
        public async Task ExtensionMethod_Mode_SupportsOfTypeWithExplicitTypeArguments()
        {
            const string source = @"
using System;
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static bool HasLongString(IEnumerable<object> items)
    {
        return items.OfType<string>().Where(s => s.Length > 3).Any();
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source, LinqFusionCodeFixProvider.ExtensionMethodEquivalenceKey);

            Assert.Contains("return items.LinqFusion_OfType_Where_Any<object, string>(s => s.Length > 3);", fixedSource);
            Assert.Contains("public static bool LinqFusion_OfType_Where_Any<TSource, TResult>(this IEnumerable<TSource> source, Func<TResult, bool> predicate)", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "HasLongString",
                new object[] { new object[] { 1, "hi", "hello" } },
                new object[] { new object[] { 1, "hi" } });
        }

        [Fact]
        public async Task ExtensionMethod_Mode_PropagatesTypeConstraintsAndParameterNamesFromMethodSymbol()
        {
            const string source = @"
using System;
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static Dictionary<string, int> BuildMap(IEnumerable<int> items)
    {
        return items.Where(x => x > 0).ToDictionary(x => x.ToString(), x => x * 10);
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source, LinqFusionCodeFixProvider.ExtensionMethodEquivalenceKey);

            Assert.Contains("return items.LinqFusion_Where_ToDictionary(x => x > 0, x => x.ToString(), x => x * 10);", fixedSource);
            Assert.Contains("public static Dictionary<TKey, TElement> LinqFusion_Where_ToDictionary<TSource, TKey, TElement>(this IEnumerable<TSource> source, Func<TSource, bool> predicate, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector)", fixedSource);
            Assert.Contains("where TKey : notnull", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "BuildMap",
                new object[] { new[] { -2, 0, 3, 7 } });
        }

        [Fact]
        public async Task ExtensionMethod_Mode_UsesParameterSymbolNamesForSkipAndTake()
        {
            const string source = @"
using System;
using System.Collections.Generic;
using System.Linq;

public static class Sample
{
    public static int CountWindow(int[] nums)
    {
        return nums.Skip(1).Take(3).Count();
    }
}";
            string fixedSource = await ApplyCodeFixAsync(source, LinqFusionCodeFixProvider.ExtensionMethodEquivalenceKey);

            Assert.Contains("return nums.LinqFusion_Skip_Take_Count(1, 3);", fixedSource);
            Assert.Contains("public static int LinqFusion_Skip_Take_Count<TSource>(this IEnumerable<TSource> source, int count, int count1)", fixedSource);

            AssertSemanticEquivalence(
                source,
                fixedSource,
                "Sample",
                "CountWindow",
                new object[] { new[] { 10, 20, 30, 40, 50 } },
                new object[] { new[] { 10 } });
        }

        // --- Test Harness Helpers ---

        private static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(string source)
        {
            using var workspace = new AdhocWorkspace();
            Document doc = CreateTestDocument(workspace, source);
            Compilation? compilation = await doc.Project.GetCompilationAsync();
            Assert.NotNull(compilation);

            var analyzer = new LinqFusionAnalyzer();
            CompilationWithAnalyzers withAnalyzers = compilation!.WithAnalyzers(
                ImmutableArray.Create<DiagnosticAnalyzer>(analyzer),
                doc.Project.AnalyzerOptions);

            return await withAnalyzers.GetAnalyzerDiagnosticsAsync();
        }

        private static async Task<string> ApplyCodeFixAsync(
            string source,
            string equivalenceKey = LinqFusionCodeFixProvider.InlineEquivalenceKey)
        {
            using var workspace = new AdhocWorkspace();
            Document doc = CreateTestDocument(workspace, source);
            Compilation? compilation = await doc.Project.GetCompilationAsync();
            Assert.NotNull(compilation);

            var analyzer = new LinqFusionAnalyzer();
            CompilationWithAnalyzers withAnalyzers = compilation!.WithAnalyzers(
                ImmutableArray.Create<DiagnosticAnalyzer>(analyzer),
                doc.Project.AnalyzerOptions);

            ImmutableArray<Diagnostic> diags = await withAnalyzers.GetAnalyzerDiagnosticsAsync();
            Assert.NotEmpty(diags);

            var actions = new List<CodeAction>();
            var provider = new LinqFusionCodeFixProvider();
            var fixContext = new CodeFixContext(
                doc,
                diags[0],
                (action, _) => actions.Add(action),
                CancellationToken.None);

            await provider.RegisterCodeFixesAsync(fixContext);
            Assert.NotEmpty(actions);

            CodeAction selectedAction = actions.FirstOrDefault(a => a.EquivalenceKey == equivalenceKey) ?? actions[0];
            ImmutableArray<CodeActionOperation> ops = await selectedAction.GetOperationsAsync(CancellationToken.None);
            ApplyChangesOperation applyOp = ops.OfType<ApplyChangesOperation>().Single();
            Document updated = applyOp.ChangedSolution.GetDocument(doc.Id)!;
            SyntaxNode? updatedRoot = await updated.GetSyntaxRootAsync();
            return updatedRoot!.ToFullString();
        }

        private static Document CreateTestDocument(AdhocWorkspace workspace, string source)
        {
            ProjectId projectId = ProjectId.CreateNewId();
            DocumentId docId = DocumentId.CreateNewId(projectId, "Test.cs");

            Solution solution = workspace.CurrentSolution
                .AddProject(projectId, "TestProj", "TestProj", LanguageNames.CSharp)
                .WithProjectCompilationOptions(projectId, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
                .AddMetadataReferences(projectId, GetCoreReferences())
                .AddDocument(docId, "Test.cs", SourceText.From(source));

            return solution.GetDocument(docId)!;
        }

        private static CSharpCompilation CreateCompilation(SyntaxTree tree)
        {
            return CSharpCompilation.Create(
                "TestAssembly",
                new[] { tree },
                GetCoreReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        }

        private static IEnumerable<MetadataReference> GetCoreReferences()
        {
            string[] trustedAssemblies = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator);

            return trustedAssemblies
                .Where(p =>
                {
                    string name = Path.GetFileNameWithoutExtension(p);
                    return name == "System.Runtime" ||
                           name == "System.Private.CoreLib" ||
                           name == "System.Linq" ||
                           name == "System.Linq.Queryable" ||
                           name == "System.Collections" ||
                           name == "netstandard";
                })
                .Select(p => MetadataReference.CreateFromFile(p));
        }

        private static void AssertSemanticEquivalence(
            string originalSource,
            string fusedSource,
            string typeName,
            string methodName,
            params object[][] testInputs)
        {
            Assembly origAsm = CompileToAssembly(originalSource, "Orig_" + Guid.NewGuid().ToString("N"));
            Assembly fusedAsm = CompileToAssembly(fusedSource, "Fused_" + Guid.NewGuid().ToString("N"));

            MethodInfo origMethod = origAsm.GetType(typeName)!.GetMethod(methodName)!;
            MethodInfo fusedMethod = fusedAsm.GetType(typeName)!.GetMethod(methodName)!;

            foreach (object[] args in testInputs)
            {
                object? expected = origMethod.Invoke(null, args);
                object? actual = fusedMethod.Invoke(null, args);
                Assert.Equal(expected, actual);
            }
        }

        private static Assembly CompileToAssembly(string source, string assemblyName)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
            CSharpCompilation compilation = CSharpCompilation.Create(
                assemblyName,
                new[] { tree },
                GetCoreReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            using var ms = new MemoryStream();
            var emitResult = compilation.Emit(ms);
            Assert.True(
                emitResult.Success,
                string.Join("\n", emitResult.Diagnostics.Select(d => d.ToString())));

            ms.Seek(0, SeekOrigin.Begin);
            return Assembly.Load(ms.ToArray());
        }
    }
}
