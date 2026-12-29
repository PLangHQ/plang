using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.on;

/// <summary>A text compared with one of plang's own words (an error's key, a type's name, an option's name) equals it,
/// capitals or not, and no other word.</summary>
public class TextAgainstAWordTests : NeverSetFixture
{
    [Test]
    [Arguments("broke", true)]
    [Arguments("BROKE", true)]
    [Arguments("bent", false)]
    public async Task AnErrorsKey(string key, bool taken)
    {
        var result = await Run(
            $"error.throw(Message=\"it broke\", Key=\"Broke\"); on.error(Key=\"{key}\", Recovery=[variable.set(Name=%taken%, Value=true)])");

        await Assert.That(result.Success).IsEqualTo(taken).Because(Why(result));
        await Assert.That(await IsSet("taken")).IsEqualTo(taken);
    }

    [Test]
    [Arguments("number", true)]
    [Arguments("NUMBER", true)]
    [Arguments("text", false)]
    public async Task ATypesName(string name, bool same)
    {
        var result = await Run("variable.set(Name=%x%, Value=5)",
            $"condition.if(Left=%x!type%, Operator=\"==\", Right=\"{name}\") {{ variable.set(Name=%same%, Value=true) }}");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await IsSet("same")).IsEqualTo(same);
    }

    [Test]
    [Arguments("RETRYFIRST", true)]
    [Arguments("goalfirst", false)]
    public async Task AChoicesName(string name, bool same)
    {
        var choice = Ctx.Choice(global::app.goal.step.ErrorOrder.RetryFirst);

        await Assert.That(await new Data("x", choice, context: Ctx).Compare(new Data("y", name, context: Ctx)))
            .IsEqualTo(same ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual);
    }
}
