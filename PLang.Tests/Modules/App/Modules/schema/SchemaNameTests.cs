namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, a schema's name (rows 35-41) and the other two forms (rows 42-45).</summary>
public class SchemaNameTests : SchemaFixture
{
    /// <summary><c>%answer%</c> is what <c>if %name% is type</c> says.</summary>
    private async Task Is(string name, string type, bool answer)
    {
        await Succeeds("variable.set(Name=%answer%, Value=false)",
            $"condition.if(Left=%{name}%, Operator=\"is\", Right=\"{type}\") {{ variable.set(Name=%answer%, Value=true) }}");
        await Assert.That(await Text("answer")).IsEqualTo(answer ? "true" : "false").Because($"%{name}% is {type}");
    }

    [Test] // 35
    public async Task S35_TheTypeIsTheFilesName()
    {
        await Made($"{{{Sent}}}");

        await Assert.That(await Type("form")).IsEqualTo("createUser");
    }

    [Test] // 35
    public async Task S35_AListOfOrders_SaysSo()
    {
        await Made("[{\"id\": 1}]", "list<order.schema.json>");

        await Assert.That(await Type("form")).IsEqualTo("list<order>");
    }

    [Test] // 36
    public async Task S36_ItIsItsSchema_ADict_AndAnItem_NotAText()
    {
        await Made($"{{{Sent}}}");

        await Is("form", "createUser", true);
        await Is("form", "dict", true);
        await Is("form", "item", true);
        await Is("form", "text", false);
    }

    [Test] // 37
    public async Task S37_APlainDictWithTheSameFields_IsNotOne()
    {
        await Succeeds($"variable.set(Name=%plain%, Value={{{Sent}}})");

        await Is("plain", "createUser", false);
    }

    [Test] // 38
    public async Task S38_AMisspelledName_IsAnUnknownType()
    {
        await Made($"{{{Sent}}}", "dict");

        await Stops(["condition.if(Left=%form%, Operator=\"is\", Right=\"creatUser\") { variable.set(Name=%ran%, Value=true) }"], "creatUser");
    }

    private void TwoLines()
    {
        File("line.schema.json", "{\"type\":\"object\",\"properties\":{\"count\":{\"type\":\"integer\"}}}");
        File("orders/line.schema.json", "{\"type\":\"object\",\"properties\":{\"sku\":{\"type\":\"string\"}}}");
    }

    [Test] // 39
    public async Task S39_TwoFilesOfOneName_TheNameIsBoth_ThePathIsOne()
    {
        TwoLines();
        await Made("{\"sku\": \"a\"}", "orders/line.schema.json");

        await Is("form", "line", true);
        await Is("form", "orders/line.schema.json", true);

        await Made("{\"count\": 1}", "line.schema.json");
        await Is("form", "line", true);
        await Is("form", "orders/line.schema.json", false);
    }

    [Test] // 40
    public async Task S40_IsOnAnotherValue_DoesntHangOnWhatWasRead()
    {
        File("elsewhere/line.schema.json", "{\"type\":\"object\",\"properties\":{\"count\":{\"type\":\"integer\"}}}");
        await Succeeds("variable.set(Name=%plain%, Value={\"count\": 1})");

        await Is("plain", "line", false);
        await Made("{\"count\": 1}", "elsewhere/line.schema.json");
        await Is("plain", "line", false);
    }

    [Test] // 41
    public async Task S41_ATextSchema_IsATextAndItself()
    {
        File("phone.schema.json", "{\"type\":\"string\"}");
        await Made("\"5551234\"", "phone.schema.json");

        await Is("form", "phone", true);
        await Is("form", "text", true);
        await Succeeds("variable.set(Name=%has%, Value=false)",
            "condition.if(Left=%form%, Operator=\"startswith\", Right=\"555\") { variable.set(Name=%has%, Value=true) }",
            "variable.set(Name=%said%, Value=\"Call %form%\")");
        await Assert.That(await Text("has")).IsEqualTo("true");
        await Assert.That(await Text("said")).IsEqualTo("Call 5551234");
    }

