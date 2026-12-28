namespace PLang.Tests.App.Modules.goal;

/// <summary>A step's code written from formal and run as it is, with no save between, runs as the saved one does: its loops
/// know what they run, its clauses are its actions'.</summary>
public class WrittenChainTests : variable.NeverSetFixture
{
    private const string Loop = "loop.foreach(Collection=[1, 2], Item=%i%); list.add(ListName=%log%, Value=%i%)";
    private const string Noted = "on.error(Recovery=[list.add(ListName=%log%, Value=\"noted\")])";

    private async Task<string> Logged()
        => await Ctx.Variable.GetValue("log") is global::app.type.item.list.@this list
            ? string.Join(",", list.Items(Ctx).Select(row => row.Peek().ToString())) : "";

    [Test]
    [Arguments(Loop, "1,2")]
    [Arguments($"condition.if(Left=1, Operator=\"==\", Right=1) {{ {Loop} }}", "1,2")]
    [Arguments($"error.throw(Message=\"made-up\"); on.error(Recovery=[loop.foreach(Collection=[1, 2], Item=%i%), list.add(ListName=%log%, Value=%i%)])", "1,2")]
    [Arguments($"error.throw(Message=\"made-up\"); {Noted}", "noted")]
    public async Task CodeWrittenToAStep_RunsAsSavedCodeDoes(string formal, string logged)
    {
        await Ctx.Variable.Set("log", new List<object?>());
        await Ctx.Variable.Set("i", 9);
        var goal = await Goal("Start", "variable.set(Name=%x%, Value=1)");
        var step = goal.Step[0];
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(formal, Ctx);
        await read.IsSuccess();
        await (await step.Set("code", false, read, Ctx)).IsSuccess();

        var result = await goal.Start(Ctx);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Logged()).IsEqualTo(logged);
    }

    // the build puts a sort's write-back in after the chain is read: it is an item's, not the loop's own keep
    [Test]
    public async Task ASortInABuiltLoop_IsWrittenBackByTheItems()
    {
        App.Building();
        await Ctx.Variable.Set("people", new List<object?> { 3, 1, 2 });
        var goal = global::app.goal.@this.Parse(
            "Start\n- loop.foreach(Collection=[1, 2], Item=%i%); list.query(List=%people%, Query={order: {}})\n",
            global::app.type.item.path.@this.Resolve("/Start.goal", Ctx), Ctx)!;
        await (await goal.Step.Read("", App.actor.list.System.Context)).IsSuccess();
        await Assert.That(goal.Step[0].Code.CountRaw).IsEqualTo(3);

        var result = await goal.Start(Ctx);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("people")).IsEqualTo("[1, 2, 3]");
    }
}
