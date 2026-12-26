namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 2, the rows of 81 to 87: what schemas put together and named schemas may be.</summary>
public class SchemaPartsTests : SchemaRuleFixture
{
    // ── 14a: a type that is directly a list or a dict of itself ──

    [Test]
    [Arguments("""{ "type": "array", "items": { "$ref": "self.schema.json" } }""", "`[]`")]
    [Arguments("""{ "type": "object", "additionalProperties": { "$ref": "self.schema.json" } }""", "`*`")]
    public async Task S214a_AListOrADictOfItself_IsAnErrorInTheFile(string file, string place)
    {
        File("self.schema.json", file);

        await Within(10, () => Stops(Make("[]", "self.schema.json"), "self.schema.json", "$ref", place));
    }

    [Test]
    public async Task S214a_ATree_IsMade_EachChildOfTheType()
    {
        File("tree.schema.json", """
            { "type": "object", "properties": { "name": { "type": "string" },
              "children": { "type": "array", "items": { "$ref": "tree.schema.json" } } } }
            """);

        await Made("{name: \"a\", children: [{name: \"b\", children: [{name: \"c\", children: []}]}]}", "tree.schema.json");

        await Assert.That(await Type("form.children[0]")).IsEqualTo("tree");
        await Assert.That(await Type("form.children[0].children[0]")).IsEqualTo("tree");
    }

    // ── 16e: which fields are extra is asked of all the parts together ──

    private void Built(string person, string employee = "")
    {
        File("person.schema.json", $$"""
            { "type": "object", "additionalProperties": {{person}}, "properties": { "name": { "type": "string" } } }
            """);
        File("employee.schema.json", $$"""
            { "type": "object", "allOf": [ { "$ref": "person.schema.json" } ], {{employee}}
              "properties": { "salary": { "type": "integer" } } }
            """);
    }

    private const string Anna = "{name: \"Anna\", salary: \"100\"}";
    private const string Extra = "{name: \"Anna\", salary: 100, team: \"5\"}";
    private const string Employee = "employee.schema.json";

    [Test]
    public async Task S216e_AParentThatTakesNoOthers_DoesntRefuseItsChildsFields()
    {
        Built("false");

        await Made(Anna, Employee);

        await Assert.That(await Type("form.salary")).StartsWith("number");
    }

    [Test]
    public async Task S216e_AFieldNeitherNames_IsStillRefused_Named()
    {
        Built("false");

        await Refused(Extra, Employee);

        await HasProblem("team", "additionalProperties");
    }

    [Test]
    public async Task S216e_TrueInAPart_HoldsForTheWhole()
    {
        Built("true");

        await Made(Extra, Employee);

        await Assert.That(await Text("form.team")).IsEqualTo("5");
        await Assert.That(await Type("form.team")).IsEqualTo("text");
    }

    [Test]
    public async Task S216e_ATypeForTheOthers_HoldsForTheWhole()
    {
        Built("{\"type\": \"number\"}");

        await Made(Extra, Employee);

        await Assert.That(await Type("form.team")).StartsWith("number");
    }

    [Test]
    public async Task S216e_TwoTypesForTheOthers_AreAnErrorInTheFile()
    {
        Built("{\"type\": \"number\"}", "\"additionalProperties\": { \"type\": \"boolean\" },");

        await Stops(Make(Anna, Employee), "no value is both", "number", "`*`");
    }

    // ── 16f, 16g (90): what a parent says holds when the child only adds to it ──

