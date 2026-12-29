namespace PLang.Tests.App.Modules.variable;

/// <summary>What <c>!type</c> says of a value a step wrote, before anything has read it.</summary>
public class LiteralKindTests : NeverSetFixture
{
    // the kind is the value's to say (a duration is born in the standard it is written in), whatever its row declares
    [Test]
    [Arguments("Value=\"PT5M\", Type=\"duration\"", "duration", "iso")]
    [Arguments("Value:duration=\"PT5M\", Type=\"duration\"", "duration", "iso")]
    [Arguments("Value:text=\"PT5M\", Type=\"duration\"", "duration", "iso")]
    [Arguments("Value=\"PT5M\"", "duration", "iso")]
    [Arguments("Value=\"30s\", Type=\"duration\"", "duration", "short")]
    [Arguments("Value=5", "number", "long")]
    [Arguments("Value=\"{\\\"a\\\":1}\", Type={name:\"item\", kind:\"json\"}", "item", "json")]
    public async Task AValueWritten_SaysItsKind(string properties, string type, string kind)
    {
        var result = await Run($"variable.set(Name=%x%, {properties})",
            "variable.set(Name=%type%, Value=%x!type.name%)", "variable.set(Name=%kind%, Value=%x!type.kind.name%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("type")).IsEqualTo(type);
        await Assert.That(await Held("kind")).IsEqualTo(kind);
    }

    // one that doesn't read as its type says what it was declared, and asking leaves no failure on the variable
    [Test]
    public async Task AValueThatDoesntRead_SaysWhatItIsDeclared()
    {
        var result = await Run("variable.set(Name=%x%, Value:duration=\"five\")", "variable.set(Name=%type%, Value=%x!type.name%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("type")).IsEqualTo("duration");
        await Assert.That((await Ctx.Variable.Get("x")).Success).IsTrue();
    }
}
