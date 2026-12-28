namespace PLang.Tests.App.Modules.loop;

/// <summary>What follows a loop in its step is run by the loop, once for each item, and by nobody else: however the loop
/// ends, well, failed, recovered, answered from the cache or cancelled. What ran is in <c>%log%</c>, in order.</summary>
public class LoopOnceTests : variable.NeverSetFixture
{
    private static string Log(string value) => $"list.add(ListName=%log%, Value={value})";
    private static string Loop(string items, string name = "i") => $"loop.foreach(Collection={items}, Item=%{name}%)";
    private static readonly string Noted = $"on.error(Recovery=[{Log("\"noted\"")}])";
    // logs the item, then fails on a 0
    private static string Item(string name = "i") => $"{Log($"%{name}%")}; math.divide(A=1, B=%{name}%)";

    private async Task Empty()
    {
        await Ctx.Variable.Set("log", new List<object?>());
        // the item's name holds something before the loop, so a run after the loop is seen as it
        await Ctx.Variable.Set("i", 9);
        await Ctx.Variable.Set("j", 9);
    }

    private async Task<string> Logged()
        => await Ctx.Variable.GetValue("log") is global::app.type.item.list.@this list
            ? string.Join(",", list.Items(Ctx).Select(row => row.Peek().ToString())) : "";

    // ── 6: retried ──

    [Test]
    public async Task ALoopRetried_RunsFromItsFirstItemAgain_AndNothingAfter()
    {
        await Empty();
        await Ctx.Variable.Set("tries", 0);

        // the second turn of all fails, so the first pass stops at item 2 and the retry goes through
        var result = await Run($"{Loop("[1, 2, 3]")}; on.error(RetryCount=1); {Log("%i%")}; "
            + "math.add(A=%tries%, B=1); variable.set(Name=%tries%, Value=%!data%); "
            + "math.subtract(A=%tries%, B=2); math.divide(A=1, B=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Logged()).IsEqualTo("1,2,1,2,3");
    }

    // ── 7: answered from the cache ──

    [Test]
    public async Task ALoopAnsweredFromTheCache_RunsNoItem_AndNotWhatFollows()
    {
        await Empty();
        var goal = await Goal("Cached", $"{Loop("[1, 2]")}; on.cache(Duration=\"60s\", Key=\"loop-once-cached\"); {Log("%i%")}");
        await (await goal.Start(Ctx)).IsSuccess();
        await Assert.That(await Logged()).IsEqualTo("1,2");

        var again = await goal.Start(Ctx);

        await Assert.That(again.Success).IsTrue().Because(Why(again));
        await Assert.That(await Logged()).IsEqualTo("1,2");
    }

    // ── 8: cancelled by an event before it ──

    [Test]
    public async Task ALoopAnEventCancels_RunsNoItem_AndNotWhatFollows()
    {
        await Empty();
        await Goal("Stop", "on.cancel(Value=1)");

        var result = await Run("on.event(Event=%!app.module[\"loop\"][\"foreach\"].on.start%, When=before, Action=goal.call(Name=\"Stop\"))",
            $"{Loop("[1, 2]")}; {Log("%i%")}");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Logged()).IsEqualTo("");
    }

    // ── 9: a loop in a loop, a loop in an if's body ──

    [Test]
    public async Task ALoopInALoop_RecoveredOnTheInnerOne_RunsEachActionOncePerItem()
    {
        await Empty();

        var result = await Run($"{Loop("[1, 2]")}; {Log("%i%")}; {Loop("[10, 0, 30]", "j")}; {Noted}; {Item("j")}");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Logged()).IsEqualTo("1,10,0,noted,2,10,0,noted");
    }

    [Test]
    public async Task ALoopInALoop_RecoveredOnTheOuterOne_RunsNothingAfterTheFailure()
    {
        await Empty();

        var result = await Run($"{Loop("[1, 2]")}; {Noted}; {Log("%i%")}; {Loop("[10, 0, 30]", "j")}; {Item("j")}");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Logged()).IsEqualTo("1,10,0,noted");
    }

    [Test]
    public async Task ALoopInAnIfsBody_Recovered_RunsNothingAfterTheFailure()
    {
        await Empty();

        var result = await Run($"condition.if(Left=1, Operator=\"==\", Right=1) {{ {Loop("[1, 0, 3]")}; {Noted}; {Item()} }}");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Logged()).IsEqualTo("1,0,noted");
    }

    // ── 10: a loop in a recovery, as a loop in a step ──

    // inside a list, formal writes `,` between actions
    private static string Recovering(string actions) => $"error.throw(Message=\"made-up\"); on.error(Recovery=[{actions.Replace("; ", ", ")}])";

    [Test]
    public async Task ALoopInARecovery_RunsWhatFollowsOncePerItem_AndItsKeepKeepsTheLoopsAnswer()
    {
        await Empty();

        var result = await Run(Recovering($"{Loop("[1, 2]")}; {Log("%i%")}; variable.set(Name=%r%, Value=%!data%)"));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Logged()).IsEqualTo("1,2");
        await Assert.That(await Held("r")).IsEqualTo("{count: 2, complete: True}");
    }

    [Test]
    public async Task ALoopInARecovery_WithAnItemThatFails_EndsThereWithTheFailure()
    {
        await Empty();

        var result = await Run(Recovering($"{Loop("[1, 0, 3]")}; {Item()}"));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(await Logged()).IsEqualTo("1,0");
    }

    [Test]
    public async Task ALoopInARecovery_WithItsOwnOnError_IsRecoveredByIt()
    {
        await Empty();

        var result = await Run(Recovering($"{Loop("[1, 0, 3]")}; {Noted}; {Item()}"));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Logged()).IsEqualTo("1,0,noted");
    }

    // ── a loop's own failure, recovered: what a plang test of it rests on ──

    [Test]
    public async Task ALoopRecovered_RunsNothingAfter()
    {
        await Empty();

        var result = await Run($"{Loop("[1, 0, 3]")}; {Noted}; {Item()}");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Logged()).IsEqualTo("1,0,noted");
    }
}
