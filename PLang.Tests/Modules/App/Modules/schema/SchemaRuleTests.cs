using System.Net;
using app.module.http.code;

namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 2, rows 1-6: each word, what fits, what doesn't, and the edge.</summary>
public class SchemaRuleTests : SchemaRuleFixture
{
    // ── 1: each word ──

    [Test]
    [Arguments("{\"type\": \"string\", \"minLength\": 1}", "\"a\"")]
    [Arguments("{\"type\": \"string\", \"maxLength\": 18}", "\"abcdefghijklmnopqr\"")]
    [Arguments("{\"type\": \"string\", \"pattern\": \"^[0-9]{3}$\"}", "\"123\"")]
    [Arguments("{\"type\": \"integer\", \"minimum\": 18}", "18")]
    [Arguments("{\"type\": \"integer\", \"maximum\": 100}", "100")]
    [Arguments("{\"type\": \"integer\", \"exclusiveMinimum\": 18}", "19")]
    [Arguments("{\"type\": \"integer\", \"exclusiveMaximum\": 100}", "99")]
    [Arguments("{\"type\": \"integer\", \"multipleOf\": 5}", "15")]
    [Arguments("{\"type\": \"number\", \"minimum\": 1.5}", "\"1.5\"")]
    [Arguments("{\"type\": \"string\", \"enum\": [\"Red\", \"Green\"]}", "\"Red\"")]
    [Arguments("{\"type\": \"integer\", \"enum\": [1, 2]}", "2")]
    [Arguments("{\"type\": \"string\", \"const\": \"Yes\"}", "\"Yes\"")]
    [Arguments("{\"type\": \"array\", \"minItems\": 2}", "[1, 2]")]
    [Arguments("{\"type\": \"array\", \"maxItems\": 2}", "[1, 2]")]
    [Arguments("{\"type\": \"array\", \"uniqueItems\": true}", "[\"a\", \"A\"]")]
    [Arguments("{\"type\": \"array\", \"items\": {\"type\": \"integer\", \"minimum\": 1}}", "[1, \"2\"]")]
    [Arguments("{\"type\": \"object\", \"minProperties\": 1}", "{a: 1}")]
    [Arguments("{\"type\": \"object\", \"maxProperties\": 1}", "{a: 1}")]
    [Arguments("{\"type\": \"object\", \"additionalProperties\": {\"type\": \"integer\"}}", "{a: \"1\"}")]
    public async Task S201_AValueThatFits_IsMade(string field, string value)
        => await Fits(field, value);

    [Test]
    [Arguments("{\"type\": \"string\", \"minLength\": 1}", "\"\"", "minLength", "1")]
    [Arguments("{\"type\": \"string\", \"maxLength\": 18}", "\"abcdefghijklmnopqrs\"", "maxLength", "18")]
    [Arguments("{\"type\": \"string\", \"pattern\": \"^[0-9]{3}$\"}", "\"sent-7731\"", "pattern", "^[0-9]{3}$")]
    [Arguments("{\"type\": \"integer\", \"minimum\": 18}", "17", "minimum", "18")]
    [Arguments("{\"type\": \"integer\", \"maximum\": 100}", "101", "maximum", "100")]
    [Arguments("{\"type\": \"integer\", \"exclusiveMinimum\": 18}", "18", "exclusiveMinimum", "18")]
    [Arguments("{\"type\": \"integer\", \"exclusiveMaximum\": 100}", "100", "exclusiveMaximum", "100")]
    [Arguments("{\"type\": \"integer\", \"multipleOf\": 5}", "17", "multipleOf", "5")]
    [Arguments("{\"type\": \"string\", \"enum\": [\"Red\", \"Green\"]}", "\"sent-7731\"", "enum", "Green")]
    [Arguments("{\"type\": \"integer\", \"enum\": [1, 2]}", "3", "enum", "2")]
    [Arguments("{\"type\": \"string\", \"const\": \"Yes\"}", "\"sent-7731\"", "const", "Yes")]
    [Arguments("{\"type\": \"array\", \"minItems\": 2}", "[1]", "minItems", "2")]
    [Arguments("{\"type\": \"array\", \"maxItems\": 2}", "[1, 2, 3]", "maxItems", "2")]
    [Arguments("{\"type\": \"array\", \"uniqueItems\": true}", "[\"sent-7731\", \"sent-7731\"]", "uniqueItems", "")]
    [Arguments("{\"type\": \"object\", \"minProperties\": 1}", "{}", "minProperties", "1")]
    [Arguments("{\"type\": \"object\", \"maxProperties\": 1}", "{a: 1, b: 2}", "maxProperties", "1")]
    public async Task S201_AValueThatDoesnt_IsAProblem(string field, string value, string word, string allowed)
        => await Breaks(field, value, word, allowed, sent: value.Contains("sent-7731") ? ["sent-7731"] : []);

