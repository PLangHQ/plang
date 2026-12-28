namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 3: a later write is checked, by the type of the field or row written; the rules about the whole
/// are checked only when the whole is made (decision 12).</summary>
public class SchemaWriteTests : SchemaRuleFixture
{
    private const string Person = "person.schema.json";
    private const string Cart = "cart.schema.json";
    private const string Profile = "profile.schema.json";

    public SchemaWriteTests()
    {
        File(Person, """
            { "type": "object",
              "properties": { "name": { "type": "string" }, "email": { "type": "string" }, "phone": { "type": "string" },
                              "age": { "type": "integer", "minimum": 18 } },
              "required": ["name", "email"] }
            """);
        File("line.schema.json", """
            { "type": "object", "properties": { "name": { "type": "string" }, "count": { "type": "integer", "minimum": 1 } },
              "required": ["count"] }
            """);
        File(Cart, """
            { "type": "object",
              "properties": { "items": { "type": "array", "items": { "$ref": "line.schema.json" } },
                              "tags": { "type": "array", "items": { "type": "string", "maxLength": 3 } } } }
            """);
        File(Profile, """
            { "type": "object",
              "properties": { "address": { "type": "object",
                  "properties": { "street": { "type": "string" }, "city": { "type": "string" },
                                  "country": { "type": "string", "default": "IS" } },
                  "required": ["street", "city"] } } }
            """);
    }

    private Task Jon() => Made("{name: \"Jon\", email: \"jon@example.com\", phone: \"555\", age: 20}", Person);

    private Task Order() => Made("{items: [{name: \"a\", count: 2}, {name: \"b\", count: 1}], tags: [\"x\"]}", Cart);

    private const string Recovery = "; on.error(Recovery=[variable.set(Name=%key%, Value=%!error.Key%), "
        + "variable.set(Name=%message%, Value=%!error.message%), variable.set(Name=%shown%, Value=\"%!error%\"), "
        + "variable.set(Name=%problems%, Value=%!error.validation.list%)])";

    /// <summary>The write is refused: one ValidationError with that problem, showing nothing of <paramref name="sent"/>.</summary>
    private async Task WriteRefused(string step, string field, string rule, params string[] sent)
    {
        var result = await Run(step + Recovery);

        await Assert.That(await Text("key")).IsEqualTo("ValidationError").Because($"{Why(result)} / {await Text("message")}");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await HasProblem(field, rule);
        foreach (var text in sent)
        {
            await Assert.That(await Text("message")).DoesNotContain(text);
            await Assert.That(await Text("shown")).DoesNotContain(text);
            foreach (var problem in await Problems())
                await Assert.That(problem.Message).DoesNotContain(text);
        }
    }

    // ── 1: a field's own type and rules ──

    [Test]
    [Arguments("12", "minimum")]
    [Arguments("\"abc\"", "type")]
    public async Task S301_AWrongWrite_IsTheError_AndTheFormIsAsItWas(string value, string rule)
    {
        await Jon();

        await WriteRefused($"variable.set(Name=%form.age%, Value={value})", "age", rule);

        await Assert.That(await Text("form.age")).IsEqualTo("20");
        await Assert.That(await Text("form.name")).IsEqualTo("Jon");
    }

    [Test]
    public async Task S301_ATextThatIsANumber_IsMadeOne()
    {
        await Jon();

        await Succeeds("variable.set(Name=%form.age%, Value=\"42\")");

        await Assert.That(await Text("form.age")).IsEqualTo("42");
        await Assert.That(await Type("form.age")).StartsWith("number");
        await Assert.That(await Type("form")).IsEqualTo("person");
    }

    // ── 2 ──

    [Test]
    public async Task S302_AFieldTheSchemaDoesntHave_Stops()
    {
        await Jon();

        await Stops(["variable.set(Name=%form.phnoe%, Value=\"x\")"], "phnoe");

        await Assert.That(await Text("form.count")).IsEqualTo("4");
    }

    [Test] // a level in: plang keeps a member a value has no place for beside the variable at the root only
    public async Task S302_AFieldTheAddressDoesntHave_Stops()
    {
        await Made("{address: {street: \"Main\", city: \"Vik\"}}", Profile);

        await Stops(["variable.set(Name=%form.address.phnoe%, Value=\"x\")"], "phnoe");

        await Assert.That(await Text("form.address.count")).IsEqualTo("3");
    }

    [Test] // a level in: the field's own type and its own `required`
    [Arguments("variable.set(Name=%form.address.street%, Value={x: \"y\"})", "address.street", "type")]
    [Arguments("variable.set(Name=%form.address.city%, Value=null)", "address.city", "required")]
    public async Task S301_AWrongWriteALevelIn_IsTheError_AndTheFormIsAsItWas(string step, string field, string rule)
    {
        await Made("{address: {street: \"Main\", city: \"Vik\"}}", Profile);

        await WriteRefused(step, field, rule);

        await Assert.That(await Text("form.address.street")).IsEqualTo("Main");
        await Assert.That(await Text("form.address.city")).IsEqualTo("Vik");
    }

    // ── 6a (97): what is added to a plain `list of number` is checked, the rows there are not looked at ──

    private Task Two() => Succeeds("variable.set(Name=%n%, Value=[1, 2], Type={name: \"list\", kind: \"number\"})");

    [Test]
    [Arguments("3", "3")]
    [Arguments("\"4\"", "4")]
    public async Task S306a_ANumberAddedToAListOfNumber_IsInAsANumber(string value, string held)
    {
        await Two();

        await Succeeds($"list.add(ListName=%n%, Value={value})");

        await Assert.That(await Text("n[2]")).IsEqualTo(held);
        await Assert.That(await Type("n[2]")).StartsWith("number");
        await Assert.That(await Type("n")).IsEqualTo("list<number>");
    }

    [Test]
    [Arguments("\"x\"")]
    [Arguments("[5, \"x\"]")]
    public async Task S306a_WhatIsNoNumber_Stops_AndNothingIsAdded(string value)
    {
        await Two();

        await Stops([$"list.add(ListName=%n%, Value={value})"], "number");

        await Assert.That(await Text("n.count")).IsEqualTo("2");
    }

    [Test]
    public async Task S306a_ARowsRefusal_NamesTheRow()
    {
        await Two();

        await Stops(["list.add(ListName=%n%, Value=[5, \"x\"])"], "[3]");
    }

    [Test] // 45: a list of number joins whole, unwalked
    public async Task S306a_AListOfNumberWithAWrongRow_JoinsUnread_AndTheRowSaysSoWhenRead()
    {
        await Two();
        await Succeeds("variable.set(Name=%m%, Value=[\"x\"], Type={name: \"list\", kind: \"number\"})",
            "list.add(ListName=%n%, Value=%m%)");

        await Assert.That(await Text("n.count")).IsEqualTo("3");
        await Stops(["output.write(Data=%n[2]%)"], "number");
    }

