namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 2, rows 12i to 12r (96): which parts apply is settled first, and the value is then made once, by
/// the one schema of all that apply.</summary>
public class SchemaWholeTests : SchemaRuleFixture
{
    // ── 12i: a field that several parts say is all of theirs ──

    private const string Kind = "\"if\": { \"properties\": { \"k\": { \"const\": \"1\" } } }";

    /// <summary><c>x</c> is what <paramref name="one"/> says it is (an `anyOf` of one) and what <paramref name="other"/>
    /// says (a `then`); both apply.</summary>
    private void Two(string one, string other)
        => File(Rule, $$"""
            { "type": "object", "properties": { "k": { "type": "string" } },
              "anyOf": [ { "properties": { "x": {{one}} } } ],
              {{Kind}}, "then": { "properties": { "x": {{other}} } } }
            """);

    private static string Object(string fields) => "{ \"type\": \"object\", \"properties\": { " + fields + " } }";

    private const string A = "\"a\": { \"type\": \"string\" }";
    private const string B = "\"b\": { \"type\": \"string\" }";

    [Test]
    public async Task S212i_TwoPartsThatSayOneObject_BothFieldsAreThere()
    {
        Two(Object(A), Object(B));

        await Made("{k: \"1\", x: {a: \"A\", b: \"B\"}}", Rule);

        await Assert.That(await Text("form.x.a")).IsEqualTo("A");
        await Assert.That(await Text("form.x.b")).IsEqualTo("B");
    }

    [Test]
    public async Task S212i_AndEachRowOfAList()
    {
        static string Rows(string fields) => "{ \"type\": \"array\", \"items\": " + Object(fields) + " }";
        Two(Rows(A), Rows(B));

        await Made("{k: \"1\", x: [{a: \"A\", b: \"B\"}, {a: \"C\", b: \"D\"}]}", Rule);

        await Assert.That(await Text("form.x[0].a")).IsEqualTo("A");
        await Assert.That(await Text("form.x[0].b")).IsEqualTo("B");
        await Assert.That(await Text("form.x[1].a")).IsEqualTo("C");
        await Assert.That(await Text("form.x[1].b")).IsEqualTo("D");
    }

    [Test] // the date is said first, so a later text lying over it would show
    public async Task S212i_ADateInOne_AndATextInTheOther_IsADate()
    {
        Two(Object("\"a\": { \"type\": \"string\", \"format\": \"date\" }"), Object(A));

        await Made("{k: \"1\", x: {a: \"2026-01-01\"}}", Rule);

        await Assert.That(await Type("form.x.a")).IsEqualTo("date");
    }

    [Test]
    [Arguments("Ax", "minLength")]
    [Arguments("xyz", "pattern")]
    public async Task S212i_ARuleOfEachPart_IsAsked(string sent, string rule)
    {
        Two(Object("\"a\": { \"type\": \"string\", \"minLength\": 3 }"), Object("\"a\": { \"type\": \"string\", \"pattern\": \"^A\" }"));

        await Refused($"{{k: \"1\", x: {{a: \"{sent}\"}}}}", Rule);

        await HasProblem("x.a", rule);
    }

    // ── 12s (97): a default only a `then` has ──

    private const string Gives = "{ \"if\": { \"properties\": { \"k\": { \"const\": \"1\" } }, \"required\": [\"k\"] }, "
        + "\"then\": { \"properties\": { \"d\": { \"type\": \"string\", \"default\": \"x\" } } } }";
    private const string Asks = "{ \"if\": { \"properties\": { \"d\": {} }, \"required\": [\"d\"] }, "
        + "\"then\": { \"required\": [\"seen\"] } }";

    [Test]
    [Arguments(Gives, Asks)]
    [Arguments(Asks, Gives)]
    public async Task S212s_AThensDefault_IsFilled_AndAPartBesideItSeesNoSuchField(string first, string second)
    {
        File(Rule, $$"""
            { "type": "object", "properties": { "k": { "type": "string" }, "seen": { "type": "string" } },
              "allOf": [ {{first}}, {{second}} ] }
            """);

        await Made("{k: \"1\"}", Rule);

        await Assert.That(await Text("form.d")).IsEqualTo("x");
    }