    [Test]
    public async Task S216f_AFieldTheChildOnlyDescribes_StillTakesNull()
    {
        File("person.schema.json", """
            { "type": "object", "required": ["name"], "properties": { "name": { "type": ["string", "null"] } } }
            """);
        File("employee.schema.json", """
            { "type": "object", "allOf": [ { "$ref": "person.schema.json" } ],
              "properties": { "name": { "description": "as on the passport" } } }
            """);

        await Made("{name: null}", "employee.schema.json");

        await ReadsEmpty("form.name");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task S216g_AParentsDefaultThatBreaksTheChildsRule_IsAnErrorInTheFile_ReadBeforeOrNot(bool parentFirst)
    {
        File("person.schema.json", """
            { "type": "object", "properties": { "country": { "type": "string", "default": "IS" } } }
            """);
        File("employee.schema.json", """
            { "type": "object", "allOf": [ { "$ref": "person.schema.json" } ],
              "properties": { "country": { "type": "string", "minLength": 3 } } }
            """);
        if (parentFirst) await Made("{}", "person.schema.json");

        // person alone is a good file: it is employee's rule that doesn't fit, so employee's file is named
        await Stops(Make("{}", "employee.schema.json"), "employee.schema.json", "country", "`default` doesn't fit");
    }

    // ── 17a, 17b: schemas that combine each other, or in very many ways (86, 87) ──
    // Red they never end and take the machine's memory: run them only with a memory limit (DOTNET_GCHeapHardLimit).
    // Slow is told from never ending against the machine's own pace, not by the clock: an ordinary file of 200 named
    // schemas is read first, and the case takes at most 30 times what that took.

    private async Task<double> Seconds(int within, Func<Task> work)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        await Within(within, work);
        return clock.Elapsed.TotalSeconds;
    }

    private void Ordinary(string name)
    {
        var defs = string.Join(", ", Enumerable.Range(0, 200).Select(i =>
            $"\"d{i}\": {{ \"type\": \"object\", \"properties\": {{ \"a\": {{ \"$ref\": \"#/$defs/d{i + 1}\" }} }} }}"));
        File(name, $$"""{ "type": "object", "properties": { "v": { "$ref": "#/$defs/d0" } }, "$defs": { {{defs}}, "d200": { "type": "object" } } }""");
    }

    private async Task Ends(Func<Task> work)
    {
        // two of them: the first warms the code, the second is read from its file as the case's is
        Ordinary("warm.schema.json");
        Ordinary("ordinary.schema.json");
        await Seconds(300, () => Made("{}", "warm.schema.json"));
        var ordinary = await Seconds(300, () => Made("{}", "ordinary.schema.json"));
        // never less than a minute (162): right it is under a second, and seconds in a full run; with the fault it
        // doesn't end, or ends out of memory after a minute and a half
        var bound = 30 * Math.Max(ordinary, 2);

        var took = await Seconds((int)Math.Ceiling(bound), work);

        Console.Out.WriteLine($"17: {took:F2}s; an ordinary file of 200, {ordinary:F2}s");
        await Assert.That(took).IsLessThan(bound);
    }

    [Test]
    public async Task S217a_TwoThatCombineEachOther_AreRead_AndAreBoth()
    {
        File(Rule, """
            { "type": "object", "properties": { "v": { "$ref": "#/$defs/P" } },
              "$defs": {
                "P": { "type": "object", "properties": { "f": { "allOf": [ { "$ref": "#/$defs/P" }, { "$ref": "#/$defs/Q" } ] } } },
                "Q": { "type": "object", "properties": { "f": { "allOf": [ { "$ref": "#/$defs/Q" }, { "$ref": "#/$defs/P" } ] } } } } }
            """);

        await Ends(() => Made("{v: {f: {}}}", Rule));

        await Is("form.v.f", "P", true);
        await Is("form.v.f", "Q", true);
    }

    [Test]
    public async Task S217a_ThreeInARing_AreRead()
    {
        static string Def(string one, string two)
            => $$"""{ "type": "object", "properties": { "f": { "allOf": [ { "$ref": "#/$defs/{{one}}" }, { "$ref": "#/$defs/{{two}}" } ] } } }""";
        File(Rule, $$"""
            { "type": "object", "properties": { "v": { "$ref": "#/$defs/P" } },
              "$defs": { "P": {{Def("P", "Q")}}, "Q": {{Def("Q", "R")}}, "R": {{Def("R", "P")}} } }
            """);

        await Ends(() => Made("{v: {f: {f: {}}}}", Rule));
    }