    // mine: the schema goes with the value wherever it goes
    [Test]
    [Arguments("variable.set(Name=%other%, Value=%form%)")]
    [Arguments("variable.set(Name=%other%, Value=%form%, Type=\"dict\")")]
    [Arguments("variable.set(Name=%other%, Value=%form%, Type=\"createUser.schema.json\")")]
    [Arguments("variable.set(Name=%box%, Value={user: \"%form%\"}); variable.set(Name=%other%, Value=%box.user%)")]
    [Arguments("list.add(List=%rows%, Value=%form%); variable.set(Name=%other%, Value=%rows[0]%)")]
    public async Task Mine_AValueMoved_KeepsItsSchema(string move)
    {
        await Made($"{{{Sent}}}");

        await Succeeds(move);

        await Assert.That(await Type("other")).IsEqualTo("createUser");
        await Assert.That(await Text("other.phone")).IsNull();
        await Stops(["output.write(Data=%other.phnoe%)"], "phnoe");
    }

    [Test] // mine: a goal handed the value
    public async Task Mine_AGoalHandedTheValue_KnowsItsFields()
    {
        await Made($"{{{Sent}}}");
        await Goal("Told", "variable.set(Name=%told%, Value=\"%user!type%:%user.phone%\")");

        await Succeeds("goal.call(Name=\"Told\", Parameter=[{user: %form%}]); variable.set(Name=%done%, Value=true)");

        await Assert.That(await Text("told")).IsEqualTo("createUser:");
    }

    // ── the other two forms ──

    [Test] // 42
    public async Task S42_TheShortForm_MakesItsFields()
    {
        await Made("{\"age\": \"30\"}", "{name: text, age: number}");

        await Assert.That(await Type("form")).IsEqualTo("dict");
        await Assert.That(await Type("form.age")).IsEqualTo("number");
        await Assert.That(await Text("form.name")).IsNull();
        await Stops(["output.write(Data=%form.nmae%)"], "nmae");
    }

    [Test] // 43
    public async Task S43_AList_ADict_AndAFile_InTheShortForm()
    {
        File("address.schema.json", "{\"type\":\"object\",\"properties\":{\"street\":{\"type\":\"string\"},\"no\":{\"type\":\"integer\"}}}");

        await Made("{\"tags\": [1, 2], \"at\": {\"street\": 5}, \"billing\": {\"no\": \"7\"}}",
            "{tags: list of text, at: {street: text}, billing: address.schema.json}");

        await Assert.That(await Type("form.tags[0]")).IsEqualTo("text");
        await Assert.That(await Type("form.at.street")).IsEqualTo("text");
        await Assert.That(await Type("form.billing")).IsEqualTo("address");
        await Assert.That(await Type("form.billing.no")).IsEqualTo("number");
    }

    [Test] // 44
    public async Task S44_AnUnknownTypeInTheShortForm_NamesItAndItsField()
    {
        var result = await Run(Make("{\"name\": \"a\"}", "{name: txet}"));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("txet");
        await Assert.That(result.Error.Message).Contains("name");
        // the whole list isn't the unknown type: the one word is
        await Assert.That(result.Error.Message).DoesNotContain("{name: txet}");
    }

    [Test] // 45
    public async Task S45_ADictOfNumber_TakesAnyName()
    {
        await Made("{\"apple\": \"3\"}", "dict<number>");

        await Assert.That(await Type("form.apple")).IsEqualTo("number");
        await Assert.That(await Text("form.pear")).IsNull();
    }

    [Test] // 45
    public async Task S45_ADictOfNumber_RefusesAText()
    {
        await Refused("{\"apple\": \"sent-abc-7731\"}", "dict<number>", "sent-abc-7731");

        await HasProblem("apple", "type");
    }
}
