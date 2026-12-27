namespace PLang.Tests.App.Modules.schema;

/// <summary>Edges of <c>anyOf</c>, <c>oneOf</c>, <c>not</c>, <c>if</c> and <c>dependentRequired</c> that no row of test.md
/// has.</summary>
public class SchemaChoiceEdgeTests : SchemaRuleFixture
{
    private const string Card = """{ "type": "object", "properties": { "number": { "type": "string" } }, "required": ["number"] }""";
    private const string Bank = """{ "type": "object", "properties": { "iban": { "type": "string" } }, "required": ["iban"] }""";

    private async Task<string> Fields()
        => string.Join("; ", (await Problems()).Select(problem => $"{problem.Field}:{problem.Rule}"));

    // ── what the value has after ──

    [Test] // an object that says no field of its own has those of the part, and no other that was sent
    public async Task AnObjectOfNoFields_HasThoseOfThePartThatApplied()
    {
        File(Rule, $"{{ \"type\": \"object\", \"anyOf\": [ {Card}, {Bank} ] }}");

        await Made("{iban: \"IS14\", extra: 1}", Rule);

        await Assert.That(await Text("form.iban")).IsEqualTo("IS14");
        await Assert.That(await Text("form.count")).IsEqualTo("1");
        await Is("form", "rule", true);
    }

    [Test] // each part adds its own, and what none names is refused once all of them are known
    public async Task TwoPartsApply_TheValueHasTheFieldsOfBoth()
    {
        File(Rule, $$"""
            { "type": "object", "additionalProperties": false, "properties": { "country": { "type": "string" } },
              "anyOf": [ {{Card}}, {{Bank}} ],
              "if": { "properties": { "country": { "const": "US" } } }, "then": { "properties": { "state": { "type": "string" } } } }
            """);

        await Made("{country: \"US\", state: \"NY\", number: 4111}", Rule);
        await Assert.That(await Text("form.count")).IsEqualTo("3");
        await Assert.That(await Type("form.number")).IsEqualTo("text");

        await Refused("{country: \"IS\", state: \"NY\", number: \"4111\"}", Rule);
        await Assert.That(await Fields()).IsEqualTo("state:additionalProperties");
    }

    [Test] // a field the value's own schema has is made as that says, and the part's own rules are asked of it too
    public async Task AFieldInBoth_KeepsTheRulesOfBoth()
    {
        File(Rule, """
            { "type": "object", "properties": { "age": { "type": "integer", "minimum": 0 }, "kind": { "type": "string" } },
              "if": { "properties": { "kind": { "const": "adult" } } }, "then": { "properties": { "age": { "minimum": 18 } } } }
            """);

        await Made("{age: \"20\", kind: \"adult\"}", Rule);
        await Assert.That(await Type("form.age")).StartsWith("number");
        await Made("{age: 3, kind: \"child\"}", Rule);
        await Refused("{age: 3, kind: \"adult\"}", Rule);
        await Assert.That(await Fields()).IsEqualTo("age:minimum");
    }

    [Test]
    public async Task AFieldTheyCantBothBe_IsAnErrorInTheFile_AndOnlyAsked_IsNot()
    {
        const string start = "{ \"type\": \"object\", \"properties\": { \"n\": { \"type\": \"integer\" } }, ";
        File(Rule, start + "\"anyOf\": [ { \"properties\": { \"n\": { \"type\": \"boolean\" } } } ] }");
        await Stops(Make("{n: 1}", Rule), "`n`", "no value is both");

        File(Rule, start + "\"not\": { \"properties\": { \"n\": { \"type\": \"boolean\" } }, \"required\": [\"n\"] } }");
        await Made("{n: 1}", Rule);
    }