    [Test]
    public async Task S217a_ThirtyLevelsOfTheSameTwice_AnswerANameItDoesntHave()
    {
        var defs = string.Join(", ", Enumerable.Range(0, 30).Select(i =>
            $"\"d{i}\": {{ \"allOf\": [ {{ \"$ref\": \"#/$defs/d{i + 1}\" }}, {{ \"$ref\": \"#/$defs/d{i + 1}\" }} ] }}"));
        File(Rule, $$"""
            { "type": "object", "properties": { "v": { "$ref": "#/$defs/d0" } },
              "$defs": { {{defs}}, "d30": { "type": "object" }, "other": { "type": "object" } } }
            """);

        await Ends(async () =>
        {
            await Made("{v: {}}", Rule);
            await Is("form.v", "other", false);
        });
    }

    [Test]
    public async Task S217b_AMillionWays_IsAnErrorInTheFile()
    {
        static string Next(int i) => $"\"q{i}\": {{ \"type\": \"object\", \"properties\": {{ \"a\": {{ \"$ref\": \"#/$defs/q{i + 1}\" }}, \"b\": {{ \"$ref\": \"#/$defs/q{i + 1}\" }} }} }}";
        var defs = string.Join(", ", Enumerable.Range(1, 19).Select(Next));
        File(Rule, $$"""
            { "type": "object", "properties": { "v": { "$ref": "#/$defs/q0" } },
              "$defs": {
                "q0": { "type": "object", "properties": { "a": { "allOf": [ { "$ref": "#/$defs/q0" }, { "$ref": "#/$defs/q1" } ] }, "b": { "$ref": "#/$defs/q0" } } },
                {{defs}}, "q20": { "type": "object" } } }
            """);

        await Ends(() => Stops(Make("{v: {}}", Rule), "combine"));
    }

    [Test]
    public async Task S217b_FiftyThatEachBuildOnTheOneBefore_AreRead()
    {
        File("s0.schema.json", """{ "type": "object", "properties": { "f0": { "type": "integer" } } }""");
        for (var i = 1; i < 50; i++)
            File($"s{i}.schema.json",
                $$"""{ "type": "object", "allOf": [ { "$ref": "s{{i - 1}}.schema.json" } ], "properties": { "f{{i}}": { "type": "integer" } } }""");

        // right it is under a second; read once for each way to each, it doesn't end
        await Within(60, () => Made("{f0: \"1\", f49: \"2\"}", "s49.schema.json"));

        await Assert.That(await Type("form.f0")).StartsWith("number");
        await Is("form", "s0", true);
    }

    // ── 45ah (83, 84): a dict of what it can't be is refused when its type is made ──

    private static IEnumerable<string> Spelled(string kind)
        => [$"{{name: \"dict\", kind: \"{kind}\"}}", $"{{name: \"dict\", kind: {{name: \"{kind}\"}}}}"];

    public static IEnumerable<(string, string)> Refusals()
        => from kind in new[] { "path", "variable", "goal", "pathh" }
           from type in Spelled(kind)
           select (kind, type);

    [Test]
    [MethodDataSource(nameof(Refusals))]
    public async Task S45ah_ADictOfWhatItCantBe_WrittenInAStep_Stops(string kind, string type)
    {
        foreach (var value in new[] { "{a: \"x\"}", "\"{\\\"a\\\": \\\"x\\\"}\"" })
            await Stops(Make(value, type), "dict", kind);
    }

    [Test]
    [MethodDataSource(nameof(Refusals))]
    public async Task S45ah_HeldInAVariable_InsideAListAndADict_Stops(string kind, string type)
    {
        await Succeeds($"variable.set(Name=%t%, Value={type})");

        await Stops(Make("{a: \"x\"}", "%t%"), "dict", kind);
        await Stops(Make("[{a: \"x\"}]", $"{{name: \"list\", kind: {type}}}"), "dict", kind);
        await Stops(Make("{one: {a: \"x\"}}", $"{{name: \"dict\", kind: {type}}}"), "dict", kind);
    }