    // ── 8c, 8d (97): a write is asked by what the file says, never by which parts applied ──

    [Test]
    [Arguments("")]
    [Arguments(", \"state\": { \"type\": \"string\" }")]
    public async Task S308c_AUsFormBecomesACanadianOne_ByTwoWrites(string own)
    {
        static string When(string country, string one, string other) => $$"""
            { "if": { "properties": { "country": { "const": "{{country}}" } }, "required": ["country"] },
              "then": { "properties": { "state": { "type": "string", "enum": ["{{one}}", "{{other}}"] } } } }
            """;
        File("address.schema.json", $$"""
            { "type": "object", "properties": { "country": { "type": "string" }{{own}} },
              "allOf": [ {{When("US", "NY", "WA")}}, {{When("CA", "ON", "BC")}} ] }
            """);
        await Made("{country: \"US\", state: \"NY\"}", "address.schema.json");

        await Succeeds("variable.set(Name=%form.country%, Value=\"CA\")", "variable.set(Name=%form.state%, Value=\"ON\")",
            "variable.set(Name=%form%, Value=%form%, Type=\"address.schema.json\")");

        await Assert.That(await Text("form.state")).IsEqualTo("ON");
    }

    [Test] // `state` named by the file itself, and only by the `then`
    [Arguments("""
        "properties": { "country": { "type": "string" }, "state": { "type": "string" } },
        "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
        "then": { "required": ["state"] }
        """)]
    [Arguments("""
        "properties": { "country": { "type": "string" } },
        "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
        "then": { "properties": { "state": { "type": "string" } }, "required": ["state"] }
        """)]
    public async Task S308d_AFieldAThenRequired_IsEmptied_OnceTheThenNoLongerApplies(string words)
    {
        File("place.schema.json", "{ \"type\": \"object\", " + words + " }");
        await Made("{country: \"US\", state: \"NY\"}", "place.schema.json");
        // the `then` applies in the US
        await Stops(Make("{country: \"US\"}", "place.schema.json"), "state");

        await Succeeds("variable.set(Name=%form.country%, Value=\"IS\")", "variable.set(Name=%form.state%, Value=null)",
            "variable.set(Name=%form%, Value=%form%, Type=\"place.schema.json\")");

        // there and empty, whether the file names it itself or only its `then` does
        await ReadsEmpty("form.state");
    }

    [Test]
    public async Task S308d_AnObjectOfAnotherPart_TakesThePlace_AndIsWrittenInto()
    {
        static string When(string country, string field) => $$"""
            { "if": { "properties": { "country": { "const": "{{country}}" } }, "required": ["country"] },
              "then": { "properties": { "x": { "type": "object", "properties": { "{{field}}": { "type": "string" } } } } } }
            """;
        File("place.schema.json", $$"""
            { "type": "object", "properties": { "country": { "type": "string" } },
              "allOf": [ {{When("US", "a")}}, {{When("CA", "b")}} ] }
            """);
        await Made("{country: \"US\", x: {a: \"1\"}}", "place.schema.json");

        await Succeeds("variable.set(Name=%form.country%, Value=\"CA\")", "variable.set(Name=%form.x%, Value={b: \"2\"})",
            "variable.set(Name=%form.x.b%, Value=\"3\")");

        await Assert.That(await Text("form.x.b")).IsEqualTo("3");
        await Assert.That(await Type("form")).IsEqualTo("place");
        // CA's `then` applies: only it says `b` is a text
        await Stops(Make("{country: \"CA\", x: {b: {}}}", "place.schema.json"), "b");
    }

    // ── 8e: two of an `anyOf` have the field and what is written fits both ──

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task S308e_AWriteThatFitsTwoOptions_IsTheOneThatAppliesWithIt(bool isTurned)
    {
        const string a = """{ "type": "object", "required": ["kind"], "properties": { "kind": { "const": "a" }, "x": { "type": "number" } } }""";
        const string b = """{ "type": "object", "required": ["kind"], "properties": { "kind": { "const": "b" }, "x": { "type": "string" } } }""";
        File("either.schema.json", $"{{ \"type\": \"object\", \"anyOf\": [ {(isTurned ? b : a)}, {(isTurned ? a : b)} ] }}");
        await Made("{kind: \"a\", x: \"1\"}", "either.schema.json");
        // the option applies: the text is the number `a` says
        await Assert.That(await Type("form.x")).StartsWith("number");

        await Succeeds("variable.set(Name=%form.kind%, Value=\"b\")", "variable.set(Name=%form.x%, Value=\"5\")",
            "variable.set(Name=%form%, Value=%form%, Type=\"either.schema.json\")");

        await Assert.That(await Text("form.x")).IsEqualTo("5");
        await Assert.That(await Type("form.x")).IsEqualTo("text");
    }

    // ── 8f, 8g, 8i (103): a write never quietly loses what the file, or a part of it, names ──

    // `address` is the file's own with `street`; a part for "US" gives it `state` too, and a row of `items` a `note`
    private void More(string part)
    {
        const string us = """
            "properties": { "country": { "const": "US" },
              "address": { "type": "object", "properties": { "state": { "type": "string", "enum": ["CA", "NY"] } } },
              "items": { "type": "array", "items": { "type": "object", "properties": { "note": { "type": "string" } } } } }
            """;
        var says = part == "if"
            ? "\"if\": { \"properties\": { \"country\": { \"const\": \"US\" } }, \"required\": [\"country\"] }, \"then\": { " + us + " }"
            : "\"anyOf\": [ { \"required\": [\"country\"], " + us + " }, { \"properties\": { \"country\": { \"const\": \"IS\" } } } ]";
        File("more.schema.json", $$"""
            { "type": "object", "properties": { "country": { "type": "string" },
                "address": { "type": "object", "properties": { "street": { "type": "string" } } },
                "items": { "type": "array", "items": { "type": "object", "properties": { "no": { "type": "integer" } } } } },
              {{says}} }
            """);
    }

    private const string Again = "variable.set(Name=%form%, Value=%form%, Type=\"more.schema.json\")";

    [Test]
    [Arguments("if")]
    [Arguments("anyOf")]
    public async Task S308f_AWholeAddressWritten_KeepsWhatThePartGivesIt(string part)
    {
        More(part);
        await Made("{country: \"US\", address: {street: \"a\", state: \"CA\"}}", "more.schema.json");

        await Succeeds("variable.set(Name=%form.address%, Value={street: \"b\", state: \"NY\"})", Again);

        await Assert.That(await Text("form.address.street")).IsEqualTo("b");
        await Assert.That(await Text("form.address.state")).IsEqualTo("NY");
    }

