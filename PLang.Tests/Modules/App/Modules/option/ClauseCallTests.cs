using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.option;

/// <summary>A clause (<c>on.error</c>, <c>on.cache</c>, <c>on.timeout</c>) runs in a call of its own, under the call of the
/// action it wraps: the action running is the clause while it runs, and the wrapped one again when an attempt does. A saved
/// run and an error's callback go on as they would with no such call.</summary>
public class ClauseCallTests : NeverSetFixture
{
    private const string Empty = "variable.set(Name=%n%, Value=null)";

    // the variable whose `next` a step reads, which keeps the call it is read in and answers value
    private async Task<System.Func<global::app.call.@this?>> Read(string name, string value)
    {
        var held = Ctx.Ok(value).Peek();
        global::app.call.@this? call = null;
        await Ctx.Variable.Set(new global::app.data.@this(name, new Counted(App.type.list["item"], () =>
        {
            call = Ctx.call.Current;
            return held;
        }), context: Ctx));
        return () => call;
    }

    private static string Of(global::app.call.@this? call) => $"{call?.Action?.Module.Name}.{call?.Action?.Name}";

    // The snapshots a run takes are signed: the app holds an identity of its own.
    private async Task Signing()
    {
        await AsOneTest();
        App.TestIdentity();
    }

    // ── while it runs ──

    [Test]
    [Arguments("error.throw(Message=%wrapped.next%); on.error(Message=%clause.next%, Ignore=true)", "error.throw", "on.error")]
    [Arguments("list.split(Value=%wrapped.next%); on.timeout(After=%clause.next%)", "list.split", "on.timeout")]
    [Arguments("list.split(Value=%wrapped.next%); on.cache(Duration=%clause.next%)", "list.split", "on.cache")]
    public async Task WhileAClauseRuns_TheActionRunningIsTheClause(string step, string action, string clause)
    {
        var wrapped = await Read("wrapped", "10s");
        var inside = await Read("clause", "10s");

        var result = await Run(step);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Of(inside())).IsEqualTo(clause);
        await Assert.That(Of(inside()!.Caller)).IsEqualTo(action);
        await Assert.That(inside()!.Step).IsSameReferenceAs(inside()!.Caller!.Step);
        await Assert.That(inside()!.Goal).IsSameReferenceAs(inside()!.Caller!.Goal);
        // the clause before the attempt has ended: the attempt runs in its action's call
        await Assert.That(Of(wrapped())).IsEqualTo(action);
        await Assert.That(wrapped()).IsSameReferenceAs(inside()!.Caller);
    }

    // ── a retry ──

    // on.error has a Key too: a retry read in its call would ask for that one
    [Test]
    [Arguments(null, "error")]
    [Arguments("Mine", "Mine")]
    public async Task ARetry_ReadsAnEmptyOption_AsItsOwnActions(string? setting, string key)
    {
        if (setting != null) Ctx.Setting.Set($"{App.Module("error")!["throw"]!.Address}.key", setting);

        var result = await Run(Empty, "error.throw(Message=\"boom\", Key=%n%); on.error(RetryCount=1)");

        await Assert.That(result.Error?.Key).IsEqualTo(key).Because(Why(result));
        await Assert.That(string.Join(", ", Ctx.call.Audit.Select(error => $"{error.call?.Action?.Name} {error.Key}")))
            .IsEqualTo($"throw {key}, throw {key}");
    }

    // ── a saved run ──

    // what runs in a clause (a goal its recovery calls) stands under the clause's frame, which has no rest of its own
    [Test]
    public async Task ARunSavedUnderAClause_GoesOnWithTheRestOfTheStepOnce_ThenTheNext()
    {
        await Signing();
        var fix = await Goal("Fix", "variable.set(Name=%x%, Value=1)", "list.add(ListName=%ran%, Value=\"fixed\")");
        var start = await Goal("Start", "variable.set(Name=%ran%, Value=[])",
            "error.throw(Message=\"boom\"); on.error(Ignore=true); list.add(ListName=%ran%, Value=\"rest\")",
            "list.add(ListName=%ran%, Value=\"next\")",
            "goal.return(Data=%ran%)");
        await (await Ctx.Action("variable.set(Name=%ran%, Value=[])")).Start(Ctx);
        var setting = await Ctx.call.Setting();
        var code = start.Step[1].Code;
        global::app.data.@this saved;
        await using (Ctx.call.Push(start, setting))
        await using (Ctx.call.Push(start.Step[1], setting))
        await using (Ctx.call.Push(code[0], setting, Ctx.Variable))
        await using (code[1].Frame(Ctx.call, setting, Ctx.Variable))
        await using (Ctx.call.Push(fix, setting))
        await using (Ctx.call.Push(fix.Step[0], setting))
        await using (Ctx.call.Push(fix.Step[0].Code[0], setting, Ctx.Variable))
            saved = await new global::app.module.snapshot.save(Ctx).Start();
        await Assert.That(saved.Success).IsTrue().Because(Why(saved));
        await Ctx.Variable.Set("snap", saved);

        var resumed = await (await Ctx.Action("snapshot.resume(Snapshot=%snap%)")).Start(Ctx);

        await Assert.That(resumed.Success).IsTrue().Because(Why(resumed));
        await Assert.That(await Ran(resumed)).IsEqualTo("fixed, rest, next");
    }

    private async Task<string> Ran(global::app.data.@this result)
        => string.Join(", ", ((global::app.type.item.list.@this)(await result.Value())!).Items(Ctx).Select(row => row.Peek().ToString()));

    // ── a callback ──

    // the error is the clause's, the call it happened in the wrapped action's: gone on from, that action runs again
    [Test]
    public async Task TheCallbackOfATimeout_RunsTheActionAgain()
    {
        await Signing();
        var result = await Run("timer.sleep(Duration=\"60s\"); on.timeout(After=\"200ms\")");
        await Assert.That(result.Error?.Key).IsEqualTo("Timeout").Because(Why(result));
        await Assert.That(Of(result.Error!.call)).IsEqualTo("timer.sleep");

        var callback = await result.Error.Callback(Ctx);
        await Assert.That(callback.Success).IsTrue().Because(Why(callback));
        var again = await new global::app.goal.step.action.composed.@this(
            new global::app.module.callback.start(Ctx) { Callback = callback }, Ctx).Start(Ctx);

        await Assert.That(again.Error?.Key).IsEqualTo("Timeout").Because(Why(again));
    }
}
