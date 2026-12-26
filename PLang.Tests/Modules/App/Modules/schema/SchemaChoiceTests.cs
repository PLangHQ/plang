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
        // with a right country, the `then` does apply
        await Stops(Make("{country: \"US\"}", Rule), "state");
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

        // the `then` applied to %a%
        await Assert.That(await Text("a.state")).IsEqualTo("WA");
        await Assert.That(await Text("b.country")).IsEqualTo("IS");
        // as if made by the file: what was sent for the `then`'s field is left out, and it reads empty
        await ReadsEmpty("b.state");
    }

    // ── 12ab (118): an `anyOf` field keeps its option's name when the file asks about something inside it ──

    [Test]
    [Arguments("", null, null)]                  // the file with no `if`, for what it says beside it
    // the `if` asks inside `pet` and applies; its `then` names a field of its own
    [Arguments("""
        , "if": { "properties": { "pet": { "properties": { "name": { "const": "Rex" } }, "required": ["name"] } }, "required": ["pet"] },
        "then": { "properties": { "seen": { "type": "string" } } }
        """, "seen", null)]
    // a `then` that applies and says of `pet`: a `not`, a limit, a new field
    [Arguments("""
        , "if": { "required": ["k"] },
        "then": { "not": { "properties": { "pet": { "properties": { "bark": { "type": "string" } }, "required": ["bark"] } }, "required": ["pet"] } }
        """, null, "{bark: \"woof\", name: \"Rex\"}")]
    [Arguments("""
        , "if": { "required": ["k"] },
        "then": { "properties": { "pet": { "properties": { "lives": { "maximum": 9 } } } } }
        """, null, "{lives: 10, name: \"Rex\"}")]
    [Arguments("""
        , "if": { "required": ["k"] },
        "then": { "properties": { "pet": { "properties": { "tag": { "type": "string" } } } } }
        """, "pet.tag", null)]
    public async Task S212ab_AnOptionsName_IsKept_WhenTheFileAsksInsideTheField(string asks, string? onlyThePartNames,
        string? onlyThePartRefuses)
    {
        File("pets.schema.json", $$"""
            { "type": "object", "properties": { "k": { "type": "string" }, "pet": { "anyOf": [ { "$ref": "#/$defs/cat" }, { "$ref": "#/$defs/dog" } ] } }{{asks}},
              "$defs": {
                "cat": { "type": "object", "required": ["lives"], "properties": { "lives": { "type": "integer" }, "name": { "type": "string" } } },
                "dog": { "type": "object", "required": ["bark"], "properties": { "bark": { "type": "string" }, "name": { "type": "string" } } } } }
            """);
        await Made("{k: \"1\", pet: {lives: 9, name: \"Rex\"}}", "pets.schema.json");

        // the part applies: something only it gives
        if (onlyThePartNames != null) await ReadsEmpty("form." + onlyThePartNames);
        if (onlyThePartRefuses != null)
            await Stops(Make($"{{k: \"1\", pet: {onlyThePartRefuses}}}", "pets.schema.json"), "pet");

        await Assert.That(await Type("form.pet")).IsEqualTo("cat");
        await Is("form.pet", "cat", true);

        await Succeeds("variable.set(Name=%form.pet%, Value={bark: \"woof\", name: \"Rex\"})");

        await Assert.That(await Type("form.pet")).IsEqualTo("dog");
        await Is("form.pet", "dog", true);
    }

    // ── 12ae (96, 135): what a part says of a field is the field's, at every depth ──

    // `a` is an object and no more in the file itself; `said` is how another part says more of it. `q.schema.json` says
    // `a.p.q` is a number. The answer is the file a value is made as, a row of it when `isRow`.
    private string Deep(string said, bool isRow)
    {
        const string q = """{ "type": "object", "properties": { "a": { "type": "object", "properties": { "p": { "type": "object", "properties": { "q": { "type": "number" } } } } } } }""";
        File("q.schema.json", q);
        // an option says what `m` is too, the first a text, the second a number: which was taken is seen on `m`
        var first = q.Replace("\"properties\": { \"a\":", "\"properties\": { \"m\": { \"type\": \"string\" }, \"a\":");
        var part = said switch
        {
            "anyOf" => $$"""
                "anyOf": [ {{first}}, { "type": "object", "properties": { "m": { "type": "number" } } } ]
                """,
            "then" => $$"""
                "if": { "required": ["k"] }, "then": {{q}}
                """,
            _ => "\"allOf\": [ { \"$ref\": \"q.schema.json\" } ]",
        };
        File("deep.schema.json", "{ \"type\": \"object\", \"properties\": { \"k\": { \"type\": \"string\" }, "
            + "\"a\": { \"type\": \"object\" } }, " + part + " }");
        if (!isRow) return "deep.schema.json";
        File("rows.schema.json", """{ "type": "array", "items": { "$ref": "deep.schema.json" } }""");
        return "rows.schema.json";
    }

    private static string Sent(string q, bool isRow)
    {
        var one = $"{{k: \"1\", m: \"5\", a: {{p: {{q: \"{q}\"}}}}}}";
        return isRow ? $"[{one}]" : one;
    }

    public static IEnumerable<(string said, bool isRow)> SaidDeep() =>
        from said in new[] { "anyOf", "then", "allOf" } from isRow in new[] { false, true } select (said, isRow);

    [Test]
    [MethodDataSource(nameof(SaidDeep))]
    public async Task S212ae_ATextThatIsANumber_IsTheNumber(string said, bool isRow)
    {
        var file = Deep(said, isRow);

        await Made(Sent("1", isRow), file);

        var at = isRow ? "form[0]" : "form";
        await Assert.That(await Type(at + ".a.p.q")).StartsWith("number");
        await Assert.That(await Text(at + ".a.p.q")).IsEqualTo("1");
        // the first option fits, so the second isn't asked
        if (said == "anyOf") await Assert.That(await Type(at + ".m")).StartsWith("text");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task S212ae_AnOptionATextDoesntFit_IsPassedBy_AndTheNextIsAsked(bool isRow)
    {
        var file = Deep("anyOf", isRow);

        await Made(Sent("x", isRow), file);

        var at = isRow ? "form[0]" : "form";
        await Assert.That(await Text(at + ".a.p.q")).IsEqualTo("x");
        await Assert.That(await Type(at + ".m")).StartsWith("number");
    }

    [Test]
    [Arguments("then", false)]
    [Arguments("then", true)]
    [Arguments("allOf", false)]
    [Arguments("allOf", true)]
    public async Task S212ae_ATextThatIsNoNumber_IsTheErrorThere(string said, bool isRow)
    {
        var file = Deep(said, isRow);

        await Refused(Sent("x", isRow), file);

        var problems = await Problems();
        await Assert.That(string.Join("; ", problems.Select(one => $"{one.Field}/{one.Rule}")))
            .IsEqualTo(isRow ? "[0].a.p.q/type" : "a.p.q/type");
    }

    [Test] // a write does as `as` does (125), also where the value has a name only the other option would let through
    public async Task S212ae_AWrite_OfATextThatIsANumber_IsTheNumber_AsAsMakesIt()
    {
        File("open.schema.json", """
            { "type": "object", "properties": { "k": { "type": "string" }, "a": { "type": "object" } },
              "anyOf": [
                { "required": ["k"], "properties": { "k": { "const": "1" }, "a": { "type": "object", "properties": { "p": { "type": "object", "properties": { "q": { "type": "number" } } } } } } },
                { "required": ["k"], "properties": { "k": { "const": "2" }, "a": { "type": "object", "properties": { "p": { "type": "object" } } } } } ] }
            """);
        // `as` does it: the first option applies, `q` is the number, `r` is left out
        await Made("{k: \"1\", a: {p: {q: \"1\", r: \"y\"}}}", "open.schema.json");
        await Assert.That(await Type("form.a.p.q")).StartsWith("number");
        await Assert.That(await Text("form.a.p")).Contains("q: 1").And.DoesNotContain("r:");

        await Succeeds("variable.set(Name=%form.a%, Value={p: {q: \"2\", r: \"y\"}})");

        await Assert.That(await Type("form.a.p.q")).StartsWith("number");
        await Assert.That(await Text("form.a.p")).Contains("q: 2").And.DoesNotContain("r:");
    }

    // ── 12af (140): an object that says no fields, beside a `then` that reaches past it ──

    public static IEnumerable<(bool express, bool gift, bool isRow)> Orders() =>
        from express in new[] { true, false } from gift in new[] { true, false } from isRow in new[] { false, true }
        select (express, gift, isRow);

    [Test]
    [MethodDataSource(nameof(Orders))]
    public async Task S212af_AnOrder_Loads_AndEachThenHasItsSay(bool express, bool gift, bool isRow)
    {
        File("order.schema.json", """
            { "type": "object",
              "properties": {
                "gift": { "type": "string" },
                "shipping": { "type": "object",
                  "properties": { "express": { "type": "string" }, "address": { "type": "object" } },
                  "if": { "required": ["express"] },
                  "then": { "properties": { "address": { "properties": { "phone": { "type": "number" } } } } } } },
              "if": { "required": ["gift"] },
              "then": { "properties": { "shipping": { "properties": { "note": { "type": "number" } } } } } }
            """);
        File("orders.schema.json", """{ "type": "array", "items": { "$ref": "order.schema.json" } }""");
        var one = "{" + (gift ? "gift: \"y\", " : "") + "shipping: {" + (express ? "express: \"y\", " : "")
            + "address: {phone: \"1\"}, note: \"2\"}}";

        await Made(isRow ? $"[{one}]" : one, isRow ? "orders.schema.json" : "order.schema.json");

        var at = isRow ? "form[0]" : "form";
        // a `then` that applies makes the text the number; one that doesn't leaves it the text it came as, or unkept
        await Has(at + ".shipping.address", "phone", express);
        await Has(at + ".shipping", "note", gift);

        async Task Has(string owner, string field, bool applies)
        {
            var kept = (await Text(owner))!.Contains(field + ":");
            if (applies) await Assert.That(kept).IsTrue().Because(await Text(owner) ?? "");
            if (kept) await Assert.That(await Type(owner + "." + field)).StartsWith(applies ? "number" : "text");
        }
    }

    // ── 12ac (119): a closed type is walked into for what its conditions ask inside a field ──

    // `closed`, a type with `additionalProperties: false` whose condition asks about `b.m`, as the file, as a field's
    // type and as a list's row's: the file, the value sent, and where the closed one stands
    private async Task<(global::app.data.@this Result, string At)> Closed(string where, string word, string extra)
    {
        var asks = "{ \"properties\": { \"b\": { \"properties\": { \"m\": { \"const\": \"1\" } }, \"required\": [\"m\"] } }, \"required\": [\"b\"] }";
        var condition = word == "not" ? $"\"not\": {asks}" : $"\"if\": {asks}, \"then\": {{}}";
        var closed = "{ \"type\": \"object\", \"additionalProperties\": false, \"properties\": { \"b\": { \"type\": \"object\", "
            + $"\"properties\": {{ \"r\": {{ \"type\": \"integer\" }} }} }} }}, {condition} }}";
        var value = $"{{b: {{m: \"2\", r: 3}}{extra}}}";
        var (file, sent, at) = where switch
        {
            "a field" => ($"{{ \"type\": \"object\", \"properties\": {{ \"box\": {closed} }} }}", $"{{box: {value}}}", "form.box."),
            "a row" => ($"{{ \"type\": \"object\", \"properties\": {{ \"rows\": {{ \"type\": \"array\", \"items\": {closed} }} }} }}",
                $"{{rows: [{value}]}}", "form.rows[0]."),
            _ => (closed, value, "form."),
        };
        File("closed.schema.json", file);
        return (await Run(Make(sent, "closed.schema.json")), at);
    }

    [Test]
    [Arguments("the file", "not")]
    [Arguments("the file", "if")]
    [Arguments("a field", "not")]
    [Arguments("a field", "if")]
    [Arguments("a row", "not")]
    [Arguments("a row", "if")]
    public async Task S212ac_WhatIsAskedInsideAClosedTypesField_IsKept(string where, string word)
    {
        var (result, at) = await Closed(where, word, "");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Text(at + "b.m")).IsEqualTo("2");
    }

    [Test]
    [Arguments("the file")]
    [Arguments("a field")]
    [Arguments("a row")]
    public async Task S212ac_ANameOfTheClosedTypesOwn_ThatNothingSays_IsStillRefused(string where)
    {
        var (result, _) = await Closed(where, "not", ", zz: 1");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("zz");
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
