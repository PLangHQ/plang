using System.Text.Json;

namespace PLang.Tests.App.Modules.schema;

/// <summary>A schema knows where its file says it, and two types are one when one place in one file says both.</summary>
public class SchemaPlaceTests : SchemaFixture
{
    // each schema that a value can be of says its own place in its `title`
    private const string Every = """
        {
          "type": "object",
          "properties": {
            "kind": { "type": "string" },
            "address": { "title": "/properties/address", "type": "object", "properties": {
              "geo": { "title": "/properties/address/properties/geo", "type": "object", "properties": { "x": { "type": "integer" } } } } },
            "rows": { "type": "array", "items": { "title": "/properties/rows/items", "type": "object", "properties": { "n": { "type": "integer" } } } },
            "by": { "type": "object", "additionalProperties": { "title": "/properties/by/additionalProperties", "type": "object",
              "properties": { "n": { "type": "integer" } } } },
            "home": { "$ref": "#/$defs/place" },
            "a/b~c": { "title": "/properties/a~1b~0c", "type": "object", "properties": { "n": { "type": "integer" } } },
            "pay": { "title": "/properties/pay", "anyOf": [
              { "title": "/properties/pay/anyOf/0", "type": "object", "properties": { "card": { "type": "string" } }, "required": ["card"] },
              { "title": "/properties/pay/anyOf/1", "type": "object", "properties": { "iban": { "type": "string" } }, "required": ["iban"] } ] }
          },
          "if": { "properties": { "kind": { "const": "gift" } }, "required": ["kind"] },
          "then": { "properties": { "wrap": { "title": "/then/properties/wrap", "type": "object", "properties": { "n": { "type": "integer" } } } } },
          "$defs": { "place": { "title": "/$defs/place", "type": "object", "properties": { "zip": { "type": "string" } } } }
        }
        """;

    private async Task<global::app.type.@this> TypeOf(string path)
    {
        await Succeeds($"variable.set(Name=%its%, Value=%{path}%)");
        return (await (await Ctx.Variable.Get("its")).Value())!.Type;
    }

    [Test]
    [Arguments("form.address", "/properties/address")]
    [Arguments("form.address.geo", "/properties/address/properties/geo")]
    [Arguments("form.rows[0]", "/properties/rows/items")]
    [Arguments("form.by.one", "/properties/by/additionalProperties")]
    [Arguments("form.home", "/$defs/place")]
    [Arguments("form[\"a/b~c\"]", "/properties/a~1b~0c")]
    [Arguments("form.wrap", "/then/properties/wrap")]
    public async Task AValuesSchema_StandsWhereTheFileSaysIt(string path, string pointer)
    {
        File("every.schema.json", Every);
        await Made("""{kind: "gift", address: {geo: {x: 1}}, rows: [{n: 1}], by: {one: {n: 1}}, home: {zip: "1"}, "a/b~c": {n: 1}, pay: {iban: "I"}, wrap: {n: 1}}""",
            "every.schema.json");

        var place = (await TypeOf(path)).Schema!.Said.Place!.Value;

        await Assert.That(place.Pointer).IsEqualTo(pointer);
        await Assert.That(place.File.Path.ToString()).EndsWith("every.schema.json");
    }

    // every schema of the file, from every other: the pointer finds, in the json, the one that says it is there
    [Test]
    public async Task EveryPointer_FindsItsSchema_InTheFile()
    {
        File("every.schema.json", Every);
        await Made("{}", "every.schema.json");
        using var json = JsonDocument.Parse(Every);
        var found = new HashSet<string>();
        var asked = new HashSet<global::app.type.schema.@this>();

        async Task Look(global::app.type.@this? type)
        {
            if (type == null) return;
            await Look(type.Element);
            if (type.Schema is not { } schema || !asked.Add(schema)) return;
            if (schema.Place is { } place)
            {
                var at = json.RootElement;
                foreach (var word in place.Pointer.Split('/').Skip(1).Select(one => one.Replace("~1", "/").Replace("~0", "~")))
                    at = at.ValueKind == JsonValueKind.Array ? at[int.Parse(word)] : at.GetProperty(word);
                if (at.TryGetProperty("title", out var title))
                {
                    await Assert.That(place.Pointer).IsEqualTo(title.GetString()!);
                    found.Add(place.Pointer);
                }
            }
            foreach (var field in schema.Property) await Look(field.Type);
            foreach (var part in schema.Every()) await Look(part);
        }

        await Look(await TypeOf("form"));

        await Assert.That(string.Join(" ", found.Order(StringComparer.Ordinal))).IsEqualTo(string.Join(" ",
            System.Text.RegularExpressions.Regex.Matches(Every, "\"title\": \"([^\"]+)\"").Select(one => one.Groups[1].Value).Order(StringComparer.Ordinal)));
    }

    private const string Same = "variable.set(Name=%same%, Value=false)",
        Ask = "condition.if(Left=%a!type%, Operator=\"==\", Right=%b!type%) { variable.set(Name=%same%, Value=true) }";

