namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 2, rows 7-12: the words that choose which parts apply.</summary>
public class SchemaShapeTests : SchemaRuleFixture
{
    private const string Address = "address.schema.json";

    private const string Countries = """
        {
          "type": "object",
          "properties": { "country": { "type": "string" }, "state": { "type": "string" }, "zip": { "type": "string" } },
          "if":   { "properties": { "country": { "const": "US" } }, "required": ["country"] },
          "then": { "required": ["state"] },
          "else": { "required": ["zip"] }
        }
        """;

    // ── 7 ──

    [Test]
    [Arguments("{country: \"US\", state: \"NY\"}")]
    [Arguments("{country: \"IS\", zip: \"101\"}")]
    public async Task S207_EachWayOfIf_Fits(string value)
    {
        File(Address, Countries);

        await Made(value, Address);
    }

    [Test]
    [Arguments("{country: \"US\", zip: \"101\"}", "state")]
    [Arguments("{country: \"IS\", state: \"NY\"}", "zip")]
    public async Task S207_EachWayOfIf_AsksItsOwn(string value, string missing)
    {
        File(Address, Countries);

        await Refused(value, Address);

        await HasProblem(missing, "required");
    }

    [Test]
    [Arguments("{country: \"US\"}", "state")]
    [Arguments("{country: \"IS\"}", "zip")]
    public async Task S207_TwoConditionsInAllOf_BothApply(string value, string missing)
    {
        File(Address, """
            {
              "type": "object",
              "properties": { "country": { "type": "string" }, "state": { "type": "string" }, "zip": { "type": "string" } },
              "allOf": [
                { "if": { "properties": { "country": { "const": "US" } } }, "then": { "required": ["state"] } },
                { "if": { "properties": { "country": { "const": "IS" } } }, "then": { "required": ["zip"] } }
              ]
            }
            """);

        await Refused(value, Address);

        await HasProblem(missing, "required");
        await Assert.That((await Problems()).Count).IsEqualTo(1);
    }

    // ── 8 ──

    private const string OnlyThen = """
        {
          "type": "object",
          "properties": { "country": { "type": "string" } },
          "if":   { "properties": { "country": { "const": "US" } } },
          "then": { "properties": { "state": { "type": "string" } } }
        }
        """;

    [Test]
    public async Task S208_AFieldOnlyThenNames_IsKeptWhenItApplies()
    {
        File(Address, OnlyThen);

        await Made("{country: \"US\", state: \"sent-state-7731\"}", Address);

        await Assert.That(await Text("form.state")).IsEqualTo("sent-state-7731");
    }

    [Test]
    public async Task S208_AndLeftOutWhenItDoesnt()
    {
        File(Address, OnlyThen);
        await Made("{country: \"IS\", state: \"sent-state-7731\"}", Address);

        Listen();
        await Succeeds("output.write(Data=%form%)");

        await Assert.That(Output).Contains("IS");
        await Assert.That(Output).DoesNotContain("sent-state-7731");
    }

    // ── 9 ──

    [Test]
    [Arguments("[{\"type\": \"number\"}, {\"type\": \"string\"}]", "number")]
    [Arguments("[{\"type\": \"string\"}, {\"type\": \"number\"}]", "text")]
    public async Task S209_AnyOf_IsTheFirstThatFits(string anyOf, string type)
    {
        await Fits($"{{\"anyOf\": {anyOf}}}", "\"42\"");

        await Assert.That(await Type("form.v")).StartsWith(type);
    }

    [Test]
    public async Task S209_AnyOf_WithNoneThatFits_IsAProblem()
        => await Breaks("{\"anyOf\": [{\"type\": \"number\"}, {\"type\": \"string\"}]}", "{a: 1}", "anyOf");

    private void Payments()
    {
        File("card.schema.json", """{ "type": "object", "properties": { "number": { "type": "string" } }, "required": ["number"] }""");
        File("bank.schema.json", """{ "type": "object", "properties": { "iban": { "type": "string" } }, "required": ["iban"] }""");
        File(Rule, """
            { "type": "object", "properties": { "payment": { "anyOf": [
                { "$ref": "card.schema.json" }, { "$ref": "bank.schema.json" } ] } } }
            """);
    }

    [Test]
    [Arguments("{number: \"4111\"}", "card", "bank")]
    [Arguments("{iban: \"IS14\"}", "bank", "card")]
    public async Task S209_AValueIsTheOneItFits(string payment, string isOne, string isNot)
    {
        Payments();

        await Made($"{{payment: {payment}}}", Rule);

        await Is("form.payment", isOne, true);
        await Is("form.payment", isNot, false);
    }

    [Test]
    public async Task S209_NeitherCardNorBank_IsAProblem()
    {
        Payments();

        await Refused("{payment: {cash: true}}", Rule);

        await HasProblem("payment", "anyOf");
    }

    // ── 10 ──

    [Test]
    public async Task S210_OneOf_WithAValueThatFitsTwo_IsTheFirst()
    {
        await Fits("{\"oneOf\": [{\"type\": \"number\"}, {\"type\": \"string\"}]}", "\"42\"");

        await Assert.That(await Type("form.v")).StartsWith("number");
    }

    // ── 11 ──

    [Test]
    public async Task S211_Not_Refuses()
        => await Breaks("{\"type\": \"string\", \"not\": {\"const\": \"admin\"}}", "\"admin\"", "not");

    [Test]
    public async Task S211_Not_NeverChangesTheType()
    {
        await Fits("{\"type\": \"string\", \"not\": {\"type\": \"integer\", \"const\": 0}}", "\"42\"");

        await Assert.That(await Type("form.v")).IsEqualTo("text");
    }

    // ── 12 ──

    private const string Cards = """
        {
          "type": "object",
          "properties": { "card": { "type": "string" }, "cvc": { "type": "string" } },
          "dependentRequired": { "card": ["cvc"] }
        }
        """;

    [Test]
    [Arguments("{card: \"4111\", cvc: \"123\"}")]
    [Arguments("{cvc: \"123\"}")]
    [Arguments("{}")]
    public async Task S212_DependentRequired_Fits(string value)
    {
        File(Rule, Cards);

        await Made(value, Rule);
    }

    [Test]
    public async Task S212_DependentRequired_AsksForTheOther()
    {
        File(Rule, Cards);

        await Refused("{card: \"4111\"}", Rule);

        await HasProblem("cvc", "dependentRequired");
    }
}