    [Test] // the write comes before the field that makes the part apply
    [Arguments("if")]
    [Arguments("anyOf")]
    public async Task S308f_WrittenBeforeThePartApplies_IsKept(string part)
    {
        More(part);
        await Made("{country: \"IS\", address: {street: \"a\"}}", "more.schema.json");

        await Succeeds("variable.set(Name=%form.address%, Value={street: \"b\", state: \"NY\"})",
            "variable.set(Name=%form.country%, Value=\"US\")", Again);

        await Assert.That(await Text("form.address.state")).IsEqualTo("NY");
    }

    [Test]
    public async Task S308f_WrittenFromAVariable_IsKept()
    {
        More("if");
        await Made("{country: \"US\", address: {street: \"a\", state: \"CA\"}}", "more.schema.json");

        await Succeeds("variable.set(Name=%address%, Value={street: \"b\", state: \"NY\"})",
            "variable.set(Name=%form.address%, Value=%address%)", Again);

        await Assert.That(await Text("form.address.state")).IsEqualTo("NY");
    }

    [Test]
    [Arguments("if")]
    [Arguments("anyOf")]
    public async Task S308f_AWholeListWritten_KeepsWhatThePartSaysOfItsRows(string part)
    {
        More(part);
        await Made("{country: \"US\", items: [{no: 1, note: \"v\"}]}", "more.schema.json");

        await Succeeds("variable.set(Name=%form.items%, Value=[{no: 4, note: \"w\"}])", Again);

        await Assert.That(await Text("form.items[0].no")).IsEqualTo("4");
        await Assert.That(await Text("form.items[0].note")).IsEqualTo("w");
    }

    [Test]
    public async Task S308i_AValueThePartRefuses_IsRefusedAtItsField_AndTheFormIsAsItWas()
    {
        More("if");
        await Made("{country: \"US\", address: {street: \"a\", state: \"CA\"}}", "more.schema.json");

        await WriteRefused("variable.set(Name=%form.address%, Value={street: \"b\", state: \"ZZ\"})", "address.state", "enum");

        await Assert.That(await Text("form.address.street")).IsEqualTo("a");
        await Assert.That(await Text("form.address.state")).IsEqualTo("CA");
    }

    // two parts say `x`, one with `a` and one with `b`
    private void Halves()
    {
        static string When(string key, string field) => $$"""
            { "if": { "properties": { "{{key}}": { "const": "1" } }, "required": ["{{key}}"] },
              "then": { "properties": { "x": { "type": "object", "properties": { "{{field}}": { "type": "string" } } } } } }
            """;
        File("halves.schema.json", $$"""
            { "type": "object", "properties": { "k": { "type": "string" }, "m": { "type": "string" } },
              "allOf": [ {{When("k", "a")}}, {{When("m", "b")}} ] }
            """);
    }

    [Test]
    public async Task S308g_WhenBothPartsApply_BothFieldsAreKept()
    {
        Halves();
        await Made("{k: \"1\", m: \"1\", x: {a: \"A\", b: \"B\"}}", "halves.schema.json");

        await Succeeds("variable.set(Name=%form.x%, Value={a: \"C\", b: \"D\"})");

        await Assert.That(await Text("form.x.a")).IsEqualTo("C");
        await Assert.That(await Text("form.x.b")).IsEqualTo("D");
    }

    [Test] // no one answer keeps both: refused, naming the one that would be lost
    public async Task S308g_WhenNeitherAppliesYet_ItIsRefused_NamingWhatWouldBeLost()
    {
        Halves();
        await Made("{k: \"0\", m: \"0\"}", "halves.schema.json");

        var result = await Run("variable.set(Name=%form.x%, Value={a: \"C\", b: \"D\"})");

        await Assert.That(result.Success).IsFalse().Because("`b` would be lost");
        await Assert.That(result.Error!.Key).IsEqualTo("ValidationError").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("x.b");
        await Assert.That(await Text("form.count")).IsEqualTo("2");
    }

    // ── 8k (106): what no part takes is refused; a name nothing says is left out ──

    [Test]
    [Arguments("if")]
    [Arguments("anyOf")]
    public async Task S308k_AValueNoPartTakes_IsRefusedAtItsField_AndTheFormIsAsItWas(string part)
    {
        More(part);
        await Made("{country: \"IS\", address: {street: \"a\"}}", "more.schema.json");

        var result = await Run("variable.set(Name=%form.address%, Value={street: \"b\", state: \"New York\"})");

        await Assert.That(result.Success).IsFalse().Because("`state` would be lost, and the part that says it refuses it");
        await Assert.That(result.Error!.Key).IsEqualTo("ValidationError").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("address.state");
        await Assert.That(await Text("form.address.street")).IsEqualTo("a");
    }

    [Test]
    [Arguments("if")]
    [Arguments("anyOf")]
    public async Task S308k_ANameNothingSays_IsLeftOut_AndTheWriteGoesOn(string part)
    {
        More(part);
        await Made("{country: \"IS\", address: {street: \"a\"}}", "more.schema.json");

        await Succeeds("variable.set(Name=%form.address%, Value={street: \"b\", nope: \"x\"})");

        await Assert.That(await Text("form.address.street")).IsEqualTo("b");
        await Assert.That(await Text("form.address.count")).IsEqualTo("1");
    }

    // ── 8l (107): a field is found whatever its letters' case, so a write loses none by it ──

    private const string OtherLetters = "variable.set(Name=%form.address%, Value={Street: \"b\", State: \"NY\"})";

    [Test]
    [Arguments("if")]
    [Arguments("anyOf")]
    public async Task S308l_OtherLetters_WhileThePartApplies_IsKept(string part)
    {
        More(part);
        await Made("{country: \"US\", address: {street: \"a\", state: \"CA\"}}", "more.schema.json");

        await Succeeds(OtherLetters, Again);

        await Assert.That(await Text("form.address.street")).IsEqualTo("b");
        await Assert.That(await Text("form.address.state")).IsEqualTo("NY");
    }

    [Test]
    [Arguments("if")]
    [Arguments("anyOf")]
    public async Task S308l_OtherLetters_BeforeThePartApplies_IsKept(string part)
    {
        More(part);
        await Made("{country: \"IS\", address: {street: \"a\"}}", "more.schema.json");

        await Succeeds(OtherLetters, "variable.set(Name=%form.country%, Value=\"US\")", Again);

        await Assert.That(await Text("form.address.street")).IsEqualTo("b");
        await Assert.That(await Text("form.address.state")).IsEqualTo("NY");
    }

    [Test]
    [Arguments("if")]
    [Arguments("anyOf")]
    public async Task S308l_OtherLetters_AValueNoPartTakes_IsRefused(string part)
    {
        More(part);
        await Made("{country: \"IS\", address: {street: \"a\"}}", "more.schema.json");

        var result = await Run("variable.set(Name=%form.address%, Value={Street: \"b\", State: \"New York\"})");

        await Assert.That(result.Success).IsFalse().Because("`State` would be lost, and the part that says it refuses it");
        await Assert.That(result.Error!.Key).IsEqualTo("ValidationError").Because(result.Error.Message);
        // named as it was sent or as the file writes it
        await Assert.That(result.Error.Message.ToLowerInvariant()).Contains("address.state");
        await Assert.That(await Text("form.address.street")).IsEqualTo("a");
    }

