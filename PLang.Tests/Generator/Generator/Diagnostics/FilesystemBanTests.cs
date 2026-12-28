using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests.Generator.Diagnostics;

/// <summary>permission-gate test.md row 44: the filesystem's methods touch the disk and ask nothing, so only a path calls
/// them. A call from any other file fails the build, as a <c>System.IO</c> reach does.</summary>
public class FilesystemBanTests
{
    // the filesystem as far as a caller sees it: a method that touches the disk, and a folder of its own
    private const string Stubs = """
        namespace app.type.item.path.file.filesystem {
            public class @this {
                protected internal virtual bool IsFile(string at) => false;
                protected internal virtual void Delete(string at) { }
                public string root => "/";
            }
        }
        """;

    private const string Module = "/workspace/plang/PLang/app/module/foo/Test.cs";
    private const string Path = "/workspace/plang/PLang/app/type/item/path/file/Test.cs";

    private static bool Refused(string caller, string at)
    {
        var options = new CSharpParseOptions(LanguageVersion.Preview);
        var compilation = CSharpCompilation.Create("FilesystemBanTest",
            new[]
            {
                CSharpSyntaxTree.ParseText(Stubs, options, path: "/workspace/plang/PLang/app/type/item/path/file/filesystem/this.cs"),
                CSharpSyntaxTree.ParseText(caller, options, path: at),
            },
            new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var driver = (GeneratorDriver)CSharpGeneratorDriver.Create(new[] { new PLang.Generators.@this().AsSourceGenerator() });
        return driver.RunGenerators(compilation).GetRunResult().Diagnostics
            .Any(found => found.Id.StartsWith("PLNG") && found.Severity == DiagnosticSeverity.Error);
    }

    private static string Handler(string body) => $$"""
        namespace app.module.foo {
            using Disk = app.type.item.path.file.filesystem.@this;
            public class Handler {
                public object Go(Disk disk) => {{body}};
            }
        }
        """;

    [Test]
    [Arguments("disk.IsFile(\"x\")")]
    [Arguments("(System.Action<string>)disk.Delete")]
    public async Task AModuleThatReachesTheDisk_FailsTheBuild(string body)
    {
        await Assert.That(Refused(Handler(body), Module)).IsTrue();
    }

    [Test]
    public async Task APathThatReachesTheDisk_Builds()
    {
        await Assert.That(Refused(Handler("disk.IsFile(\"x\")"), Path)).IsFalse();
    }

    // the build looks only at a use of a name it knows, so a method the filesystem gets has to be one of them
    [Test]
    public async Task EveryMethodOfTheFilesystem_IsLookedAt()
    {
        var disk = typeof(global::app.type.item.path.file.filesystem.@this);
        var methods = disk.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
            .Where(method => method.IsVirtual && !method.IsSpecialName).Select(method => method.Name);

        await Assert.That(string.Join(", ", methods.Except(PLang.Generators.Diagnostics.Plng007.Names))).IsEqualTo("");
    }

    [Test]
    public async Task AModuleThatReadsAFolderOfTheFilesystem_Builds()
    {
        await Assert.That(Refused(Handler("disk.root"), Module)).IsFalse();
    }
}
