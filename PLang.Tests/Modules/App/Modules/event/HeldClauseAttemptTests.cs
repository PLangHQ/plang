using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.actions.EventTests;

/// <summary>
/// A clause held by <c>on.event</c> runs on each action as one written after it does: a deadline is one attempt's, so the
/// action's own <c>on.error</c> sees the timeout and each retry has a deadline of its own, and a recovery's result is
/// never cached.
/// </summary>
public class HeldClauseAttemptTests : NeverSetFixture
{
    private async Task Bound(string item, string clause)
        => await (await Run($"on.event(Event=%!app.module.{item}.on.start%, When=before, Action={clause})")).IsSuccess();

    [Test]
    public async Task ATimeout_IsTheErrorTheActionsOnErrorSees()
    {
        await Bound("timer.sleep", "on.timeout(After=\"100ms\")");

        var result = await Run(
            "timer.sleep(Duration=\"5s\"); on.error(Key=\"Timeout\", Recovery=[variable.set(Name=%late%, Value=\"late\")])",
            "timer.sleep(Duration=\"10ms\")", "variable.set(Name=%went%, Value=\"on\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("late")).IsEqualTo("late");
        await Assert.That(await Held("went")).IsEqualTo("on");
    }

    // each attempt is cut by a deadline of its own, and none is left when they are done: what comes after isn't cancelled
    [Test]
    public async Task ARetry_HasADeadlineOfItsOwn_AndLeavesNone()
    {
        await Bound("timer.sleep", "on.timeout(After=\"150ms\")");
        var clock = System.Diagnostics.Stopwatch.StartNew();

        var result = await Run("timer.sleep(Duration=\"5s\"); on.error(RetryCount=2)");
        var took = clock.ElapsedMilliseconds;
        await Task.Delay(300);
        var next = await Run("timer.sleep(Duration=\"10ms\")", "variable.set(Name=%went%, Value=\"on\")");

        await Assert.That(result.Error?.Key).IsEqualTo("Timeout").Because(Why(result));
        await Assert.That(took).IsGreaterThan(400).Because("three attempts, each its whole deadline");
        await Assert.That(next.Success).IsTrue().Because(Why(next));
        await Assert.That(await Held("went")).IsEqualTo("on");
    }

    [Test]
    public async Task ARecoverysResult_IsNotCached()
    {
        await Bound("file.read", "on.cache(Duration=\"10m\")");
        const string read = "file.read(Path=\"late.txt\"); on.error(Recovery=[variable.set(Name=%x%, Value=\"none\")]); variable.set(Name=%got%, Value=%!data%)";

        await (await Run(read)).IsSuccess();
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "late.txt"), "here");
        await (await Run(read)).IsSuccess();

        await Assert.That(await Held("got")).IsEqualTo("here");
    }

    // the clauses begin once every before event has run, so a check bound after the cache runs on a hit too
    [Test]
    public async Task ACheckBoundAfterTheCache_RunsOnAHit()
    {
        await Goal("Check", "output.write(Data=\"checked;\")");
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "note.txt"), "first");
        Listen();
        await Bound("file.read", "on.cache(Duration=\"10m\")");
        await Bound("file.read", "goal.call(Name=\"Check\")");
        const string read = "file.read(Path=\"note.txt\"); variable.set(Name=%got%, Value=%!data%)";

        await (await Run(read)).IsSuccess();
        await Assert.That(await Held("got")).IsEqualTo("first");
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "note.txt"), "changed");
        await (await Run(read)).IsSuccess();

        await Assert.That(await Held("got")).IsEqualTo("first").Because("the second read is a hit");
        await Assert.That(Output.Split("checked;").Length - 1).IsEqualTo(2);
    }

    // two deadlines on one action: the shorter cuts it whichever is outermost, and both are taken off
    [Test]
    [Arguments("100ms", "5s")]
    [Arguments("5s", "100ms")]
    public async Task AHeldTimeout_AndTheActionsOwn_EndAsTimeout_AndLeaveNone(string held, string after)
    {
        await Bound("timer.sleep", $"on.timeout(After=\"{held}\")");
        var token = Ctx.CancellationToken;

        var result = await Run($"timer.sleep(Duration=\"30s\"); on.timeout(After=\"{after}\")");

        await Assert.That(result.Error?.Key).IsEqualTo("Timeout").Because(Why(result));
        await Assert.That(Ctx.CancellationToken).IsEqualTo(token);
    }

    // taken off while the action it runs on is running: the attempt that began the deadline still ends it
    [Test]
    public async Task ATimeoutUnboundWhileTheActionRuns_StillEndsItsDeadline()
    {
        await Goal("Off", "on.unbind(Event=%bound%)");
        await (await Run("on.event(Event=%!app.module.goal.call.on.start%, When=before, Action=on.timeout(After=\"30s\")); "
            + "variable.set(Name=%bound%, Value=%!data%)")).IsSuccess();
        var token = Ctx.CancellationToken;

        var result = await Run("goal.call(Name=\"Off\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Ctx.CancellationToken).IsEqualTo(token);
    }
}
