using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests.Generator.Diagnostics;

/// <summary>
/// PLNG006 — a value's change is its answer: a list or a dict never changes, so a change member whose answer is
/// thrown away is a change that went nowhere. A program's structure (a list's subclass) changes in place.
/// </summary>
public class Plng006DroppedChangeTests
{
    private const string Stubs = """
        using System.Threading.Tasks;
        namespace app.type.item.list {
            public class @this {
                public @this Add(object v) => this;
                public @this Reverse() => this;
                public Task<@this> SetAt(int i, object v) => Task.FromResult(this);
                public ValueTask<bool> Remove(object v) => new(true);
                public void Clear() { }
                public void Inside() { Add(1); this.Add(2); }
            }
            public class @this<T> : @this { public void Typed() { Add(3); } }
        }
        namespace app.type.item.dict { public sealed class @this { public @this Set(string k, object v) => this; } }
        namespace app.goal.list { public sealed class @this : app.type.item.list.@this<int> { public void Mine() { Add(4); this.Reverse(); } } }
        """;

    private static System.Collections.Immutable.ImmutableArray<Diagnostic> Run(string body)
    {
        var source = $$"""
            namespace app.module.foo {
                public class Use {
                    public async System.Threading.Tasks.Task Run(app.type.item.list.@this list, app.type.item.list.@this<int> typed,
                        app.type.item.dict.@this dict, app.goal.list.@this goals)
                    {
                        {{body}}
                    }
                }
            }
            """;
        var compilation = CSharpCompilation.Create(
            "Plng006Test",
            new[]
            {
                CSharpSyntaxTree.ParseText(Stubs, new CSharpParseOptions(LanguageVersion.Preview), path: "/src/Stubs.cs"),
                CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview), path: "/src/Test.cs"),
            },
            new[]
            {
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(System.Runtime.CompilerServices.RuntimeHelpers).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(System.Threading.Tasks.Task).Assembly.Location),
            },
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var driver = (GeneratorDriver)CSharpGeneratorDriver.Create(
            new[] { new PLang.Generators.@this().AsSourceGenerator() });
        return driver.RunGenerators(compilation).GetRunResult().Diagnostics;
    }

    private static int Found(System.Collections.Immutable.ImmutableArray<Diagnostic> diags)
        => diags.Count(d => d.Id == "PLNG006" && d.Location.GetLineSpan().Path == "/src/Test.cs");

    [Test] public async Task Fires_OnADroppedAdd_ADroppedDictSet_AndAnAwaitedOrDiscardedChange()
    {
        var diags = Run("""
            list.Add(1);
            typed.Reverse();
            dict.Set("a", 1);
            await list.SetAt(0, 1);
            _ = list.Add(2);
            """);

        await Assert.That(Found(diags)).IsEqualTo(5);
        var first = diags.First(d => d.Id == "PLNG006");
        await Assert.That(first.Severity).IsEqualTo(DiagnosticSeverity.Error);
        await Assert.That(first.GetMessage()).Contains("keep the answer");
    }

    [Test] public async Task DoesNotFire_WhenTheAnswerIsKept()
    {
        var diags = Run("""
            list = list.Add(1);
            var next = typed.Reverse();
            dict = dict.Set("a", 1);
            list = await list.SetAt(0, 1);
            """);

        await Assert.That(Found(diags)).IsEqualTo(0);
    }

    [Test] public async Task DoesNotFire_OnAProgramsStructure_AQuestion_OrAVoid()
    {
        var diags = Run("""
            goals.Add(1);
            await list.Remove(1);
            list.Clear();
            """);

        await Assert.That(Found(diags)).IsEqualTo(0);
    }

    // A value's own code runs for every value: a change it makes on itself and drops (`Add(1);`, `this.Add(2);`, in the
    // list and in list<T>) went nowhere. A structure's own class (goal.list) changes itself where it stands.
    [Test] public async Task Fires_OnAChangeAValueMakesOnItself_NeverOnAStructuresOwn()
    {
        var diags = Run("");
        var inStubs = diags.Where(d => d.Id == "PLNG006" && d.Location.GetLineSpan().Path == "/src/Stubs.cs")
            .Select(d => d.Location.GetLineSpan().StartLinePosition.Line).ToList();

        await Assert.That(inStubs.Count).IsEqualTo(3).Because("Inside's two calls and Typed's one; Mine's are the structure's");
        await Assert.That(inStubs.Distinct().Count()).IsEqualTo(2).Because("Inside's line and Typed's line, never Mine's");
    }
}