    // ── 12t (103): what a value is doesn't hang on the rows around it ──

    // inner is `a` or `b`, the first that fits, and by `kind` asks `a` or `b` too; a row inner refuses is `open`
    private void Rows() => File(Rule, """
        { "type": "object", "properties": { "rows": { "type": "array", "items": { "anyOf": [ { "$ref": "#/$defs/inner" }, { "$ref": "#/$defs/open" } ] } } },
          "$defs": {
            "a": { "type": "object", "required": ["x"], "properties": { "x": { "type": "string" } } },
            "b": { "type": "object", "required": ["y"], "properties": { "y": { "type": "string" } } },
            "open": { "type": "object", "properties": { "y": { "type": "string" }, "kind": { "type": "string" } } },
            "inner": { "type": "object", "anyOf": [ { "$ref": "#/$defs/a" }, { "$ref": "#/$defs/b" } ],
                       "if": { "properties": { "kind": { "const": "swap" } }, "required": ["kind"] },
                       "then": { "$ref": "#/$defs/a" }, "else": { "$ref": "#/$defs/b" } } } }
        """);

    private const string P = "{x: \"1\", y: \"2\"}";
    private const string Q = "{y: \"2\", kind: \"swap\"}";

    [Test]
    [Arguments("[" + P + "]", 0)]
    [Arguments("[" + P + ", " + Q + "]", 0)]
    [Arguments("[" + Q + ", " + P + "]", 1)]
    public async Task S212t_ARow_IsWhatItIs_WhereverItStands(string rows, int at)
    {
        Rows();

        await Made($"{{rows: {rows}}}", Rule);

        await Is($"form.rows[{at}]", "a", true);
        await Is($"form.rows[{at}]", "b", false);
    }

    // ── 12u (103): a field only an `if` or a `not` names is a field of the value ──

    [Test]
    [Arguments("\"if\": { \"properties\": { \"k\": {} }, \"required\": [\"k\"] }, "
        + "\"then\": { \"properties\": { \"m\": { \"type\": \"integer\" } } }, "
        + "\"else\": { \"properties\": { \"x\": { \"type\": \"integer\" } } }")]
    [Arguments("\"properties\": { \"m\": { \"type\": \"integer\" } }, "
        + "\"not\": { \"properties\": { \"k\": { \"const\": 5 } }, \"required\": [\"k\"] }")]
    public async Task S212u_AFieldOnlyAConditionNames_IsKept_AndTheSameAfterEachAs(string words)
    {
        File(Rule, "{ \"type\": \"object\", " + words + " }");
        const string again = "variable.set(Name=%form%, Value=%form%, Type=\"rule.schema.json\")";
        Listen();
        await Made("{k: 2, m: 2}", Rule);

        for (var time = 0; time < 3; time++)
        {
            await Assert.That(await Text("form.k")).IsEqualTo("2").Because($"after {time} `as` again");
            await Assert.That(await Text("form.m")).IsEqualTo("2").Because($"after {time} `as` again");
            await Succeeds(again);
        }
        await Succeeds("output.write(Data=%form%)");
        await Assert.That(Output).Contains("\"k\"");
        // the part that types `m` applies
        await Stops(Make("{k: 2, m: \"abc\"}", Rule), "m");
    }

    // ── 12w (106): the same at every depth ──

    private const string Address = "\"properties\": { \"address\": { \"type\": \"object\", \"properties\": { \"street\": { \"type\": \"string\" } } } }";
    private const string Lines = "\"properties\": { \"rows\": { \"type\": \"array\", \"items\": { \"type\": \"object\", \"properties\": { \"street\": { \"type\": \"string\" } } } } }";
    private const string AsksAddress = "{ \"properties\": { \"address\": { \"properties\": { \"country\": { \"const\": \"US\" } }, \"required\": [\"country\"] } }, \"required\": [\"address\"] }";
    private const string AsksRows = "{ \"properties\": { \"rows\": { \"items\": { \"properties\": { \"country\": { \"const\": \"US\" } }, \"required\": [\"country\"] } } }, \"required\": [\"rows\"] }";