    // ── 8q: the field another's `if` depends on can be changed first: only the file alone takes it then ──

    [Test]
    public async Task S308q_TheFieldAnIfHolds_IsChangedBeforeWhatMakesItApply()
    {
        File("held.schema.json", """
            { "type": "object", "properties": { "k": { "type": "string" }, "v": { "type": "string" } },
              "if": { "properties": { "v": { "const": "x" } }, "required": ["v"] },
              "then": { "properties": { "k": { "const": "a" } } } }
            """);
        await Made("{k: \"a\", v: \"x\"}", "held.schema.json");

        // the `then` applies while `v` is x
        await Stops(Make("{k: \"b\", v: \"x\"}", "held.schema.json"), "k");

        await Succeeds("variable.set(Name=%form.k%, Value=\"b\")", "variable.set(Name=%form.v%, Value=\"y\")",
            "variable.set(Name=%form%, Value=%form%, Type=\"held.schema.json\")");

        await Assert.That(await Text("form.k")).IsEqualTo("b");
    }

    // ── 8r: a name a part refuses is still named, so no other answer drops it ──

    [Test] // the part's field is of another type: what it made of the whole has no `state` at all
    public async Task S308r_ANameAPartCantRead_IsNotQuietlyDropped()
    {
        File("numbered.schema.json", """
            { "type": "object", "properties": { "country": { "type": "string" },
                "address": { "type": "object", "properties": { "street": { "type": "string" } } } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "properties": { "address": { "type": "object", "properties": { "state": { "type": "integer" } } } } } }
            """);
        await Made("{country: \"IS\", address: {street: \"a\"}}", "numbered.schema.json");

        var result = await Run("variable.set(Name=%form.address%, Value={street: \"b\", state: \"abc\"})");

        await Assert.That(result.Success).IsFalse().Because("`state` would be lost, and the part that says it refuses it");
        await Assert.That(result.Error!.Message).Contains("address.state");
        await Assert.That(await Text("form.address.street")).IsEqualTo("a");
    }

    // ── 8s (118): a name no part has is left out, also when a part that doesn't apply closes the field ──

    [Test]
    public async Task S308s_ANameNoPartHas_IsLeftOut_ThoughAPartThatDoesntApplyClosesTheField()
    {
        File("closed.schema.json", """
            { "type": "object", "properties": { "k": { "type": "string" },
                "a": { "type": "object", "properties": { "q": { "type": "string" } } } },
              "if": { "properties": { "k": { "const": "1" } }, "required": ["k"] },
              "then": { "properties": { "a": { "type": "object", "properties": { "q": { "type": "string" } }, "additionalProperties": false } } } }
            """);
        await Made("{k: \"2\", a: {q: \"x\"}}", "closed.schema.json");

        await Succeeds("variable.set(Name=%form.a%, Value={q: \"y\", p: \"z\"})",
            "variable.exists(Name=%form.a.p%); variable.set(Name=%has%, Value=%!data%)");

        await Assert.That(await Text("form.a.q")).IsEqualTo("y");
        await Assert.That(await Text("has")).IsEqualTo("false");
    }

    // ── 8t (118, 121): a rule of the form is about the whole and waits for it; one of the field's own schema refuses the write ──

    [Test]
    public async Task S308t_ALimitTheFormPutsOnAField_IsAskedOfTheWhole_NotOfTheWrite()
    {
        File("limit.schema.json", """
            { "type": "object", "properties": { "a": { "type": "object",
                "properties": { "n": { "type": "number" }, "q": { "type": "number" } } } },
              "if": { "properties": { "a": { "properties": { "n": { "const": 9 } }, "required": ["n"] } }, "required": ["a"] },
              "then": { "properties": { "a": { "type": "object", "properties": { "q": { "type": "number", "maximum": 10 } } } } } }
            """);
        await Made("{a: {n: 1, q: 1}}", "limit.schema.json");

        await Succeeds("variable.set(Name=%form.a%, Value={n: 9, q: 50})");
        await Assert.That(await Text("form.a.q")).IsEqualTo("50");

        await WriteRefused("variable.set(Name=%form%, Value=%form%, Type=\"limit.schema.json\")", "a.q", "maximum");
    }

    [Test]
    public async Task S308t_TheSameLimitInTheFieldsOwnSchema_RefusesTheWrite()
    {
        File("own.schema.json", """
            { "type": "object", "properties": { "a": { "type": "object",
                "properties": { "n": { "type": "number" }, "q": { "type": "number" } },
                "if": { "properties": { "n": { "const": 9 } }, "required": ["n"] },
                "then": { "properties": { "q": { "type": "number", "maximum": 10 } } } } } }
            """);
        await Made("{a: {n: 1, q: 1}}", "own.schema.json");

        await WriteRefused("variable.set(Name=%form.a%, Value={n: 9, q: 50})", "a.q", "maximum");
        await Assert.That(await Text("form.a.q")).IsEqualTo("1");
    }

    [Test] // a `9` sent as text, with the `then` making something of the field
    public async Task S308t_ANumberSentAsText_AnIfAsksAbout_TheFieldIsMadeAsItsThenSays()
    {
        File("counted.schema.json", """
            { "type": "object", "properties": { "a": { "type": "object", "properties": { "n": { "type": "number" }, "q": {} } } },
              "if": { "properties": { "a": { "properties": { "n": { "const": 9 } }, "required": ["n"] } }, "required": ["a"] },
              "then": { "properties": { "a": { "type": "object", "properties": { "q": { "type": "number" } } } } } }
            """);
        await Made("{a: {q: \"x\"}}", "counted.schema.json");

        await Succeeds("variable.set(Name=%form.a%, Value={n: \"9\", q: \"50\"})");

        await Assert.That(await Type("form.a.q")).StartsWith("number");
    }

    // ── 8m (112): where only a part that doesn't apply says a field, a write keeps it as `as` does: as sent ──

    private const string Details = "\"details\": { \"type\": \"object\", \"properties\": { \"number\": { \"type\": \"string\" } } }";
    private const string ByThen = "\"if\": { \"properties\": { \"kind\": { \"const\": \"card\" } }, \"required\": [\"kind\"] }, "
        + "\"then\": { \"properties\": { " + Details + " } }";
    private const string ByOption = "\"anyOf\": [ { \"required\": [\"kind\"], \"properties\": { \"kind\": { \"const\": \"card\" }, "
        + Details + " } }, {} ]";

    private async Task Cash(string words)
    {
        File("cash.schema.json", "{ \"type\": \"object\", " + words + " }");
        await Made("{kind: \"cash\"}", "cash.schema.json");
    }

