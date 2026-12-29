namespace PLang.Tests.App.Modules.builder;

/// <summary>
/// A step holding <c>\%</c> through a whole build, its decider and its writer answered here (no key, nothing leaves
/// the machine): everything before the writer reads the step too, and none of it stops on the <c>\%</c>.
/// </summary>
public class PlainPercentBuildTests : RefusedAnswerBuildTests
{
    [Test]
    public async Task AStepWithAPlainPercent_GetsAsFarAsTheWriter()
    {
        _certain = ["s0_variable.set"];
        _answer = ["[0] variable.set(Name=%like%, Value=\"\\%apple\\%\")"];

        var built = await Build("Start\n- set %like% = \"\\%apple\\%\"\n");

        await Assert.That(_written).IsGreaterThan(0).Because(built.Error?.Message ?? "");
    }
}