    [Test]
    [Arguments(Address + ", \"if\": " + AsksAddress + ", \"then\": { \"required\": [\"address\"] }",
        "{address: {street: \"a\", country: \"US\"}}", "form.address.country", "US")]
    [Arguments(Address + ", \"not\": " + AsksAddress,
        "{address: {street: \"a\", country: \"IS\"}}", "form.address.country", "IS")]
    [Arguments(Lines + ", \"if\": " + AsksRows + ", \"then\": { \"required\": [\"rows\"] }",
        "{rows: [{street: \"a\", country: \"US\"}]}", "form.rows[0].country", "US")]
    [Arguments(Lines + ", \"not\": " + AsksRows,
        "{rows: [{street: \"a\", country: \"IS\"}]}", "form.rows[0].country", "IS")]
    public async Task S212w_AFieldAConditionNamesFurtherIn_IsKept_AndTheSameAfterEachAs(string words, string value,
        string path, string country)
    {
        File(Rule, "{ \"type\": \"object\", " + words + " }");
        await Made(value, Rule);

        for (var time = 0; time < 3; time++)
        {
            await Assert.That(await Text(path)).IsEqualTo(country).Because($"after {time} `as` again");
            await Succeeds("variable.set(Name=%form%, Value=%form%, Type=\"rule.schema.json\")");
        }
    }

    // ── 12x (106): a value with no fields of its own keeps every name ──

    [Test]
    [Arguments("\"not\": { \"properties\": { \"k\": { \"const\": 5 } }, \"required\": [\"k\"] }")]
    [Arguments("\"if\": { \"properties\": { \"k\": { \"const\": 5 } }, \"required\": [\"k\"] }, "
        + "\"then\": { \"properties\": { \"m\": { \"type\": \"integer\" } } }")]
    public async Task S212x_AValueWithNoFieldsOfItsOwn_KeepsEveryName(string words)
    {
        File(Rule, "{ \"type\": \"object\", " + words + " }");
        await Made("{k: 2, other: 1}", Rule);

        for (var time = 0; time < 2; time++)
        {
            await Assert.That(await Text("form.k")).IsEqualTo("2");
            await Assert.That(await Text("form.other")).IsEqualTo("1");
            await Succeeds("variable.set(Name=%form%, Value=%form%, Type=\"rule.schema.json\")");
        }
    }

    // ── 12v (92, 97): three lines nothing asked ──

    [Test]
    public async Task S212v_AnIf_SeesTheDefaultOfAFieldNotSent()
    {
        File(Rule, """
            { "type": "object", "properties": { "c": { "type": "string", "default": "US" }, "s": { "type": "string" } },
              "if": { "properties": { "c": { "const": "US" } }, "required": ["c"] },
              "then": { "required": ["s"] } }
            """);

        await Refused("{}", Rule);

        await HasProblem("s", "required");
    }

    [Test] // the `if` inside asks about a field told wrong outside it: neither side is asked
    public async Task S212v_AnIfInsideAThen_AsksNeitherSideOfAWrongField()
    {
        File(Rule, """
            { "type": "object",
              "properties": { "k": { "type": "string" }, "n": { "type": "integer" }, "o": { "type": "string" }, "q": { "type": "string" } },
              "if": { "properties": { "k": { "const": "1" } }, "required": ["k"] },
              "then": { "if": { "properties": { "n": { "const": 1 } }, "required": ["n"] },
                        "then": { "required": ["q"] }, "else": { "required": ["o"] } } }
            """);

        await Refused("{k: \"1\", n: \"abc\"}", Rule);

        var problems = await Problems();
        await Assert.That(string.Join("; ", problems.Select(p => $"{p.Field}/{p.Rule}"))).IsEqualTo("n/type");
        // with `n` a number, the inner `then` and `else` do apply
        await Stops(Make("{k: \"1\", n: 1}", Rule), "q");
        await Stops(Make("{k: \"1\", n: 2}", Rule), "o");
    }

