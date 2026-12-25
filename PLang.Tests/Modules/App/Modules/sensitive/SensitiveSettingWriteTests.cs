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

    // so is a dict, with or without a secret in it
    [Test]
    [Arguments("Role: %form%, Content: \"x\"", "Role", true)]
    [Arguments("Role: %form%, Content: \"x\"", "Role", false)]
    [Arguments("Role: \"user\", Content: \"x\", Images: [%form%]", "Images", true)]
    [Arguments("Role: \"user\", Content: \"x\", Images: [%form%]", "Images", false)]
    public async Task ADictAsAMessagesMember_IsDeclinedNamingTheMember(string members, string member, bool secret)
    {
        if (secret) await Form();
        else await Taken("variable.set(Name=%form%, Value={\"user\": \"bob\"})");

        var asked = await Run($"llm.query(Message=[{{{members}}}])");

        await StopsKeeping(asked);
        await Assert.That(asked.Error!.Message).Contains($"'{member}' can't be made from the {(member == "Role" ? "dict" : "list")} it was given");
        await Assert.That(asked.Error.Key).IsEqualTo("CreateItemDeclined");
    }

    // a value nobody has read that fails when it is read (a message that came twice, json that is none): its failure is
    // the write's answer, the only one
    [Test]
    [MatrixDataSource]
    public async Task AValueThatFailsWhenRead_IsTheWritesError_AndTheSettingStaysAsItWas(
        [Matrix("Name=%!http.request.setting%, Value=%got%", "Name=%!http.request.setting.defaultheaders%, Value=%got%",
            "Name=%!http.request.setting%, Value={\"defaultheaders\": %got%}", "Name=%!http.setting.unsigned%, Value=%got%",
            "Name=%!http.setting%, Value={\"unsigned\": %got%}", "Name=%!app.module[\"http\"].setting.unsigned%, Value=%got%",
            "Name=%!llm.setting.cache%, Value=%got%", "Name=%!app.test.list%, Value=%got%",
            "Name=%!http.setting.unsigned%, Value=%got%, Type=\"bool\"", "Name=%!http.setting.timeout%, Value=%got%, Type=\"number\"",
            "Name=%!llm.setting.cache%, Value=%got%, Type=\"text\"", "Name=%!http.request.setting.defaultheaders%, Value=%got%, Type=\"dict\"",
            "Name=%!app.test.list%, Value=%got%, Type=\"list\"", "Name=%mine%, Value=%got%, Type=\"text\"")] string write,
        [Matrix("again.plang", "bad.json")] string file)
    {
        App.TestIdentity();
        await Taken($"variable.set(Name={Headers}, Value={{\"kept\": \"1\"}})", "variable.set(Name=%!http.setting.unsigned%, Value=true)",
            "variable.set(Name=%mine%, Value=\"as it was\")", "variable.set(Name=%d%, Value={\"user\": \"bob\"})");
        using var stream = new MemoryStream();
        await (await App.type.list.Plang.Encode(stream, await Ctx.Variable.Get("d"), Ctx, global::app.View.Out)).IsSuccess();
        await (await App.type.list.Plang.Decode(stream.ToArray(), Ctx, view: global::app.View.Out)).IsSuccess();
        await System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(Dir, "again.plang"), stream.ToArray());
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(Dir, "bad.json"), "{ \"user\": ");
        // as a folder's listing holds it: a file no step has read
        await Ctx.Variable.Set(new global::app.data.@this("got", new global::app.type.item.file.@this(
            global::app.type.item.path.@this.Resolve(file, Ctx), Ctx), context: Ctx));

        var ran = await Run($"variable.set({write})");

        await Assert.That(ran.Success).IsFalse();
        await Assert.That(ran.Error!.Key).IsEqualTo(file == "bad.json" ? "MaterializeFailed" : "NonceReplay").Because(Why(ran));
        await Assert.That(await Holds(At(Headers, "kept"))).IsTrue();
        await Assert.That(await Holds(At(Headers, "user"))).IsFalse();
        await Taken("variable.set(Name=%unsigned%, Value=%!http.setting.unsigned%)");
        await Assert.That(await Held("unsigned")).IsEqualTo("true");
        await Assert.That(await Held("mine")).IsEqualTo("as it was");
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