    [Test]
    [Arguments(ByThen)]
    [Arguments(ByOption)]
    public async Task S308m_DetailsNoPartLimits_AreKeptAsSent(string words)
    {
        await Cash(words);

        await Succeeds("variable.set(Name=%form.details%, Value={note: \"keep me\"})");

        await Assert.That(await Text("form.details.note")).IsEqualTo("keep me");
    }

    [Test]
    [Arguments(ByThen)]
    [Arguments(ByOption)]
    public async Task S308m_ANumberThePartCallsAText_IsKeptAsSent(string words)
    {
        await Cash(words);

        await Succeeds("variable.set(Name=%form.details%, Value={number: 7, note: \"keep me\"})");

        await Assert.That(await Text("form.details.note")).IsEqualTo("keep me");
        await Assert.That(await Text("form.details.number")).IsEqualTo("7");
        await Assert.That(await Type("form.details.number")).StartsWith("number");
    }

    [Test]
    [Arguments(ByThen)]
    [Arguments(ByOption)]
    public async Task S308m_ATextWhereThePartSaysAnObject_IsKept(string words)
    {
        await Cash(words);

        await Succeeds("variable.set(Name=%form.details%, Value=\"cash\")");

        await Assert.That(await Text("form.details")).IsEqualTo("cash");
    }

    // ── 8n (112): a write that loses nothing costs close to what it does when only the file says the rows, in bytes ──

    // two byte counts, one after the other in a process where nothing else runs
    private static readonly Together ByteCounts = new(typeof(SchemaWriteTests), null,
        nameof(Alone_BytesOfAListWritten), nameof(Alone_BytesOfAWrite));

    [Test]
    public async Task S308n_AListWrittenWhereAPartSaysMore_CostsCloseToWhereTheFileSaysIt()
        => await ByteCounts.Passed(nameof(Alone_BytesOfAListWritten));

    [Test, Explicit] // measured: nothing else may run in its process
    public async Task Alone_BytesOfAListWritten()
    {
        const int count = 1000;
        File("flat.schema.json", """
            { "type": "object", "properties": { "country": { "type": "string" },
                "items": { "type": "array", "items": { "type": "object",
                  "properties": { "no": { "type": "integer" }, "note": { "type": "string" } } } } } }
            """);
        More("if");
        var big = "[" + string.Join(",", Enumerable.Range(0, count).Select(i => $"{{\"no\":{i},\"note\":\"w\"}}")) + "]";
        await Ctx.Variable.Set("rows", Ctx.Json.Parse(System.Text.Json.JsonDocument.Parse(big).RootElement.Clone()));
        await Succeeds("variable.set(Name=%flat%, Value={country: \"US\"}, Type=\"flat.schema.json\")",
            "variable.set(Name=%part%, Value={country: \"US\"}, Type=\"more.schema.json\")");

        var file = await BytesOfARun("variable.set(Name=%flat.items%, Value=%rows%)", count);
        var part = await BytesOfARun("variable.set(Name=%part.items%, Value=%rows%)", count);

        Console.Out.WriteLine($"8n: {file} bytes a row where the file says it, {part} where a part does");
        await Assert.That(await Text("part.items[999].note")).IsEqualTo("w");
        // three times as much today
        await Assert.That(part).IsLessThan(file * 2);
    }

    private int _runs;

    private async Task<long> BytesOfARun(string step, int rows)
    {
        var goal = await Goal($"Listed{_runs++}", step);
        for (var i = 0; i < 3; i++) await (await goal.Start(Ctx)).IsSuccess();
        var before = System.GC.GetTotalAllocatedBytes(precise: true);
        for (var i = 0; i < 10; i++) await goal.Start(Ctx);
        return (System.GC.GetTotalAllocatedBytes(precise: true) - before) / 10 / rows;
    }

    // ── 8h (12, 103): two fields that depend on each other both ways can still be set, one and then the other ──

    [Test]
    public async Task S308h_TwoThatDependOnEachOtherBothWays_AreSetOneAndThenTheOther()
    {
        static string Goes(string field, string value, string then, string with) => $$"""
            { "if": { "properties": { "{{field}}": { "const": "{{value}}" } }, "required": ["{{field}}"] },
              "then": { "properties": { "{{then}}": { "const": "{{with}}" } } } }
            """;
        File("pair.schema.json", $$"""
            { "type": "object", "properties": { "k": { "type": "string" }, "v": { "type": "string" } },
              "allOf": [ {{Goes("k", "a", "v", "x")}}, {{Goes("v", "x", "k", "a")}},
                         {{Goes("k", "b", "v", "y")}}, {{Goes("v", "y", "k", "b")}} ] }
            """);
        await Made("{k: \"a\", v: \"x\"}", "pair.schema.json");

        // the `then`s apply
        await Stops(Make("{k: \"a\", v: \"y\"}", "pair.schema.json"), "v");

        await Succeeds("variable.set(Name=%form.k%, Value=\"b\")", "variable.set(Name=%form.v%, Value=\"y\")",
            "variable.set(Name=%form%, Value=%form%, Type=\"pair.schema.json\")");

        await Assert.That(await Text("form.k")).IsEqualTo("b");
        await Assert.That(await Text("form.v")).IsEqualTo("y");
    }

    // ── 8j (97, 103): a number written to a `list of number` costs what it does in a plain list, in bytes ──

    [Test]
    public async Task S308j_ANumberWrittenToAListOfNumber_CostsWhatItDoesInAPlainList()
        => await ByteCounts.Passed(nameof(Alone_BytesOfAWrite));

    [Test, Explicit] // measured: nothing else may run in its process
    public async Task Alone_BytesOfAWrite()
    {
        await Succeeds("variable.set(Name=%n%, Value=[1, 2, 3], Type={name: \"list\", kind: \"number\"})",
            "variable.set(Name=%p%, Value=[1, 2, 3])", "variable.set(Name=%five%, Value=5)");
        // a number that has been read (120): the step's own `5` is read by a list of number at the write and by a plain
        // list at its first use, and that reading isn't what is measured
        await Assert.That(await Text("five")).IsEqualTo("5");

        var set = await Bytes("variable.set(Name=%p[0]%, Value=%five%)", "variable.set(Name=%n[0]%, Value=%five%)");
        var add = await Bytes("list.add(ListName=%p%, Value=%five%)", "list.add(ListName=%n%, Value=%five%)");

        Console.Out.WriteLine($"8j: set {set.plain} plain, {set.typed} typed; add {add.plain} plain, {add.typed} typed");
        await Assert.That(await Type("n")).IsEqualTo("list<number>");
        // a checked write costs thousands of bytes more today; one that looks at a number that is one already, none
        await Assert.That(set.typed - set.plain).IsLessThan(1000);
        await Assert.That(add.typed - add.plain).IsLessThan(1000);
    }

    private const int Writes = 2000;

