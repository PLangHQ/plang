namespace PLang.Tests.App.Modules.on;

/// <summary>A recovery is a chain as a step's code is: a clause in it is its action's.</summary>
public class RecoveryClauseTests : variable.NeverSetFixture
{
    [Test]
    public async Task AnActionInARecovery_ThatFails_IsRecoveredByItsOwnOnError()
    {
        var result = await Run("error.throw(Message=\"first\"); on.error(Recovery=[error.throw(Message=\"second\"), "
            + "on.error(Recovery=[variable.set(Name=%x%, Value=\"inner\")]), variable.set(Name=%y%, Value=\"after\")])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("x")).IsEqualTo("inner");
        await Assert.That(await Held("y")).IsEqualTo("after");
    }
}
