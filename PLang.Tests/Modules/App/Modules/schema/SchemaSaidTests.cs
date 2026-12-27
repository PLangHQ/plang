namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, rows 45r and 45s (decision 41): what a type says beside its schema is refused by name, and
/// the refusal of a word types don't have, in a type held in a variable.</summary>
public class SchemaSaidTests : SchemaFixture
{
    // ── 45r: the schema says what the type is ──

    [Test]
    [Arguments("strict: true", "strict")]
    [Arguments("template: \"plang\"", "template")]
    [Arguments("template: \"nosuch\"", "template")]
    [Arguments("kind: \"number\"", "kind")]
    public async Task S45r_BesideASchema_IsRefused(string said, string word)
    {
        await Stops(Make("{age: 1}", "{name: \"dict\", schema: {age: \"number\"}, " + said + "}"), word);

        await Assert.That(await IsSet("form")).IsFalse();
    }

    [Test]
    [Arguments("strict: true", "strict")]
    [Arguments("template: \"plang\"", "template")]
    [Arguments("template: \"nosuch\"", "template")]
    [Arguments("kind: \"number\"", "kind")]
    public async Task S45r_BesideAFile_IsRefused(string said, string word)
    {
        await Stops(Make($"{{{Sent}}}", "{name: \"createUser.schema.json\", " + said + "}"), word);

        await Assert.That(await IsSet("form")).IsFalse();
    }

    // ── 45s ──

    [Test] // a type held in a variable is read by the type's own reader: a word types don't have is named
    public async Task S45s_ATypeInAVariable_WithAWordTypesDontHave_Stops()
    {
        await Succeeds("variable.set(Name=%t%, Value={name: \"text\", phone: \"text\"})", "variable.set(Name=%request%, Value=\"a\")");

        await Stops(["variable.set(Name=%form%, Value=%request%, Type=%t%)"], "phone");

        await Assert.That(await IsSet("form")).IsFalse();
    }
}