    // the bytes each of the two steps allocates, run the same number of times after warming up
    private async Task<(long plain, long typed)> Bytes(string plain, string typed)
    {
        var goals = new[] { await Goal("Plain", plain), await Goal("Typed", typed) };
        foreach (var goal in goals)
            for (var i = 0; i < 200; i++) await (await goal.Start(Ctx)).IsSuccess();
        var bytes = new long[2];
        for (var at = 0; at < 2; at++)
        {
            var before = System.GC.GetTotalAllocatedBytes(precise: true);
            for (var i = 0; i < Writes; i++) await goals[at].Start(Ctx);
            bytes[at] = (System.GC.GetTotalAllocatedBytes(precise: true) - before) / Writes;
        }
        return (bytes[0], bytes[1]);
    }

    // ── 3: emptying ──

    [Test]
    public async Task S303_ARequiredFieldCantBeEmptied()
    {
        await Jon();

        await WriteRefused("variable.set(Name=%form.email%, Value=null)", "email", "required");

        await Assert.That(await Text("form.email")).IsEqualTo("jon@example.com");
    }

    [Test]
    public async Task S303_AnotherEmptied_IsNotSent()
    {
        await Jon();

        await Succeeds("variable.set(Name=%form.phone%, Value=null)",
            "variable.exists(Name=%form.phone%); variable.set(Name=%there%, Value=%!data%)");

        await Assert.That(await Text("there")).IsEqualTo("false");
        await ReadsEmpty("form.phone");
        await Assert.That(await Text("form.count")).IsEqualTo("3");
    }

    // ── 4: a write into what isn't there yet ──

    [Test]
    public async Task S304_AWriteIntoAnAddressNotSent_MakesIt_AndAsksForNothingElse()
    {
        await Made("{}", Profile);

        await Succeeds("variable.set(Name=%form.address.street%, Value=\"Main\")");

        await Assert.That(await Text("form.address.street")).IsEqualTo("Main");
        await ReadsEmpty("form.address.city");
        // the address is made as if it was sent empty: its default is filled (95)
        await Assert.That(await Text("form.address.country")).IsEqualTo("IS");
        await Assert.That(await Text("form.address.count")).IsEqualTo("2");
    }

    [Test] // mine
    public async Task Mine_ARefusedWriteIntoAnAddressNotSent_MakesNone()
    {
        await Made("{}", Profile);

        await WriteRefused("variable.set(Name=%form.address.street%, Value={x: \"sent-7731\"})", "address.street", "type",
            "sent-7731");

        await Assert.That(await Text("form.count")).IsEqualTo("0");
    }

    // ── 5: rows ──

    [Test]
    public async Task S305_ARightRow_IsMade()
    {
        await Order();

        await Succeeds("variable.set(Name=%line%, Value={name: \"c\", count: \"3\"})",
            "list.add(ListName=%form.items%, Value=%line%)");

        await Assert.That(await Text("form.items.count")).IsEqualTo("3");
        await Assert.That(await Type("form.items[2].count")).StartsWith("number");
        await Assert.That(await Type("form.items")).IsEqualTo("list<line>");
    }

    [Test]
    [Arguments("{name: \"c\", count: 0}", "items[2].count", "minimum")]
    [Arguments("{name: \"c\"}", "items[2].count", "required")]
    public async Task S305_AWrongRow_IsTheError_NamingTheRow(string line, string field, string rule)
    {
        await Order();

        await WriteRefused($"list.add(ListName=%form.items%, Value={line})", field, rule);

        await Assert.That(await Text("form.items.count")).IsEqualTo("2");
    }

    [Test]
    public async Task S305_AWrongFieldOfARow_IsTheError_NamingTheRow()
    {
        await Order();

        await WriteRefused("variable.set(Name=%form.items[0].count%, Value=0)", "items[0].count", "minimum");

        await Assert.That(await Text("form.items[0].count")).IsEqualTo("2");
    }

    // ── 6: every other way to change a list or a dict ──

    [Test]
    [Arguments("list.add(ListName=%form.items%, Value={count: \"sent-7731\"}, At=0)")]
    [Arguments("list.set(ListName=%form.items%, Index=0, Value={count: \"sent-7731\"})")]
    public async Task S306_AWrongRow_PutInAPlace_IsRefused(string step)
    {
        await Order();

        await WriteRefused(step, "items[0].count", "type", "sent-7731");

        await Assert.That(await Text("form.items.count")).IsEqualTo("2");
        await Assert.That(await Text("form.items[0].name")).IsEqualTo("a");
    }

    [Test]
    [Arguments("list.add(ListName=%form.items%, Value={count: \"5\"}, At=0)", "3")]
    [Arguments("list.set(ListName=%form.items%, Index=0, Value={count: \"5\"})", "2")]
    public async Task S306_ARightRow_PutInAPlace_IsMade(string step, string count)
    {
        await Order();

        await Succeeds(step);

        await Assert.That(await Text("form.items.count")).IsEqualTo(count);
        await Assert.That(await Type("form.items[0].count")).StartsWith("number");
        await Assert.That(await Type("form.items")).IsEqualTo("list<line>");
    }

    [Test]
    [Arguments("list.reverse(ListName=%form.items%)")]
    [Arguments("list.remove(ListName=%form.items%, At=0)")]
    [Arguments("list.query(List=%form.items%, Query={order: \"count\"}); variable.set(Name=%form.items%, Value=%!data%)")]
    public async Task S306_TheTypeStays_ThroughAChange(string step)
    {
        await Order();

        await Succeeds(step);

        await Assert.That(await Type("form.items")).IsEqualTo("list<line>");
        await Assert.That(await Type("form")).IsEqualTo("cart");
        await Stops(["list.add(ListName=%form.items%, Value={count: 0})"], "count");
    }

    [Test]
    public async Task S306_ADictKeepsItsType_WhenAFieldIsRemoved()
    {
        await Jon();

        // a field is emptied by a set; `variable.remove` takes whole variables (95)
        await Succeeds("variable.set(Name=%form.phone%, Value=null)");

        await Assert.That(await Type("form")).IsEqualTo("person");
        await WriteRefused("variable.set(Name=%form.age%, Value=12)", "age", "minimum");
    }

    [Test] // mine: a list of plain values checks its new one, and makes it
    public async Task Mine_AListOfTexts_ChecksAndMakesWhatIsAdded()
    {
        await Order();
        await Succeeds("list.add(ListName=%form.tags%, Value=5)");
        await Assert.That(await Type("form.tags[1]")).IsEqualTo("text");

        await WriteRefused("list.add(ListName=%form.tags%, Value=\"sent-7731\")", "tags[2]", "maxLength", "sent-7731");
    }

    [Test] // mine: the list written whole
    public async Task Mine_AWholeListWritten_IsChecked()
    {
        await Order();

        await WriteRefused("variable.set(Name=%form.items%, Value=[{count: 1}, {count: 0}])", "items[1].count", "minimum");

        await Assert.That(await Text("form.items[0].name")).IsEqualTo("a");
    }