    [Test]
    public async Task S212v_OneMistake_FoundByTheFileAndByAPart_IsToldOnce()
    {
        // the `then` gives x a limit, and both options of the `anyOf` give it another: a part that applies finds x
        // wrong, and so does the choice, in other words
        File(Rule, """
            { "type": "object", "properties": { "k": { "type": "string" }, "x": { "type": "integer" } },
              "anyOf": [ { "properties": { "x": { "minimum": 10 } } }, { "properties": { "x": { "minimum": 10 } } } ],
              "if": { "properties": { "k": { "const": "1" } }, "required": ["k"] },
              "then": { "properties": { "x": { "minimum": 5, "maximum": 20 } } } }
            """);

        await Refused("{k: \"1\", x: 1}", Rule);

        var problems = await Problems();
        await Assert.That(string.Join("; ", problems.Select(p => $"{p.Field}/{p.Rule}"))).IsEqualTo("x/minimum");
        // the `then` applies: only it has a most
        await Stops(Make("{k: \"1\", x: 30}", Rule), "x");
    }

    // ── 12y (112): a condition's names are kept inside a part's field too ──

    private const string Not = "\"not\": { \"properties\": { \"q\": { \"const\": \"1\" } }, \"required\": [\"q\"] }";
    private const string If = "\"if\": { \"properties\": { \"q\": { \"const\": \"1\" } }, \"required\": [\"q\"] }, "
        + "\"then\": { \"properties\": { \"r\": { \"type\": \"integer\" } }, \"required\": [\"r\"] }";

    private static string PartsA(string condition)
        // the part's `a` says only the condition
        => "{ \"properties\": { \"a\": { \"type\": \"object\", " + condition + " } } }";

    private static string Then(string condition)
        => "\"if\": { \"properties\": { \"k\": { \"const\": \"1\" } }, \"required\": [\"k\"] }, \"then\": " + PartsA(condition);

    private static string Option(string condition) => "\"anyOf\": [ " + PartsA(condition) + " ]";

    public static IEnumerable<(string, string)> InAParts()
    {
        foreach (var condition in new[] { Not, If })
        {
            yield return (Then(condition), "2");
            yield return (Option(condition), "2");
        }
        // the value the `if` holds for
        yield return (Then(If), "1");
        yield return (Option(If), "1");
    }

    [Test]
    [MethodDataSource(nameof(InAParts))]
    public async Task S212y_AFieldAConditionNames_InsideAPartsField_IsKept(string words, string q)
    {
        // the file says `a` itself; the part's `a` adds the condition
        File(Rule, "{ \"type\": \"object\", \"properties\": { \"k\": { \"type\": \"string\" }, "
            + "\"a\": { \"type\": \"object\", \"properties\": { \"r\": { \"type\": \"integer\" } } } }, " + words + " }");
        await Made($"{{k: \"1\", a: {{r: 7, q: \"{q}\"}}}}", Rule);

        await Assert.That(await Text("form.a.q")).IsEqualTo(q);
        await Succeeds("variable.set(Name=%form%, Value=%form%, Type=\"rule.schema.json\")");
        await Assert.That(await Text("form.a.q")).IsEqualTo(q).Because("made again");

        await Succeeds($"variable.set(Name=%form.a%, Value={{r: 8, q: \"{q}\"}})");
        await Assert.That(await Text("form.a.r")).IsEqualTo("8");
        await Assert.That(await Text("form.a.q")).IsEqualTo(q).Because("written");
    }

    // ── 12j: no value can be both ──

    [Test]
    public async Task S212j_ADateAndASecret_IsOneProblemAtTheField_NamingBoth()
    {
        static string Then(string format) => "{ " + Kind + ", \"then\": { \"properties\": { \"x\": { \"type\": \"string\", \"format\": \""
            + format + "\" } } } }";
        File(Rule, $$"""
            { "type": "object", "properties": { "k": { "type": "string" } }, "allOf": [ {{Then("date")}}, {{Then("sensitive")}} ] }
            """);

        await Refused("{k: \"1\", x: \"2026-01-01\"}", Rule, "2026-01-01");

        var problems = await Problems();
        await Assert.That(string.Join("; ", problems.Select(p => p.Field))).IsEqualTo("x");
        await Assert.That(problems[0].Message).Contains("date").And.Contains("sensitive");
    }

    // ── 12k: a sender's rows use as many sets of parts as they like ──

