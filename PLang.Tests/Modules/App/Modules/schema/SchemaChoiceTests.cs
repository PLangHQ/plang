namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 2, rows 12a to 12f (92): what <c>anyOf</c>, <c>if</c> and <c>not</c> have to hold.</summary>
public class SchemaChoiceTests : SchemaRuleFixture
{
    // ── 9b (97): a payment that fits card is a card, however the file is written ──

    private const string Kinds = "\"anyOf\": [ { \"$ref\": \"#/$defs/card\" }, { \"$ref\": \"#/$defs/bank\" } ]";
    private const string Defs = "\"$defs\": { "
        + "\"card\": { \"type\": \"object\", \"required\": [\"number\"], \"properties\": { \"number\": { \"type\": \"string\" } } }, "
        + "\"bank\": { \"type\": \"object\", \"required\": [\"iban\"], \"properties\": { \"iban\": { \"type\": \"string\" } } } }";
    private const string Amount = "\"properties\": { \"amount\": { \"type\": \"integer\" } }, ";

    [Test]
    [Arguments("\"type\": \"object\", ")]
    [Arguments("\"type\": \"object\", " + Amount)]
    public async Task S209b_APaymentWithAChoiceBesideItsType_IsACard(string beside)
    {
        File(Rule, "{ \"type\": \"object\", \"properties\": { \"payment\": { " + beside + Kinds + " } }, " + Defs + " }");

        await Made("{payment: {number: \"4111\"}}", Rule);

        await Is("form.payment", "card", true);
        await Is("form.payment", "bank", false);
    }

    [Test] // one that says nothing besides the choice goes by the choice's name
    public async Task S209b_OneThatSaysNothingBesidesTheChoice_IsNamedCard()
    {
        File(Rule, "{ \"type\": \"object\", \"properties\": { \"payment\": { \"type\": \"object\", " + Kinds + " } }, " + Defs + " }");

        await Made("{payment: {number: \"4111\"}}", Rule);

        await Assert.That(await Type("form.payment")).IsEqualTo("card");
    }

    [Test]
    public async Task S209b_AFileWithFieldsOfItsOwn_GoesByItsName_AndIsACardToo()
    {
        File("payment.schema.json", "{ \"type\": \"object\", " + Amount + Kinds + ", " + Defs + " }");

        await Made("{amount: 1, number: \"4111\"}", "payment.schema.json");

        await Assert.That(await Type("form")).IsEqualTo("payment");
        await Is("form", "payment", true);
        await Is("form", "card", true);
    }

    // ── 12a: a word that says nothing is a mistake in the file ──

    [Test]
    [Arguments("""{ "type": "string", "then": { "minLength": 2 } }""", "`then`")]
    [Arguments("""{ "type": "string", "else": { "minLength": 2 } }""", "`else`")]
    [Arguments("""{ "type": "string", "if": { "minLength": 2 } }""", "`if`")]
    [Arguments("""{ "type": "null" }""", "\"null\"")]
    public async Task S212a_IsAnErrorInTheFile_NamingTheWord(string field, string word)
    {
        Field(field);

        var result = await Run(Make("{v: \"ab\"}", Rule));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains(Rule).And.Contains(word);
        // refused for what it says, not for being a word plang doesn't know yet
        await Assert.That(result.Error.Message).DoesNotContain("is no word plang takes");
    }

    // ── 12b: a field wrong in itself is told once ──

    [Test]
    public async Task S212b_AFieldWrongInItself_IsOneProblem_AndNothingRestsOnIt()
    {
        File(Rule, """
            { "type": "object",
              "properties": { "country": { "type": "string", "enum": ["US", "IS"] }, "state": { "type": "string" }, "zip": { "type": "string" } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "required": ["state"] },
              "else": { "required": ["zip"] },
              "anyOf": [ { "properties": { "country": { "const": "US" } } }, { "properties": { "country": { "const": "IS" } } } ],
              "not": { "properties": { "country": { "const": "XX" } }, "required": ["country"] } }
            """);

        await Refused("{country: \"XX\"}", Rule);

        var problems = await Problems();
        await Assert.That(string.Join("; ", problems.Select(p => p.Field))).IsEqualTo("country");
    }

    // ── 12c: json's text is read only where the whole comes ──

    private const string Card = """{ "type": "object", "required": ["number"], "properties": { "number": { "type": "string" } } }""";
    private const string Bank = """{ "type": "object", "required": ["iban"], "properties": { "iban": { "type": "string" } } }""";
    private const string Json = "\"{\\\"number\\\": \\\"4111\\\"}\"";

    [Test]
    public async Task S212c_AFieldSentAsJsonsText_IsNotReadAsJson()
    {
        Field($"{{ \"anyOf\": [ {Card}, {Bank} ] }}");

        await Refused($"{{v: {Json}}}", Rule);

        await Assert.That((await Problems()).Select(p => p.Field)).Contains("v");
    }

