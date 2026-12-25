namespace PLang.Tests.App.Modules.variable;

/// <summary><c>as</c> a type a dict or a list isn't, when the step's own value holds a variable: it is read anew at each
/// use, and is refused or written as any other.</summary>
public class AsAnotherTypeTests : NeverSetFixture
{
    [Test]
    [Arguments("{\"a\": %n%}", "number", "dict")]
    [Arguments("{\"a\": %n%}", "list", "dict")]
    [Arguments("[%n%, 2]", "dict", "list")]
    public async Task AValueWithAVariableInside_AsATypeItIsnt_Stops(string value, string type, string held)
    {
        var result = await Run("variable.set(Name=%n%, Value=7)", $"variable.set(Name=%x%, Value={value}, Type=\"{type}\")");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).IsEqualTo($"cannot make a '{type}' from a {held} value");
        await Assert.That(await IsSet("x")).IsFalse();
    }

    [Test]
    public async Task ADictWithAVariableInside_AsText_HoldsWhatTheVariableHeld()
    {
        var result = await Run("variable.set(Name=%n%, Value=7)", "variable.set(Name=%x%, Value={\"a\": %n%}, Type=\"text\")",
            "variable.set(Name=%n%, Value=8)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("x")).IsEqualTo("{\"a\":7}");
    }

    [Test]
    public async Task AnImageMadeFromAFile_AsPath_StaysTheImage()
    {
        var result = await Run("variable.set(Name=%i%, Value=\"/photo.png\", Type=\"image\")",
            "variable.set(Name=%x%, Value=%i%, Type=\"path\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That((await Ctx.Variable.Get("x")).Type!.Name).IsEqualTo("image");
    }

    // a list slot given one dict is a list of one: only the `as` refuses it
    [Test]
    public async Task AListOption_GivenADict_IsAListOfOne()
    {
        var result = await Run("variable.set(Name=%d%, Value={\"a\": 1})",
            "list.query(List=%d%, Query={where: {field: \"a\", op: \">\", value: 0}}); variable.set(Name=%kept%, Value=%!data%)",
            "variable.set(Name=%count%, Value=%kept.count%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("count")).IsEqualTo("1");
    }
}
