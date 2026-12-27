namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, a secret in the data (rows 20a, 20b, 45h, 45k; decisions 25 and 27). No field or `as` makes it
/// a text; a dict holding one is serialized with the mask, and a step that uses that text stops.</summary>
public class SchemaSecretTests : SchemaFixture
{
    // made up, and of a length nothing else in an error would have
    private const string Password = "Zq7xK-made-up-and-only-in-the-secret-4471";

    // %password% is what `ask ... secretly` answers
    private async Task Secret()
    {
        await Ctx.Variable.Set(new global::app.data.@this("password",
            new global::app.type.item.sensitive.@this(Password, App.type.list[typeof(global::app.type.item.sensitive.@this)]),
            context: Ctx));
    }

    private async Task ShowsOnlyTheMask(string written)
    {
        Listen();
        await Succeeds($"output.write(Data={written})");
        await Assert.That(Output).Contains("****");
        await Assert.That(Output).DoesNotContain(Password);
    }

    private async Task StopsKeepingIt(string step, params string[] words)
    {
        var result = await Run(step);

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        foreach (var word in words)
            await Assert.That(result.Error!.Message).Contains(word);
        await Assert.That(result.Error!.Message).DoesNotContain(Password);
        await Assert.That(result.Error.ToString()).DoesNotContain(Password);
    }

    // ── 20a, 20b: a secret in the data is a problem like any other, whatever the field's type ──

    private async Task RefusedForASecret(string value, string field, string type = "createUser.schema.json")
    {
        await Secret();
        await Succeeds("variable.set(Name=%form%, Value=\"before\")");

        await Refused(value, type, sent: [Password, "****"]);

        await HasProblem(field, "type");
        // nor how long it is
        var length = Password.Length.ToString();
        await Assert.That(await Text("message")).DoesNotContain(length);
        foreach (var problem in await Problems())
            await Assert.That(problem.Message).DoesNotContain(length);
        await Assert.That(await Text("form")).IsEqualTo("before");
    }

    [Test]
    public async Task S20a_ASecretInATextField_IsAProblem_SayingItIsASecret()
    {
        File("login.schema.json", """
            { "type": "object", "properties": { "user": { "type": "string" }, "password": { "type": "string" } } }
            """);

        await RefusedForASecret("{user: \"jon\", password: %password%}", "password", "login.schema.json");

        var problem = (await Problems()).Single(p => p.Field == "password");
        await Assert.That(problem.Message).Contains("secret");
    }

    [Test]
    public async Task S20b_ASecretForAWholeNumber_IsAProblem_SayingNothingOfIt()
        => await RefusedForASecret($"{{{Sent}, age: %password%}}", "age");

    // ── 45h: a dict with a secret inside, as text ──

    private async Task FormAsText()
    {
        await Secret();
        await Succeeds("variable.set(Name=%request%, Value={user: \"jon\", password: %password%})",
            "variable.set(Name=%form%, Value=%request%, Type=\"text\")");
        // as a template with a secret written into it is
        await Assert.That(await Type("form")).IsEqualTo("sensitive");
    }

    [Test]
    public async Task S45h_ADictWithASecret_AsText_IsShownWithTheMask()
    {
        await FormAsText();

        await ShowsOnlyTheMask("%form%");
        await Assert.That(Output).Contains("jon");
    }

    [Test]
    public async Task S45h_ADictWithASecret_AsText_Hashed_Stops()
    {
        await FormAsText();

        await StopsKeepingIt("crypto.hash(Data=%form%)");
    }

    // ── 45k: a secret by itself is no text: the `as` stops, as it does without a schema (green, must stay) ──

    [Test]
    public async Task S45k_ASecretAsText_Stops_AndSetsNothing()
    {
        await Secret();

        await StopsKeepingIt("variable.set(Name=%t%, Value=%password%, Type=\"text\")", "sensitive");

        await Assert.That(await IsSet("t")).IsFalse();
    }
}