    [Test]
    public async Task S212k_RowsThatUseMoreThanAThousandSetsOfParts_AreEachMade()
    {
        var names = Enumerable.Range(0, 12).ToArray();
        var fields = string.Join(", ", names.Select(i => $"\"f{i}\": {{ \"type\": \"boolean\" }}"));
        var parts = string.Join(", ", names.Select(i =>
            $"{{ \"if\": {{ \"properties\": {{ \"f{i}\": {{ \"const\": true }} }}, \"required\": [\"f{i}\"] }}, "
            + $"\"then\": {{ \"properties\": {{ \"g{i}\": {{ \"type\": \"string\" }} }} }} }}"));
        File(Rule, $$"""
            { "type": "object", "properties": { "rows": { "type": "array", "items": {
              "type": "object", "properties": { {{fields}} }, "allOf": [ {{parts}} ] } } } }
            """);
        // row n has f<i> true for each bit of n: 2,000 rows, 2,000 sets of parts
        var rows = Enumerable.Range(0, 2000).Select(row => "{" + string.Join(",", names.Select(i =>
            $"\"f{i}\":{((row >> i & 1) == 1 ? "true" : "false")},\"g{i}\":\"x\"")) + "}");
        await Ctx.Variable.Set("big", "{\"rows\":[" + string.Join(",", rows) + "]}");

        await Within(120, () => Made("%big%", Rule));

        await Assert.That(await Text("form.rows.count")).IsEqualTo("2000");
        await Assert.That(await Text("form.rows[1].g0")).IsEqualTo("x");
        await ReadsEmpty("form.rows[1].g1");
        // 1999 is every bit below 2048 but 4 and 5
        await Assert.That(await Text("form.rows[1999].g10")).IsEqualTo("x");
        await ReadsEmpty("form.rows[1999].g4");
    }

    // ── 12l: what is in a value is read once in a check ──

    private const long Gigabytes = 1L << 30;

    [Test]
    public async Task S212l_CSharpDictionariesEighteenDeep_AreAsFastAsText()
        => await Alone<SchemaWholeTests>(nameof(Alone_EighteenDeep), 2 * Gigabytes);

    [Test, Explicit] // red it takes gigabytes: run only through the one above, which limits it
    public async Task Alone_EighteenDeep()
    {
        const string either = """
            { "type": "object", "additionalProperties": false, "properties": { "next": { "anyOf": [
                { "$ref": "a.schema.json" }, { "$ref": "b.schema.json" } ] } } }
            """;
        File("a.schema.json", either);
        File("b.schema.json", either);
        // a leaf neither takes, so both ways are walked at every level
        object value = new Dictionary<string, object?> { ["x"] = 1 };
        var text = "{\"x\":1}";
        for (var i = 1; i < 18; i++)
        {
            value = new Dictionary<string, object?> { ["next"] = value };
            text = "{\"next\":" + text + "}";
        }
        await Ctx.Variable.Set("text", text);
        await Ctx.Variable.Set("n", value);

        // once to warm the code and read the files, then the measure
        await Refused("%text%", "a.schema.json");
        var ordinary = await Seconds(() => Refused("%text%", "a.schema.json"));
        var bound = 20 * Math.Max(ordinary, 0.15);
        var took = await Seconds(() => Within((int)Math.Ceiling(bound), () => Refused("%n%", "a.schema.json")));

        Console.Out.WriteLine($"12l: dictionaries {took:F2}s; the same as text {ordinary:F2}s");
        await Assert.That(took).IsLessThan(bound);
    }