    [Test] // 84, 89: a message from outside that says its value is one. Unsigned: the type is read before that is asked
    [Arguments("\"path\"")]
    [Arguments("{\"name\":\"path\"}")]
    public async Task S45ah_AMessageThatSaysItsValueIsOne_AnswersTheTypesOwnError(string kind)
    {
        var wire = "{\"@schema\":\"data\",\"type\":{\"name\":\"dict\",\"kind\":" + kind + "},\"value\":{\"a\":1}}";

        var back = Ctx.Format("application/plang").Deserialize(wire, Ctx);
        await back.Value();

        await Assert.That(back.Success).IsFalse();
        await Assert.That(back.Error!.Key).IsNotEqualTo("UnsignedPlang").Because(back.Error.Message);
        await Assert.That(back.Error.Message).Contains("dict").And.Contains("path");
    }

    [Test]
    public async Task S45ah_ADictOfNumber_InBothSpellings_IsChecked()
    {
        foreach (var type in Spelled("number"))
        {
            await Made("{a: \"1\"}", type);
            await Assert.That(await Type("form.a")).StartsWith("number");
            await Refused("{a: \"sent-7731\"}", type, "sent-7731");
        }
    }

    // ── 7a: a named $defs asked of a value plang kept (81); it waits for part 3 (anyOf) and stage 5 (the store) ──

    [Test]
    public async Task S207a_ADefsName_AskedOfAKeptValue_InAnAppThatHasNotReadTheFile_IsFalse()
    {
        File("payment.schema.json", """
            { "anyOf": [ { "$ref": "#/$defs/card" }, { "$ref": "#/$defs/bank" } ],
              "$defs": {
                "card": { "type": "object", "required": ["number"], "properties": { "number": { "type": "string" } } },
                "bank": { "type": "object", "required": ["iban"], "properties": { "iban": { "type": "string" } } } } }
            """);
        await AsOneTest();
        await Made("{iban: \"IS12\"}", "payment.schema.json");
        var saved = await App.store.Set("kept", "payment", await Ctx.Variable.Get("form"));
        await Assert.That(saved.Success).IsTrue().Because(saved.Error?.Message ?? "");

        Another();
        var back = await App.store.Get<global::app.type.item.dict.@this>("kept", "payment");
        await Assert.That(back.Success).IsTrue().Because(back.Error?.Message ?? "");
        await Ctx.Variable.Set("back", await back.Value());

        await Is("back", "card", false);
        await Is("back", "bank", true);
    }

    // ── 45ai ──

    private const string Deep = "{name: \"list\", kind: {name: \"list\", kind: {name: \"list\", kind: \"number\"}}}";

    [Test]
    public async Task S45ai_AListThreeDeep_SaysItsWholeType()
    {
        await Succeeds($"variable.set(Name=%x%, Value=[], Type={Deep})");
        await Assert.That(await Type("x")).IsEqualTo("list<list<list<number>>>");
    }

    // a plain list isn't walked when it is set (45): a wrong row says so when it is read
    [Test]
    public async Task S45ai_AWrongRowThreeDeep_StopsWhenRead_TheTypeFromAVariable()
    {
        await Succeeds($"variable.set(Name=%t%, Value={Deep})", "variable.set(Name=%y%, Value=[[[\"a\"]]], Type=%t%)");

        await Stops(["output.write(Data=%y[0][0][0]%)"], "number");
    }

    [Test]
    public async Task S45ai_AWrongRowThreeDeep_StopsWhenRead_TheTypeWrittenInTheStep()
    {
        await Succeeds($"variable.set(Name=%y%, Value=[[[\"a\"]]], Type={Deep})");

        await Stops(["output.write(Data=%y[0][0][0]%)"], "number");
    }

    [Test]
    public async Task S45ai_SetAgainAsTheSameOfText_IsOfText()
    {
        await Succeeds($"variable.set(Name=%x%, Value=[[[1]]], Type={Deep})",
            $"variable.set(Name=%y%, Value=%x%, Type={Deep.Replace("\"number\"", "\"text\"")})");

        await Assert.That(await Type("y")).IsEqualTo("list<list<list<text>>>");
        await Assert.That(await Type("y[0][0][0]")).IsEqualTo("text");
    }
}
