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
            public class @this<T> : @this { }
        }
        namespace app.type.item.dict { public sealed class @this { public @this Set(string k, object v) => this; } }
        namespace app.goal.list { public sealed class @this : app.type.item.list.@this<int> { } }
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

    [Test] public async Task DoesNotFire_OnACallAListMakesOnItself()
    {
        var diags = Run("");

        await Assert.That(diags.Count(d => d.Id == "PLNG006")).IsEqualTo(0);
    }
}
