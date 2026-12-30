using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.actions.EventTests;

/// <summary>
/// A clause held by <c>on.event</c> runs whole: it is one event, on the side its kind has on the moment, whatever
/// <c>When</c> says, and one run of the step binds one.
/// </summary>
public class HeldClauseTests : NeverSetFixture
{
    private const string Cache = "on.cache(Duration=\"10m\")";
    private const string ReadStart = "%!app.module.file.read.on.start%";

    private static string OnEvent(string moment, string clause, string when = "before", string option = "")
        => $"on.event(Event={moment}, When={when}, Action={clause}{option})";

    // the running actor's events that hold a clause the program bound (plang's own system events left out)
    private List<global::app.@event.@this> Bound()
        => Ctx.Actor!.@event.Items()
            .Where(e => e.action is { } action && action.Module.Name == "on" && action.Step?.Goal.IsSystem != true).ToList();

    private string Sides() => string.Join(",", Bound().Select(e => $"{e.Name}.{e.When}").Order(System.StringComparer.Ordinal));

    private void OnDisk(string text) => System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "note.txt"), text);

    // the file read and used, changed on disk, read again: what the second read got
    private async Task<string?> ReadTwice()
    {
        OnDisk("first");
        await Done("file.read(Path=\"note.txt\"); variable.set(Name=%first%, Value=%!data%)");
        await Assert.That(await Held("first")).IsEqualTo("first");
        OnDisk("changed");
        await Done("file.read(Path=\"note.txt\"); variable.set(Name=%second%, Value=%!data%)");
        return await Held("second");
    }

    private async Task Done(params string[] steps)
    {
        var result = await Run(steps);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // ---- before the start, whatever When says ----

    [Test]
    [Arguments("before")]
    [Arguments("after")]
    public async Task ACache_IsHeldBeforeTheStart_AndHits(string when)
    {
        await Done(OnEvent(ReadStart, Cache, when));

        await Assert.That(Sides()).IsEqualTo("start.before");
        await Assert.That(await ReadTwice()).IsEqualTo("first");
    }

    [Test]
    [Arguments("before")]
    [Arguments("after")]
    public async Task ATimeout_IsHeldBeforeTheStart_AndCutsALongOne(string when)
    {
        await Done(OnEvent("%!app.module.timer.sleep.on.start%", "on.timeout(After=\"100ms\")", when));

        await Assert.That(Sides()).IsEqualTo("start.before");
        var result = await Run("timer.sleep(Duration=\"5s\")");
        await Assert.That(result.Success).IsFalse().Because("the sleep is longer than its deadline");
        await Assert.That(result.Error!.Key).IsEqualTo("Timeout").Because(result.Error.Message);
    }

    // the deadline is one sleep's: taken off after it, so what follows isn't cancelled
    [Test]
    public async Task ATimeoutsDeadline_IsTakenOff_AfterTheSleepItWasFor()
    {
        await Done(OnEvent("%!app.module.timer.sleep.on.start%", "on.timeout(After=\"200ms\")"));

        await Done("timer.sleep(Duration=\"10ms\")", "timer.sleep(Duration=\"10ms\")",
            "file.save(Path=\"after.txt\", Value=\"x\")", "variable.set(Name=%after%, Value=\"ran\")");
        await Task.Delay(400);
        await Done("file.read(Path=\"after.txt\"); variable.set(Name=%read%, Value=%!data%)",
            "timer.sleep(Duration=\"10ms\")");

        await Assert.That(await Held("after")).IsEqualTo("ran");
    }

    // ---- taken off ----

    private const string Bind = "on.event(Event=%!app.module.file.read.on.start%, When=before, Action=on.cache(Duration=\"10m\")); "
        + "variable.set(Name=%bound%, Value=%!data%)";

    private async Task<global::app.@event.@this> Answered()
        => (global::app.@event.@this)(await Ctx.Variable.Get("bound")).Peek();

    [Test]
    public async Task UnbindingTheAnsweredEvent_LeavesNone()
    {
        await Done(Bind);
        await Ctx.Variable.Set("target", await Answered());

        await Done("on.unbind(Event=%target%)");

        await Assert.That(Bound()).IsEmpty();
        await Assert.That(await ReadTwice()).IsEqualTo("changed").Because("nothing is cached any more");
    }

    [Test]
    public async Task AStepRunTwice_UnbindingOne_LosesOnlyThatOne()
    {
        var step = await Goal("Bind", Bind);
        await (await step.Start(Ctx)).IsSuccess();
        var first = await Answered();
        await (await step.Start(Ctx)).IsSuccess();
        var second = await Answered();
        await Assert.That(Bound().Count).IsEqualTo(2);

        await Ctx.Variable.Set("target", first);
        await Done("on.unbind(Event=%target%)");

        await Assert.That(Sides()).IsEqualTo("start.before");
        await Assert.That(Bound()).Contains(second);
        await Assert.That(Bound()).DoesNotContain(first);
    }

    // ---- a sub app ----

    [Test]
    public async Task ASubApp_TakesItIn()
    {
        await Done(OnEvent(ReadStart, Cache));
        Another();

        await Assert.That(await ReadTwice()).IsEqualTo("first");
        await Assert.That(Sides()).IsEqualTo("start.before");
    }

    [Test]
    public async Task ASubApp_WithSubNone_TakesInNone()
    {
        await Done(OnEvent(ReadStart, Cache, option: ", Sub=\"none\""));
        Another();

        await Assert.That(await ReadTwice()).IsEqualTo("changed");
        await Assert.That(Sides()).IsEqualTo("");
    }

    // ---- a moment the clause has no side of ----

    [Test]
    [Arguments("error", Cache)]
    [Arguments("error", "on.timeout(After=\"100ms\")")]
    [Arguments("start", "on.error(Ignore=true)")]
    public async Task AMomentTheClauseHasNoSideOf_IsRefused(string moment, string clause)
    {
        var result = await Run(OnEvent($"%!app.module.file.read.on.{moment}%", clause));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("ClauseNoEvent").Because(result.Error.Message);
        await Assert.That(Bound()).IsEmpty();
    }

    // a clause runs on an action: held on an item that is none and stands for none, it would never run. Nor on one step's
    // own action: an actor's events are asked for by the module's action
    [Test]
    [Arguments("%!step.code[0].on.start%", "on.timeout(After=\"100ms\")")]
    [Arguments("%!app.type.step.on.start%", "on.timeout(After=\"100ms\")")]
    [Arguments("%!app.type.goal.on.start%", Cache)]
    [Arguments("%!app.type.goal.on.error%", "on.error(Ignore=true)")]
    public async Task AnItemThatHasNoAction_IsRefused(string moment, string clause)
    {
        var result = await Run(OnEvent(moment, clause));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("ClauseNoEvent").Because(result.Error.Message);
        await Assert.That(Bound()).IsEmpty();
    }

    // an action, its module, and the type of every action each have one
    [Test]
    [Arguments("%!app.module.timer.sleep.on.start%")]
    [Arguments("%!app.module.timer.on.start%")]
    [Arguments("%!app.type.action.on.start%")]
    public async Task AnItemThatHasTheAction_RunsTheClauseOnIt(string moment)
    {
        await Done(OnEvent(moment, "on.timeout(After=\"100ms\")"));

        var result = await Run("timer.sleep(Duration=\"5s\")");

        await Assert.That(result.Error?.Key).IsEqualTo("Timeout").Because(Why(result));
    }

    // on.error has one side of an error, and runs on it whichever When is written
    [Test]
    [Arguments("before")]
    [Arguments("after")]
    public async Task AnOnError_IsHeldOnItsOneSide_AndTakesTheError(string when)
    {
        await Done(OnEvent("%!app.type.action.on.error%", "on.error(Ignore=true)", when));

        await Assert.That(Sides()).IsEqualTo("error.before");
        await Done("file.read(Path=\"nowhere.txt\")", "variable.set(Name=%went%, Value=\"on\")");
        await Assert.That(await Held("went")).IsEqualTo("on");
    }
}
