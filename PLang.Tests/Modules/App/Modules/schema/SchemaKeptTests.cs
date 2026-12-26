namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md rows 6b-6d: what a file says about a row or a field it doesn't name is never dropped (67-69).</summary>
public class SchemaKeptTests : SchemaRuleFixture
{
    private static string Others(string rule) => "{\"type\": \"object\", \"additionalProperties\": " + rule + "}";
    private static string Rows(string rule) => "{\"type\": \"array\", \"items\": " + rule + "}";

    // ── 6b: a rule with no `type` beside it (67) ──

    [Test]
    [Arguments("{\"enum\": [\"a\", \"b\"]}", "{x: \"a\"}")]
    [Arguments("{\"const\": 1}", "{x: 1}")]
    public async Task S206b_AsAdditionalProperties_OneThatFits_IsMade(string rule, string value)
        => await Fits(Others(rule), value);

    [Test]
    [Arguments("{\"enum\": [\"a\", \"b\"]}", "{x: \"c\"}", "enum")]
    [Arguments("{\"const\": 1}", "{x: 2}", "const")]
    public async Task S206b_AsAdditionalProperties_OneThatDoesnt_IsAProblemAtItsName(string rule, string value, string word)
        => await Breaks(Others(rule), value, word, at: "v.x");

    [Test]
    [Arguments("{\"enum\": [\"a\", \"b\"]}", "[\"a\"]")]
    [Arguments("{\"const\": 1}", "[1]")]
    public async Task S206b_AsItems_OneThatFits_IsMade(string rule, string value)
        => await Fits(Rows(rule), value);

    [Test]
    [Arguments("{\"enum\": [\"a\", \"b\"]}", "[\"a\", \"c\"]", "enum")]
    [Arguments("{\"const\": 1}", "[1, 2]", "const")]
    public async Task S206b_AsItems_OneThatDoesnt_IsAProblemAtItsRow(string rule, string value, string word)
        => await Breaks(Rows(rule), value, word, at: "v[1]");

    // ── 6c: a field the file doesn't name (67, 69) ──

    private const string Extra = "extra.schema.json";

    private Task Sending(string word)
    {
        File(Extra, "{ \"type\": \"object\", \"properties\": { \"name\": { \"type\": \"string\" } }" + word + " }");
        return Made("{name: \"Jon\", nickname: \"42\"}", Extra);
    }

    [Test]
    [Arguments(", \"additionalProperties\": true")]
    [Arguments(", \"additionalProperties\": {}")]
    public async Task S206c_AFieldTheFileDoesntName_IsKeptAsSent(string word)
    {
        await Sending(word);

        await Assert.That(await Text("form.nickname")).IsEqualTo("42");
        await Assert.That(await Type("form.nickname")).IsEqualTo("text");
        await Assert.That(await Text("form.count")).IsEqualTo("2");
    }

    [Test]
    [Arguments(", \"additionalProperties\": true")]
    [Arguments(", \"additionalProperties\": {}")]
    public async Task S206c_ANameNeitherTheFileNorTheDataHas_StillStops(string word)
    {
        await Sending(word);

        await Stops(["output.write(Data=%form.nickame%)"], "nickame");
    }

    [Test]
    public async Task S206c_WithoutTheWord_TheFieldIsLeftOut()
    {
        await Sending("");

        await Assert.That(await Text("form.count")).IsEqualTo("1");
        await Stops(["output.write(Data=%form.nickname%)"], "nickname");
    }

    // ── 6d: null where the file says it may be (68) ──

    private const string Nullable = "{\"type\": [\"string\", \"null\"]}";
    private const string NotNullable = "{\"type\": \"string\"}";

    [Test]
    public async Task S206d_ANullRow_WhereTheFileSaysNull_IsHeld()
    {
        await Fits(Rows(Nullable), "[\"a\", null]");

        await Assert.That(await Text("form.v.count")).IsEqualTo("2");
    }

    [Test]
    public async Task S206d_ANullValue_WhereTheFileSaysNull_IsHeld()
    {
        await Fits(Others(Nullable), "{x: null}");

        await Assert.That(await Text("form.v.count")).IsEqualTo("1");
    }

    // 6e (74): red until parts 2 and 3, `$ref` and `anyOf`
    [Test]
    public async Task Stage2Parts_S206e_ARowThatIsARefOrNull_HoldsBoth()
    {
        await Fits(Rows("{\"anyOf\": [{\"$ref\": \"order.schema.json\"}, {\"type\": \"null\"}]}"), "[{id: 1}, null]");

        await Is("form.v[0]", "order", true);
        // the option applies: the row goes by its name
        await Assert.That(await Type("form.v[0]")).IsEqualTo("order");
        await Assert.That(await Text("form.v.count")).IsEqualTo("2");
    }

    [Test]
    public async Task S206d_ANullRow_WhereTheFileDoesntSayNull_IsAProblem()
        => await Breaks(Rows(NotNullable), "[\"a\", null]", "type", at: "v[1]");

    [Test]
    public async Task S206d_ANullValue_WhereTheFileDoesntSayNull_IsAsNotSent()
    {
        await Fits(Others(NotNullable), "{x: null}");

        await Assert.That(await Text("form.v.count")).IsEqualTo("0");
    }
}
