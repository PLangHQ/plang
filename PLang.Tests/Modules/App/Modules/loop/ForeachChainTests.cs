namespace PLang.Tests.App.actions.loop;

/// <summary>
/// What each item of a loop runs is the step's own chain after the loop: a clause belongs to its action, a condition
/// runs its branch, a loop inside it takes the rest. Built from formal, written as the .pr, read back and run; what the
/// items did is in <c>%!app.log%</c>, which an item in parallel writes too.
/// </summary>
public class ForeachChainTests : System.IAsyncDisposable
{
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/app").Testing().Building();
    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    public async System.Threading.Tasks.ValueTask DisposeAsync() => await _app.DisposeAsync();

    private const string Log = "list.add(ListName=%!app.log%, Value=";

    private async Task<global::app.goal.@this> Built(params string[] step)
    {
        var goal = global::app.goal.@this.Parse($"Start\n- {string.Join("\n- ", step)}\n",
            global::app.type.item.path.@this.Resolve("/Start.goal", Ctx), Ctx)!;
        await (await goal.Step.Read("", _app.actor.list.System.Context)).IsSuccess();
        return await RealGoalLoad.ViaChannel(_app, goal);
    }

    // what the items logged, in the order of its text: in parallel any item may end first
    private async Task<string> Logged()
        => await Ctx.Variable.GetValue("!app.log") is global::app.type.item.list.@this list
            ? string.Join(",", list.Items(Ctx).Select(row => row.Peek().ToString()).Order(System.StringComparer.Ordinal)) : "";

    [Test]
    [Arguments($"math.add(A=%i%, B=1); on.error(Ignore=true); {Log}%!data%)", "2,3")]
    [Arguments($"condition.if(Left=%i%, Operator=\">\", Right=1) {{ {Log}%i%) }}", "2")]
    [Arguments($"condition.if(Left=%i%, Operator=\">\", Right=1) {{ {Log}\"big\") }}; condition.else() {{ {Log}\"small\") }}", "big,small")]
    [Arguments($"loop.foreach(Collection=[10, 20], Item=%j%); {Log}%j%)", "10,10,20,20")]
    [Arguments($"math.add(A=%i%, B=1); variable.set(Name=%r%, Value=%!data%); {Log}%r%)", "2,3")]
    public async Task AnItem_RunsTheStepsChain(string chain, string logged)
    {
        // one after another, then as tasks — one at a time, as two items adding to one list at once would lose an add
        foreach (var parallel in new[] { "", ", Parallel={cpu: 1}" })
        {
            await using var loop = new ForeachChainTests();
            await loop.Ctx.Variable.Set("!app.log", new List<object?>());
            var ran = await (await loop.Built($"loop.foreach(Collection=[1, 2], Item=%i%{parallel}); {chain}")).Start(loop.Ctx);
            await ran.IsSuccess();
            // in parallel the loop answers its task, and what the items did is that task's answer
            if (parallel != "") await (await ((global::app.task.@this)(await ran.Value())!).Wait()).IsSuccess();
            await Assert.That(await loop.Logged()).IsEqualTo(logged).Because($"with '{parallel}'");
        }
    }

    // with no event running there is nothing to cancel: an error, so the loop ends at the first item
    [Test]
    public async Task ACancelInAnItem_WithNoEventRunning_IsRefused()
    {
        await Ctx.Variable.Set("!app.log", new List<object?>());

        var ran = await (await Built($"loop.foreach(Collection=[1, 2], Item=%i%); {Log}%i%); on.cancel(Value=1); {Log}\"after\")")).Start(Ctx);

        await Assert.That(ran.Error?.Status.Code.ToInt32()).IsEqualTo(400);
        await Assert.That(await Logged()).IsEqualTo("1");
    }

    [Test]
    public async Task AReturnInAnItem_EndsTheLoopAndItsGoal()
    {
        await Ctx.Variable.Set("!app.log", new List<object?>());

        var ran = await (await Built($"loop.foreach(Collection=[1, 2], Item=%i%); {Log}%i%); goal.return()", $"{Log}\"after\")")).Start(Ctx);

        await ran.IsSuccess();
        await Assert.That(await Logged()).IsEqualTo("1");
    }

