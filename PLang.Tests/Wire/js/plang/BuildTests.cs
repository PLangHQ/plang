using System.Diagnostics;
using PLang.Tests.Shared;

namespace PLang.Tests.Js;

/// <summary>
/// The build of plang.js (<c>plang.js.targets</c>, its target <c>BuildPlangJs</c>): the compiler is checked against its
/// pinned hash before it runs, and what it makes lands beside the binary, never in the source.
/// </summary>
public class BuildTests
{
    private static async Task<(int exit, string said)> Build(string output, params string[] properties)
    {
        var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in new[]
                 {
                     "msbuild", Path.Combine(Fixture.Root(), "PlangConsole", "PLangConsole.csproj"),
                     "-t:BuildPlangJs", "-nologo", $"-p:OutDir={output}{Path.DirectorySeparatorChar}",
                 }.Concat(properties))
            start.ArgumentList.Add(argument);
        using var build = Process.Start(start)!;
        var error = build.StandardError.ReadToEndAsync();
        var said = await build.StandardOutput.ReadToEndAsync() + await error;
        await build.WaitForExitAsync();
        return (build.ExitCode, said);
    }

    [Test]
    public async Task TheBuild_PutsPlangJsBesideTheBinary()
    {
        await Assert.That(File.Exists(Path.Combine(Page.Built, "app", "this.js"))).IsTrue();
        // <OutDir>/os is a link into the source tree: nothing built goes there
        await Assert.That(Directory.Exists(Path.Combine(AppContext.BaseDirectory, "os", "js"))).IsFalse();
        await Assert.That(Directory.Exists(Path.Combine(Fixture.Root(), "js", "plang", "app"))).IsTrue();
        await Assert.That(Directory.GetFiles(Path.Combine(Fixture.Root(), "js"), "*.js", SearchOption.AllDirectories)).IsEmpty()
            .Because("nothing built is beside the source");
    }

    [Test]
    public async Task ACompilerWhoseHashIsNotThePinnedOne_FailsTheBuild_AndIsNotRun()
    {
        var output = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "plang_tsc_" + Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            // the control: with the pinned hash the target builds, so the failure below is the hash's
            var right = await Build(output);
            await Assert.That(right.exit).IsEqualTo(0).Because(right.said);
            await Assert.That(File.Exists(Path.Combine(output, "js", "plang", "app", "this.js"))).IsTrue();
            Directory.Delete(Path.Combine(output, "js"), true);

            var wrong = await Build(output, "-p:TscHash=0000000000000000000000000000000000000000000000000000000000000000");

            await Assert.That(wrong.exit).IsNotEqualTo(0);
            await Assert.That(wrong.said).Contains("hash", StringComparison.OrdinalIgnoreCase);
            await Assert.That(Directory.Exists(Path.Combine(output, "js"))).IsFalse();
        }
        finally { Directory.Delete(output, true); }
    }

    // a page would go on being given a module whose source is gone
    [Test]
    public async Task ASourceThatIsGone_TakesItsBuiltFileWithIt()
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "plang_js_source_" + Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            var source = Directory.CreateDirectory(Path.Combine(root, "source", "app")).Parent!.FullName + Path.DirectorySeparatorChar;
            File.Copy(Path.Combine(Fixture.Root(), "js", "plang", "tsconfig.json"), Path.Combine(source, "tsconfig.json"));
            await File.WriteAllTextAsync(Path.Combine(source, "app", "stays.ts"), "export default 1;\n");
            await File.WriteAllTextAsync(Path.Combine(source, "app", "goes.ts"), "export default 2;\n");
            var output = Path.Combine(root, "output");
            string[] properties = [$"-p:PlangJsSource={source}", $"-p:IntermediateOutputPath={Path.Combine(root, "obj")}{Path.DirectorySeparatorChar}"];
            string Built(string name) => Path.Combine(output, "js", "plang", "app", name);

            var both = await Build(output, properties);
            await Assert.That(both.exit).IsEqualTo(0).Because(both.said);
            await Assert.That(File.Exists(Built("goes.js"))).IsTrue();

            File.Delete(Path.Combine(source, "app", "goes.ts"));
            var one = await Build(output, properties);

            await Assert.That(one.exit).IsEqualTo(0).Because(one.said);
            await Assert.That(File.Exists(Built("goes.js"))).IsFalse();
            await Assert.That(File.Exists(Built("stays.js"))).IsTrue();
        }
        finally { Directory.Delete(root, true); }
    }
}
