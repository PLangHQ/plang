namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, row 45aa (decision 51): a type held in a variable never makes a template. A sender's text
/// with a variable written in it stays as sent.</summary>
public class SchemaTemplateTests : SchemaFixture
{
    private const string Secret = "made-up-secret-7731";

    [Test]
    [Arguments("{name: \"text\", template: \"plang\"}", "sent.txt", "Hi %secret%")]
    [Arguments("{name: \"list\", kind: {name: \"text\", template: \"plang\"}}", "sent.json", "[\"Hi %secret%\"]")]
    [Arguments("{name: \"dict\", kind: {name: \"text\", template: \"plang\"}}", "sent.json", "{\"a\": \"Hi %secret%\"}")]
    public async Task S45aa_ATemplateInATypeHeldInAVariable_IsRefused_AndNothingIsFilledIn(string type, string file, string sent)
    {
        // as a sender's: read, never written in a step
        File(file, sent);
        await Succeeds($"variable.set(Name=%secret%, Value=\"{Secret}\")",
            $"file.read(Path=\"{file}\"); variable.set(Name=%request%, Value=%!data%)",
            $"variable.set(Name=%t%, Value={type})", "variable.set(Name=%form%, Value=\"before\")");
        Listen();

        var result = await Run("variable.set(Name=%form%, Value=%request%, Type=%t%)");
        await Run("output.write(Data=%form%); output.write(Data=%request%)");

        await Assert.That(Output).DoesNotContain(Secret);
        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Message).Contains("template");
        await Assert.That(await Text("form")).IsEqualTo("before");
    }

    [Test] // a type plang itself holds passes as it is
    public async Task S45aa_AValuesOwnType_HeldInAVariable_IsTaken()
    {
        await Succeeds("variable.set(Name=%x%, Value=\"a\")", "variable.set(Name=%t%, Value=%x!type%)",
            "variable.set(Name=%form%, Value=\"b\", Type=%t%)");

        await Assert.That(await Text("form")).IsEqualTo("b");
    }
}
