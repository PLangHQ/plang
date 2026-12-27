namespace PLang.Tests.App.Modules.schema;

/// <summary>A field that only a <c>then</c> or an <c>else</c> names is there and empty, whichever applies: inside another
/// field, in a row, in what was taken out of the form, and whatever the rest of the file says of the place.</summary>
public class SchemaSideTests : SchemaFixture
{
    private const string Rule = "rule.schema.json";

    private const string US = "\"if\": { \"properties\": { \"country\": { \"const\": \"US\" } }, \"required\": [\"country\"] }";

    private static string Object(string fields) => "{ \"type\": \"object\", \"properties\": { " + fields + " } }";

    // A form whose `address`, `rows` and `any` have more in the US.
    private async Task Form(string value)
    {
        File(Rule, "{ \"type\": \"object\", \"properties\": { \"country\": { \"type\": \"string\" }, \"any\": { \"type\": \"object\" }, "
            + $"\"address\": {Object("\"street\": { \"type\": \"string\" }, \"geo\": " + Object("\"lat\": { \"type\": \"number\" }"))}, "
            + $"\"rows\": {{ \"type\": \"array\", \"items\": {Object("\"no\": { \"type\": \"integer\" }")} }} }}, " + US
            + ", \"then\": { \"properties\": { \"any\": " + Object("\"tag\": { \"type\": \"string\" }") + ", "
            + $"\"address\": {Object("\"state\": { \"type\": \"string\" }, \"geo\": " + Object("\"zone\": { \"type\": \"string\" }"))}, "
            + $"\"rows\": {{ \"type\": \"array\", \"items\": {Object("\"note\": { \"type\": \"string\" }")} }} }} }} }}");
        await Made(value, Rule);
    }

    private const string Iceland = "{country: \"IS\", any: {a: 1}, address: {street: \"a\", geo: {lat: 1}}, rows: [{no: 1}]}";

    [Test]
    [Arguments("form.address.state")]
    [Arguments("form.address.geo.zone")]
    [Arguments("form.rows[0].note")]
    [Arguments("form.any.tag")]
    [Arguments("address.state")]
    [Arguments("address.geo.zone")]
    [Arguments("geo.zone")]
    [Arguments("row.note")]
    public async Task InsideWhatTheFileSaysItself_AndTakenOutOfIt(string path)
    {
        await Form(Iceland);
        await Succeeds("variable.set(Name=%address%, Value=%form.address%)", "variable.set(Name=%geo%, Value=%form.address.geo%)",
            "variable.set(Name=%row%, Value=%form.rows[0]%)");

        await ReadsEmpty(path);
        await Stops([$"output.write(Data=%{path}x%)"], path[(path.LastIndexOf('.') + 1)..] + "x");
    }

    [Test]
    [Arguments("form.address.state")]
    [Arguments("form.address.geo.zone")]
    [Arguments("form.rows[0].note")]
    [Arguments("form.any.tag")]
    public async Task SetDefaultFillsIt_AndTheFormStaysWhatItIs(string path)
    {
        await Form(Iceland);

        await Succeeds($"variable.set(Name=%{path}%, Value=\"d\", Default=true)");

        await Assert.That(await Text(path)).IsEqualTo("d");
        await Assert.That(await Type("form")).IsEqualTo("rule");
        await Assert.That(await Text("form.address.street")).IsEqualTo("a");
        await ReadsEmpty("form.address.state" == path ? "form.address.geo.zone" : "form.address.state");
    }

    [Test] // neither applies, and each says something of `x`: it has what either says
    [Arguments("{country: \"IS\"}")]
    [Arguments("{country: \"US\"}")]
    [Arguments("{country: \"US\", x: {a: \"1\", in: {a: \"1\"}}}")]
    public async Task TwoSidesSayOneField(string value)
    {
        static string When(string country, string field) => $$"""
            { "if": { "properties": { "country": { "const": "{{country}}" } }, "required": ["country"] },
              "then": { "properties": { "x": {{Object($"\"{field}\": {{ \"type\": \"string\" }}, \"in\": " + Object($"\"{field}\": {{ \"type\": \"string\" }}"))}} } } }
            """;
        File(Rule, $$"""
            { "type": "object", "properties": { "country": { "type": "string" } }, "allOf": [ {{When("US", "a")}}, {{When("CA", "b")}} ] }
            """);
        await Made(value, Rule);

        await ReadsEmpty("form.x.b");
        await ReadsEmpty("form.x.in.b");
        await Stops(["output.write(Data=%form.x.c%)"], "c");
    }

    [Test] // a type that has itself in it is read, and read into
    public async Task ATypeInsideItself()
    {
        File(Rule, """
            { "type": "object", "properties": { "k": { "type": "string" }, "child": { "$ref": "rule.schema.json" } },
              "if": { "properties": { "k": { "const": "1" } }, "required": ["k"] },
              "then": { "properties": { "more": { "type": "string" }, "child": { "type": "object", "properties": { "deep": { "type": "string" }, "child": { "$ref": "rule.schema.json" } } } } },
              "else": { "properties": { "child": { "type": "object", "properties": { "other": { "type": "string" } } } } } }
            """);
        await Made("{k: \"2\", child: {k: \"2\", child: {k: \"3\"}}}", Rule);

        foreach (var path in new[] { "form.more", "form.child.deep", "form.child.child.deep", "form.child.child.other", "form.child.child.child.more" })
            await ReadsEmpty(path);
        await Stops(["output.write(Data=%form.child.child.nope%)"], "nope");
    }

    [Test] // what only an option that wasn't taken has inside a field stops; a `then` of the one that was is a side
    public async Task AnOptionInsideAField()
    {
        File(Rule, $$"""
            { "type": "object", "properties": { "address": {{Object("\"street\": { \"type\": \"string\" }")}} },
              "anyOf": [
                { "required": ["card"], "properties": { "card": { "type": "string" }, "address": {{Object("\"bank\": { \"type\": \"string\" }")}} } },
                { "properties": { "country": { "type": "string" } }, {{US}},
                  "then": { "properties": { "address": {{Object("\"state\": { \"type\": \"string\" }")}} } } } ] }
            """);
        await Made("{country: \"IS\", address: {street: \"a\"}}", Rule);

        await ReadsEmpty("form.address.state");
        await Stops(["output.write(Data=%form.address.bank%)"], "bank");
    }

    [Test] // what the file asks, or says, inside a field that is one of two leaves it what it is
    // asks inside the field, and applies: only its `then` refuses a form with no `k`
    [Arguments("\"if\": { \"properties\": { \"pay\": { \"properties\": { \"iban\": { \"const\": \"1\" } }, \"required\": [\"iban\"] } }, \"required\": [\"pay\"] }, "
        + "\"then\": { \"properties\": { \"k\": { \"type\": \"string\" } }, \"required\": [\"k\"] }",
        "{k: \"x\", pay: {iban: \"1\"}}", "{pay: {iban: \"1\"}}", "k")]
    // says inside the field, and applies: only its `then` refuses a long iban
    [Arguments("\"if\": { \"required\": [\"pay\"] }, \"then\": { \"properties\": { \"pay\": { \"properties\": { \"iban\": { \"maxLength\": 3 } } } } }",
        "{pay: {iban: \"1\"}}", "{pay: {iban: \"12345\"}}", "iban")]
    // one says inside it and applies, and another that doesn't apply does too
    [Arguments("\"if\": { \"required\": [\"pay\"] }, \"then\": { \"properties\": { \"pay\": { \"properties\": { \"iban\": { \"maxLength\": 3 } } } } }, "
        + "\"else\": { \"properties\": { \"pay\": { \"type\": \"object\", \"properties\": { \"note\": { \"type\": \"string\" } } } } }",
        "{pay: {iban: \"1\"}}", "{pay: {iban: \"12345\"}}", "iban")]
    public async Task AFieldThatIsOneOfTwo_GoesByTheNameOfTheOneItIs(string words, string value, string refused, string names)
    {
        File(Rule, $$"""
            { "type": "object", "properties": { "pay": { "anyOf": [ { "$ref": "#/$defs/card" }, { "$ref": "#/$defs/bank" } ] } }, {{words}},
              "$defs": { "card": { "type": "object", "properties": { "no": { "type": "string" } }, "required": ["no"] },
                         "bank": { "type": "object", "properties": { "iban": { "type": "string" } }, "required": ["iban"] } } }
            """);
        await Made(value, Rule);

        // the part applies
        await Stops(Make(refused, Rule), names);
        await Assert.That(await Type("form.pay")).IsEqualTo("bank");
        await Stops(["output.write(Data=%form.pay.no%)"], "no");
    }

    [Test] // an object with no fields of its own, that a `then` two levels up reaches past
    [Arguments(false, false, false)]
    [Arguments(false, true, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, true)]
    [Arguments(true, true, true)]
    [Arguments(true, false, false)]
    public async Task AnObjectWithNoFieldsOfItsOwn(bool isRow, bool isExpress, bool isGift)
    {
        static string When(string field, string of, string has) => $$"""
            "if": { "properties": { "{{field}}": { "const": true } }, "required": ["{{field}}"] },
            "then": { "properties": { "{{of}}": { "type": "object", "properties": { "{{has}}": { "type": "string" } } } } }
            """;
        var order = $$"""
            { "type": "object", "properties": { "gift": { "type": "boolean" }, "shipping": {
                "type": "object", "properties": { "express": { "type": "boolean" }, "address": { "type": "object" } }, {{When("express", "address", "phone")}} } },
              {{When("gift", "shipping", "note")}} }
            """;
        File(Rule, isRow ? Object($"\"rows\": {{ \"type\": \"array\", \"items\": {order} }}") : order);
        // each is a text by the part that says it, and stays the number that was sent when that doesn't apply
        var value = $"{{gift: {(isGift ? "true" : "false")}, shipping: {{express: {(isExpress ? "true" : "false")}, address: {{phone: 555}}, note: \"n\"}}}}";
        await Made(isRow ? $"{{rows: [{value}]}}" : value, Rule);

        var at = isRow ? "form.rows[0]" : "form";
        await Assert.That(await Type($"{at}.shipping.address.phone")).StartsWith(isExpress ? "text" : "number");
        if (isGift) await Assert.That(await Text($"{at}.shipping.note")).IsEqualTo("n");
        else await ReadsEmpty($"{at}.shipping.note");
        await Stops([$"output.write(Data=%{at}.shipping.nope%)"], "nope");
    }

    [Test] // a set is made at each step down: as deep as they go before they are too many, the defaults are still made
    [Arguments(400, true)]
    [Arguments(1500, false)]
    public async Task TwoChainsOfFields_PutTogether(int deep, bool isMade)
    {
        string Chain(string name, string last) => string.Join(", ", Enumerable.Range(0, deep).Select(at =>
            $"\"{name}{at}\": " + Object("\"a\": " + (at + 1 < deep ? $"{{ \"$ref\": \"#/$defs/{name}{at + 1}\" }}" : last))));
        File(Rule, "{ \"type\": \"object\", \"properties\": { \"country\": { \"type\": \"string\" }, \"a\": { \"$ref\": \"#/$defs/d0\" } }, " + US
            + ", \"then\": { \"properties\": { \"a\": { \"$ref\": \"#/$defs/e0\" } } }, \"$defs\": { "
            + Chain("d", "{ \"type\": \"string\", \"default\": \"x\" }") + ", " + Chain("e", "{ \"type\": \"string\" }") + " } }");

        var result = await Run(Make("{country: \"US\"}", Rule));

        await Assert.That(result.Success).IsEqualTo(isMade).Because(Why(result));
        if (!isMade) await Assert.That(result.Error!.Key).IsEqualTo("SchemaInvalid");
    }

    [Test] // what `as` makes is as before: a side that doesn't apply gives nothing
    public async Task WhatAsMakes_HasNothingOfASideThatDoesntApply()
    {
        await Form("{country: \"IS\", address: {street: \"a\", state: \"x\", geo: {lat: 1, zone: \"x\"}}, rows: [{no: 1, note: \"x\"}]}");

        foreach (var path in new[] { "form.address.state", "form.address.geo.zone", "form.rows[0].note" }) await ReadsEmpty(path);
    }
}
