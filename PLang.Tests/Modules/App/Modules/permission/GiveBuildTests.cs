namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md row 22: a <c>give</c> says for good or for a length of time, never both; the build
/// refuses a step that says both, naming the two.</summary>
public class GiveBuildTests : global::PLang.Tests.App.Modules.builder.RefusedAnswerBuildTests
{
    // a goal of one step, written as its own code, built
    private Task<global::app.data.@this> Gives(string options)
    {
        var step = $"permission.give(Identity=%MyIdentity%, Path=\"/data.txt\", {options})";
        _certain = ["s0_permission.give", "s0_@main.permission.give"];
        _answer = [$"[0] {step}"];
        return Build($"Start\n- {step}\n");
    }

    private string Said(global::app.data.@this built, string step)
        => string.Join("\n", Causes(built.Error!).Select(error => error.Message)).Replace(step, "");

    [Test]
    [Arguments("Always=true")]
    [Arguments("Expires=1d")]
    public async Task ForGood_OrForALength_Builds(string option)
    {
        var built = await Gives(option);

        await Assert.That(built.Success).IsTrue().Because(built.Error?.Message + " " + Steps()?.ToJsonString());
    }

    [Test]
    public async Task ForGoodAndForALength_IsRefused_NamingBoth()
    {
        const string both = "Always=true, Expires=1d";

        var built = await Gives(both);

        await Assert.That(built.Success).IsFalse().Because("the build should stop: " + Steps()?.ToJsonString());
        var said = Said(built, $"permission.give(Identity=%MyIdentity%, Path=\"/data.txt\", {both})");
        await Assert.That(said).Contains("Always");
        await Assert.That(said).Contains("Expires");
        // a build that only knows no `Always` names both too, listing what `give` has
        await Assert.That(said).DoesNotContain("has no property");
    }
}
