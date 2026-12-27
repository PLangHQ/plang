namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, rows 28a, 28b and 45z (decision 50): a field not sent reached through a method, and a type
/// held in a variable whose kind is itself a dict.</summary>
public class SchemaUnsentTests : SchemaFixture
{
    // the first line is sent without its note
    private async Task Lines()
    {
        File("noted.schema.json", """
            { "type": "object", "properties": { "items": { "type": "array", "items": { "type": "object",
              "properties": { "name": { "type": "string" }, "note": { "type": "string" } } } } } }
            """);
        await Made("{items: [{name: \"a\"}, {name: \"b\", note: \"n\"}]}", "noted.schema.json");
    }

    // ── 28a ──

    [Test]
    public async Task S28a_AnUnsentFieldAfterAMethod_IsEmpty_WrittenInATextAndAsked()
    {
        await Lines();
        Listen();

        await Succeeds("output.write(Data=%form.items.first().note%)");
        await Assert.That(Output.Trim()).IsEqualTo("");

        await Succeeds("variable.set(Name=%text%, Value=\"Note: %form.items.first().note%.\")",
            "variable.set(Name=%empty%, Value=false)",
            "condition.if(Left=%form.items.first().note%, Operator=\"isempty\") { variable.set(Name=%empty%, Value=true) }");
        await Assert.That(await Text("text")).IsEqualTo("Note: .");
        await Assert.That(await Text("empty")).IsEqualTo("true");
    }

    [Test]
    [Arguments("output.write(Data=%form.items.first().noet%)")]
    [Arguments("variable.set(Name=%text%, Value=\"Note: %form.items.first().noet%\")")]
    [Arguments("condition.if(Left=%form.items.first().noet%, Operator=\"isempty\") { variable.set(Name=%ran%, Value=true) }")]
    public async Task S28a_AMisspelledFieldAfterAMethod_Stops_NamingIt(string step)
    {
        await Lines();

        await Stops([step], "noet");
    }

    // ── 28b ──

    [Test] // the text has the method; there is no value to call it on
    [Arguments("output.write(Data=%form.phone.toupper()%)")]
    [Arguments("variable.set(Name=%text%, Value=\"Call %form.phone.trim()%\")")]
    public async Task S28b_AMethodOnAFieldNotSent_Stops_SayingTheFieldIsEmpty(string step)
    {
        await Made($"{{{Sent}}}");

        await Stops([step], "phone", "empty");
    }

    // ── 45z ──

    private const string DictsOfNumbers = "{name: \"list\", kind: {name: \"dict\", kind: \"number\"}}";

    [Test] // as the step writes it, or refused by name: never a bare list
    public async Task S45z_ATypeInAVariable_WithAKindThatIsADict_KeepsItOrSaysSo()
    {
        await Succeeds($"variable.set(Name=%written%, Value=[{{a: \"1\"}}], Type={DictsOfNumbers})",
            $"variable.set(Name=%t%, Value={DictsOfNumbers})",
            "variable.set(Name=%request%, Value=[{a: \"1\"}])");

        var result = await Run("variable.set(Name=%form%, Value=%request%, Type=%t%)");

        if (!result.Success)
        {
            await Assert.That(result.Error!.Message).Contains("kind");
            return;
        }
        await Assert.That(await Type("form")).IsEqualTo(await Type("written"));
        await Assert.That(await Type("form[0].a")).StartsWith("number");
    }
}