    // ── 7: the same value in another variable ──

    [Test]
    public async Task S307_AWriteThroughAnotherVariable_IsChecked_AndTheFormIsUntouched()
    {
        await Jon();
        await Succeeds("variable.set(Name=%y%, Value=%form%)");

        await WriteRefused("variable.set(Name=%y.age%, Value=12)", "age", "minimum");
        await Succeeds("variable.set(Name=%y.age%, Value=30)");

        await Assert.That(await Text("y.age")).IsEqualTo("30");
        await Assert.That(await Text("form.age")).IsEqualTo("20");
    }

    // ── 8, and decision 12: the rules about the whole aren't asked of a write ──

    [Test]
    public async Task S308_TwoFieldsThatDependOnEachOther_BothLand()
    {
        File("pay.schema.json", """
            { "type": "object", "properties": { "card": { "type": "string" }, "cvc": { "type": "string" } },
              "dependentRequired": { "card": ["cvc"], "cvc": ["card"] } }
            """);
        await Made("{}", "pay.schema.json");

        await Succeeds("variable.set(Name=%form.card%, Value=\"4111\")", "variable.set(Name=%form.cvc%, Value=\"123\")");

        await Assert.That(await Text("form.card")).IsEqualTo("4111");
        await Assert.That(await Text("form.cvc")).IsEqualTo("123");
    }

    // ── 8a, 8b (95): a field only a part of the file names may be written; which parts apply is asked of the whole ──

    private async Task Place(string country)
    {
        File("place.schema.json", """
            { "type": "object", "properties": { "country": { "type": "string" } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "properties": { "state": { "type": "string" } }, "required": ["state"] } }
            """);
        await Made($"{{country: \"{country}\"}}", "place.schema.json");
    }

    private const string Validate = "variable.set(Name=%form%, Value=%form%, Type=\"place.schema.json\")";

    [Test]
    public async Task S308a_AFieldOfThePartThatDoesntApplyYet_IsWritten_AndTheWholeThenFits()
    {
        await Place("IS");

        await Succeeds("variable.set(Name=%form.country%, Value=\"US\")", "variable.set(Name=%form.state%, Value=\"NY\")", Validate);

        await Assert.That(await Text("form.state")).IsEqualTo("NY");
    }

    [Test]
    public async Task S308a_ItsTypeIsAsked()
    {
        await Place("IS");

        await WriteRefused("variable.set(Name=%form.state%, Value={x: \"sent-7731\"})", "state", "type", "sent-7731");
    }

    [Test]
    public async Task S308a_ANameNoPartHas_Stops()
    {
        await Place("IS");

        await Stops(["variable.set(Name=%form.stat%, Value=\"NY\")"], "stat");
    }

    private void Payment()
        => File("order.schema.json", """
            { "type": "object", "properties": { "payment": { "anyOf": [ { "$ref": "#/$defs/card" }, { "$ref": "#/$defs/bank" } ] } },
              "$defs": {
                "card": { "type": "object", "required": ["number"], "properties": { "number": { "type": "string" } } },
                "bank": { "type": "object", "required": ["iban"], "properties": { "iban": { "type": "string" } } } } }
            """);

    [Test]
    public async Task S308b_AWriteIntoOneOfTwo_NotSent_MakesIt_AndItIsThatOne()
    {
        Payment();
        await Made("{}", "order.schema.json");

        await Succeeds("variable.set(Name=%form.payment.number%, Value=\"4111\")",
            "variable.set(Name=%form%, Value=%form%, Type=\"order.schema.json\")");

        await Is("form.payment", "card", true);
        await Is("form.payment", "bank", false);
    }

    [Test]
    public async Task S308b_OneThatIsACard_HasNoIban()
    {
        Payment();
        await Made("{payment: {number: \"4111\"}}", "order.schema.json");

        await Stops(["variable.set(Name=%form.payment.iban%, Value=\"IS00\")"], "iban");
    }

    [Test] // 10: what the writes don't ask, `as` the schema asks of the same value
    public async Task S310_TheSecondNeverSet_AsTheSchema_IsTheError()
    {
        File("pay.schema.json", """
            { "type": "object", "properties": { "card": { "type": "string" }, "cvc": { "type": "string" } },
              "dependentRequired": { "card": ["cvc"], "cvc": ["card"] } }
            """);
        await Made("{}", "pay.schema.json");
        await Succeeds("variable.set(Name=%form.card%, Value=\"4111\")");

        await WriteRefused("variable.set(Name=%form%, Value=%form%, Type=\"pay.schema.json\")", "cvc", "dependentRequired");

        await Assert.That(await Text("form.card")).IsEqualTo("4111");
    }

    [Test] // mine (12)
    public async Task Mine_AConditionIsNotAskedOfAWrite()
    {
        File("place.schema.json", """
            { "type": "object", "properties": { "country": { "type": "string" }, "state": { "type": "string" } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "required": ["state"] } }
            """);
        await Made("{country: \"IS\"}", "place.schema.json");
        // the condition is one the file holds a whole value to
        await Stops(Make("{country: \"US\"}", "place.schema.json"), "state");

        await Succeeds("variable.set(Name=%form.country%, Value=\"US\")");

        await Assert.That(await Text("form.country")).IsEqualTo("US");
    }

    [Test] // mine (12): nor the counts
    [Arguments("{v: [1]}", "list.add(ListName=%form.v%, Value=2); list.add(ListName=%form.v%, Value=3)", "3")]
    [Arguments("{v: [1, 2]}", "list.remove(ListName=%form.v%, At=0); list.remove(ListName=%form.v%, At=0)", "0")]
    public async Task Mine_ACountIsNotAskedOfAWrite(string value, string step, string count)
    {
        File("bag.schema.json", """
            { "type": "object", "properties": { "v": { "type": "array", "items": { "type": "integer" },
              "minItems": 1, "maxItems": 2 } } }
            """);
        await Made(value, "bag.schema.json");

        await Succeeds(step);

        await Assert.That(await Text("form.v.count")).IsEqualTo(count);
    }

    // ── 9: a refused write has changed nothing, and shows nothing of what was sent ──

    [Test]
    public async Task S309_ARefusedWrite_ChangesNeitherVariable()
    {
        await Jon();
        await Succeeds("variable.set(Name=%y%, Value=%form%)");

        await WriteRefused("variable.set(Name=%form.age%, Value=\"sent-7731\")", "age", "type", "sent-7731");

        await Assert.That(await Text("form.age")).IsEqualTo("20");
        await Assert.That(await Text("y.age")).IsEqualTo("20");
    }

    [Test]
    public async Task S309_ARefusedRow_ChangesNeitherList()
    {
        await Order();
        await Succeeds("variable.set(Name=%lines%, Value=%form.items%)");

        await WriteRefused("list.add(ListName=%lines%, Value={count: \"sent-7731\"})", "[2].count", "type", "sent-7731");

        await Assert.That(await Text("lines.count")).IsEqualTo("2");
        await Assert.That(await Text("form.items.count")).IsEqualTo("2");
    }