    [Test] // written where it's used, a type is its fields
    [Arguments("{name: \"dict\", schema: {n: \"number\"}}", "{name: \"dict\", schema: {n: \"number\"}}", true)]
    [Arguments("{name: \"dict\", schema: {n: \"number\"}}", "{name: \"dict\", schema: {m: \"number\"}}", false)]
    [Arguments("{name: \"dict\", schema: {n: \"number\"}}", "{name: \"dict\", schema: {n: \"text\"}}", false)]
    [Arguments("{name: \"dict\", schema: {n: \"number\"}}", "{name: \"dict\", schema: {n: \"number\", m: \"number\"}}", false)]
    [Arguments("{name: \"dict\", schema: {n: {name: \"list\", kind: \"image\"}}}", "{name: \"dict\", schema: {n: {name: \"list\", kind: \"image\"}}}", true)]
    [Arguments("{name: \"dict\", schema: {n: \"number\"}}", "\"n.schema.json\"", false)]
    public async Task TwoShortForms_AreOne_WhenTheirFieldsAre(string one, string other, bool isSame)
    {
        File("n.schema.json", """{ "type": "object", "properties": { "n": { "type": "number" } } }""");

        await Succeeds($"variable.set(Name=%a%, Value={{}}, Type={one})", $"variable.set(Name=%b%, Value={{}}, Type={other})", Same, Ask);

        await Assert.That(await Text("same")).IsEqualTo(isSame ? "true" : "false");
    }

    [Test] // two files that say the same are two types, and so are two places in one
    public async Task TwoPlaces_AreTwoTypes_ThoughTheySayTheSame()
    {
        const string one = """{ "type": "object", "properties": { "n": { "type": "integer" } } }""";
        File("one.schema.json", one);
        File("two.schema.json", one);
        File("both.schema.json", $$"""{ "type": "object", "properties": { "x": {{one}}, "y": {{one}} } }""");

        await Succeeds("variable.set(Name=%a%, Value={n: 1}, Type=\"one.schema.json\")", "variable.set(Name=%b%, Value={n: 1}, Type=\"two.schema.json\")", Same, Ask);
        await Assert.That(await Text("same")).IsEqualTo("false");

        await Made("{x: {n: 1}, y: {n: 1}}", "both.schema.json");
        await Succeeds("variable.set(Name=%a%, Value=%form.x%)", "variable.set(Name=%b%, Value=%form.y%)", Same, Ask);
        await Assert.That(await Text("same")).IsEqualTo("false");
    }

    [Test] // what more a `then` says of one of them doesn't make its address another type, read once or twice
    [Arguments(false)]
    [Arguments(true)]
    public async Task OnePlace_IsOneType_WhicheverPartsApplied(bool isReadAgain)
    {
        const string file = """
            { "type": "object", "properties": { "country": { "type": "string" }, "address": { "type": "object", "properties": { "street": { "type": "string" } } } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "properties": { "address": { "type": "object", "properties": { "state": { "type": "string" } } } } } }
            """;
        File("sale.schema.json", file);
        await Made("{country: \"US\", address: {street: \"a\", state: \"NY\"}}", "sale.schema.json");
        await Succeeds("variable.set(Name=%a%, Value=%form.address%)", "variable.set(Name=%us%, Value=%form%)");
        if (isReadAgain) File("sale.schema.json", file + "\n ");
        await Made("{country: \"IS\", address: {street: \"b\"}}", "sale.schema.json");

        await Succeeds("variable.set(Name=%b%, Value=%form.address%)", Same, Ask);
        await Assert.That(await Text("same")).IsEqualTo("true");
        await Succeeds("variable.set(Name=%a%, Value=%us%)", "variable.set(Name=%b%, Value=%form%)", Same, Ask);
        await Assert.That(await Text("same")).IsEqualTo("true");
    }

    [Test] // an employee made before both files changed is a person of the file as it is now
    public async Task AFileReadAgain_IsTheFile_ForWhatBuildsOnItToo()
    {
        void Write(string more)
        {
            File("person.schema.json", $$"""{ "type": "object", "properties": { "name": { "type": "string" }{{more}} } }""");
            File("employee.schema.json", $$"""{ "allOf": [ { "$ref": "person.schema.json" } ], "properties": { "salary": { "type": "integer" }{{more}} } }""");
        }
        Write("");
        await Succeeds("variable.set(Name=%a%, Value={name: \"Anna\", salary: 1}, Type=\"employee.schema.json\")");
        Write(", \"since\": { \"type\": \"integer\" }");

        await Succeeds("variable.set(Name=%b%, Value={name: \"Jon\"}, Type=\"person.schema.json\")",
            "variable.set(Name=%c%, Value={name: \"Eva\"}, Type=\"employee.schema.json\")");

        var (before, person, after) = (await TypeOf("a"), await TypeOf("b"), await TypeOf("c"));
        await Assert.That(ReferenceEquals(before.Schema!.Said, after.Schema!.Said)).IsFalse();
        await Assert.That(before.Is(person)).IsTrue();
        await Assert.That(before.Is(after) && after.Is(before)).IsTrue();
        await Assert.That(before.Equals(after)).IsTrue();
        await Assert.That(person.Is(before) || person.Equals(before)).IsFalse();
    }
}
