namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// A setting is judged where it is written, as a send is: a secret the step names is taken, one inside a value it names
/// stops the write, says which field, and leaves the setting as it was.
/// </summary>
public class SensitiveSettingWriteTests : SensitiveFixture
{
    private const string Headers = "%!http.request.setting.defaultheaders%";
    private const string Environment = "%!terminal.setting.environment%";

    private static string At(string setting, string key) => setting[..^1] + "." + key + "%";

    private async Task Form()
        => await Ctx.Variable.Set(new global::app.data.@this("form", global::app.type.item.@this.Create(
            new Dictionary<string, object?> { ["user"] = "bob", ["password"] = Sensitive(Password) }, Ctx), context: Ctx));

    private async Task<bool> Holds(string variable)
        => (await (await Run($"variable.exists(Name={variable})")).Value())?.ToString() == "true";

    private async Task Taken(params string[] steps)
    {
        var ran = await Run(steps);
        await Assert.That(ran.Success).IsTrue().Because(Why(ran));
    }

    private async Task StopsNaming(string step, string field)
    {
        var ran = await Run(step);
        await StopsKeeping(ran);
        await Assert.That(ran.Error!.Key).IsEqualTo("SecretInside");
        await Assert.That(ran.Error.Message).Contains(field);
        await Assert.That(ran.Error.Message).Contains("name it by itself");
    }

    [Test]
    [Arguments(Headers)]
    [Arguments(Environment)]
    public async Task AFormWithASecretInside_Stops_AndTheSettingStaysAsItWas(string setting)
    {
        await Form();
        await Taken($"variable.set(Name={setting}, Value={{\"kept\": \"1\"}})");

        await StopsNaming($"variable.set(Name={setting}, Value=%form%)", "form.password");

        await Assert.That(await Holds(At(setting, "kept"))).IsTrue();
        await Assert.That(await Holds(At(setting, "password"))).IsFalse();
    }

    [Test]
    [Arguments(Headers)]
    [Arguments(Environment)]
    public async Task AFormWithNoSecret_IsTaken(string setting)
    {
        await Taken("variable.set(Name=%form%, Value={\"user\": \"bob\"})", $"variable.set(Name={setting}, Value=%form%)");

        await Assert.That(await Holds(At(setting, "user"))).IsTrue();
    }

    // the step names the secret, where it writes the entry
    [Test]
    [Arguments(Headers)]
    [Arguments(Environment)]
    public async Task ASecretTheStepNames_IsTaken(string setting)
    {
        await Secret("key");

        await Taken($"variable.set(Name={setting}, Value={{\"Authorization\": \"Bearer %key%\", \"Whole\": %key%}})");

        await IsSecret(At(setting, "Authorization")[1..^1]);
        await IsSecret(At(setting, "Whole")[1..^1]);
    }

    // an entry written by itself, beside a secret the setting took before
    [Test]
    [Arguments(Headers)]
    [Arguments(Environment)]
    public async Task AnEntryWrittenByItself_IsTaken_BesideASecretAlreadyThere(string setting)
    {
        await Secret("key");

        await Taken($"variable.set(Name={setting}, Value={{\"First\": \"1\"}})",
            $"variable.set(Name={At(setting, "Authorization")}, Value=%key%)",
            $"variable.set(Name={At(setting, "Plain")}, Value=\"1\")");

        await IsSecret(At(setting, "Authorization")[1..^1]);
        await Assert.That(await Holds(At(setting, "Plain"))).IsTrue();
    }

    [Test]
    public async Task AnEntryThatHoldsASecretInside_Stops()
    {
        await Form();
        await Taken($"variable.set(Name={Headers}, Value={{\"First\": \"1\"}})");

        await StopsNaming($"variable.set(Name={At(Headers, "data")}, Value=%form%)", "form.password");

        await Assert.That(await Holds(At(Headers, "data"))).IsFalse();
    }

    // a dict of options the step names is one value: a secret inside it stops, as in any other
    [Test]
    public async Task OptionsFromAVariable_WithASecretInside_Stop()
    {
        await Secret("key");
        await Taken("variable.set(Name=%options%, Value={\"key\": %key%})");

        await StopsNaming("variable.set(Name=%!llm.decider.setting%, Value=%options%)", "options.key");
        await Taken("variable.set(Name=%!llm.decider.setting.key%, Value=%key%)");
    }

    // what was judged is what the setting holds: a value that answers something else the next time is read once
    [Test]
    public async Task AValueThatChanges_IsReadOnce()
    {
        var read = 0;
        await Ctx.Variable.Set(new global::app.data.DynamicData("once", asker => new global::app.data.@this("once",
            global::app.type.item.@this.Create(new Dictionary<string, object?>
                { ["code"] = ++read == 1 ? "4711" : Sensitive(Password) }, Ctx), context: asker), Ctx));

        await Taken($"variable.set(Name={Headers}, Value=%once%)", $"variable.set(Name=%code%, Value={At(Headers, "code")})");

        await Assert.That(await Held("code")).IsEqualTo("4711");
        await Assert.That(read).IsEqualTo(1);
    }

    // %!data% is the program's own answer, no setting: nothing leaves when it is written on
    [Test]
    public async Task AnActionsAnswer_TakesAFormWithASecretInside()
    {
        await Form();

        await Taken("variable.set(Name=%x%, Value={\"a\": 1})", "variable.set(Name=%!data.form%, Value=%form%)",
            "variable.set(Name=%kept%, Value=%!data.form%)");

        await IsSecret("kept.password");
    }

    // a member that is a text takes no secret, and says so in plang's words
    [Test]
    [Arguments("Role: %key%, Content: \"x\"", "Role")]
    [Arguments("Role: \"user\", Content: \"x\", Images: [%key%]", "Images")]
    public async Task ASecretAsAMessagesMember_IsDeclinedNamingTheMember(string members, string member)
    {
        await Secret("key");

        var asked = await Run($"llm.query(Message=[{{{members}}}])");

        await StopsKeeping(asked);
        await Assert.That(asked.Error!.Message).Contains($"'{member}' can't be made from");
        await Assert.That(asked.Error.Message).DoesNotContain("InvalidCast");
    }

    // the step that made the dict named the secret, the one that writes the setting names the dict
    [Test]
    public async Task ADictBuiltInAStepBefore_Stops()
    {
        await Secret("key");
        await Taken("variable.set(Name=%h%, Value={\"Authorization\": \"Bearer %key%\"})");

        await StopsNaming($"variable.set(Name={Headers}, Value=%h%)", "h.Authorization");
    }

    // a value nobody has read is read there
    [Test]
    public async Task AValueNobodyHasRead_IsReadThere_AndStops()
    {
        await Form();
        var slice = await global::app.type.item.wire.@this.Of(
            (global::app.type.item.@this)(await Ctx.Variable.Get("form")).Peek()!, global::app.View.Store, Ctx);
        await Ctx.Variable.Set(new global::app.data.@this("received", slice, context: Ctx));

        await StopsNaming($"variable.set(Name={Headers}, Value=%received%)", "received.password");
    }

    [Test]
    public async Task ASettingWrittenWhole_JudgesEachOption()
    {
        await Form();
        await Secret("key");
        const string whole = "%!http.request.setting%";

        await Taken($"variable.set(Name={whole}, Value={{\"defaultheaders\": {{\"Authorization\": \"Bearer %key%\"}}}})");
        await IsSecret(At(Headers, "Authorization")[1..^1]);

        await StopsNaming($"variable.set(Name={whole}, Value={{\"defaultheaders\": %form%}})", "form.password");
        await IsSecret(At(Headers, "Authorization")[1..^1]);
    }
}
