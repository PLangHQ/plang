namespace PLang.Tests.App.Modules.schema;

/// <summary>"exists" of what isn't there: no, and no error.</summary>
public class SchemaExistsTests : SchemaFixture
{
    private async Task<string?> Asked(string value)
    {
        await Succeeds("variable.set(Name=%seen%, Value=\"no\")",
            $"condition.if(Left={value}, Operator=\"exists\") {{ variable.set(Name=%seen%, Value=\"yes\") }}");
        return await Text("seen");
    }

    [Test]
    public async Task AVariableNeverSet_DoesNotExist() => await Assert.That(await Asked("%never%")).IsEqualTo("no");

    [Test]
    public async Task ADictsFieldThatIsNotThere_DoesNotExist()
    {
        await Succeeds("variable.set(Name=%user%, Value={\"name\": \"Jon\"})");

        await Assert.That(await Asked("%user.name%")).IsEqualTo("yes");
        await Assert.That(await Asked("%user.phone%")).IsEqualTo("no");
    }

    [Test]
    public async Task AFieldTheSchemaHas_ThatWasNotSent_DoesNotExist()
    {
        await Made($"{{{Sent}}}");

        await Assert.That(await Asked("%form.name%")).IsEqualTo("yes");
        await Assert.That(await Asked("%form.phone%")).IsEqualTo("no");
    }
}