    [Test] // a file that is one of two is each by its name, and the one it is
    public async Task AFileThatIsOneOfTwo_IsBothItAndTheOne()
    {
        File("card.schema.json", Card);
        File("bank.schema.json", Bank);
        File("payment.schema.json", """{ "anyOf": [ { "$ref": "card.schema.json" }, { "$ref": "bank.schema.json" } ] }""");

        await Made("{iban: \"IS14\"}", "payment.schema.json");

        await Is("form", "payment", true);
        await Is("form", "bank", true);
        await Is("form", "card", false);
        await Assert.That(await Type("form")).IsEqualTo("bank");
    }

    // ── what is asked ──

    [Test] // a field that wasn't sent is its default before it is asked about
    [Arguments("{}", "")]
    [Arguments("{country: \"IS\"}", "zip:required")]
    public async Task ADefault_IsThere_WhenItIsAskedAbout(string value, string wrong)
    {
        File(Rule, """
            { "type": "object", "properties": { "country": { "type": "string", "default": "US" }, "zip": { "type": "string" } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "properties": { "state": { "type": "string", "default": "NY" } } }, "else": { "required": ["zip"] } }
            """);
        if (wrong.Length > 0)
        {
            await Refused(value, Rule);
            await Assert.That(await Fields()).IsEqualTo(wrong);
            return;
        }

        await Made(value, Rule);
        await Assert.That(await Text("form.state")).IsEqualTo("NY");
    }

    [Test] // what is wrong elsewhere keeps no part from being asked, and each is told once
    public async Task AFieldWrongElsewhere_AndAPart_AreBothTold()
    {
        File(Rule, """
            { "type": "object", "properties": { "age": { "type": "integer" }, "email": { "type": "string" }, "phone": { "type": "string" } },
              "anyOf": [ { "required": ["email"] }, { "required": ["phone"] } ] }
            """);

        await Refused("{age: \"sent-7731\"}", Rule, "sent-7731");

        await Assert.That(await Fields()).IsEqualTo("age:type; :anyOf");
    }

    [Test] // wrong whichever it is, it is told as itself
    public async Task WhatEveryOneLacks_IsToldAtItsPlace()
    {
        await Breaks("""
            { "anyOf": [ { "type": "object", "properties": { "id": { "type": "integer" }, "a": { "type": "string" } }, "required": ["id"] },
                         { "type": "object", "properties": { "id": { "type": "integer" }, "b": { "type": "string" } }, "required": ["id"] } ] }
            """, "{a: \"x\"}", "required", at: "v.id");
    }

    [Test]
    [Arguments("null", true)]
    [Arguments("\"a\"", true)]
    [Arguments("\"\"", false)]
    public async Task OneOrNull_IsThatOne(string value, bool isFit)
    {
        const string field = """{ "anyOf": [ { "type": "null" }, { "type": "string", "minLength": 1 } ] }""";
        if (isFit) await Fits(field, value);
        else await Breaks(field, value, "minLength");
    }

    // ── what comes from outside ──

    [Test] // a file's name is never the app's file, whichever part it is asked by
    [Arguments("""{ "type": "string", "format": "image/gif", "anyOf": [ { "minLength": 1 } ] }""")]
    [Arguments("""{ "type": "string", "format": "image/gif", "if": { "minLength": 1 }, "then": { "maxLength": 100 } }""")]
    [Arguments("""{ "anyOf": [ { "type": "string", "format": "image/gif" }, { "type": "integer" } ] }""")]
    public async Task AFilesName_IsNoImage(string field)
    {
        System.IO.File.WriteAllBytes(At("anna.gif"), Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7"));
        Field(field);

        await Refused("{v: \"anna.gif\"}", Rule, "anna.gif");
    }

    [Test] // two ways at each level, as json's text and refused at the bottom
    public async Task FortyDeep_AsJsonsText_AnswersAtOnce()
    {
        const string either = """
            { "type": "object", "properties": { "n": { "type": "integer" }, "next": { "anyOf": [ { "$ref": "a.schema.json" }, { "$ref": "b.schema.json" } ] } },
              "anyOf": [ { "properties": { "n": { "minimum": 1 } } }, { "properties": { "next": {} }, "required": ["next"] } ] }
            """;
        File("a.schema.json", either);
        File("b.schema.json", either);
        var deep = string.Concat(Enumerable.Repeat("{\\\"n\\\": 0, \\\"next\\\": ", 40)) + "{\\\"n\\\": 0}" + new string('}', 40);

        // tried again at every level it never ends, so the room costs nothing: over 10 seconds under load (242)
        await Within(60, () => Refused($"\"{deep}\"", "a.schema.json"));
        await Within(60, () => Made($"\"{deep.Replace("{\\\"n\\\": 0}", "{\\\"n\\\": 1}")}\"", "a.schema.json"));
    }