    [Test]
    public async Task S212c_TheWholeSentAsJsonsText_IsMade()
    {
        File(Rule, $"{{ \"anyOf\": [ {Card}, {Bank} ] }}");

        await Made(Json, Rule);

        await Assert.That(await Text("form.number")).IsEqualTo("4111");
    }

    // ── 12d: the depth is counted on inside a part. Red it may end the process: run it alone ──

    [Test]
    public async Task S212d_AThousandDeep_InATypeThatNamesItselfInAnyOf_IsRefused()
    {
        const string either = """
            { "type": "object", "properties": { "next": { "anyOf": [ { "$ref": "a.schema.json" }, { "$ref": "b.schema.json" } ] } } }
            """;
        File("a.schema.json", either);
        File("b.schema.json", either);
        var steps = new List<string> { "variable.set(Name=%n%, Value={})" };
        for (var i = 1; i < 1000; i++) steps.Add("variable.set(Name=%n%, Value={next: %n%})");
        await Succeeds([.. steps]);

        await Within(20, () => Stops(Make("%n%", "a.schema.json"), "nested deeper than 64"));
    }

    // ── 12g (94): the same inside a `not` and an `if`, on a value that is any besides. Red it may end the process ──

    [Test]
    [Arguments("\"not\": { \"$ref\": \"#/$defs/t\" }")]
    [Arguments("\"if\": { \"$ref\": \"#/$defs/t\" }, \"else\": {}")]
    public async Task S212g_AThousandDeep_InANotOrAnIf_IsRefused(string part)
    {
        File(Rule, $$"""
            { "type": "object", "properties": { "v": { {{part}} } },
              "$defs": { "t": { "type": "object", "properties": { "next": { "$ref": "#/$defs/t" } } } } }
            """);
        var steps = new List<string> { "variable.set(Name=%n%, Value={})" };
        for (var i = 1; i < 1000; i++) steps.Add("variable.set(Name=%n%, Value={next: %n%})");
        await Succeeds([.. steps]);

        await Within(20, () => Stops(Make("{v: %n%}", Rule), "nested deeper than 64"));
    }

    // ── 12h (94): `as %a!type%` is the file's type, not the one the parts gave %a% ──

    [Test]
    public async Task S212h_AsAnothersType_IsAsIfMadeByTheFile()
    {
        File(Rule, """
            { "type": "object", "properties": { "country": { "type": "string" } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "properties": { "state": { "type": "string" } } } }
            """);
        await Succeeds($"variable.set(Name=%a%, Value={{country: \"US\", state: \"WA\"}}, Type=\"{Rule}\")",
            "variable.set(Name=%c%, Value={country: \"IS\", state: \"x\"})",
            "variable.set(Name=%b%, Value=%c%, Type=%a!type%)");

        await Assert.That(await Text("b.country")).IsEqualTo("IS");
        // as if made by the file: what was sent for the `then`'s field is left out, and it reads empty
        await ReadsEmpty("b.state");
    }

    // ── 12e: one file, one type, whichever parts applied ──

    [Test]
    public async Task S212e_TwoValuesOfOneFile_HaveOneType_AndEachItsOwnFields()
    {
        File(Rule, """
            { "type": "object", "properties": { "country": { "type": "string" } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "properties": { "state": { "type": "string" } } } }
            """);
        await Succeeds($"variable.set(Name=%a%, Value={{country: \"US\"}}, Type=\"{Rule}\")",
            $"variable.set(Name=%b%, Value={{country: \"IS\"}}, Type=\"{Rule}\")",
            "variable.set(Name=%same%, Value=false)",
            "condition.if(Left=%a!type%, Operator=\"==\", Right=%b!type%) { variable.set(Name=%same%, Value=true) }");

        await Assert.That(await Text("same")).IsEqualTo("true");
        await Is("a", "rule", true);
        await Is("b", "rule", true);
        await ReadsEmpty("a.state");
        await ReadsEmpty("b.state");
    }

    // ── 12f: when none fits, what was asked is said ──

    [Test]
    public async Task S212f_NoNamedTypeFits_EachNameIsSaid_AndNothingSent()
    {
        File(Rule, $$"""
            { "type": "object", "properties": { "v": { "anyOf": [ { "$ref": "#/$defs/card" }, { "$ref": "#/$defs/bank" } ] } },
              "$defs": { "card": {{Card}}, "bank": {{Bank}} } }
            """);

        await Refused("{v: {other: \"sent-7731\"}}", Rule, "sent-7731");

        var said = string.Join(" ", (await Problems()).Select(p => p.Message));
        await Assert.That(said).Contains("card").And.Contains("bank");
    }

    [Test]
    public async Task S212f_UnnamedParts_SayWhatEachLacks()
    {
        File(Rule, """
            { "type": "object", "properties": { "email": { "type": "string" }, "phone": { "type": "string" }, "name": { "type": "string" } },
              "anyOf": [ { "required": ["email"] }, { "required": ["phone"] } ] }
            """);

        await Refused("{name: \"sent-7731\"}", Rule, "sent-7731");

        var said = string.Join(" ", (await Problems()).Select(p => p.Message));
        await Assert.That(said).Contains("email").And.Contains("phone");
    }
}
