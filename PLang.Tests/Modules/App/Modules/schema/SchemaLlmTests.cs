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

    // ── 14 ──

    [Test]
    public async Task S614_TheValidator_IsAskedOnlyOfAnAnswerThatFits_AndTheySharetheRetries()
    {
        await Goal("Check", "output.write(Data=%response%)", "error.throw(Message=\"no\")");
        Listen();
        Answers(DoesNotFit, Fits);

        await Fails(Review(rest: ", Limit={retry: 1}, OnValidateResponse=goal.call(Name=\"Check\")"), asked: 2);

        await Assert.That(Output).Contains("\"why\": \"good\"");
        await Assert.That(Output).DoesNotContain("sent-7731");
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
        var key = JsonNode.Parse(said[said.IndexOf('{')..(said.LastIndexOf('}') + 1)])!["properties"]!["key"]!;
        await Assert.That(key["type"]?.GetValue<string>()).IsEqualTo("string");
        await Assert.That(key["format"]?.GetValue<string>()).IsEqualTo("sensitive");
        await Assert.That(Output).IsEqualTo("****\n");
    }

    // ── 19: the set takes its type from the answer, which is born once (168) ──

    [Test]
    public async Task S619_TheAnswerSetWithNoAs_IsAReview_BornOnce()
    {
        await Goal("Born", "output.write(Data=\"born\")");
        Listen();

        await Succeeds("on.event(Event=%!app.type[\"review\"].on.create%, When=after, Action=goal.call(Name=\"Born\"))",
            Review());

        await Assert.That(await Type("review")).IsEqualTo("review");
        await Assert.That(Times(Output, "born")).IsEqualTo(1);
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

    // ── 23: what is a schema, and what is free words (168) ──

    [Test]
    public async Task S623_ADictThatOnlyLooksLikeAType_IsFreeWords()
    {
        Answers("""{"anything": "goes"}""");

        await Succeeds(Review("{name: \"the person's name\", kind: \"adult or child\"}"));

        await Assert.That(Said()).IsEqualTo(Said3 + """{"name":"the person\u0027s name","kind":"adult or child"}""");
    }

    [Test]
    [Arguments("{name: \"dict\", schema: {score: \"nmber\"}}")]
    [Arguments("{name: \"dict\", kind: \"nmber\"}")]
    public async Task S623_ATypeThatIsMeant_AndMisspelt_IsAnError_AndTheModelIsNotAsked(string schema)
    {
        var result = await Run(Review(schema));

        await Assert.That(result.Success).IsFalse().Because("nmber is no type");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("nmber");
        await Assert.That(_model.CallCount).IsEqualTo(0);
    }

    // ── 24: the tool limit (168) ──

    private void AsksForAToolForEver()
        => _model.Handler = _ => Task.FromResult(LlmTestHelper.JsonResponse(
            LlmTestHelper.MakeToolCallResponse(("call_1", "Echo", "{}"))));

    private static string Limited(string rest = "")
        => Query($"Tool=[goal.call(Name=\"Echo\")], Limit={{tool: 1}}{rest}");

    [Test]
    public async Task S624_TheToolLimit_WithASchema_IsAnError_AndNothingIsSet()
    {
        await Goal("Echo", "output.write(Data=\"echo\")");
        AsksForAToolForEver();

        var result = await Run(Limited(", Schema=\"review.schema.json\"") + "; variable.set(Name=%review%, Value=%!data%)");

        await Assert.That(result.Success).IsFalse().Because("there is no answer that fits");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(await IsSet("review")).IsFalse();
    }

    [Test]
    public async Task S624_TheToolLimit_WithNoSchema_IsTruncated_AsBefore()
    {
        await Goal("Echo", "output.write(Data=\"echo\")");
        AsksForAToolForEver();

        await Succeeds(Limited() + "; variable.set(Name=%cut%, Value=%!data!Truncated%)");

        await Assert.That(await Text("cut")).IsEqualTo("true");
    }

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