    [Test]
    [Arguments("{\"type\": \"array\", \"items\": {\"type\": \"integer\", \"minimum\": 1}}", "[1, 0]", "v[1]", "minimum")]
    [Arguments("{\"type\": \"object\", \"additionalProperties\": {\"type\": \"integer\"}}", "{a: \"sent-7731\"}", "v.a", "type")]
    public async Task S201_ARuleInside_NamesWhereItStands(string field, string value, string at, string word)
        => await Breaks(field, value, word, at: at, sent: ["sent-7731"]);

    [Test] // mine: the words that are read and not used
    public async Task Mine_WordsThatSayNothingAboutTheValue_AreTaken()
    {
        File(Rule, """
            { "$schema": "https://json-schema.org/draft/2020-12/schema", "$id": "https://api.test/x", "$comment": "c",
              "title": "t", "description": "d", "examples": [{}], "deprecated": false, "readOnly": false,
              "writeOnly": false, "type": "object", "properties": { "v": { "type": "string", "title": "v" } } }
            """);

        await Made("{v: \"a\"}", Rule);

        await Assert.That(await Text("form.v")).IsEqualTo("a");
    }

    // mine (plan, "No type given: the words say it")
    [Test]
    public async Task Mine_WithNoType_TheWordsSayIt()
        => await Breaks("{\"minLength\": 2}", "\"a\"", "minLength", "2");

    [Test]
    [Arguments("1")]
    [Arguments("\"a\"")]
    public async Task Mine_WithOnlyEnum_AnyTypeIsTaken(string value)
        => await Fits("{\"enum\": [1, \"a\"]}", value);

    [Test]
    public async Task Mine_WordsOfTwoTypes_AreAnErrorInTheFile()
        => await FileRefused("{\"minLength\": 1, \"minimum\": 1}", Rule, "minimum");

    [Test] // mine (plan, "default"): a default that breaks its own field's rules
    public async Task Mine_ADefaultThatBreaksTheRules_IsAnErrorInTheFile()
        => await FileRefused("{\"type\": \"integer\", \"minimum\": 18, \"default\": 5}", Rule, "default");

    // ── 2 ──

    [Test]
    public async Task S202_PointThree_IsAMultipleOfPointOne()
        => await Fits("{\"type\": \"number\", \"multipleOf\": 0.1}", "0.3");

    [Test]
    public async Task S202_PointThreeFive_IsNot()
        => await Breaks("{\"type\": \"number\", \"multipleOf\": 0.1}", "0.35", "multipleOf", "0.1");

    // ── 3 ──

    [Test]
    public async Task S203_APattern_FindsAnywhere()
        => await Fits("{\"type\": \"string\", \"pattern\": \"b+\"}", "\"abbbc\"");

    [Test]
    public async Task S203_AnAnchoredPattern_DoesNot()
        => await Breaks("{\"type\": \"string\", \"pattern\": \"^b+$\"}", "\"abbbc\"", "pattern", "^b+$", sent: ["abbbc"]);

    [Test]
    public async Task S203_ALookahead_IsAnErrorInTheFile()
        => await FileRefused("{\"type\": \"string\", \"pattern\": \"a(?=b)\"}", Rule, "pattern");

    // ── 3a: a pattern means what json schema says, where .NET takes more (54) ──

    private const string ArabicDigits = "\u0661\u0662";

    private static string Patterned(string pattern)
        => "{\"type\": \"string\", \"pattern\": " + System.Text.Json.JsonSerializer.Serialize(pattern) + "}";

