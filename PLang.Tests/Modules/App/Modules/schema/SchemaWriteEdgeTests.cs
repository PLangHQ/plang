namespace PLang.Tests.App.Modules.schema;

/// <summary>Edges of a later write that no row of test.md has.</summary>
public class SchemaWriteEdgeTests : SchemaRuleFixture
{
    private const string Recovery = "; on.error(Recovery=[variable.set(Name=%key%, Value=%!error.Key%), "
        + "variable.set(Name=%message%, Value=%!error.message%), variable.set(Name=%problems%, Value=%!error.validation.list%)])";

    private const string Whole = $"variable.set(Name=%form%, Value=%form%, Type=\"{Rule}\")";

    private async Task Refuses(string step, string field, string rule)
    {
        await Succeeds(step + Recovery);
        await Assert.That(await Text("key")).IsEqualTo("ValidationError").Because(await Text("message"));
        await Assert.That(string.Join("; ", (await Problems()).Select(problem => $"{problem.Field}:{problem.Rule}")))
            .IsEqualTo($"{field}:{rule}");
    }

    private void Order() => File(Rule, """
        { "type": "object", "properties": {
            "name": { "type": "string" },
            "country": { "type": "string", "default": "IS" },
            "note": { "type": ["string", "null"] },
            "count": { "type": "array", "items": { "type": "integer" }, "minItems": 2 },
            "line": { "type": "array", "items": { "type": "object", "properties": { "no": { "type": "integer", "minimum": 1 } } } },
            "address": { "type": "object", "properties": { "street": { "type": "string" }, "city": { "type": "string" } }, "required": ["street"] },
            "extra": {} } }
        """);

    [Test] // it is there for the row, so how many it must have isn't asked yet
    public async Task AListNotSent_TakesARow_AndIsAskedWhenTheWholeIs()
    {
        Order();
        await Made("{}", Rule);

        await Succeeds("list.add(ListName=%form.count%, Value=\"5\")");
        await Assert.That(await Text("form.count[0]")).IsEqualTo("5");
        await Is("form", "rule", true);

        await Refuses(Whole, "count", "minItems");
        await Succeeds("list.add(ListName=%form.count%, Value=6)", Whole);
    }

    [Test]
    [Arguments("list.add(ListName=%form.count%, Value=\"x\")", "count[2]")]
    [Arguments("list.add(ListName=%form.count%, Value=[3, \"x\"])", "count[3]")]
    [Arguments("list.add(ListName=%form.count%, Value=[\"x\", 3], At=0)", "count[0]")]
    [Arguments("variable.set(Name=%form.count[1]%, Value=\"x\")", "count[1]")]
    [Arguments("variable.set(Name=%i%, Value=1); variable.set(Name=%form.count[i]%, Value=\"x\")", "count[1]")]
    [Arguments("variable.set(Name=%form[\"name\"]%, Value={a: 1})", "name")]
    [Arguments("variable.set(Name=%form.address%, Value={city: \"Vik\"})", "address.street")]
    [Arguments("variable.set(Name=%form.name.first%, Value=\"x\")", "name")]
    public async Task AWrongWrite_IsToldAtItsPlace_AndChangesNothing(string step, string field)
    {
        Order();
        await Made("{count: [1, 2]}", Rule);
        var steps = step.Split("; ");
        await Succeeds(steps[..^1]);

        await Refuses(steps[^1], field, field == "address.street" ? "required" : "type");

        await Assert.That(await Text("form.count.count")).IsEqualTo("2");
        await ReadsEmpty("form.name");
        await ReadsEmpty("form.address");
    }

    [Test] // a null it takes stays, one it doesn't is as not sent: its default again
    public async Task Emptied_IsAsNotSent()
    {
        Order();
        await Made("{country: \"US\", note: \"x\"}", Rule);

        await Succeeds("variable.set(Name=%form.country%, Value=null)", "variable.set(Name=%form.note%, Value=null)");

        await Assert.That(await Text("form.country")).IsEqualTo("IS");
        await ReadsEmpty("form.note");
        await Is("form", "rule", true);
    }

    [Test]
    public async Task AFieldOfAnyValue_TakesAny_AndIsWrittenInto()
    {
        Order();
        await Made("{}", Rule);

        await Succeeds("variable.set(Name=%form.extra.a%, Value=1)", "variable.set(Name=%form.extra.b%, Value={c: {}})",
            "variable.set(Name=%form.extra.b.c.d%, Value=2)");

        await Assert.That(await Text("form.extra.a")).IsEqualTo("1");
        await Assert.That(await Text("form.extra.b.c.d")).IsEqualTo("2");
        await Is("form", "rule", true);
        await Refuses("variable.set(Name=%form.name%, Value=[1])", "name", "type");
    }

    [Test] // a list starts in a field that may be one, and in no other
    public async Task ARowAddedToAFieldNotSent_StartsAList()
    {
        Order();
        await Made("{}", Rule);

        await Succeeds("list.add(ListName=%form.extra%, Value=1)", "list.add(ListName=%form.extra%, Value=\"a\")");

        await Assert.That(await Text("form.extra.count")).IsEqualTo("2");
        await Refuses("list.add(ListName=%form.name%, Value=1)", "name", "type");
        await ReadsEmpty("form.name");
    }

    [Test] // several rows, and one of a list of lists
    public async Task RowsAdded_AreMade()
    {
        Order();
        await Made("{line: [{no: 1}]}", Rule);

        await Succeeds("list.add(ListName=%form.line%, Value=[{no: \"2\"}, {no: \"3\", other: 1}])");
        await Assert.That(await Text("form.line.count")).IsEqualTo("3");
        await Assert.That(await Type("form.line[2].no")).StartsWith("number");
        await Assert.That(await Text("form.line[2].count")).IsEqualTo("1");

        await Refuses("variable.set(Name=%form.line[1].no%, Value=0)", "line[1].no", "minimum");
    }

    [Test] // a value of a file that is one of two takes a field of either, whichever it is besides
    public async Task APersonThatPays_MayHaveAFieldOfEither()
    {
        File(Rule, """
            { "type": "object", "properties": { "name": { "type": "string" } }, "anyOf": [
              { "properties": { "card": { "type": "string" } }, "required": ["card"] },
              { "properties": { "iban": { "type": "string", "minLength": 4 } }, "required": ["iban"] } ] }
            """);
        await Made("{name: \"Jon\", card: \"4111\"}", Rule);

        await Refuses("variable.set(Name=%form.iban%, Value=\"IS\")", "iban", "minLength");
        await Succeeds("variable.set(Name=%form.iban%, Value=\"IS14\")", "variable.set(Name=%form.card%, Value=null)", Whole);

        await Assert.That(await Text("form.iban")).IsEqualTo("IS14");
        await Stops(["variable.set(Name=%z%, Value=%form.card%)"], "card");
    }
}
