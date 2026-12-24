namespace PLang.Tests.App.Modules;

/// <summary>An option an action can't do without: a step that leaves it out stops and names it, and one that gives it
/// empty stops too. One an action can do without leaves no error.</summary>
public class RequiredOptionTests : variable.NeverSetFixture
{
    [Test]
    [Arguments("goal.call()", "name")]
    [Arguments("condition.compare(Left=1, Right=1)", "operator")]
    [Arguments("setting.save()", "setting")]
    [Arguments("setting.remove()", "setting")]
    [Arguments("terminal.start()", "app")]
    [Arguments("terminal.open()", "app")]
    [Arguments("browser.start()", "url")]
    public async Task LeftOut_TheStepStops_NamingIt(string step, string option)
    {
        var result = await (await Ctx.Action(step)).Start(Ctx);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("MissingRequiredProperty").Because(Why(result));
        await Assert.That(result.Error.Message).Contains($"'{option}'");
    }

    [Test]
    [Arguments("goal.call(Name=%empty%)")]
    [Arguments("condition.compare(Left=1, Operator=%empty%, Right=1)")]
    [Arguments("condition.if(Left=1, Operator=%empty%, Right=1)")]
    public async Task GivenEmpty_TheStepStops(string step)
    {
        await Run("variable.set(Name=%empty%, Value=null)");

        var result = await (await Ctx.Action(step)).Start(Ctx);

        await Assert.That(result.Success).IsFalse().Because("the step names nothing to use");
        await Assert.That(result.Error).IsNotNull();
    }

    [Test]
    public async Task AnOptionalOne_LeftOut_LeavesNoError()
    {
        await Run("variable.set(Name=%x%, Value=1)");

        var result = await Run("condition.if(Left=%x%) { variable.set(Name=%seen%, Value=1) }");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(result.Error).IsNull();
        await Assert.That(await Held("seen")).IsEqualTo("1");
    }
}
