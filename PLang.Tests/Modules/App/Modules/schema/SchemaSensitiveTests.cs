namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 7: a field that is <c>"format": "sensitive"</c>. Every secret here is made up.</summary>
public class SchemaSensitiveTests : SchemaRuleFixture
{
    private const string Password = "made-up-secret-9931";
    private const string Field7 = """{"type": "string", "format": "sensitive", "minLength": 12}""";

    /// <summary><c>%form%</c> with the field <c>v</c> a secret of <see cref="Password"/>.</summary>
    private async Task Secret(string field = Field7)
    {
        Field(field);
        await Made($"{{v: \"{Password}\"}}", Rule);
    }

    /// <summary>What a file gets when the step that saves it names <paramref name="value"/>.</summary>
    private async Task<string> Saved(string value)
    {
        await Succeeds($"file.save(Path=\"/out.txt\", Value={value})");
        return System.IO.File.ReadAllText(At("out.txt"));
    }

    private async Task<string> Shown(string value)
    {
        Listen();
        var before = Output.Length;
        await Succeeds($"output.write(Data={value})");
        return Output[before..];
    }

    private async Task IsSecret(string path, string characters = Password)
    {
        await Assert.That(await Type(path)).IsEqualTo("sensitive");
        await Assert.That(await Shown($"%{path}%")).IsEqualTo("****\n");
        await Assert.That(await Saved($"%{path}%")).IsEqualTo(characters);
    }

    // ── 1 ──

    [Test]
    public async Task S701_ItIsASecret_ShownMasked_AndGoesWithItsCharactersWhereNamed()
    {
        await Secret();

        await IsSecret("form.v");
    }

    [Test]
    public async Task S701_TheWholeForm_ShowsItMasked()
    {
        await Secret();

        var shown = await Shown("%form%");

        await Assert.That(shown).Contains("****").And.DoesNotContain(Password);
    }

    // ── 2: what is wrong is said, nothing of the secret is ──

    [Test]
    [Arguments(""", "minLength": 12""", "qqqqqqq", "minLength", "12")]
    [Arguments(""", "pattern": "^[0-9]+$" """, "qqqqqqq", "pattern", "")]
    [Arguments(""", "enum": ["allowed-one-4411", "allowed-two"]""", "qqqqqqq", "enum", "")]
    [Arguments(""", "const": "allowed-one-4411" """, "qqqqqqq", "const", "")]
    public async Task S702_AProblemSaysWhatItMustBe_AndNothingOfTheSecret(string rule, string sent, string word, string says)
    {
        await Breaks("{\"type\": \"string\", \"format\": \"sensitive\"" + rule + "}", $"\"{sent}\"", word, says, sent: sent);

        var problem = (await Problems()).First(p => p.Rule == word);
        await Assert.That(problem.Message).DoesNotContain("7").And.DoesNotContain("allowed-one").And.DoesNotContain("allowed-two");
    }

    // ── 3, 4: a secret in the data ──

    private Task HeldSecret(string characters = Password)
        => Succeeds($"variable.set(Name=%secret%, Value=\"{characters}\", Type=\"sensitive\")");

    [Test]
    public async Task S703_ASecretSent_Fits_AndIsTheSameSecret()
    {
        await HeldSecret();
        Field(Field7);

        await Made("{v: %secret%}", Rule);

        await IsSecret("form.v");
    }

    [Test]
    public async Task S703_ItsRulesLookAtItsCharacters()
    {
        await HeldSecret("qqqqqqq");

        await Breaks(Field7, "%secret%", "minLength", sent: "qqqqqqq");
    }

    [Test]
    public async Task S704_ASecretInATextField_IsToldTheWayOut()
    {
        await HeldSecret();

        await Breaks("{\"type\": \"string\"}", "%secret%", "type", "\"format\": \"sensitive\"", sent: Password);
    }

    // ── 5 ──

    [Test]
    public async Task S705_NotSent_IsEmpty()
    {
        Field(Field7);

        await Made("{}", Rule);

        await ReadsEmpty("form.v");
    }

    [Test]
    public async Task S705_RequiredAndNotSent_IsTold()
    {
        File(Rule, "{ \"type\": \"object\", \"required\": [\"v\"], \"properties\": { \"v\": " + Field7 + " } }");

        await Refused("{}", Rule);

        await HasProblem("v", "required");
    }

