namespace PLang.Tests.App.Modules.variable;

/// <summary>What <c>!type</c> says of a duration a step wrote, before anything has read it.</summary>
public class LiteralKindTests : NeverSetFixture
{
    // a duration is born in the standard it is written in, and its row says which when its form is a standard one
    [Test]
    [Arguments("Value=\"PT5M\"", "iso")]
    [Arguments("Value=\"PT5M\", Type=\"duration\"", "iso")]
    [Arguments("Value:text=\"PT5M\", Type=\"duration\"", "iso")]
    [Arguments("Value=\"30s\", Type=\"duration\"", "short")]
    public async Task ADurationWritten_SaysItsStandard(string properties, string kind)
    {
        var result = await Run($"variable.set(Name=%x%, {properties})",
            "variable.set(Name=%type%, Value=%x!type.name%)", "variable.set(Name=%kind%, Value=%x!type.kind.name%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("type")).IsEqualTo("duration");
        await Assert.That(await Held("kind")).IsEqualTo(kind);
    }

    // written out as formal, the row reads back as it was
    [Test]
    public async Task ADurationWritten_ReadsBackFromItsFormal()
    {
        var action = await Ctx.Action("variable.set(Name=%x%, Value=\"PT5M\")");
        var writer = new global::app.goal.step.action.formal.Writer(Ctx);
        await action.Output(writer);

        var again = await Ctx.Action(writer.ToString());

        await Assert.That(again.Property["Value"]!.Type.ToString()).IsEqualTo("duration<iso>").Because(writer.ToString());
    }
}
