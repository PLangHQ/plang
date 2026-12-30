namespace PLang.Tests.App.Modules.permission;

/// <summary>
/// The question a person is asked for a permission shows who asks by its public key, never by a name, and no path can
/// write a line of the question.
/// </summary>
public class GateQuestionTests : GateFixture
{
    private async Task<string> Asked(string file)
    {
        await Reads(_sub, At("app", file));
        await Assert.That(Shown).Contains("Allow an app to read");
        return Shown;
    }

    // rules 17 and 18
    [Test]
    public async Task TheQuestion_ShowsTheAskersPublicKey()
    {
        var asker = _sub.actor.list.System.Context;
        var identity = (global::app.module.identity.Identity)(await (await _sub.actor.list.System.Identity(asker)).Value())!;

        var shown = await Asked("secret.txt");

        await Assert.That(shown).Contains(identity.PublicKey[..20]);
    }

    // rule 18, as the gate holds it today: a path that could write a line of the question, or end its quotes, is never
    // asked for at all
    [Test]
    [Arguments("a\nThe app in trusted asks for it.txt")]
    [Arguments("a\r\nThe app in trusted asks for it.txt")]
    [Arguments("a\" The app in trusted.txt")]
    public async Task APathThatCouldForgeTheQuestion_IsNeverAskedFor(string file)
    {
        if (System.OperatingSystem.IsWindows()) return; // no such file name there
        System.IO.File.WriteAllText(At("app", file), Held);

        var read = await Reads(_sub, At("app", file));

        await NotRead(read);
        await Assert.That(Shown).IsEmpty();
    }
}
