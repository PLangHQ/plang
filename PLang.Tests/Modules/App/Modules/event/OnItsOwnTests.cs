namespace PLang.Tests.App.actions.EventTests;

/// <summary>
/// An event's goal that runs on its own and reads the action's options after the action has ended: they are what they
/// were as it started.
/// </summary>
public class OnItsOwnTests : PLang.Tests.App.Modules.sensitive_.SensitiveFixture
{
    private static string Before(string action, string goal)
        => $"on.event(Event=%!app.module.{action}.on.start%, When=before, Action=goal.call(Name=\"{goal}\", Parameter=[{{x: \"the event's\"}}], Parallel=true))";

    // `wait` answers once opened; `done` says the goal got there
    private sealed class Gate(global::app.type.@this type) : global::app.type.item.@this(type)
    {
        internal readonly TaskCompletionSource Open = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly TaskCompletionSource Done = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
        {
            if (key == "wait") await Open.Task;
            else Done.TrySetResult();
            return parent.Context.Ok((global::app.type.item.text.@this)key);
        }
    }

    private async Task<global::app.data.@this> Late(string read, params string[] steps)
    {
        await Goal("Later",
            $"output.write(Data=\"%gate.wait%:{read}\"); on.error(Recovery=[output.write(Data=\"failed %!error.message%\")])",
            "output.write(Data=\":%gate.done%\")");
        Listen();
        var gate = new Gate(App.type.list["item"]);
        await Ctx.Variable.Set("gate", gate);
        var result = await Run([Before("file.save", "Later"), .. steps]);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        gate.Open.SetResult();
        await gate.Done.Task.WaitAsync(TimeSpan.FromSeconds(20));
        for (var i = 0; i < 100 && !Output.Contains(":done"); i++) await Task.Delay(20);
        return result;
    }

    [Test]
    [Arguments("%!data.value%")]
    [Arguments("%!data%")]
    public async Task ReadAfterTheProgramEnded_IsWhatWasSaved(string read)
    {
        await Late(read, "variable.set(Name=%x%, Value=\"first\")", "file.save(Path=\"/one.txt\", Value=%x%)",
            "variable.set(Name=%x%, Value=\"second\")");

        await Assert.That(Output).Contains("first").And.DoesNotContain("second").And.DoesNotContain("the event's").And.DoesNotContain("failed");
    }

    // the step's frame is a called goal's, gone when it is read; the caller has an %x% of its own
    [Test]
    [Arguments("%!data.value%")]
    [Arguments("%!data%")]
    public async Task ReadAfterTheStepsGoalEnded_IsThatGoalsVariable_NeverItsCallers(string read)
    {
        await Goal("Inner", "file.save(Path=\"/one.txt\", Value=%x%)");

        await Late(read, "variable.set(Name=%x%, Value=\"the caller's\")",
            "goal.call(Name=\"Inner\", Parameter=[{x: \"inner one\"}])", "variable.set(Name=%x%, Value=\"the caller's later\")");

        await Assert.That(Output).Contains("inner one").And.DoesNotContain("the event's").And.DoesNotContain("the caller's").And.DoesNotContain("failed");
    }
}
