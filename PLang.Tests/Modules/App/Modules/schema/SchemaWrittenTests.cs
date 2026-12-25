namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, row 45r: a word beside a schema that doesn't go with one is refused, never passed over; and
/// an app makes nothing of schemas before a step asks for one.</summary>
public class SchemaWrittenTests : SchemaFixture
{
    [Test] // 45r
    [Arguments("{name: \"dict\", schema: {v: \"text\"}, strict: true}", "strict")]
    [Arguments("{name: \"dict\", schema: {v: \"text\"}, strict: false}", "strict")]
    [Arguments("{name: \"dict\", schema: {v: \"text\"}, template: \"plang\"}", "template")]
    [Arguments("{name: \"dict\", schema: {v: \"text\"}, kind: \"number\"}", "kind")]
    [Arguments("{name: \"createUser.schema.json\", strict: true}", "strict")]
    [Arguments("{name: \"createUser.schema.json\", template: \"plang\"}", "template")]
    [Arguments("{name: \"createUser.schema.json\", kind: \"number\"}", "kind")]
    [Arguments("{name: \"createUser.schema.json\", schema: {v: \"text\"}}", "schema")]
    [Arguments("{name: \"list\", kind: \"order.schema.json\", strict: true}", "strict")]
    [Arguments("{name: \"list\", kind: {name: \"dict\", schema: {v: \"text\"}, strict: true}}", "strict")]
    public async Task S45r_AWordThatDoesntGoWithASchema_IsRefusedByName(string type, string word)
    {
        await Stops(Make("{\"name\": \"a\", \"email\": \"b\"}", type), $"'{word}'");
    }

    [Test] // mine: a type held in a variable is read as strictly as one in the step
    public async Task Mine_ATypeInAVariable_WithAWordTypesDontHave_IsRefusedByName()
    {
        await Succeeds("variable.set(Name=%t%, Value={name: \"text\", phone: \"text\"})", "variable.set(Name=%request%, Value=\"a\")");

        await Stops(["variable.set(Name=%form%, Value=%request%, Type=%t%)"], "'phone'");
    }

    [Test] // each type a field may have refuses by answering, so a value it can't take is a problem and no fault
    [Arguments("number")]
    [Arguments("bool")]
    [Arguments("date")]
    [Arguments("datetime")]
    [Arguments("time")]
    [Arguments("duration")]
    [Arguments("guid")]
    [Arguments("binary")]
    [Arguments("dict")]
    [Arguments("list")]
    public async Task Mine_AValueTheTypeCantTake_IsAProblem(string type)
    {
        foreach (var value in new[] { "\"sent-7731 !\"", "\"\"", "-5.5", "99999999999999999999999999", "true", "[1]", "{b: 1}" })
        {
            var result = await Run(Make($"{{v: {value}}}", $"{{name: \"dict\", schema: {{v: \"{type}\"}}}}"));

            if (!result.Success) await Assert.That(result.Error!.Key).IsEqualTo("ValidationError").Because($"{value} as {type}: {result.Error}");
        }
        // any text is bytes
        if (type == "binary") return;
        await Refused("{v: \"sent-7731 !\"}", $"{{name: \"dict\", schema: {{v: \"{type}\"}}}}", "sent-7731");
        await HasProblem("v", "type");
    }

    [Test] // mine: a list or a dict of plain types, written nested, checks what is in it
    public async Task Mine_ADictOfListsOfNumber_IsADict()
    {
        await Made("{\"a\": [1, 2]}", "{name: \"dict\", kind: {name: \"list\", kind: \"number\"}}");

        await Assert.That(await Type("form")).StartsWith("dict");
        await Refused("{\"a\": 5}", "{name: \"dict\", kind: {name: \"list\", kind: \"number\"}}");
        await HasProblem("a", "type");
    }
}
