namespace PLang.Tests.App.Modules.permission;

/// <summary>
/// No path can write a line of the question a person is asked for a permission.
/// </summary>
public class GateQuestionTests : GateFixture
{
    // as the gate holds it: a path that could write a line of the question, or end its quotes, is never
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
