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

    [Test] // a field written whole has what a part that applies says of it too, as the value made at once has
    [Arguments("{street: \"b\", state: \"NY\"}")]
    [Arguments("%address%")]
    public async Task AFieldWrittenWhole_KeepsWhatAnApplyingPartSaysOfIt(string address)
    {
        File(Rule, """
            { "type": "object", "properties": { "country": { "type": "string" },
                "address": { "type": "object", "properties": { "street": { "type": "string" } } },
                "items": { "type": "array", "items": { "type": "object", "properties": { "no": { "type": "integer" } } } } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "properties": { "address": { "type": "object", "properties": { "state": { "type": "string", "maxLength": 2 } } },
                "items": { "type": "array", "items": { "type": "object", "properties": { "note": { "type": "string" } } } } } } }
            """);
        await Made("{country: \"US\", address: {street: \"a\", state: \"CA\"}}", Rule);

        await Succeeds("variable.set(Name=%address%, Value={street: \"b\", state: \"NY\"})",
            $"variable.set(Name=%form.address%, Value={address})", "variable.set(Name=%form.items%, Value=[{no: 4, note: \"w\"}])");
        await Assert.That(await Text("form.address.street")).IsEqualTo("b");
        await Assert.That(await Text("form.address.state")).IsEqualTo("NY");
        await Assert.That(await Text("form.items[0].note")).IsEqualTo("w");
        await Refuses("variable.set(Name=%form.address%, Value={state: \"New York\"})", "address.state", "maxLength");

        // the part applies no longer, and an address is what the file says again
        await Succeeds("variable.set(Name=%form.country%, Value=\"IS\")", "variable.set(Name=%form.address%, Value={street: \"c\", other: 1})", Whole);
        await Assert.That(await Text("form.address.street")).IsEqualTo("c");
        // a field a `then` names is there and empty, whether the part applies or not
        await ReadsEmpty("form.address.state");
    }

    [Test] // two parts apply and each says the field: it has what both say
    public async Task AFieldTwoApplyingPartsSay_IsWrittenAsBothSay()
    {
        File(Rule, """
            { "type": "object", "properties": { "k": { "type": "string" } },
              "anyOf": [ { "properties": { "x": { "type": "object", "properties": { "a": { "type": "string" } } } } } ],
              "if": { "properties": { "k": { "const": "1" } } },
              "then": { "properties": { "x": { "type": "object", "properties": { "b": { "type": "string" } } } } } }
            """);
        await Made("{k: \"1\", x: {a: \"A\", b: \"B\"}}", Rule);

        await Succeeds("variable.set(Name=%form.x%, Value={a: \"C\", b: \"D\"})", Whole);

        await Assert.That(await Text("form.x.a")).IsEqualTo("C");
        await Assert.That(await Text("form.x.b")).IsEqualTo("D");
    }

    [Test] // which of its parts is what a row is, never what a row before it was tried as
    [Arguments("[{x: \"1\", y: \"2\"}, {y: \"2\", kind: \"swap\"}]", 0)]
    [Arguments("[{y: \"2\", kind: \"swap\"}, {x: \"1\", y: \"2\"}]", 1)]
    public async Task WhatARowIs_DoesNotTurnOnTheRowsBeforeIt(string rows, int at)
    {
        File("a.schema.json", """{ "type": "object", "properties": { "x": { "type": "string" } }, "required": ["x"] }""");
        File("b.schema.json", """{ "type": "object", "properties": { "y": { "type": "string" } }, "required": ["y"] }""");
        File(Rule, """
            { "type": "array", "items": { "anyOf": [
              { "anyOf": [ { "$ref": "a.schema.json" }, { "$ref": "b.schema.json" } ],
                "if": { "properties": { "kind": { "const": "swap" } }, "required": ["kind"] },
                "then": { "$ref": "a.schema.json" }, "else": { "$ref": "b.schema.json" } },
              { "type": "object", "properties": { "y": { "type": "string" }, "kind": { "type": "string" } }, "required": ["kind"] } ] } }
            """);
        await Made(rows, Rule);

        await Is($"form[{at}]", "a", true);
        await Is($"form[{at}]", "b", false);
        // the `then` applies to the other row: it is no `b`, which it would be by the `anyOf` alone
        await Is($"form[{1 - at}]", "b", false);
    }

    [Test] // a file that takes no other field takes none that only its `if` asks about
    public async Task AFieldOnlyAnIfAsksAbout_IsRefused_WhereNoOtherMayBe()
    {
        File(Rule, """
            { "type": "object", "additionalProperties": false, "properties": { "name": { "type": "string" } },
              "if": { "properties": { "k": { "const": "1" } }, "required": ["k"] }, "then": { "required": ["name"] } }
            """);
        await Refused("{name: \"a\", k: \"2\"}", Rule);
        await HasProblem("k", "additionalProperties");

        await Made("{name: \"a\"}", Rule);
        await Stops(["variable.set(Name=%form.k%, Value=\"2\")"], "k");
    }

    [Test] // what is written comes from a variable, and an option of an `anyOf` is what says the rest of it
    public async Task WrittenFromAVariable_KeepsWhatAnOptionSaysOfIt()
    {
        File(Rule, """
            { "type": "object", "properties": { "country": { "type": "string" }, "address": { "type": "object", "properties": { "street": { "type": "string" } } } },
              "anyOf": [ { "required": ["country"], "properties": { "country": { "const": "US" }, "address": { "type": "object", "properties": { "state": { "type": "string" } } } } },
                         { "properties": { "country": { "const": "IS" } } } ] }
            """);
        await Made("{country: \"US\", address: {street: \"a\", state: \"CA\"}}", Rule);

        await Succeeds("variable.set(Name=%address%, Value={street: \"b\", state: \"NY\"})", "variable.set(Name=%form.address%, Value=%address%)", Whole);

        await Assert.That(await Text("form.address.street") + await Text("form.address.state") + await Text("address.state")).IsEqualTo("bNYNY");
    }

    [Test] // a part inside the field or the row itself, which doesn't apply to what is written
    [Arguments("variable.set(Name=%form.a%, Value={k: \"2\", m: \"x\"})", "a.m")]
    [Arguments("variable.set(Name=%form.rows[0]%, Value={k: \"2\", m: \"x\"})", "[0].m")]
    [Arguments("list.add(ListName=%form.rows%, Value={k: \"2\", m: \"x\"})", "[1].m")]
    public async Task WhatOnlyAPartFurtherInNames_IsNeverGoneQuietly(string write, string place)
    {
        const string When = """
            { "type": "object", "properties": { "k": { "type": "string" } },
              "if": { "properties": { "k": { "const": "1" } }, "required": ["k"] }, "then": { "properties": { "m": { "type": "string" } } } }
            """;
        File(Rule, $$"""{ "type": "object", "properties": { "a": {{When}}, "rows": { "type": "array", "items": {{When}} } } }""");
        await Made("{a: {k: \"1\", m: \"a\"}, rows: [{k: \"1\", m: \"b\"}]}", Rule);

        await Stops([write], place);
        await Assert.That(await Text("form.a.m")).IsEqualTo("a");
        await Assert.That(await Text("form.rows[0].m")).IsEqualTo("b");

        // where it applies, and where nothing names what is left out
        await Succeeds(write.Replace("\"2\"", "\"1\""), write.Replace("m: ", "other: "));
    }

    [Test] // `b` says no fields but by its own `then`, and the file asks about `b.q`
    [Arguments("{0} \"if\": {1}, \"then\": {{ \"properties\": {{ \"r\": {{ \"type\": \"integer\" }} }} }}")]
    [Arguments("\"if\": {1}, \"then\": {{ {0} \"title\": \"\" }}")]
    public async Task WhatTheFileAsksInsideAField_IsKept_WhereThatGetsItsFieldsFromAPart(string words)
    {
        const string B = """
            "properties": { "b": { "type": "object",
              "if": { "properties": { "m": { "const": "2" } }, "required": ["m"] }, "then": { "properties": { "n": { "type": "integer" } } } } },
            """;
        const string Asks = """{ "properties": { "b": { "properties": { "q": { "const": "1" } }, "required": ["q"] } }, "required": ["b"] }""";
        File(Rule, "{ \"type\": \"object\", " + string.Format(words, B, Asks) + " }");
        await Made("{b: {m: \"2\", n: 1, q: \"1\"}}", Rule);

        await Assert.That(await Text("form.b.q")).IsEqualTo("1");
        await Assert.That(await Text("form.b.n")).IsEqualTo("1");
        await Succeeds("variable.set(Name=%form.b%, Value={m: \"2\", q: \"3\"})");
        await Assert.That(await Text("form.b.q")).IsEqualTo("3");
        // `b`'s own `then` applies: only it says `n` is a number
        await Stops(Make("{b: {m: \"2\", n: \"abc\", q: \"1\"}}", Rule), "n");
    }

    [Test] // `m` is named by a `not` alone, in a part of a part that doesn't apply
    public async Task WhatOnlyAConditionOfAPartNames_IsNotGoneQuietly()
    {
        await More("""
            { "type": "object", "if": { "properties": { "k": { "const": "2" } }, "required": ["k"] },
              "then": { "not": { "properties": { "m": { "const": "1" } }, "required": ["m"] } } }
            """);

        await Stops(["variable.set(Name=%form.a%, Value={m: \"1\"})"], "a.m");
    }

    // `then` says more of `a` when `k` is 1, which it is
    private async Task More(string a)
    {
        File(Rule, $$"""
            { "type": "object", "properties": { "k": { "type": "string" }, "a": { "type": "object", "properties": { "r": { "type": "string" } } } },
              "if": { "properties": { "k": { "const": "1" } }, "required": ["k"] }, "then": { "properties": { "a": {{a}} } } }
            """);
        await Made("{k: \"1\", a: {r: \"1\"}}", Rule);
    }

    [Test] // the file by itself takes no `p` either, and says nothing: the part that applies has said it may not be there
    public async Task AFieldThePartThatAppliesRefuses_IsNotLeftOutQuietly()
    {
        await More("""{ "type": "object", "properties": { "r": { "type": "string" } }, "additionalProperties": false }""");

        await Stops(["variable.set(Name=%form.a%, Value={r: \"2\", p: \"x\"})"], "a.p");
        await Assert.That(await Text("form.a.r")).IsEqualTo("1");
    }

    [Test] // `k` may be about to change: the whole is asked when it is made again
    public async Task AValueTheFileTakes_IsWritten_BeforeThePartThatRefusesItStopsApplying()
    {
        await More("""{ "properties": { "r": { "type": "string", "maxLength": 2 } } }""");
        const string again = "variable.set(Name=%form%, Value=%form%, Type=\"rule.schema.json\")";

        await Succeeds("variable.set(Name=%form.a%, Value={r: \"long\"})");
        await Stops([again], "a.r");
        await Succeeds("variable.set(Name=%form.k%, Value=\"2\")", again);
        await Assert.That(await Text("form.a.r")).IsEqualTo("long");
    }

    [Test] // where a field that isn't there can be added: the file that says the others, or the step
    public async Task AFieldNoSchemaHas_IsSaidWhereToAdd()
    {
        File("address.schema.json", """{ "type": "object", "properties": { "street": { "type": "string" } } }""");
        File(Rule, """
            { "type": "object", "properties": { "address": { "$ref": "address.schema.json" }, "note": { },
              "who": { "type": "object", "properties": { "name": { "type": "string" } } },
              "rows": { "type": "array", "items": { "type": "object", "properties": { "no": { "type": "integer" } } } } } }
            """);
        await Made("{address: {street: \"a\"}, who: {name: \"b\"}, rows: [{no: 1}], note: {x: 1}}", Rule);
        await Succeeds("variable.set(Name=%said%, Value={who: {name: \"b\"}}, Type={name: \"dict\", schema: {who: {name: \"dict\", schema: {name: \"text\"}}}})");

        foreach (var (path, says) in new[] { ("form.x", "/" + Rule), ("form.who.x", "/" + Rule), ("form.rows[0].x", "/" + Rule), ("form.address.x", "/address.schema.json"),
                     ("said.x", "what %said% is set as"), ("said.who.x", "what %said% is set as") })
        {
            var read = await Run($"variable.set(Name=%z%, Value=%{path}%)");
            await Assert.That(read.Error!.Message).EndsWith($" If it may be missing, ask first (`if variable %{path}% exists, …`), or add it to {says}.");
            var write = await Run($"variable.set(Name=%{path}%, Value=1)");
            await Assert.That(write.Error!.Message).EndsWith($"has no 'x'. Add it to {says}.");
        }
        // what a field that takes any value holds has no schema
        await Stops(["variable.set(Name=%z%, Value=%form.note.y%)"], "set default", "in a schema");
    }

    [Test] // a name is the same whatever its letters' case, so it isn't lost when only a part that doesn't apply has it
    public async Task AFieldInOtherLetters_IsKept_AsThePartSpellsIt()
    {
        File(Rule, """
            { "type": "object", "properties": { "country": { "type": "string" }, "address": { "type": "object", "properties": { "street": { "type": "string" } } } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "properties": { "address": { "type": "object", "properties": { "state": { "type": "string" } } } } } }
            """);
        await Made("{country: \"IS\", address: {street: \"a\"}}", Rule);

        await Succeeds("variable.set(Name=%form.address%, Value={street: \"b\", State: \"NY\"})", "variable.set(Name=%form.country%, Value=\"US\")", Whole);

        await Assert.That(await Text("form.address.street") + await Text("form.address.state")).IsEqualTo("bNY");
    }

    // `country` is named only by the `if`, inside the address and inside each row
    private void Asked() => File(Rule, """
        { "type": "object", "properties": {
            "address": { "$ref": "address.schema.json" },
            "items": { "type": "array", "items": { "type": "object", "properties": { "no": { "type": "integer" } } } } },
          "if": { "properties": { "address": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
                                  "items": { "items": { "properties": { "kind": { "type": "string" } } } } }, "required": ["address"] },
          "then": { "properties": { "tax": { "type": "integer" } } } }
        """);

    [Test] // what only an `if` asks about, inside a field or a row, is there to be asked again, and written as sent
    public async Task WhatAnIfAsksInsideAField_IsKept_WhenMadeAndWhenWritten()
    {
        File("address.schema.json", """{ "type": "object", "properties": { "street": { "type": "string" } } }""");
        Asked();
        await Made("{address: {street: \"a\", country: \"US\", other: 1}, items: [{no: 1, kind: \"x\"}], tax: 3}", Rule);
        for (var time = 0; time < 2; time++)
        {
            await Assert.That(await Text("form.address.country") + await Text("form.items[0].kind") + await Text("form.tax")).IsEqualTo("USx3");
            await Is("form.address", "address", true);
            await Stops(["variable.set(Name=%z%, Value=%form.address.other%)"], "other");
            await Succeeds(Whole);
        }

        await Succeeds("variable.set(Name=%form.address%, Value={street: \"b\", country: \"IS\"})", "variable.set(Name=%form.address.country%, Value=\"US\")",
            "list.add(ListName=%form.items%, Value={no: 2, kind: \"y\"})", Whole);
        await Assert.That(await Text("form.address.country") + await Text("form.items[1].kind") + await Text("form.tax")).IsEqualTo("USy3");
    }

    [Test] // the `if`'s names don't make a value with no fields of its own drop the others, and may be written
    public async Task AFileWithNoFields_KeepsEveryName_UntilAPartApplies()
    {
        File(Rule, """
            { "type": "object", "if": { "properties": { "k": { "const": "1" } }, "required": ["k"] },
              "then": { "properties": { "m": { "type": "integer" } } } }
            """);
        await Made("{k: \"2\", other: 1}", Rule);
        await Assert.That(await Text("form.k") + await Text("form.other")).IsEqualTo("21");

        await Succeeds("variable.set(Name=%form.k%, Value=\"1\")", "variable.set(Name=%form.m%, Value=\"5\")", Whole);
        await Assert.That(await Text("form.k") + await Text("form.m")).IsEqualTo("15");
        // the `then` applied: `m` is a number
        await Assert.That(await Type("form.m")).StartsWith("number");
    }

    [Test] // a type that has itself in it, asked about by one that does too
    public async Task ATypeWithItselfInIt_KeepsWhatIsAskedAtEachLevel()
    {
        File(Rule, """
            { "type": "object", "properties": { "name": { "type": "string" }, "child": { "$ref": "#/$defs/own" } },
              "not": { "$ref": "#/$defs/asks" },
              "$defs": { "own": { "type": "object", "properties": { "name": { "type": "string" }, "child": { "$ref": "#/$defs/own" } } },
                         "asks": { "type": "object", "required": ["k", "child"], "properties": { "k": { "const": "no" }, "child": { "$ref": "#/$defs/asks" } } } } }
            """);
        await Made("{name: \"a\", k: \"1\", child: {k: \"2\", child: {k: \"3\", other: 1}}}", Rule);
        await Succeeds(Whole);

        await Assert.That(await Text("form.k") + await Text("form.child.k") + await Text("form.child.child.k")).IsEqualTo("123");
        await Stops(["variable.set(Name=%z%, Value=%form.child.child.other%)"], "other");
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
