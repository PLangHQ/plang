namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, rows 45r and 45s (decision 41): what a type says beside its schema is refused by name, and
/// two refusals that worked with no test to guard them.</summary>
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

    [Test] // told when the step is built, not first when it runs
    public async Task S45s_ALiteralThatIsntItsType_IsToldAtBuild()
    {
        var step = new global::app.goal.step.@this(App.type.list) { Text = "set d" };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module)
            .Read("variable.set(Name=%d%, Value=\"30s\", Type={name: \"duration\", kind: \"iso\"})", Ctx);
        var line = (global::app.goal.step.action.list.@this)read.Peek()!;

        var invalid = await line.Validate(Ctx);

        await Assert.That(invalid).IsNotNull();
        await Assert.That(invalid!.Message).Contains("'30s' is not a duration in iso");
    }
}
