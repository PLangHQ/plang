namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, rows 44a and 44b: the types a field may have are a closed list (decision 31).</summary>
public class SchemaClosedListTests : SchemaFixture
{
    // 44a: a sent name never reaches a variable or a file of the app
    [Test]
    [Arguments("\"variable\"", "\"wanted7731\"", "variable")]
    [Arguments("\"path\"", "\"wanted7731\"", "path")]
    [Arguments("\"file\"", "\"wanted7731\"", "file")]
    [Arguments("\"url\"", "\"wanted7731\"", "url")]
    [Arguments("\"directory\"", "\"wanted7731\"", "directory")]
    [Arguments("\"archive\"", "\"wanted7731\"", "archive")]
    [Arguments("\"goal\"", "\"wanted7731\"", "goal")]
    [Arguments("{name: \"list\", kind: \"variable\"}", "[\"wanted7731\"]", "variable")]
    [Arguments("{name: \"list\", kind: \"file\"}", "[\"wanted7731\"]", "file")]
    [Arguments("{name: \"dict\", schema: {at: \"variable\"}}", "{at: \"wanted7731\"}", "variable")]
    public async Task S44a_ATypeNoFieldMayBe_Stops_AndNothingOfTheAppIsRead(string type, string value, string word)
    {
        await Ctx.Variable.Set("wanted7731", "var-content-4471");
        File("wanted7731", "file-content-4471");
        await Succeeds("variable.set(Name=%form%, Value=\"before\")");

        var result = await Run(Make($"{{avatar: {value}}}", "{name: \"dict\", schema: {avatar: " + type + "}}"));

        // what a program would see of it, had the field been made
        Listen();
        await Run("output.write(Data=%form%)", "output.write(Data=%form.avatar%)");
        await Assert.That(Output).DoesNotContain("content-4471");
        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Message).Contains(word);
        await Assert.That(result.Error.Message).Contains("avatar");
        await Assert.That(result.Error.ToString()).DoesNotContain("content-4471");
        await Assert.That(await Text("form")).IsEqualTo("before");
    }

    // 44b: each type a field may be, but image (stage 2)
    [Test]
    [Arguments("text", "\"a\"", "text")]
    [Arguments("number", "\"3\"", "number")]
    [Arguments("bool", "\"true\"", "bool")]
    [Arguments("date", "\"2026-12-24\"", "date")]
    [Arguments("datetime", "\"2026-12-24T10:00:00Z\"", "datetime")]
    [Arguments("time", "\"12:30:00\"", "time")]
    [Arguments("duration", "\"P1D\"", "duration")]
    [Arguments("guid", "\"9b2e3c1a-1f0e-4d7a-9c3b-2a1f0e4d7a9c\"", "guid")]
    [Arguments("binary", "\"aGVsbG8=\"", "binary")]
    [Arguments("sensitive", "\"made-up-4471\"", "sensitive")]
    public async Task S44b_ATypeAFieldMayBe_IsMade(string type, string value, string made)
    {
        await Made($"{{v: {value}}}", "{name: \"dict\", schema: {v: \"" + type + "\"}}");

        await Assert.That(await Type("form.v")).StartsWith(made);
    }
}