    private static async Task<double> Seconds(Func<Task> work)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        await work();
        return clock.Elapsed.TotalSeconds;
    }

    // ── 12m: a sent null is what an `if` asks about, not the default ──

    [Test]
    public async Task S212m_ANullSent_AppliesTheIfThatAsksForNull_AndStaysNull()
    {
        File(Rule, """
            { "type": "object",
              "properties": { "x": { "type": ["string", "null"], "default": "d" }, "note": { "type": "string" } },
              "if": { "properties": { "x": { "anyOf": [ { "type": "null" }, { "type": "integer" } ] } }, "required": ["x"] },
              "then": { "required": ["note"] } }
            """);

        await Refused("{x: null}", Rule);
        await HasProblem("note", "required");

        await Made("{x: null, note: \"n\"}", Rule);
        await ReadsEmpty("form.x");
    }

    // ── 12n: a field a part only requires is what another says it is ──

    [Test]
    [Arguments("""{ "type": "object", "properties": { "x": { "type": "number" } }, "anyOf": [ { "required": ["x"] } ] }""")]
    [Arguments("""{ "type": "object", "properties": { "x": {} }, "required": ["x"], "anyOf": [ { "properties": { "x": { "type": "number" } } } ] }""")]
    public async Task S212n_ANumberInOne_AndOnlyRequiredInTheOther_IsANumber(string schema)
    {
        File(Rule, schema);

        await Made("{x: \"5\"}", Rule);

        await Assert.That(await Type("form.x")).StartsWith("number");
    }

    // ── 12o: a problem is told once ──

    [Test]
    // wrong in itself, and no option fits: each also lacks a field of its own
    [Arguments("\"properties\": { \"x\": { \"type\": \"integer\" }, \"y\": { \"type\": \"string\" }, \"z\": { \"type\": \"string\" } }, "
        + "\"anyOf\": [ { \"properties\": { \"x\": { \"const\": 1 } }, \"required\": [\"y\"] }, "
        + "{ \"properties\": { \"x\": { \"const\": 2 } }, \"required\": [\"z\"] } ]", "{x: \"abc\"}")]
    // every option fails on the same field, and it is wrong whichever it is
    [Arguments("\"anyOf\": [ { \"properties\": { \"x\": { \"type\": \"integer\" } } }, "
        + "{ \"properties\": { \"x\": { \"type\": \"integer\" } } } ]", "{x: \"abc\"}")]
    // needed by another field, and sent wrong
    [Arguments("\"properties\": { \"a\": { \"type\": \"string\" }, \"x\": { \"type\": \"integer\" } }, "
        + "\"dependentRequired\": { \"a\": [\"x\"] }", "{a: \"1\", x: \"abc\"}")]
    public async Task S212o_AWrongField_IsItsOneProblem(string schema, string value)
    {
        File(Rule, "{ \"type\": \"object\", " + schema + " }");

        await Refused(value, Rule);

        var problems = await Problems();
        await Assert.That(string.Join("; ", problems.Select(p => $"{p.Field}/{p.Rule}"))).IsEqualTo("x/type");
    }

    // ── 12p: one value in two places ──

    [Test]
    public async Task S212p_OneValueInTwoFields_IsAProblemAtEach()
    {
        File(Rule, """
            { "type": "object", "properties": { "one": { "$ref": "#/$defs/t" }, "two": { "$ref": "#/$defs/t" } },
              "$defs": { "t": { "type": "object", "properties": { "n": { "type": "integer" } },
                                "if": { "required": ["n"] }, "then": { "properties": { "n": { "minimum": 1 } } } } } }
            """);
        await Succeeds("variable.set(Name=%v%, Value={n: 0})");

        await Refused("{one: %v%, two: %v%}", Rule);

        var problems = await Problems();
        await Assert.That(string.Join("; ", problems.Select(p => p.Field).OrderBy(f => f))).IsEqualTo("one.n; two.n");
    }

    // ── 12q: a field only asked for must be said ──

    [Test]
    public async Task S212q_AnIfThatRequiresAFieldNothingSays_SaysToWriteIt()
    {
        File(Rule, """
            { "type": "object", "properties": { "name": { "type": "string" } },
              "if": { "required": ["card"] }, "then": { "required": ["name"] } }
            """);

        await Stops(Make("{name: \"a\"}", Rule), Rule, "\"card\": {}", "properties");
    }

    [Test]
    public async Task S212q_SaidInTheIfsProperties_ItAppliesWhenSent()
    {
        File(Rule, """
            { "type": "object", "properties": { "name": { "type": "string" } },
              "if": { "properties": { "card": {} }, "required": ["card"] },
              "then": { "properties": { "cvc": { "type": "string" } }, "required": ["cvc"] } }
            """);

        await Made("{name: \"a\"}", Rule);

        await Refused("{name: \"a\", card: \"4111\"}", Rule);
        await HasProblem("cvc", "required");
    }

    // ── 12r: a file every app shares holds nothing of the one that read it first ──

    private static async Task<bool> Collected(System.WeakReference app)
    {
        for (var i = 0; i < 40 && app.IsAlive; i++)
        {
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            await Task.Delay(50);
        }
        return !app.IsAlive;
    }

    // a forced full collection pays for all its process holds, so these run in one that holds only them
    private static readonly Together LetGo = new(typeof(SchemaWholeTests), null, nameof(LetGo_NoSchema),
        nameof(LetGo_AFileWithNoDefault), nameof(LetGo_AValue), nameof(LetGo_ADefaultFirst));

    [Test] // the measure itself: an ended sub app that read no schema is collected
    public Task S212r_ASubAppThatReadNoSchema_IsNotHeld() => LetGo.Passed(nameof(LetGo_NoSchema));

    [Test] // a kept file holds nothing of its reader, default or none
    public Task S212r_ASubAppThatReadAFileWithNoDefault_IsNotHeld() => LetGo.Passed(nameof(LetGo_AFileWithNoDefault));

    [Test] // whatever the values are that the file says
    public Task S212r_ASubAppThatReadAValue_IsNotHeld() => LetGo.Passed(nameof(LetGo_AValue), cases: 7);

    [Test]
    public Task S212r_ASubAppThatReadADefaultFirst_IsNotHeld_AndTheDefaultIsStillGiven()
        => LetGo.Passed(nameof(LetGo_ADefaultFirst));

    [Test, Explicit]
    public async Task LetGo_NoSchema()
    {
        var sub = await InAnEndedSubApp(() => Succeeds("variable.set(Name=%x%, Value={a: 1}, Type={name: \"dict\", schema: {a: \"number\"}})"));

        await Assert.That(await Collected(sub)).IsTrue();
    }

    [Test, Explicit]
    public async Task LetGo_AFileWithNoDefault()
    {
        File("place.schema.json", """{ "type": "object", "properties": { "country": { "type": "string" } } }""");

        var sub = await InAnEndedSubApp(() => Made("{}", "place.schema.json"));

        await Assert.That(await Collected(sub)).IsTrue();
    }

    [Test, Explicit]
    [Arguments("""{ "type": "object", "properties": { "a": { "type": "string" } }, "default": { "a": "x", "b": { "c": [1, "y"] } } }""")]
    [Arguments("""{ "type": "array", "items": { "type": "string" }, "default": ["x", "y"] }""")]
    [Arguments("""{ "default": { "a": ["x", { "b": 1 }] } }""")]
    [Arguments("""{ "type": "string", "format": "date", "default": "2026-01-31" }""")]
    [Arguments("""{ "enum": ["x", 1, { "a": "y" }, ["z"], null] }""")]
    [Arguments("""{ "type": "string", "format": "date", "enum": ["2026-01-31"] }""")]
    [Arguments("""{ "type": "object", "properties": { "a": { "type": "string" } }, "const": { "a": "x" } }""")]
    public async Task LetGo_AValue(string said)
    {
        File("place.schema.json", $$"""{ "type": "object", "properties": { "it": {{said}} } }""");

        System.WeakReference types = null!;
        var sub = await InAnEndedSubApp(() => { types = new(App.type.list); return Made("{}", "place.schema.json"); });

        await Assert.That(await Collected(sub)).IsTrue();
        await Assert.That(await Collected(types)).IsTrue().Because("what is kept is of the types of the app that keeps it");
    }

    [Test, Explicit]
    public async Task LetGo_ADefaultFirst()
    {
        File("place.schema.json", """{ "type": "object", "properties": { "country": { "type": "string", "default": "IS" } } }""");
        File("home.schema.json", """{ "type": "object", "allOf": [ { "$ref": "place.schema.json" } ] }""");

        var sub = await InAnEndedSubApp(() => Made("{}", "place.schema.json"));

        await Assert.That(await Collected(sub)).IsTrue().Because("a schema holds its default as a value, not the app that read it");

        await Made("{}", "home.schema.json");
        await Assert.That(await Text("form.country")).IsEqualTo("IS");
    }
}
