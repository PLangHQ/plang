namespace PLang.Tests.App.Modules.schema;

/// <summary><c>variable.exists</c> and <c>variable.defined</c> of what isn't there: no, and no error.</summary>
public class SchemaExistsTests : SchemaFixture
{
    private async Task<string?> Asked(string action, string name)
    {
        await Succeeds($"variable.{action}(Name={name}); variable.set(Name=%seen%, Value=%!data%)");
        return await Text("seen");
    }

    [Test]
    [Arguments("exists")]
    [Arguments("defined")]
    public async Task AVariableNeverSet_IsNo(string action) => await Assert.That(await Asked(action, "%never%")).IsEqualTo("false");

    [Test]
    [Arguments("exists")]
    [Arguments("defined")]
    public async Task ADictsFieldThatIsNotThere_IsNo(string action)
    {
        await Succeeds("variable.set(Name=%user%, Value={\"name\": \"Jon\"})");

        await Assert.That(await Asked(action, "%user.name%")).IsEqualTo("true");
        await Assert.That(await Asked(action, "%user.phone%")).IsEqualTo("false");
    }

    [Test]
    [Arguments("exists")]
    [Arguments("defined")]
    public async Task AFieldTheSchemaHas_ThatWasNotSent_IsNo(string action)
    {
        await Made($"{{{Sent}}}");

        await Assert.That(await Asked(action, "%form.name%")).IsEqualTo("true");
        await Assert.That(await Asked(action, "%form.phone%")).IsEqualTo("false");
    }
}