    // made up, and of a length nothing else in an error would have
    private const string Password = "Zq7xK-made-up-and-only-in-the-secret-4471";

    [Test]
    [Arguments("variable.set(Name=%form.name%, Value=%password%)", "name")]
    [Arguments("variable.set(Name=%form.age%, Value=%password%)", "age")]
    public async Task S309_ASecretWritten_IsAProblem_SayingItIsASecret(string step, string field)
    {
        await Jon();
        await Ctx.Variable.Set(new global::app.data.@this("password",
            new global::app.type.item.sensitive.@this(Password, App.type.list[typeof(global::app.type.item.sensitive.@this)]),
            context: Ctx));
        await Succeeds("variable.set(Name=%y%, Value=%form%)");

        await WriteRefused(step, field, "type", Password, "****");

        var problem = (await Problems()).Single(p => p.Field == field);
        await Assert.That(problem.Message).Contains("secret");
        await Assert.That(problem.Message).DoesNotContain(Password.Length.ToString());
        await Assert.That(await Text("form.name")).IsEqualTo("Jon");
        await Assert.That(await Text("form.age")).IsEqualTo("20");
        await Assert.That(await Text("y.name")).IsEqualTo("Jon");
    }

    // ── mine: the short form and `dict of` are schemas too ──

    [Test]
    public async Task Mine_AShortFormWrite_IsChecked()
    {
        await Made("{age: 1}", "{name: \"dict\", schema: {age: \"number\"}}");

        await WriteRefused("variable.set(Name=%form.age%, Value=\"sent-7731\")", "age", "type", "sent-7731");
        await Stops(["variable.set(Name=%form.nmae%, Value=1)"], "nmae");
    }

    // ── 8w (148): a file that is only an `anyOf`, and a write no option takes ──

    // `n` a whole number or `s` a text, each required; `beside` is a field of the file's own, `open` an option that says nothing
    private async Task Either(bool beside = false, bool open = false)
    {
        var own = beside ? """ "properties": { "z": { "type": "string" } }, """ : "";
        File("either.schema.json", "{ \"type\": \"object\", " + own + " \"anyOf\": [ "
            + """{ "properties": { "n": { "type": "integer" } }, "required": ["n"] }, """
            + """{ "properties": { "s": { "type": "string" } }, "required": ["s"] }"""
            + (open ? ", {}" : "") + " ] }");
        await Made("{n: 1}", "either.schema.json");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task S308w_AWriteNoOptionTakes_IsRefused_NamingTheField(bool beside)
    {
        await Either(beside);

        await Stops(["variable.set(Name=%form.n%, Value=\"x\")"], "n");
        await Assert.That(await Text("form.n")).IsEqualTo("1");

        await Succeeds("variable.set(Name=%form.n%, Value=\"7\")");
        await Assert.That(await Type("form.n")).StartsWith("number");
        await Assert.That(await Text("form.n")).IsEqualTo("7");

        await Succeeds("variable.set(Name=%form.s%, Value=\"a\")");
        await Assert.That(await Text("form.s")).IsEqualTo("a");
    }

    [Test]
    public async Task S308w_WithAnOptionThatSaysNothing_TheWriteIsTakenAsSent_AsAsDoes()
    {
        await Either(open: true);

        await Succeeds("variable.set(Name=%form.n%, Value=\"x\")");
        await Assert.That(await Text("form.n")).IsEqualTo("x");
        await Assert.That(await Type("form.n")).StartsWith("text");

        await Made("{n: \"x\"}", "either.schema.json");
        await Assert.That(await Type("form.n")).StartsWith("text");
    }

    // ── 8v (145): a write loses no field quietly; then 8u (125, 112): a part that lets any name through names none ──

    [Test]
    public async Task S308v_AWriteThatWouldLoseAField_IsRefused_NamingIt_AndOneThatLosesNone_IsTaken()
    {
        // a `then` with nothing in it applies for `k` "1", so what the `else` says of `a` and its `p` doesn't
        File("lose.schema.json", """
            { "type": "object",
              "properties": { "k": { "type": "string" }, "a": { "type": "object", "properties": { "p": { "type": "object" } } } },
              "if": { "properties": { "k": { "const": "1" } }, "required": ["k"] },
              "then": {},
              "else": { "properties": { "a": { "properties": { "r": { "type": "integer" },
                        "p": { "properties": { "p": { "type": "string" } } } } } } } }
            """);

        await Stops([.. Make("{k: \"1\"}", "lose.schema.json"), "variable.set(Name=%form.a%, Value={r: 7, p: {q: \"x\"}})"], "a.r");
        await ReadsEmpty("form.a");

        await Succeeds("variable.set(Name=%form.a%, Value={p: {q: \"x\"}})");
        await Assert.That(await Text("form.a.p.q")).IsEqualTo("x");
    }

    [Test]
    public async Task S308u_ANameOnlyTheOtherOptionWouldLetThrough_IsLeftOut_AsAsDoes()
    {
        File("open.schema.json", """
            { "type": "object", "properties": { "k": { "type": "string" }, "a": { "type": "object" } },
              "anyOf": [
                { "required": ["k"], "properties": { "k": { "const": "1" }, "a": { "type": "object", "properties": { "p": { "type": "object", "properties": { "q": { "type": "string" } } } } } } },
                { "required": ["k"], "properties": { "k": { "const": "2" }, "a": { "type": "object", "properties": { "p": { "type": "object" } } } } } ] }
            """);
        // `k` "1" fits the first option alone, so what that option refuses is refused: it is the one that applies
        await Stops(Make("{k: \"1\", a: {p: {q: {}}}}", "open.schema.json"), "a");
        // `as` of the whole: the first option applies, `r` is left out
        await Made("{k: \"1\", a: {p: {q: \"x\", r: \"y\"}}}", "open.schema.json");
        await Assert.That(await Text("form.a.p")).Contains("q: x").And.DoesNotContain("r:");

        await Succeeds("variable.set(Name=%form.a%, Value={p: {q: \"z\", r: \"y\"}})");

        await Assert.That(await Text("form.a.p.q")).IsEqualTo("z");
        await Assert.That(await Text("form.a.p")).Contains("q: z").And.DoesNotContain("r:");
    }

    [Test]
    public async Task Mine_ADictOfNumber_TakesAnyName_ButOnlyNumbers()
    {
        await Made("{apple: 1}", Numbers);

        await Succeeds("variable.set(Name=%form.pear%, Value=\"2\")");
        await Assert.That(await Type("form.pear")).StartsWith("number");

        await WriteRefused("variable.set(Name=%form.plum%, Value=\"sent-7731\")", "plum", "type", "sent-7731");
        await Assert.That(await Text("form.count")).IsEqualTo("2");
    }
}