    [Test]
    [Arguments(@"^\d+$", "12")]
    [Arguments(@"^\w+$", "a_B1")]
    [Arguments(@"^.+$", "a \u00fe")]
    [Arguments(@"^\D+$", ArabicDigits)]        // no digit of json schema's
    [Arguments(@"^\W+$", "\u00fe")]
    [Arguments(@"^[\d-]+$", "1-2")]
    [Arguments(@"^[^\d]+$", ArabicDigits)]
    [Arguments(@"^[\D]+$", ArabicDigits)]
    [Arguments(@"^[\W]+$", "\u00fe")]
    [Arguments(@"^\p{L}+$", "\u00de\u00f3r")]
    [Arguments(@"^a\.[.]$", "a..")]            // mine: a dot that is a dot stays one
    public async Task S203a_WhatJsonSchemaTakes_Fits(string pattern, string text)
    {
        // held as sent, never written in a step
        await Ctx.Variable.Set("s", text);

        await Fits(Patterned(pattern), "%s%");
    }

    [Test]
    [Arguments(@"^\d+$", ArabicDigits)]
    [Arguments(@"^\w+$", "\u00fe")]
    [Arguments(@"^.+$", "a\rb")]
    [Arguments(@"^.+$", "a\nb")]
    [Arguments(@"^.+$", "a\u2028b")]
    [Arguments(@"^.+$", "a\u2029b")]
    [Arguments(@"^\D+$", "1")]
    [Arguments(@"^\W+$", "a")]
    [Arguments(@"^[\d-]+$", ArabicDigits)]
    [Arguments(@"^[^\d]+$", "1")]
    [Arguments(@"^[\w.]+$", "\u00fe")]
    [Arguments(@"^[^\W]+$", "\u00fe")]
    [Arguments(@"^a$", "a\n")]                 // mine: `$` is the very end
    public async Task S203a_WhatJsonSchemaKeepsOut_IsAProblem(string pattern, string text)
    {
        await Ctx.Variable.Set("s", text);

        await Breaks(Patterned(pattern), "%s%", "pattern");
    }

    // ── 4a: a uri has no line break or space, an email has a length (58) ──

    [Test]
    [Arguments("https://api.test/a\n")]
    [Arguments("https://api.test/a\r")]
    [Arguments("https://api.test/a\nb")]
    [Arguments("https://api.test/a b")]
    [Arguments("https://api.test/a ")]
    [Arguments("https://api.test/a\u00A0b")]
    [Arguments("https://api.test/a\u2028b")]
    [Arguments("https://api.test/a\u0090b")]
    public async Task S204_AUriWithALineBreakOrASpace_IsAProblem(string uri)
    {
        await Ctx.Variable.Set("s", uri);

        await Breaks("{\"type\": \"string\", \"format\": \"uri\"}", "%s%", "format");
    }

    private static string Address(int length) => new string('a', length - "@example.com".Length) + "@example.com";

    private const string Email = "{\"type\": \"string\", \"format\": \"email\"}";

    [Test]
    public async Task S204_AnEmailOf254Characters_Fits() => await Fits(Email, $"\"{Address(254)}\"");

    [Test]
    public async Task S204_AnEmailOf255Characters_IsAProblem() => await Breaks(Email, $"\"{Address(255)}\"", "format");

    // ── 4: format ──

    [Test]
    [Arguments("date-time", "2026-12-24T10:00:00Z", "datetime")]
    [Arguments("date", "2026-12-24", "date")]
    [Arguments("time", "12:30:00", "time")]
    [Arguments("duration", "P1D", "duration<iso>")]
    [Arguments("uuid", "9b2e3c1a-1f0e-4d7a-9c3b-2a1f0e4d7a9c", "guid")]
    [Arguments("email", "jon@example.com", "text")]
    [Arguments("uri", "https://api.test/page", "text")]
    public async Task S204_AFormat_MakesItsType(string format, string value, string type)
    {
        await Fits($"{{\"type\": \"string\", \"format\": \"{format}\"}}", $"\"{value}\"");

        await Assert.That(await Type("form.v")).IsEqualTo(type);
    }

