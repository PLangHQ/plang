using Chains = PLang.Tests.App.Modules.schema.SchemaChainTests;

namespace PLang.Tests.App.Modules.builder;

/// <summary>schema test.md row 34 (218), at the build: a chain 2,000 deep stops it, naming the file. Waiting for 218:
/// each case runs in a process of its own, since today it ends one.</summary>
public class SchemaChainBuildTests : RefusedAnswerBuildTests
{
    [Test] // every way just past the limit; one far past it, below, in a process of its own (241)
    [MethodDataSource(typeof(Chains), nameof(Chains.Refused))]
    public Task S834_AChainPastTheLimit_StopsTheBuild(string which) => Stopped(which, 100);

    [Test, Explicit]
    public Task S834_Build_Inside()
        => Stopped(System.Environment.GetEnvironmentVariable(global::PLang.Tests.App.Modules.schema.SchemaFixture.Case)!, 2000);

    private async Task Stopped(string which, int deep)
    {
        var parts = which.Split('|');
        Chains.Chain((name, content) => System.IO.File.WriteAllText(System.IO.Path.Combine(_root, name), content),
            parts[0], deep, parts[1] == "files");
        _certain = ["s0_variable.set"];
        _answer = [$"[0] {Chains.Set}"];

        var built = await Build($"Start\n- {Chains.Set}\n");

        await Assert.That(built.Success).IsFalse().Because("the build should stop");
        var said = string.Join("\n", Causes(built.Error!).Select(error => error.Message));
        // the file's name first, then what is said of it: the name is `deep.schema.json`
        await Assert.That(said).Contains(".schema.json");
        await Assert.That(said.Replace("deep.schema.json", "")).Contains("deep");
    }

    [Test]
    [Arguments("$ref|files")]
    public Task S834_AChain2000Deep_StopsTheBuild(string which)
        => global::PLang.Tests.App.Modules.schema.SchemaFixture.Alone<SchemaChainBuildTests>(nameof(S834_Build_Inside), memory: 1L << 31, which: which);
}
