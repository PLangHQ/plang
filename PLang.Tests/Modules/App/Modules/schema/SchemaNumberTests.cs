namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, row 45y (decision 49): a schema's number is one json can write.</summary>
public class SchemaNumberTests : SchemaRuleFixture
{
    public static IEnumerable<string> Unwritable() => ["NaN", "Infinity", "-Infinity", "1e999999"];

    [Test]
    [MethodDataSource(nameof(Unwritable))]
    public async Task S45y_AFilesNumber_SentAsOneJsonCantWrite_IsAProblem(string sent)
        => await Breaks("{\"type\": \"number\"}", $"\"{sent}\"", "type", "must be a number");

    [Test]
    [MethodDataSource(nameof(Unwritable))]
    public async Task S45y_AShortFormsNumber_SentAsOneJsonCantWrite_IsAProblem(string sent)
    {
        await Refused($"{{v: \"{sent}\"}}", "{name: \"dict\", schema: {v: \"number\"}}");

        await HasProblem("v", "type");
        await Assert.That((await Problems()).Single().Message).Contains("must be a number");
    }

    [Test] // as today: the schema asks it, `as number` doesn't
    [Arguments("NaN", "NaN")]
    [Arguments("Infinity", "Infinity")]
    [Arguments("-Infinity", "-Infinity")]
    [Arguments("1e999999", "Infinity")]
    public async Task S45y_APlainAsNumber_IsAsItWas(string sent, string held)
    {
        await Succeeds($"variable.set(Name=%n%, Value=\"{sent}\", Type=\"number\")");

        await Assert.That(await Type("n")).StartsWith("number");
        await Assert.That(await Text("n")).IsEqualTo(held);
    }
}