    [Test]
    [Arguments("date-time", "\"sent-7731\"", "date")]
    [Arguments("date", "\"sent-7731\"", "date")]
    [Arguments("time", "\"sent-7731\"", "time")]
    [Arguments("duration", "\"sent-7731\"", "duration")]
    [Arguments("uuid", "\"sent-7731\"", "")]
    [Arguments("email", "\"sent-7731\"", "email")]
    [Arguments("uri", "\"sent 7731 not a uri\"", "")]
    public async Task S204_AWrongOne_IsAProblem(string format, string value, string allowed)
        => await Breaks($"{{\"type\": \"string\", \"format\": \"{format}\"}}", value, "format", allowed,
            sent: [value.Trim('"')]);

    // ── 4a: image/gif takes the image itself; a text never names a file to open (decision 30) ──

    private const string Gif = "R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7";
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
    private const string Image = "{\"type\": \"string\", \"format\": \"image/gif\"}";

    [Test]
    [Arguments(Gif)]
    [Arguments("data:image/gif;base64," + Gif)]
    public async Task S204a_AGifItself_IsTheImage(string value)
    {
        await Fits(Image, $"\"{value}\"");

        await Assert.That(await Type("form.v")).IsEqualTo("image<gif>");
    }

    [Test] // the app has a real gif by that name: it is refused, and nothing of the file comes out
    [Arguments("cat.gif", "cat.gif")]
    [Arguments("/private/anna.gif", "private/anna.gif")]
    public async Task S204a_AFilesName_IsRefused_AndTheFileIsNeverShown(string value, string file)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(At(file))!);
        System.IO.File.WriteAllBytes(At(file), Convert.FromBase64String(Gif));
        Field(Image);
        await Succeeds("variable.set(Name=%form%, Value=\"before\")");

        await Refused($"{{v: \"{value}\"}}", Rule, value);

        await HasProblem("v", "format");
        Listen();
        await Succeeds("output.write(Data=%form%)");
        await Assert.That(Output).Contains("before");
        await Assert.That(Output).DoesNotContain(Gif[..12]);
    }

    [Test]
    [Arguments(Png)]
    [Arguments("data:image/png;base64," + Png)]
    [Arguments("sent-not-base64-7731!")]
    public async Task S204a_WhatIsNoGif_IsAProblem(string value)
        => await Breaks(Image, $"\"{value}\"", "format", sent: [value]);

    [Test] // mine (security v2): an image from a sent url fetched that url when written out
    public async Task S204a_AUrl_IsAProblem_AndNothingIsAsked()
    {
        var wire = new Wire();
        App.Code.Register<IHttp>(new Default(wire) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");
        await Succeeds("variable.set(Name=%form%, Value=\"before\")");

        await Breaks(Image, "\"http://api.test/sent-7731.gif\"", "format", sent: ["sent-7731"]);

        Listen();
        await Succeeds("output.write(Data=%form%)");
        await Assert.That(wire.Calls).IsEqualTo(0);
    }

    // ── 4b: a type no field may be, as a format, at every depth (decision 31) ──

    [Test]
    [MatrixDataSource]
    public async Task S204b_AsAFormat_IsAnErrorInTheSchema_AtEveryDepth(
        [Matrix("variable", "path", "file", "url", "directory", "archive", "goal")] string word,
        [Matrix("top", "items", "additionalProperties", "anyOf", "$ref")] string depth)
    {
        var bad = $"{{\"type\": \"string\", \"format\": \"{word}\"}}";
        File("other.schema.json", bad);
        var field = depth switch
        {
            "top" => bad,
            "items" => $"{{\"type\": \"array\", \"items\": {bad}}}",
            "additionalProperties" => $"{{\"type\": \"object\", \"additionalProperties\": {bad}}}",
            "anyOf" => $"{{\"anyOf\": [{bad}, {{\"type\": \"number\"}}]}}",
            _ => "{\"$ref\": \"other.schema.json\"}",
        };
        File(Rule, "{ \"type\": \"object\", \"properties\": { \"avatar\": " + field + " } }");

        var result = await Run(Make("{}", Rule));

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Key).IsNotEqualTo("UnknownType").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains(word);
        // where it stands: the field, or the other file
        await Assert.That(result.Error.Message).Contains(depth == "$ref" ? "other.schema.json" : "avatar");
    }

    [Test] // 4b: and a sent file's name for an image in the short form is a problem, as in 4a
    public async Task S204b_AFilesNameForAnImage_InTheShortForm_IsAProblem()
    {
        System.IO.File.WriteAllBytes(At("anna.gif"), Convert.FromBase64String(Gif));
        await Succeeds("variable.set(Name=%form%, Value=\"before\")");

        await Refused("{avatar: \"anna.gif\"}", "{name: \"dict\", schema: {avatar: \"image\"}}", "anna.gif");

        await HasProblem("avatar", "format");
        Listen();
        await Succeeds("output.write(Data=%form%)");
        await Assert.That(Output).Contains("before");
        await Assert.That(Output).DoesNotContain(Gif[..12]);
    }

    [Test] // 4: a dict is no image
    public async Task S204_ADictForAnImage_IsAProblem()
    {
        Field("{\"type\": \"string\", \"format\": \"image/gif\"}");

        await Refused("{v: {a: \"sent-7731\"}}", Rule, "sent-7731");

        await Assert.That((await Problems()).Single().Field).IsEqualTo("v");
    }

    [Test]
    public async Task S204_AnUnknownFormat_IsAnErrorInTheFile()
        => await FileRefused("{\"type\": \"string\", \"format\": \"colour\"}", Rule, "colour");

    private sealed class Wire : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("fetched") });
        }
    }

    [Test]
    public async Task S204_AUri_IsNotFetchedWhenWritten()
    {
        var wire = new Wire();
        App.Code.Register<IHttp>(new Default(wire) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");
        await Fits("{\"type\": \"string\", \"format\": \"uri\"}", "\"http://api.test/page\"");

        Listen();
        await Succeeds("output.write(Data=%form.v%)");

        await Assert.That(Output).Contains("http://api.test/page");
        await Assert.That(wire.Calls).IsEqualTo(0);
    }

    // ── 5: minLength with a format is counted on the text as sent ("2026-12-24T10:00:00Z" is 20) ──

    [Test]
    public async Task S205_TheTextAsSent_IsWithinItsLength()
        => await Fits("{\"type\": \"string\", \"format\": \"date-time\", \"maxLength\": 20}", "\"2026-12-24T10:00:00Z\"");

    [Test]
    public async Task S205_TheTextAsSent_IsShorterThanItsLength()
        => await Breaks("{\"type\": \"string\", \"format\": \"date-time\", \"minLength\": 25}", "\"2026-12-24T10:00:00Z\"",
            "minLength", "25");

    // ── 6 ──

    [Test]
    [Arguments("{\"type\": \"string\", \"enum\": [\"Red\"]}", "\"red\"", "enum")]
    [Arguments("{\"type\": \"string\", \"const\": \"Yes\"}", "\"yes\"", "const")]
    public async Task S206_AnotherCapitalLetter_IsRefused(string field, string value, string word)
        => await Breaks(field, value, word);

    // ── 6a: a list and a dict are the same only with as many of each ──

    private const string ListConst = "{\"const\": [1, 2]}";
    private const string ListEnum = "{\"enum\": [[1, 2], [3]]}";
    private const string DictConst = "{\"const\": {\"a\": 1, \"b\": 2}}";
    private const string DictEnum = "{\"enum\": [{\"a\": 1, \"b\": 2}, {\"c\": 3}]}";

    [Test]
    [Arguments(ListConst, "[1, 2]")]
    [Arguments(ListEnum, "[1, 2]")]
    [Arguments(DictConst, "{b: 2, a: 1}")]
    [Arguments(DictEnum, "{a: 1, b: 2}")]
    public async Task S206a_TheSameListOrDict_Fits(string field, string value)
        => await Fits(field, value);

    [Test]
    [Arguments(ListConst, "[1]", "const")]
    [Arguments(ListConst, "[1, 2, 3]", "const")]
    [Arguments(ListEnum, "[1]", "enum")]
    [Arguments(ListEnum, "[1, 2, 3]", "enum")]
    [Arguments(DictConst, "{a: 1}", "const")]
    [Arguments(DictConst, "{a: 1, b: 2, c: 3}", "const")]
    [Arguments(DictEnum, "{a: 1}", "enum")]
    [Arguments(DictEnum, "{a: 1, b: 2, c: 3}", "enum")]
    public async Task S206a_OneThatIsShorterOrHasMore_IsRefused(string field, string value, string word)
        => await Breaks(field, value, word);
}