    [Test] // too deep to say whether it fits is no "it doesn't", whichever part asks
    [Arguments("\"not\": { \"$ref\": \"chain.schema.json\" }")]
    [Arguments("\"if\": { \"$ref\": \"chain.schema.json\" }, \"then\": {}, \"else\": {}")]
    [Arguments("\"anyOf\": [ { \"$ref\": \"chain.schema.json\" }, { \"properties\": { \"next\": {} } } ]")]
    [Arguments("\"not\": { \"not\": { \"$ref\": \"chain.schema.json\" } }")]
    public async Task TooDeep_IsRefused_WhicheverPartAsks(string part)
    {
        File("chain.schema.json", """{ "type": "object", "properties": { "next": { "$ref": "chain.schema.json" } } }""");
        File(Rule, $"{{ \"type\": \"object\", \"additionalProperties\": true, {part} }}");
        var steps = new List<string> { "variable.set(Name=%n%, Value={})" };
        for (var i = 1; i < 1000; i++) steps.Add("variable.set(Name=%n%, Value={next: %n%})");
        await Succeeds([.. steps]);

        await Within(20, () => Stops(Make("%n%", Rule), "nested deeper than 64"));
    }

    [Test] // the type of a value the `then` applied to makes another as the file says
    public async Task AsAnotherValuesType_ThePartsAreAskedAnew()
    {
        File(Rule, """
            { "type": "object", "properties": { "kind": { "type": "string" } },
              "if": { "properties": { "kind": { "const": "a" } } }, "then": { "properties": { "x": { "type": "integer" } } } }
            """);
        await Made("{kind: \"a\", x: 1}", Rule);

        await Succeeds("variable.set(Name=%b%, Value={kind: \"b\", x: 2}, Type=%form!type%)",
            "variable.set(Name=%c%, Value={kind: \"a\", x: 3}, Type=%form!type%)");

        await Assert.That(await Text("b.count")).IsEqualTo("1");
        // the `then` doesn't apply to %b%: what was sent for its field is left out, and it reads empty
        await ReadsEmpty("b.x");
        await Assert.That(await Text("c.x")).IsEqualTo("3");
    }

    [Test]
    public async Task ManyRows_ThatTheSamePartsApplyTo_ShareOneSchema()
    {
        File("line.schema.json", """
            { "type": "object", "properties": { "kind": { "type": "string" } },
              "if": { "properties": { "kind": { "const": "a" } } }, "then": { "properties": { "x": { "type": "integer" } } } }
            """);
        File(Rule, """{ "type": "array", "items": { "$ref": "line.schema.json" } }""");

        await Made("[{kind: \"a\", x: \"1\"}, {kind: \"b\"}, {kind: \"a\", x: \"2\"}]", Rule);

        // the `then` applies: the text is the number it says
        await Assert.That(await Type("form[0].x")).StartsWith("number");
        var one = (await Read("form[0]")).Peek().Type;
        var other = (await Read("form[2]")).Peek().Type;
        await Assert.That(ReferenceEquals(one.Schema, other.Schema)).IsTrue();
        await Assert.That(one.Equals((await Read("form[1]")).Peek().Type)).IsTrue();
    }
}
