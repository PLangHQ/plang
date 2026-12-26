namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, row 45u (decision 43): a null in what is named by its values' type. Row 45t changed a value
/// by writes stage 3 refuses; its cases are stage 3's rows (<see cref="SchemaWriteTests"/>).</summary>
public class SchemaChangedTests : SchemaFixture
{
    [Test] // as in any field: the dict doesn't hold it
    public async Task S45u_ANullInADictOfNumber_IsAsNotSent()
    {
        await Made("{a: 1, b: null}", Numbers);

        await Assert.That(await Text("form.a")).IsEqualTo("1");
        await ReadsEmpty("form.b");
        await Assert.That(await Text("form.count")).IsEqualTo("1");
    }

    [Test] // leaving it out would move the rows after it
    public async Task S45u_ANullRowInAFieldThatIsAListOfNumber_IsAProblem()
    {
        await Refused("{v: [1, null]}", "{name: \"dict\", schema: {v: {name: \"list\", kind: \"number\"}}}");

        await HasProblem("v[1]", "type");
        await Assert.That(await IsSet("form")).IsFalse();
    }

    // a list that isn't a schema's isn't walked when it is set (45)

    [Test]
    public async Task S45u_APlainListOfNumber_WithANullRow_IsSet()
    {
        await Made("[1, null]", "{name: \"list\", kind: \"number\"}");

        await Assert.That(await Text("form.count")).IsEqualTo("2");
        await Assert.That(await Text("form[0]")).IsEqualTo("1");
    }

    [Test]
    public async Task S45u_APlainListOfNumber_SaysAWrongRowWhenItIsRead()
    {
        await Made("[1, \"abc\"]", "{name: \"list\", kind: \"number\"}");

        await Stops(["variable.set(Name=%n%, Value=%form[1]%); output.write(Data=%n%)"], "number");
    }
}