    [Test]
    public async Task AFailureInAnItem_EndsTheLoopWithIt()
    {
        await Ctx.Variable.Set("!app.log", new List<object?>());

        var ran = await (await Built($"loop.foreach(Collection=[1, 2], Item=%i%); {Log}%i%); error.throw(Message=\"stop\", Key=\"Stop\")")).Start(Ctx);

        await Assert.That(ran.Error?.Key).IsEqualTo("Stop");
        await Assert.That(await Logged()).IsEqualTo("1");
    }

    // side by side the first of the items to fail is the loop's answer, whole: its message, the step it failed at and the
    // call it was in. One that went well leaves only its count
    [Test]
    public async Task AFailureInAnItemSideBySide_IsTheLoopsAnswer_WithWhereItHappened()
    {
        async Task<global::app.data.@this> Answered(string rounds)
        {
            var ran = await (await Built($"loop.foreach(Collection={rounds}, Item=%i%, Parallel={{cpu: 2}}); condition.if(Left=%i%, Operator=\">\", Right=1) {{ error.throw(Message=\"stop %i%\", Key=\"Stop\") }}")).Start(Ctx);
            await ran.IsSuccess();
            return await ((global::app.task.@this)(await ran.Value())!).Wait();
        }

        var failed = await Answered("[1, 2, 3]");
        await Assert.That(failed.Error?.Key).IsEqualTo("Stop");
        await Assert.That(failed.Error?.Message).IsEqualTo("stop 2");
        await Assert.That(failed.Error?.Step?.Goal?.Name).IsEqualTo("Start");
        await Assert.That(failed.Error?.call?.Action?.ToString()).IsNotNull();

        var went = await Answered("[1, 0]");
        await went.IsSuccess();
        await Assert.That((await went.Get("count")).Peek().ToString()).IsEqualTo("2");
    }

    // an output that cancels the run when it is written to
    private sealed class Cancelling : global::app.channel.@this
    {
        private readonly global::app.actor.context.@this _context;
        private readonly System.Threading.CancellationTokenSource _cancel;
        public Cancelling(global::app.actor.context.@this context, System.Threading.CancellationTokenSource cancel) : base(context.Actor!.Channel)
        { _context = context; _cancel = cancel; Name = "output"; Direction = global::app.channel.ChannelDirection.Bidirectional; }
        public override Task<global::app.data.@this> Write(global::app.data.@this data, CancellationToken ct = default) { _cancel.Cancel(); return Task.FromResult(_context.Ok()); }
        public override Task<global::app.data.@this> Read(CancellationToken ct = default) => Task.FromResult(_context.Ok((object?)null));
        public override Task<global::app.data.@this> Ask(global::app.module.output.ask action, CancellationToken ct = default) => Task.FromResult(_context.Ok((object?)null));
    }

    // the keep at the end is the loop's: no item runs it, so a loop that fails has kept nothing
    [Test]
    public async Task ALoopThatFails_KeepsNoItemsAnswer()
    {
        var ran = await (await Built("loop.foreach(Collection=[1, 0], Item=%i%); math.divide(A=1, B=%i%); variable.set(Name=%r%, Value=%!data%)")).Start(Ctx);

        await ran.IsFailure();
        await Assert.That((await Ctx.Variable.Get("r")).IsInitialized).IsFalse();
    }

    [Test]
    public async Task ALoopCancelledInsideAnItem_AnswersNotComplete()
    {
        await Ctx.Variable.Set("!app.log", new List<object?>());
        using var cancel = new System.Threading.CancellationTokenSource();
        Ctx.PushCancellation(cancel);
        var goal = await Built($"loop.foreach(Collection=[1, 2, 3], Item=%i%); {Log}%i%); output.write(Data=%i%); {Log}\"end\"); variable.set(Name=%r%, Value=%!data%)");
        _app.actor.list.User.Channel.Register(new Cancelling(Ctx, cancel));

        var ran = await goal.Step[0].Start(Ctx);

        // the item the cancel came in stops there and isn't counted
        await ran.IsSuccess();
        await Assert.That(await Logged()).IsEqualTo("1");
        await Assert.That((await Ctx.Variable.Get("r")).Peek().ToString()).IsEqualTo("{count: 0, complete: False}");
    }
}
