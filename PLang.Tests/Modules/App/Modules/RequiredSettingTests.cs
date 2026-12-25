namespace PLang.Tests.App.Modules;

/// <summary>An option that must have a value is given by the step or by a setting; given by neither, or a null, the step
/// stops and names it.</summary>
public class RequiredSettingTests : variable.NeverSetFixture
{
    [Test]
    [Arguments("timer.sleep()", false)]
    [Arguments("timer.sleep(Duration=null)", false)]
    [Arguments("timer.sleep()", true)]
    [Arguments("timer.sleep(Duration=null)", true)]
    public async Task ASettingGivesIt(string step, bool set)
    {
        if (set) Ctx.Setting.Set("app.module.timer.sleep.setting.duration", "1ms");

        var result = await (await Ctx.Action(step)).Start(Ctx);

        await Assert.That(result.Success).IsEqualTo(set).Because(Why(result));
        if (set) return;
        await Assert.That(result.Error!.Key).IsEqualTo("ValueRequired");
        await Assert.That(result.Error.Message).Contains("'duration' must have a value");
    }
}
