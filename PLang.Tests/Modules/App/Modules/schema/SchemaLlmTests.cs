using System.Text.Json.Nodes;
using PLang.Tests.App.Modules.llm;

namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 6 (76): the llm step's schema. The model is the test's own: it answers what the test says
/// and keeps what it was asked.</summary>
public class SchemaLlmTests : SchemaFixture
{
    private MockHttpMessageHandler _model = null!;
    private readonly List<string> _asked = [];

    private const string ReviewFile = """
        { "title": "review", "description": "a review of a book",
          "type": "object",
          "properties": {
            "score": { "type": "integer", "minimum": 1, "maximum": 10, "description": "how good", "examples": [7] },
            "why": { "type": "string" },
            "note": { "type": "string" } },
          "required": ["score"] }
        """;

    private const string Fits = """{"score": "8", "why": "good"}""";
    private const string DoesNotFit = """{"score": 4411, "why": "sent-7731"}""";

    [Before(Test)]
    public void Model()
    {
        _model = LlmTestHelper.SetupMockHttp(App);
        File("review.schema.json", ReviewFile);
        Answers(Fits);
    }

    /// <summary>The nth question gets the nth answer; the last one answers every question after it.</summary>
    private void Answers(params string[] answers)
    {
        var at = 0;
        _model.Handler = async request =>
        {
            _asked.Add(await request.Content!.ReadAsStringAsync());
            return LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse(answers[Math.Min(at++, answers.Length - 1)]));
        };
    }

    private static string Query(string rest, string text = "review this")
        => $"llm.query(Message=[{{Role: \"user\", Content: \"{text}\"}}], {rest})";

    private static string Review(string schema = "\"review.schema.json\"", string rest = "")
        => Query($"Schema={schema}{rest}") + "; variable.set(Name=%review%, Value=%!data%)";

    private List<string> Messages(int question)
        => JsonNode.Parse(_asked[question])!["messages"]!.AsArray().Select(m => m!["content"]!.GetValue<string>()).ToList();

    /// <summary>The system message of the question: where the schema is said.</summary>
    private string Said(int question = 0) => Messages(question)[0];

    private static int Times(string text, string part) => (text.Length - text.Replace(part, "").Length) / part.Length;

    private async Task Fails(string step, int asked)
    {
        var result = await Run(step);
        await Assert.That(result.Success).IsFalse().Because("the step should fail");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(_model.CallCount).IsEqualTo(asked);
    }

    // ── 1 ──

    [Test]
    public async Task S601_AnAnswerThatFits_IsAReview()
    {
        await Succeeds(Review());

        await Assert.That(await Type("review")).IsEqualTo("review");
        await Assert.That(await Type("review.score")).StartsWith("number");
        await Assert.That(await Text("review.score")).IsEqualTo("8");
        await ReadsEmpty("review.note");
        await Stops(["output.write(Data=%review.scroe%)"], "scroe");
    }

    // ── 2 ──

    [Test]
    public async Task S602_TheShortForm_IsMade()
    {
        await Succeeds(Review("{name: \"dict\", schema: {score: \"number\", why: \"text\"}}"));

        await Assert.That(await Type("review.score")).StartsWith("number");
        await Stops(["output.write(Data=%review.scroe%)"], "scroe");
    }

    [Test]
    public async Task S602_AListOfASchema_IsMade()
    {
        Answers("""[{"score": "8"}, {"score": 3}]""");

        await Succeeds(Review("{name: \"list\", kind: \"review.schema.json\"}"));

        await Assert.That(await Type("review")).IsEqualTo("list<review>");
        await Assert.That(await Type("review[0].score")).StartsWith("number");
    }

    [Test]
    public async Task S602_ADictOfNumber_IsMade()
    {
        Answers("""{"a": "1", "b": 2}""");

        await Succeeds(Review("{name: \"dict\", kind: \"number\"}"));

        await Assert.That(await Type("review.a")).StartsWith("number");
    }

    // ── 3: free words, the same characters to the model as before ──

    private const string Said3 = "You MUST respond in JSON, schema: ";

    [Test]
    [Arguments("\"a score and why\"", "a score and why")]
    [Arguments("{score: \"1 to 10\", why: \"one sentence\"}", """{"score":"1 to 10","why":"one sentence"}""")]
    [Arguments("{name: \"text\"}", """{"name":"text"}""")]
    public async Task S603_FreeWords_AreSentAsTheyWere_AndNotChecked(string schema, string sent)
    {
        Answers("""{"anything": "goes"}""");

        await Succeeds(Review(schema));

        await Assert.That(Said()).IsEqualTo(Said3 + sent);
        await Assert.That(_model.CallCount).IsEqualTo(1);
    }

    [Test]
    public async Task S603_AJsonSchemasContent_ReadIntoAVariable_IsSentAsItWas()
    {
        File("plain.json", """{"type": "object", "properties": {"score": {"type": "integer"}}}""");
        Answers("""{"anything": "goes"}""");

        await Succeeds("file.read(Path=\"plain.json\"); variable.set(Name=%shape%, Value=%!data%)", Review("%shape%"));

        await Assert.That(Said()).IsEqualTo(Said3 + """{"type":"object","properties":{"score":{"type":"integer"}}}""");
    }

    // ── 4 ──

    [Test]
    public async Task S604_AnAnswerThatDoesntFit_IsAskedAgain_NamingTheField_HoldingNothingOfTheAnswer()
    {
        Answers(DoesNotFit, Fits);

        await Succeeds(Review());

        await Assert.That(_model.CallCount).IsEqualTo(2);
        var again = Messages(1).Last();
        await Assert.That(again).Contains("score");
        await Assert.That(_asked[1]).DoesNotContain("4411");
        await Assert.That(_asked[1]).DoesNotContain("sent-7731");
        await Assert.That(await Text("review.score")).IsEqualTo("8");
    }

    // `list of number` said as words is free words (170): the dict form is the schema
    private const string ListOfNumber = "{name: \"list\", kind: \"number\"}";

    [Test] // row 28: a list's rows are checked too (171)
    public async Task S628_AListOfNumber_AnsweredWithAText_DoesntFit_AndTheRowIsNamed()
    {
        Answers("[1, \"x\"]", "[1, 2]");

        await Succeeds(Review(ListOfNumber, ", Limit={retry: 1}"));

        await Assert.That(_model.CallCount).IsEqualTo(2);
        await Assert.That(Messages(1).Last()).Contains("1").And.Contains("number");
        await Assert.That(await Text("review[1]")).IsEqualTo("2");
    }

    [Test]
    public async Task S628_WithNoRetryLeft_ItIsTheValidationError_AndNothingIsSet()
    {
        Answers("[1, \"x\"]");

        var result = await Run(Review(ListOfNumber, ", Limit={retry: 0}"));

        await Assert.That(result.Success).IsFalse().Because("\"x\" is no number");
        await Assert.That(result.Error!.Key).IsEqualTo("ValidationError").Because(result.Error.Message);
        await Assert.That(await IsSet("review")).IsFalse();
    }

    // ── 5 ──

    [Test]
    public async Task S605_AnAnswerThatNeverFits_IsTheValidationError_AndNothingIsSet()
    {
        Answers(DoesNotFit);

        var result = await Run(Review(rest: ", Limit={retry: 2}"));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("ValidationError");
        await Assert.That(result.Error.Message).DoesNotContain("sent-7731");
        await Assert.That(_model.CallCount).IsEqualTo(3);
        await Assert.That(await IsSet("review")).IsFalse();
    }

    [Test]
    public async Task S605_ItsProblems_AreInTheErrorsValidationList()
    {
        Answers(DoesNotFit);

        await Succeeds(Query("Schema=\"review.schema.json\", Limit={retry: 0}")
            + "; on.error(Recovery=[variable.set(Name=%problems%, Value=%!error.validation.list%)])");

        await HasProblem("score", "maximum");
    }

    // ── 6 ──

    [Test]
    public async Task S606_NoJson_WithASchema_IsAskedAgain()
    {
        Answers("I liked it", Fits);

        await Succeeds(Review());

        await Assert.That(_model.CallCount).IsEqualTo(2);
        await Assert.That(await Text("review.score")).IsEqualTo("8");
    }

    [Test]
    public async Task S606_NoJson_WithFormatJsonAlone_IsTodaysError_AskedOnce()
    {
        Answers("I liked it", Fits);

        var result = await Run(Query("Format=\"json\""));

        await Assert.That(result.Error?.Key).IsEqualTo("JsonParseError");
        await Assert.That(_model.CallCount).IsEqualTo(1);
    }

    // ── 7, 8: what a file sends ──

    [Test]
    public async Task S607_AFile_IsSentAsItWasWritten()
    {
        await Succeeds(Review());

        await Assert.That(Said()).Contains(ReviewFile);
    }

    [Test]
    public async Task S608_TheFilesAFileNames_AreEachSentOnce_UnderTheirNames()
    {
        File("line.schema.json", """{"description": "the-line-file", "type": "object", "properties": {"count": {"type": "integer"}}}""");
        File("base.schema.json", """{"description": "the-base-file", "type": "object", "properties": {"id": {"type": "integer"}}}""");
        File("cart.schema.json", """
            {"description": "the-cart-file", "allOf": [{"$ref": "base.schema.json"}], "type": "object",
             "properties": {"first": {"$ref": "line.schema.json"}, "items": {"type": "array", "items": {"$ref": "line.schema.json"}}}}
            """);
        Answers("{}");

        await Succeeds(Review("\"cart.schema.json\""));

        var said = Said();
        foreach (var marker in new[] { "the-cart-file", "the-base-file", "the-line-file" })
            await Assert.That(Times(said, marker)).IsEqualTo(1);
        await Assert.That(said).Contains("line.schema.json").And.Contains("base.schema.json");
    }

    [Test]
    public async Task S608_TwoFilesThatNameEachOther_AreEachSentOnce()
    {
        File("person.schema.json", """{"description": "the-person-file", "type": "object", "properties": {"home": {"$ref": "home.schema.json"}}}""");
        File("home.schema.json", """{"description": "the-home-file", "type": "object", "properties": {"owner": {"$ref": "person.schema.json"}}}""");
        Answers("{}");

        await Succeeds(Review("\"person.schema.json\""));

        await Assert.That(Times(Said(), "the-person-file")).IsEqualTo(1);
        await Assert.That(Times(Said(), "the-home-file")).IsEqualTo(1);
    }

    // ── 9: the short form as json schema, which the file's reader reads as the same type ──

    private const string Short = """
        {name: "dict", schema: {t: "text", n: "number", b: "bool", d: "date", dt: "datetime", ti: "time", du: "duration",
         g: "guid", bin: "binary", img: "image", s: "sensitive", l: {name: "list", kind: "text"},
         o: {name: "dict", schema: {street: "text"}}}}
        """;

    private const string Sent9 = """
        {"t": "a", "n": 1.5, "b": true, "d": "2026-01-02", "dt": "2026-01-02T10:00:00Z", "ti": "10:00:00", "du": "PT1H",
         "g": "0f8fad5b-d9cb-469f-a165-70867728950e", "bin": "aGVq", "s": "made-up", "l": ["a"], "o": {"street": "x"}}
        """;

    [Test]
    public async Task S609_TheShortForm_IsSentAsJsonSchema_ThatReadsAsTheSameType()
    {
        Answers("{}");
        await Succeeds(Review(Short.ReplaceLineEndings(" ")));
        var said = Said();
        var sent = said[said.IndexOf('{')..(said.LastIndexOf('}') + 1)];

        var properties = JsonNode.Parse(sent)!["properties"]!;
        await Assert.That(properties).IsNotNull().Because(said);
        // bytes don't come back through json: each is a string that says what it holds (168)
        foreach (var bytes in new[] { "bin", "img" })
        {
            await Assert.That($"{bytes}: {properties[bytes]?["type"]}").IsEqualTo($"{bytes}: string");
            await Assert.That(properties[bytes]!.ToJsonString()).Contains("base64");
        }
        File("back.schema.json", sent);

        var value = $"Value={Sent9.ReplaceLineEndings(" ")}";
        await Succeeds($"variable.set(Name=%a%, {value}, Type={Short.ReplaceLineEndings(" ")})",
            $"variable.set(Name=%b%, {value}, Type=\"back.schema.json\")");

        foreach (var field in new[] { "t", "n", "b", "d", "dt", "ti", "du", "g", "s", "l", "o", "o.street" })
            await Assert.That($"{field}: {await Type("b." + field)}").IsEqualTo($"{field}: {await Type("a." + field)}");
    }

    // ── 10, 11: the model isn't asked ──

    [Test]
    public async Task S610_AMissingFile_IsTheStepsError_AndTheModelIsNotAsked()
        => await Fails(Review("\"nothere.schema.json\""), asked: 0);

    [Test]
    [Arguments("not json at all")]
    [Arguments("""{"type": "object", "patternProperties": {}}""")]
    public async Task S610_AFileThatIsNoSchema_IsTheStepsError_AndTheModelIsNotAsked(string content)
    {
        File("bad.schema.json", content);

        await Fails(Review("\"bad.schema.json\""), asked: 0);
    }

    [Test]
    public async Task S611_TheFilesNameFromAVariable_IsRefused_AndTheModelIsNotAsked()
    {
        await Succeeds("variable.set(Name=%name%, Value=\"review.schema.json\")");

        await Fails(Review("%name%"), asked: 0);
    }

    // ── 12, 13: the cache ──

    private const string Kept = ", Cache=\"use\"";

    [Test]
    public async Task S612_AnAnswerKept_IsTheSameValue_AndAChangedFileAsksAgain()
    {
        await Succeeds(Review(rest: Kept));
        await Succeeds(Review(rest: Kept));

        await Assert.That(_model.CallCount).IsEqualTo(1);
        await Assert.That(await Type("review")).IsEqualTo("review");
        await Assert.That(await Type("review.score")).StartsWith("number");

        File("review.schema.json", ReviewFile.Replace("how good", "how very good"));
        await Succeeds(Review(rest: Kept));

        await Assert.That(_model.CallCount).IsEqualTo(2);
    }

    [Test]
    public async Task S613_AnAnswerThatDoesntFit_IsNeverKept()
    {
        Answers(DoesNotFit, Fits);

        await Fails(Review(rest: Kept + ", Limit={retry: 0}"), asked: 1);
        await Succeeds(Review(rest: Kept + ", Limit={retry: 0}"));

        await Assert.That(_model.CallCount).IsEqualTo(2);
        await Assert.That(await Text("review.score")).IsEqualTo("8");
    }

    [Test] // what was kept has no answer's text that reads (169)
    [Arguments("not an answer {")]
    [Arguments(null)]
    public async Task S612_AKeptAnswerWithNoTextThatReads_IsAskedAgain(string? raw)
    {
        await Succeeds(Review(rest: Kept));
        var all = await App.store.GetAll<global::app.type.item.@this>("LlmCache");
        var keys = ((global::app.type.item.list.@this)(await all.Value())!).Items(Ctx).Select(row => row.Name).ToList();
        await Assert.That(keys.Count).IsEqualTo(1);
        var entry = new Dictionary<string, object?> { ["Model"] = "made-up" };
        if (raw != null) entry["RawResponse"] = raw;
        await (await App.store.Set("LlmCache", keys[0], new global::app.data.@this("cache", entry, context: Ctx))).IsSuccess();

        await Succeeds(Review(rest: Kept));

        await Assert.That(_model.CallCount).IsEqualTo(2);
        await Assert.That(await Text("review.score")).IsEqualTo("8");
    }

    // ── 14 ──

    [Test]
    public async Task S614_TheValidator_IsAskedOnlyOfAnAnswerThatFits_AndTheySharetheRetries()
    {
        // the answer is the review, its score a number (169)
        await Goal("Check", "output.write(Data=\"got %response!type% %response.score% %response.score!type% %response.why%\")",
            "error.throw(Message=\"no\")");
        Listen();
        Answers(DoesNotFit, Fits);

        await Fails(Review(rest: ", Limit={retry: 1}, OnValidateResponse=goal.call(Name=\"Check\")"), asked: 2);

        await Assert.That(Output).Contains("got review 8 number").And.Contains("good");
        await Assert.That(Output).DoesNotContain("sent-7731");
    }

    [Test]
    public async Task S614_WithNoSchema_TheValidatorGetsTheText()
    {
        await Goal("Check", "output.write(Data=\"got %response!type% %response%\")");
        Listen();
        Answers("plain words");

        await Succeeds(Query("OnValidateResponse=goal.call(Name=\"Check\")"));

        await Assert.That(Output).Contains("got text plain words");
    }

    // ── 15: a continued query ──

    [Test]
    public async Task S615_AQueryThatContinuesOne_SendsItsSchema_AndChecksToo()
    {
        await Succeeds(Query("Schema=\"review.schema.json\"") + "; variable.set(Name=%first%, Value=%!data%)");
        Answers(DoesNotFit);

        await Fails(Query("Conversation={continue: %first%}, Limit={retry: 0}", "and again"), asked: 2);

        await Assert.That(_asked[1]).Contains("how good");
    }

    // ── 16 ──

    [Test]
    public async Task S616_TheAnswerHandedStraightToACall_IsAReviewThere()
    {
        await Goal("Show", "output.write(Data=\"%review!type% %review.score!type%\")");
        Listen();

        await Succeeds(Query("Schema=\"review.schema.json\"") + "; goal.call(Name=\"Show\", Parameter=[{review: %!data%}])");

        await Assert.That(Output).StartsWith("review number");
    }

    // ── 17: a tool's parameters ──

    [Test]
    public async Task S617_AToolsParameters_AreAsTheyWere_AndAListOfTextSaysItsRows()
    {
        Answers("done");
        global::app.data.@this Row(string name, string type, string? kind = null)
            => new(name, null, new global::app.type.@this(type, kind), context: Ctx);
        var action = new global::app.module.llm.query(Ctx)
        {
            Message = new List<global::app.module.llm.type.message.@this> { new() { Role = "user", Content = "go" } }.ToListData<global::app.module.llm.type.message.@this>(Ctx),
            Tool = new List<global::app.goal.step.action.@this>
            {
                global::PLang.Tests.Shared.Make.Tool(Ctx, "Echo", parameter:
                [
                    Row("t", "text"), Row("i", "number", "int"), Row("n", "number", "decimal"), Row("b", "bool"),
                    Row("l", "list"), Row("o", "dict"), Row("lt", "list", "text"), Row("d", "date"), Row("ti", "time"),
                ]),
            }.ToListData(Ctx),
        };
        await action.Attach(null, Ctx);

        await (await action.Start()).IsSuccess();

        var parameters = JsonNode.Parse(_asked[0])!["tools"]![0]!["function"]!["parameters"]!["properties"]!;
        foreach (var (name, type) in new[] { ("t", "string"), ("i", "integer"), ("n", "number"), ("b", "boolean"), ("l", "array"), ("o", "object"), ("lt", "array"), ("d", "string"), ("ti", "string") })
            await Assert.That($"{name}: {parameters[name]!["type"]}").IsEqualTo($"{name}: {type}");
        await Assert.That(parameters["lt"]!["items"]?["type"]?.GetValue<string>()).IsEqualTo("string");
        await Assert.That(parameters["d"]!["format"]?.GetValue<string>()).IsEqualTo("date");
        await Assert.That(parameters["ti"]!["format"]?.GetValue<string>()).IsEqualTo("time");
    }

    // ── 20: a schema beside another format (82) ──

    private const string ShortReview = "{name: \"dict\", schema: {score: \"number\"}}";

    [Test]
    [Arguments("\"review.schema.json\"")]
    [Arguments(ShortReview)]
    public async Task S620_AnotherFormatBesideASchema_IsRefused_AndTheModelIsNotAsked(string schema)
        => await Fails(Review(schema, ", Format=\"md\""), asked: 0);

    [Test]
    public async Task S620_AndAtTheBuild()
    {
        var (handler, error) = await global::PLang.Tests.Shared.Make.Action(Ctx, "llm", "query",
            ("Message", "review this"), ("Schema", "review.schema.json"), ("Format", "md")).Bind(Ctx);
        await Assert.That(error).IsNull();

        await (await ((global::app.module.IClass)handler!).Build()).IsFailure();
    }

    [Test]
    public async Task S620_FreeWords_AreSentWithWhateverFormatIsNamed()
    {
        Answers("```md\n# hi\n```");

        await Succeeds(Query("Schema=\"a title and one line\", Format=\"md\""));

        await Assert.That(Said()).Contains("a title and one line").And.Contains("md");
    }

    // ── 18: a secret field (stage 7) ──

    [Test]
    public async Task S618_ASensitiveField_IsASecret_AndTheModelIsToldItIsAText()
    {
        Answers("""{"key": "made-up-9931"}""");
        Listen();

        await Succeeds(Review("{name: \"dict\", schema: {key: \"sensitive\"}}"), "output.write(Data=%review.key%)");

        var said = Said();
        var key = JsonNode.Parse(said[said.IndexOf('{')..(said.LastIndexOf('}') + 1)])!["properties"]?["key"];
        await Assert.That(key).IsNotNull().Because(said);
        await Assert.That(key!["type"]?.GetValue<string>()).IsEqualTo("string");
        await Assert.That(key["format"]?.GetValue<string>()).IsEqualTo("sensitive");
        await Assert.That(Output).IsEqualTo("****\n");
    }

    // ── 19: the set takes its type from the answer, which is born once (168) ──

    [Test]
    public async Task S619_TheAnswerSetWithNoAs_IsAReview_BornOnce()
    {
        // a schema's name is no type in app.type, so it is bound on dict's (171): other dicts are born in the step too
        await Goal("Born", "output.write(Data=\"born %!event!data!type%;\")");
        Listen();

        await Succeeds("on.event(Event=%!app.type.dict.on.create%, When=after, Action=goal.call(Name=\"Born\"))",
            Review());

        await Assert.That(await Type("review")).IsEqualTo("review");
        await Assert.That(Times(Output, "born review;")).IsEqualTo(1).Because(Output);
    }

    // ── 21: an empty schema is none (101) ──

    [Test]
    public async Task S621_AnEmptySchema_IsNone_AtTheRun()
    {
        Answers("""{"score": 1}""");

        await Succeeds(Review("\"\""));

        await Assert.That(await Type("review")).StartsWith("text");
        await Assert.That(Messages(0).Count).IsEqualTo(1).Because(Said());
        await Assert.That(Said()).IsEqualTo("review this");
    }

    [Test]
    public async Task S621_AnEmptySchema_IsNone_AtTheBuild()
    {
        var (handler, error) = await global::PLang.Tests.Shared.Make.Action(Ctx, "llm", "query",
            ("Message", "review this"), ("Schema", "")).Bind(Ctx);
        await Assert.That(error).IsNull();

        var built = await ((global::app.module.IClass)handler!).Build();

        await built.IsSuccess();
        await Assert.That((await built.Value())?.ToString()).IsNotEqualTo("json");
    }

    // ── 22: a file that would send a secret's own value is refused (168) ──

    public static IEnumerable<(string word, string held)> Holding() =>
    [
        ("enum", "[\"made-up-1111\", \"made-up-2222\"]"),
        ("const", "\"made-up-1111\""),
        ("default", "\"made-up-1111\""),
        ("examples", "[\"made-up-1111\"]"),
    ];

    public static IEnumerable<(string word, string held, bool named)> HoldingHereOrInANamedFile() =>
        from holding in Holding() from named in new[] { false, true } select (holding.word, holding.held, named);

    // `pin.schema.json` holds it; the file asked for is that one, or one that names it
    private string Holds(string word, string held, bool named)
    {
        File("pin.schema.json", $$"""
            { "type": "object", "properties": { "pin": { "type": "string", "format": "sensitive", "{{word}}": {{held}} } } }
            """);
        if (!named) return "pin.schema.json";
        File("door.schema.json", """{ "type": "object", "properties": { "lock": { "$ref": "pin.schema.json" } } }""");
        return "door.schema.json";
    }

    [Test]
    [MethodDataSource(nameof(HoldingHereOrInANamedFile))]
    public async Task S622_ASecretsOwnValueInTheFile_IsRefused_AndTheModelIsNotAsked(string word, string held, bool named)
    {
        var file = Holds(word, held, named);

        var result = await Run(Review($"\"{file}\""));

        await Assert.That(result.Success).IsFalse().Because($"the file says the secret's {word}");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("pin").And.DoesNotContain("made-up");
        await Assert.That(_model.CallCount).IsEqualTo(0);
    }

    [Test]
    [MethodDataSource(nameof(Holding))]
    public async Task S622_TheSameFileInASet_IsAsBefore(string word, string held)
    {
        var file = Holds(word, held, named: false);

        await Succeeds($"variable.set(Name=%form%, Value={{pin: \"made-up-1111\"}}, Type=\"{file}\")");
    }

    [Test] // `examples` on the whole, which holds the field; a field sensitive by `$ref`, with a `const` in an `if` (169)
    [Arguments("""{ "type": "object", "examples": [ { "pin": "made-up-1111" } ], "properties": { "pin": { "type": "string", "format": "sensitive" } } }""")]
    [Arguments("""{ "type": "object", "properties": { "pin": { "$ref": "secretpin.schema.json" } }, "if": { "properties": { "pin": { "const": "made-up-1111" } } }, "then": { "required": ["pin"] } }""")]
    public async Task S622_ASecretsOwnValueElsewhereInTheFile_IsRefused(string content)
    {
        File("secretpin.schema.json", """{ "type": "string", "format": "sensitive" }""");
        File("pin.schema.json", content);

        var result = await Run(Review("\"pin.schema.json\""));

        await Assert.That(result.Success).IsFalse().Because("the file says the secret's own value");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("pin").And.DoesNotContain("made-up");
        await Assert.That(_model.CallCount).IsEqualTo(0);
    }

    [Test] // the examples stand on a plain field, which a file building on it says is a secret (170)
    public async Task S622_AnExampleOfAFieldAnotherFileMakesSecret_IsRefused()
    {
        File("person.schema.json", """
            { "type": "object", "properties": { "pin": { "type": "string", "examples": ["made-up-1111"] } } }
            """);
        File("employee.schema.json", """
            { "type": "object", "allOf": [ { "$ref": "person.schema.json" } ], "properties": { "pin": { "type": "string", "format": "sensitive" } } }
            """);

        var result = await Run(Review("\"employee.schema.json\""));

        await Assert.That(result.Success).IsFalse().Because("the file it builds on says the secret's own value");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("pin").And.DoesNotContain("made-up");
        await Assert.That(_model.CallCount).IsEqualTo(0);
    }

    [Test]
    public async Task S622_ASensitiveFieldsPatternAndDescription_AreSent()
    {
        File("pin.schema.json", """
            { "type": "object", "properties": { "pin": { "type": "string", "format": "sensitive", "pattern": "^made", "description": "the door code" } } }
            """);
        Answers("""{"pin": "made-up-1"}""");

        await Succeeds(Review("\"pin.schema.json\""));

        await Assert.That(Said()).Contains("^made").And.Contains("the door code");
    }

    // ── 26: nothing of the answer is in an error (169) ──

    private static string SeenError(string rest)
        => Query($"Schema=\"review.schema.json\"{rest}")
            + "; on.error(Recovery=[variable.set(Name=%seen%, Value=\"%!error% %!error.Message% %!error.Detail%\")])";

    [Test]
    [Arguments(DoesNotFit)]
    [Arguments("I liked it, sent-7731, 4411")]
    public async Task S626_NothingOfTheAnswer_IsInTheError(string answer)
    {
        Answers(answer);

        await Succeeds(SeenError(", Limit={retry: 0}"));

        var seen = await Text("seen");
        await Assert.That(seen).IsNotNull().And.IsNotEqualTo("");
        // every part of the record but its id and its time, which digits of their own may spell "4411" in
        var searched = System.Text.RegularExpressions.Regex.Replace(seen!, "\"(id|createdUtc)\":\"[^\"]*\"", "");
        await Assert.That(searched).DoesNotContain("sent-7731").And.DoesNotContain("4411");
    }

    [Test]
    public async Task S626_NorInTheToolLimitsError()
    {
        _model.Handler = _ => Task.FromResult(LlmTestHelper.JsonResponse(
            LlmTestHelper.MakeToolCallResponse(("call_1", "Echo", """{"said": "sent-7731"}"""))));

        var result = await Limited(new global::app.type.@this("text"));

        await Assert.That(result.Success).IsFalse().Because("there is no answer that fits");
        await Ctx.Variable.Set("error", result.Error);
        await Succeeds("variable.set(Name=%seen%, Value=\"%error% %error.Message% %error.Detail%\")");
        await Assert.That((await Text("seen"))!).DoesNotContain("sent-7731");
    }

    // ── 29: with no retry named, a step asks once more (172) ──

    private const string Checked = "OnValidateResponse=goal.call(Name=\"Check\")";

    [Test]
    [Arguments("", 2)]
    [Arguments(", Limit={token: 4000}", 2)]
    [Arguments(", Limit={retry: 0}", 1)]
    public async Task S629_ASchemaAndAnAnswerThatNeverFits(string limit, int asked)
    {
        Answers(DoesNotFit);
        Listen();

        await Fails(Review(rest: limit), asked);

        await Assert.That(Output).DoesNotContain("retry");
    }

    [Test]
    [Arguments("", 2)]
    [Arguments(", Limit={token: 4000}", 2)]
    [Arguments(", Limit={retry: 0}", 1)]
    public async Task S629_AValidatingGoalThatAlwaysSaysNo_WithNoSchema(string limit, int asked)
    {
        await Goal("Check", "error.throw(Message=\"no\")");
        Answers("plain words");
        Listen();

        await Fails(Query(Checked + limit), asked);

        await Assert.That(Output).DoesNotContain("retry");
    }

    [Test]
    public async Task S629_DebugHasTheRetry()
    {
        await Goal("Check", "error.throw(Message=\"no\")");
        Answers("plain words");
        await Debugging();
        Listen();

        await Fails(Query(Checked), asked: 2);

        await Assert.That(Output).DoesNotContain("retry");
        await Assert.That(Debugged).Contains("retry");
    }

    // ── 30: what stage 6's code read found (173) ──

    [Test]
    public async Task S630_AnAnswersSchemaNamedAgain_BesideMd_IsRefused()
    {
        await Succeeds(Review());

        var result = await Run(Query("Schema=%review!Schema%, Format=\"md\"", "again"));

        await Assert.That(result.Success).IsFalse().Because("a schema is asked for as json");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(_model.CallCount).IsEqualTo(1);
    }

    [Test]
    public async Task S630_FormatJsonInCapitals_BesideASchema_IsJson()
    {
        await Succeeds(Review(rest: ", Format=\"JSON\""));

        await Assert.That(Said()).StartsWith(Said3);
        await Assert.That(await Type("review")).IsEqualTo("review");
    }

    [Test]
    public async Task S630_DictInCapitals_AsTheName_IsASchema()
    {
        Answers("""{"score": "not one"}""");

        var result = await Run(Review("{name: \"Dict\", schema: {score: \"number\"}}", ", Limit={retry: 0}"));

        await Assert.That(result.Success).IsFalse().Because("score is no number, so it was checked");
        await Assert.That(result.Error!.Key).IsEqualTo("ValidationError").Because(result.Error.Message);
    }

    [Test]
    public async Task S630_AToolsParameterOfASchemaFile_SendsNoRef()
    {
        File("name.schema.json", """{ "type": "string" }""");
        File("reader.schema.json", """{ "type": "object", "properties": { "name": { "$ref": "name.schema.json" } } }""");
        // the type as one a value of the file has, read; the bare file's name makes none
        await Succeeds("variable.set(Name=%read%, Value={name: \"x\"}, Type=\"reader.schema.json\")");
        var type = (await Ctx.Variable.Get("read"))!.Type;
        Answers("done");
        var action = new global::app.module.llm.query(Ctx)
        {
            Message = new List<global::app.module.llm.type.message.@this> { new() { Role = "user", Content = "go" } }.ToListData<global::app.module.llm.type.message.@this>(Ctx),
            Tool = new List<global::app.goal.step.action.@this>
            {
                global::PLang.Tests.Shared.Make.Tool(Ctx, "Echo", parameter:
                [
                    new global::app.data.@this("r", null, type, context: Ctx),
                ]),
            }.ToListData(Ctx),
        };
        await action.Attach(null, Ctx);

        await (await action.Start()).IsSuccess();

        var parameters = JsonNode.Parse(_asked[0])!["tools"]![0]!["function"]!["parameters"]!;
        // an object, and nothing more of the file
        await Assert.That(parameters["properties"]!["r"]?["type"]?.GetValue<string>()).IsEqualTo("object");
        await Assert.That(parameters.ToJsonString()).DoesNotContain("$ref");
    }

    // ── 27: a continued query that names its own format (170) ──

    [Test]
    public async Task S627_AContinuedQueryThatAsksForMd_SendsNoSchema_AndAnswersMd()
    {
        await Succeeds(Query("Schema=\"review.schema.json\"") + "; variable.set(Name=%first%, Value=%!data%)");
        Answers("```md\n# hi\n```");

        await Succeeds(Query("Conversation={continue: %first%}, Format=\"md\"", "and again")
            + "; variable.set(Name=%out%, Value=%!data%)");

        // the one it continues did send the file, so its absence from this one says something
        await Assert.That(_asked[0]).Contains("how good");
        await Assert.That(Messages(1).Last()).Contains("and again");
        await Assert.That(Said(1)).Contains("md").And.DoesNotContain("how good");
        await Assert.That(await Type("out")).IsEqualTo("text<md>");
    }

    // ── stage 7, 13 to 16 (169): an llm step whose schema has a sensitive field ──

    private const string Pw = "made-up-pw-551";
    private const string Login = "{\"user\": \"eva\", \"password\": \"" + Pw + "\"}";
    private System.IO.MemoryStream? _debug;

    private void SecretFile()
        => File("login.schema.json", """
            { "type": "object", "properties": { "user": { "type": "string" }, "password": { "type": "string", "format": "sensitive" } },
              "required": ["user", "password"] }
            """);

    private static string Ask(string rest = "") => Review("\"login.schema.json\"", rest);

    // debug shows the model's response, into a channel the test reads
    private async Task Debugging()
    {
        _debug = new System.IO.MemoryStream();
        var system = App.actor.list.System;
        system.Channel.Register(new global::app.channel.type.stream.@this(system.Channel,
            global::app.channel.list.@this.Debug, _debug,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        App.debug = new global::app.module.debug.@this(App.type.list[typeof(global::app.module.debug.@this)]);
        var llm = new Dictionary<string, object?> { ["llm"] = new Dictionary<string, object?> { ["response"] = true } };
        await system.Setting.Flag("debug.setting", llm, system.Context);
        await App.actor.list.User.Setting.Flag("debug.setting", llm, Ctx);
    }

    private string Debugged => System.Text.Encoding.UTF8.GetString(_debug!.ToArray());

    [Test]
    [Arguments("%review!RawResponse%")]
    [Arguments("%review!Messages[1].Content%")] // the answer's turn; a turn written whole is `{}`
    public async Task S713_TheAnswersTextAndTurns_ShowTheFieldMasked_AndTheRest(string shown)
    {
        SecretFile();
        Answers(Login);
        Listen();

        await Succeeds(Ask(), $"output.write(Data={shown})");

        await Assert.That(Output).Contains("eva").And.Contains("****").And.DoesNotContain(Pw);
    }

    [Test]
    public async Task S713_DebugsResponse_ShowsTheFieldMasked_AndTheRest()
    {
        SecretFile();
        Answers(Login);
        await Debugging();

        await Succeeds(Ask());

        await Assert.That(Debugged).Contains("LLM RESPONSE").And.Contains("eva").And.Contains("****").And.DoesNotContain(Pw);
    }

    [Test]
    public async Task S713_TheKeptAnswer_GivesTheFieldBack()
    {
        SecretFile();
        Answers(Login);

        await Succeeds(Ask(Kept));
        await Succeeds(Ask(Kept), "file.save(Path=\"/out.txt\", Value=%review.password%)");

        await Assert.That(_model.CallCount).IsEqualTo(1);
        await Assert.That(await Type("review.password")).IsEqualTo("sensitive");
        await Assert.That(System.IO.File.ReadAllText(At("out.txt"))).IsEqualTo(Pw);
    }

    [Test]
    public async Task S713_AQueryThatContinuesIt_DoesNotSendTheSecret()
    {
        SecretFile();
        Answers(Login);

        await Succeeds(Ask(), Query("Conversation={continue: %review%}", "and again"));

        await Assert.That(_asked[1]).Contains("eva").And.Contains("****").And.DoesNotContain(Pw);
    }

    [Test] // the key twice; the field under a name the schema lacks; its letters written as \u
    [Arguments("{\"user\": \"eva\", \"password\": \"made-up-pw-550\", \"password\": \"made-up-pw-551\"}")]
    [Arguments("{\"user\": \"eva\", \"pass\": \"made-up-pw-551\", \"password\": \"made-up-pw-550\"}")]
    [Arguments("{\"user\": \"eva\", \"password\": \"\\u006d\\u0061\\u0064\\u0065-up-pw-551\"}")]
    public async Task S714_NothingOfItShowsAnywhere(string answer)
    {
        SecretFile();
        Answers(answer);
        await Debugging();
        Listen();

        // it may be taken or refused: whichever, what is shown holds none of it
        var result = await Run(Ask(", Limit={retry: 0}"));
        if (result.Success)
            await Succeeds("output.write(Data=%review!RawResponse%)", "output.write(Data=%review!Messages[1].Content%)",
                "output.write(Data=%review%)");

        var shown = Debugged + Output + result.Error?.Message;
        await Assert.That(Debugged).Contains("LLM RESPONSE");
        await Assert.That(shown).DoesNotContain("-up-pw-55");
    }

    [Test]
    [Arguments("{\"password\": \"made-up-pw-551\"}")]
    [Arguments("the password is made-up-pw-551")]
    public async Task S715_AnAnswerThatDoesntFit_OrIsNoJson_IsShownMaskedWhole(string answer)
    {
        SecretFile();
        Answers(answer);
        await Debugging();

        await Succeeds(Query("Schema=\"login.schema.json\", Limit={retry: 0}")
            + "; on.error(Recovery=[variable.set(Name=%seen%, Value=\"%!error% %!error.Detail%\")])");

        const string open = "=== LLM RESPONSE ===", close = "=== END LLM RESPONSE ===";
        await Assert.That(Debugged).Contains(open);
        var from = Debugged.IndexOf(open) + open.Length;
        await Assert.That(Debugged[from..Debugged.IndexOf(close, from)].Trim()).IsEqualTo("****");
        await Assert.That(Debugged).DoesNotContain(Pw);
        await Assert.That((await Text("seen"))!).DoesNotContain(Pw);
    }

    [Test] // the model's `****` is taken; the password is one nobody holds (178)
    public async Task S716_TheMaskAsTheModelsAnswer_IsTaken_AndThePasswordStopsWhereUsed()
    {
        SecretFile();
        Answers("""{"user": "eva", "password": "****"}""");

        await Succeeds(Ask());

        await Assert.That(_model.CallCount).IsEqualTo(1);
        await Assert.That(await Text("review.user")).IsEqualTo("eva");
        var used = await Run("file.save(Path=\"/out.txt\", Value=%review.password%)");
        await Assert.That(used.Success).IsFalse().Because("there is no password to give");
        await Assert.That(used.Error!.Key).IsEqualTo("SecretHidden").Because(used.Error.Message);
    }

    [Test]
    public async Task S716_AFormSentWithTheMask_IsTaken()
    {
        SecretFile();

        await Succeeds("variable.set(Name=%form%, Value={user: \"eva\", password: \"****\"}, Type=\"login.schema.json\")");
    }

    // ── 17: debug shows each answer when it comes, also a refused one (178) ──

    // what debug showed as the model's answers, one per block
    private List<string> Responses() => Debugged.Split("=== LLM RESPONSE ===").Skip(1)
        .Select(block => block.Split("=== END LLM RESPONSE ===")[0].Trim()).ToList();

    [Test]
    public async Task S717_DebugShowsARefusedAnswer_AndTheNext_WithASchema()
    {
        Answers(DoesNotFit, Fits);
        await Debugging();

        await Succeeds(Review());

        var shown = Responses();
        await Assert.That(shown.Count).IsEqualTo(2).Because(Debugged);
        await Assert.That(shown[0]).Contains("sent-7731");
        await Assert.That(shown[1]).Contains("good");
    }

    [Test]
    public async Task S717_DebugShowsEachRefusedAnswer_WithOnlyAValidatingGoal()
    {
        await Goal("Check", "error.throw(Message=\"no\")");
        Answers("first words", "second words");
        await Debugging();

        await Fails(Query(Checked), asked: 2);

        var shown = Responses();
        await Assert.That(shown.Count).IsEqualTo(2).Because(Debugged);
        await Assert.That(shown[0]).Contains("first words");
        await Assert.That(shown[1]).Contains("second words");
    }

    // ── 23: what is a schema, and what is free words (168) ──

    [Test]
    public async Task S623_ADictThatOnlyLooksLikeAType_IsFreeWords()
    {
        Answers("""{"anything": "goes"}""");

        await Succeeds(Review("{name: \"the person's name\", kind: \"adult or child\"}"));

        await Assert.That(Said()).IsEqualTo(Said3 + """{"name":"the person\u0027s name","kind":"adult or child"}""");
    }

    [Test] // a file's name said as a type's name is the file, as the bare name is (170)
    public async Task S623_AFilesNameAsTheSchemasName_IsThatSchema()
    {
        await Succeeds(Review("{name: \"review.schema.json\"}"));

        await Assert.That(await Type("review")).IsEqualTo("review");
        await Assert.That(await Type("review.score")).StartsWith("number");
    }

    [Test] // an object is a schema only when its name is `list` or `dict` (170)
    public async Task S623_ADictWithASchemaKey_UnderAnotherName_IsFreeWords()
    {
        Answers("""{"anything": "goes"}""");

        await Succeeds(Review("{name: \"the table's name\", schema: \"its columns\", rows: \"how many\"}"));

        await Assert.That(Said()).StartsWith(Said3).And.Contains("its columns").And.Contains("how many");
        await Assert.That(_model.CallCount).IsEqualTo(1);
    }

    [Test]
    [Arguments("{name: \"dict\", schema: {score: \"nmber\"}}", "nmber")]
    [Arguments("{name: \"dict\", kind: \"nmber\"}", "nmber")]
    [Arguments("{name: \"dict\", schema: {score: \"number\"}, title: \"x\"}", "title")]
    public async Task S623_ATypeThatIsMeant_AndWrong_IsAnError_AndTheModelIsNotAsked(string schema, string named)
    {
        var result = await Run(Review(schema));

        await Assert.That(result.Success).IsFalse().Because($"{named} is wrong in it");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains(named);
        await Assert.That(_model.CallCount).IsEqualTo(0);
    }

    // ── 24: the tool limit (168) ──

    private void AsksForAToolForEver()
        => _model.Handler = _ => Task.FromResult(LlmTestHelper.JsonResponse(
            LlmTestHelper.MakeToolCallResponse(("call_1", "Echo", "{}"))));

    // formal takes no action as a value, so the query is made here
    private async Task<global::app.data.@this> Limited(global::app.type.@this? schema = null)
    {
        await Goal("Echo", "output.write(Data=\"echo\")");
        var action = new global::app.module.llm.query(Ctx)
        {
            Message = new List<global::app.module.llm.type.message.@this> { new() { Role = "user", Content = "go" } }.ToListData<global::app.module.llm.type.message.@this>(Ctx),
            Tool = new List<global::app.goal.step.action.@this> { global::PLang.Tests.Shared.Make.Call(Ctx, "Echo") }.ToListData(Ctx),
            Limit = new global::app.module.llm.type.limit.@this(16000, 1, 0),
            Schema = schema == null ? null! : new global::app.data.@this("Schema", "review.schema.json", context: Ctx),
        };
        await action.Attach(null, Ctx);
        return await action.Start();
    }

    [Test]
    public async Task S624_TheToolLimit_WithASchema_IsAnError()
    {
        AsksForAToolForEver();

        var result = await Limited(new global::app.type.@this("text"));

        await Assert.That(result.Success).IsFalse().Because("there is no answer that fits");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
    }

    [Test]
    public async Task S624_TheToolLimit_WithNoSchema_IsTruncated_AsBefore()
    {
        AsksForAToolForEver();

        var result = await Limited();

        await result.IsSuccess();
        await Assert.That((await result.Opened("Truncated"))).IsEqualTo(true);
    }

    // ── stage 8, row 38 (225): an answer too deep to check is never taken for a checked one. It comes from outside ──

    private async Task TooDeep(int deep, int nots, bool onASmallStack)
    {
        SchemaUncheckedTests.Schemas(File, nots);
        Answers(SchemaUncheckedTests.Node(deep));
        await App.type.list.schema.Load("node.schema.json", Ctx);
        Listen();
        await Goal("Try", Review("\"node.schema.json\"", ", Limit={retry: 0}"));
        const string caught = "goal.call(Name=\"Try\"); on.error(Recovery=[variable.set(Name=%message%, Value=%!error.message%), "
            + "variable.set(Name=%shown%, Value=\"%!error%\"), variable.set(Name=%problems%, Value=%!error.validation.list%)])";

        var result = onASmallStack ? await SchemaUncheckedTests.OnASmallStack(() => Run(caught)) : await Run(caught);

        await Assert.That(result.Success).IsTrue().Because($"`on error` catches it: {Why(result)}");
        await Assert.That(await IsSet("message")).IsTrue().Because("the step should stop");
        // said by the error itself or by what it lists
        await Assert.That(await Held("message") + await Held("problems")).Contains("deep");
        await Assert.That(await IsSet("review")).IsFalse();
        await Succeeds("output.write(Data=%shown%)", "output.write(Data=%message%)", "output.write(Data=%problems%)");
        await Assert.That(Output).DoesNotContain(SchemaUncheckedTests.Secret);
    }

    [Test]
    public async Task S838_AnAnswerPast64_Stops() => await TooDeep(deep: 70, nots: 2, onASmallStack: false);

    [Test, Explicit]
    public async Task S838_AnAnswerOutOfStack_Inside() => await TooDeep(deep: 50, nots: 20, onASmallStack: true);

    private static readonly Together Deep = new(typeof(SchemaLlmTests), 1L << 31,
        nameof(S838_AnAnswerOfSecuritysSize_Inside), nameof(S838_AnAnswerOutOfStack_Inside));

    [Test] // security's size, which runs out whichever thread the answer is checked on
    public async Task S838_AnAnswerOfSecuritysSize_Stops()
        => await Deep.Passed(nameof(S838_AnAnswerOfSecuritysSize_Inside));

    [Test, Explicit]
    public async Task S838_AnAnswerOfSecuritysSize_Inside() => await TooDeep(deep: 58, nots: 54, onASmallStack: false);

    [Test]
    public Task S838_AnAnswerOutOfStack_Stops()
        => Deep.Passed(nameof(S838_AnAnswerOutOfStack_Inside));

    // ── 25: the answer says which schema it was asked with (168) ──

    [Test]
    [Arguments("\"review.schema.json\"", "review")]
    [Arguments("\"a score and why\"", "a score and why")]
    public async Task S625_TheAnswersSchema_IsItsName_OrTheWords(string schema, string said)
    {
        await Succeeds(Review(schema));

        await Assert.That(await Text("review!Schema")).IsEqualTo(said);
    }
}
