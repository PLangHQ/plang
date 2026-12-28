using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests.Generator.Diagnostics;

/// <summary>A place is the gate's yes, and all the disk's methods take: one made anywhere but in the gate, or by a place
/// for what is under it, fails the build.</summary>
public class PlaceBanTests
{
    private const string Folder = "/workspace/plang/PLang/app/type/item/path/file/";

    private const string Stub = """
        namespace app.type.item.path.file.place {
            public sealed class @this { internal @this(string at, string written, int verb) { } }
        }
        """;

    private static bool Refused(string made, string at)
    {
        var options = new CSharpParseOptions(LanguageVersion.Preview);
        var caller = $$"""
            namespace app.somewhere {
                using Place = app.type.item.path.file.place.@this;
                public class Maker { public Place Go() => {{made}}; }
            }
            """;
        var compilation = CSharpCompilation.Create("PlaceBanTest",
            new[]
            {
                CSharpSyntaxTree.ParseText(Stub, options, path: Folder + "place/this.cs"),
                CSharpSyntaxTree.ParseText(caller, options, path: at),
            },
            new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var driver = (GeneratorDriver)CSharpGeneratorDriver.Create(new[] { new PLang.Generators.@this().AsSourceGenerator() });
        return driver.RunGenerators(compilation).GetRunResult().Diagnostics
            .Any(found => found.Id == PLang.Generators.Diagnostics.Plng008.DiagnosticId && found.Severity == DiagnosticSeverity.Error);
    }

    [Test]
    [Arguments("new Place(\"a\", \"a\", 1)", "/workspace/plang/PLang/app/module/foo/Test.cs")]
    [Arguments("new(\"a\", \"a\", 1)", "/workspace/plang/PLang/app/module/foo/Test.cs")]
    [Arguments("new(\"a\", \"a\", 1)", Folder + "this.Operations.cs")]
    [Arguments("new(\"a\", \"a\", 1)", Folder + "filesystem/this.cs")]
    public async Task APlaceMadeAnywhereElse_FailsTheBuild(string made, string at)
        => await Assert.That(Refused(made, at)).IsTrue();

    [Test]
    public async Task APlaceMadeByTheGate_Builds()
        => await Assert.That(Refused("new(\"a\", \"a\", 1)", Folder + "this.Authorize.cs")).IsFalse();

    // the build looks only at what is made of as many things as a place is
    [Test]
    public async Task APlace_IsMadeOneWay_OfThreeThings()
    {
        var made = typeof(global::app.type.item.path.file.place.@this).GetConstructors(
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        await Assert.That(made.Length).IsEqualTo(1);
        await Assert.That(made[0].GetParameters().Length).IsEqualTo(3);
        await Assert.That(made[0].IsAssembly).IsTrue();
    }
}
