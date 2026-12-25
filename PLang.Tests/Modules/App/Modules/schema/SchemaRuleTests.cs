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

    // ── 4: format ──

    [Test]
    [Arguments("date-time", "2026-12-24T10:00:00Z", "datetime")]
    [Arguments("date", "2026-12-24", "date")]
    [Arguments("time", "12:30:00", "time")]
    [Arguments("duration", "P1D", "duration")]
    [Arguments("uuid", "9b2e3c1a-1f0e-4d7a-9c3b-2a1f0e4d7a9c", "guid")]
    [Arguments("email", "jon@example.com", "text")]
    [Arguments("uri", "https://api.test/page", "text")]
    [Arguments("image/gif", "cat.gif", "image<gif>")]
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

    [Test] // 4: a dict is no image (what else image/gif refuses is the architect's to say)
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
}
