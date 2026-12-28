namespace PLang.Tests.App.Modules.on;

/// <summary>A recovery is a chain as a step's code is: a clause in it is its action's, bound once.</summary>
public class RecoveryClauseTests : variable.NeverSetFixture
{
    private static string Log(string value) => $"list.add(ListName=%log%, Value=\"{value}\")";

    private async Task<string> Logged()
        => await Ctx.Variable.GetValue("log") is global::app.type.item.list.@this list
            ? string.Join(",", list.Items(Ctx).Select(row => row.Peek().ToString())) : "";

    // `call A, on error call B, on error call C`, the second on error B's own
    private async Task<global::app.data.@this> Recovered(string onError)
    {
        await Ctx.Variable.Set("log", new List<object?>());
        await Goal("A", Log("a"), "error.throw(Message=\"a broke\")");
        await Goal("B", Log("b"), "error.throw(Message=\"b broke\")");
        await Goal("C", Log("c"));
        return await Run($"goal.call(Name=\"A\"); on.error(Recovery=[goal.call(Name=\"B\"), {onError}])", Log("next"));
    }

    [Test]
    public async Task AnActionInARecovery_ThatFails_IsRecoveredByItsOwnOnError()
    {
        var result = await Recovered("on.error(Recovery=[goal.call(Name=\"C\")])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Logged()).IsEqualTo("a,b,c,next");
    }

    [Test]
    public async Task AnActionInARecovery_IsRetriedAsManyTimesAsItSays()
    {
        var result = await Recovered("on.error(RetryCount=2, Recovery=[goal.call(Name=\"C\")])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Logged()).IsEqualTo("a,b,b,b,c,next");
    }
}