    [Test]
    public async Task S705_ANull_IsEmpty()
    {
        Field("{\"type\": [\"string\", \"null\"], \"format\": \"sensitive\"}");

        await Made("{v: null}", Rule);

        await ReadsEmpty("form.v");
    }

    // ── 6 ──

    [Test]
    public async Task S706_ADefault_IsFilledIn_AndIsASecret()
    {
        Field($"{{\"type\": \"string\", \"format\": \"sensitive\", \"default\": \"{Password}\"}}");

        await Made("{}", Rule);

        await IsSecret("form.v");
    }

    // ── 7 ──

    [Test]
    public async Task S707_TheFormSentWhole_Stops_NamingTheSecret()
    {
        await Secret();

        var result = await Run("file.save(Path=\"/out.txt\", Value=%form%)");

        await Assert.That(result.Error?.Key).IsEqualTo("SecretInside");
        await Assert.That(result.Error!.Message).Contains("v");
        await Assert.That(System.IO.File.Exists(At("out.txt"))).IsFalse();
    }

    // ── 8 ──

    [Test]
    public async Task S708_KeptAndReadBack_ItIsASecretStill()
    {
        await AsOneTest();
        await Secret();
        var saved = await App.store.Set("kept", "value", await Ctx.Variable.Get("form"));
        await Assert.That(saved.Success).IsTrue().Because(saved.Error?.Message ?? "");

        Another();
        var back = await App.store.Get<global::app.type.item.@this>("kept", "value");
        await Ctx.Variable.Set("back", await back.Value());

        await IsSecret("back.v");
    }

    // ── 9 ──

    [Test]
    public async Task S709_AWrongWrite_IsTheError_AndTheFormIsAsItWas()
    {
        await Secret();

        var result = await Run("variable.set(Name=%form.v%, Value=\"qqqqqqq\")");

        await Assert.That(result.Error?.Key).IsEqualTo("ValidationError");
        await Assert.That(result.Error!.Message).DoesNotContain("qqqqqqq");
        await IsSecret("form.v");
    }

    // ── 10: equal secrets are the same (66) ──

    private const string Secrets = "{\"type\": \"array\", \"uniqueItems\": true, \"items\": {\"type\": \"string\", \"format\": \"sensitive\"}}";
    private const string Rows = "{\"type\": \"array\", \"uniqueItems\": true, \"items\": {\"type\": \"object\", \"properties\": {\"p\": {\"type\": \"string\", \"format\": \"sensitive\"}}}}";

    [Test]
    [Arguments(Secrets, "[\"made-up-a\", \"made-up-a\"]")]
    [Arguments(Rows, "[{p: \"made-up-a\"}, {p: \"made-up-a\"}]")]
    public async Task S710_TwoEqualSecrets_AreAProblem_ThatShowsNeither(string field, string value)
        => await Breaks(field, value, "uniqueItems", sent: "made-up-a");

    [Test]
    [Arguments(Secrets, "[\"made-up-a\", \"made-up-b\"]")]
    [Arguments(Rows, "[{p: \"made-up-a\"}, {p: \"made-up-b\"}]")]
    public async Task S710_TwoDifferentSecrets_Fit(string field, string value)
        => await Fits(field, value);

    // ── 11: the short form ──

    [Test]
    public async Task S711_TheShortForm_MakesASecret()
    {
        await Made($"{{name: \"Jon\", password: \"{Password}\"}}", "{name: \"dict\", schema: {name: \"text\", password: \"sensitive\"}}");

        await IsSecret("form.password");
    }

    [Test]
    public async Task S711_AListOfSensitive_MakesEachRowOne()
    {
        await Made($"[\"{Password}\"]", "{name: \"list\", kind: \"sensitive\"}");

        await IsSecret("form[0]");
    }

    // ── 12: a condition of the file's that asks about a secret ──

    private void Admin()
        => File(Rule, """
            { "type": "object",
              "properties": { "v": { "type": "string", "format": "sensitive" }, "code": { "type": "string" } },
              "if": { "properties": { "v": { "type": "string", "pattern": "^admin" } }, "required": ["v"] },
              "then": { "required": ["code"] } }
            """);

    [Test]
    public async Task S712_AnIf_IsAnsweredOnTheCharacters_AndTheProblemShowsNone()
    {
        Admin();

        await Refused("{v: \"admin-made-up-1\"}", Rule, "admin-made-up-1");
        await HasProblem("code", "required");
    }

    [Test]
    public async Task S712_AndTheOtherWay()
    {
        Admin();

        await Made("{v: \"user-made-up-1\"}", Rule);
    }
}
