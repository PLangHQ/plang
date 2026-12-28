namespace PLang.Tests.App.Modules.on;

/// <summary><c>%!data%</c> in a recovery's goal and after it.</summary>
public class RecoveryDataTests : variable.NeverSetFixture
{
    private const string Read = "made-up-line-6104";
    private const string Fails = "error.throw(Message=\"it broke\", Key=\"Broke\"); on.error(Recovery=[goal.call(Name=\"Fix\")])";

    public RecoveryDataTests() => System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "a.txt"), Read);

    [Test]
    public async Task ARecoveryThatSucceeds_IsTheStepsAnswer()
    {
        await Goal("Fix", "variable.set(Name=%x%, Value=\"fixed\")");
        Listen();

        var result = await Run("file.read(Path=\"a.txt\")", Fails, "output.write(Data=\"after:%!data%;\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains("after:fixed;");
    }

    [Test]
    public async Task FirstInARecoverysGoal_DataIsWhatTheFailedActionFound()
    {
        await Goal("Fix", "output.write(Data=%!data%)");
        Listen();

        var result = await Run("file.read(Path=\"a.txt\")", Fails);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains(Read);
    }
}
