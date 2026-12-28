namespace PLang.Tests.App.Modules.goal;

/// <summary><c>%!data%</c> around a goal a step calls, and first in the goal of an event before one.</summary>
public class CalledGoalDataTests : variable.NeverSetFixture
{
    private const string Read = "made-up-line-2290";

    public CalledGoalDataTests() => System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "a.txt"), Read);

    [Test]
    public async Task AGoalAStepCalls_ReadsTheCallersLastAnswer_AndHandsItsOwnBack()
    {
        await Goal("Sub", "output.write(Data=%!data%)", "variable.set(Name=%x%, Value=\"from sub\")");
        Listen();

        var result = await Run("file.read(Path=\"a.txt\")", "goal.call(Name=\"Sub\")", "output.write(Data=\"after:%!data%;\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains(Read).And.Contains("after:from sub;");
    }

    [Test]
    public async Task BeforeAGoalCalledWithNothing_DataIsEmpty_NeverTheCallersLastAnswer()
    {
        await Goal("Sub", "variable.set(Name=%x%, Value=1)");
        await Goal("Check", "variable.set(Name=%seen%, Value=\"<%!data%>\")");

        var result = await Run("on.event(Event=%!app.goal[\"Sub\"].on.start%, When=before, Action=goal.call(Name=\"Check\"))",
            "file.read(Path=\"a.txt\")", "goal.call(Name=\"Sub\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var seen = await Held("seen");
        // an empty dict or nothing at all, as it writes itself
        await Assert.That(seen is "<>" or "<{}>").IsTrue().Because($"seen: {seen}");
    }
}
