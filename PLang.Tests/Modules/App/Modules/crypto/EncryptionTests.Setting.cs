namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// How what a step says of its encryption lies over the run's own (<c>%!crypto.setting.encryption%</c>), and that nothing
/// it says is ever left out without a word.
/// </summary>
public partial class EncryptionTests
{
    private Task Encryption(string name, string value) => Done($"variable.set(Name=%!crypto.setting.encryption.{name}%, Value={value})");

    // the part of the layer that says who can open %secret%, and what it was closed with
    private async Task<(string Part, string Algorithm)> Said()
    {
        await Save("secret", "order.plang");
        var layer = Layer("order.plang");
        return (layer["part"]!.GetValue<string>(), layer["type"]!.GetValue<string>());
    }

    [Test]
    public async Task TheRunsPassword_IsUsedWhenTheStepSaysNothing()
    {
        await Cheap();
        await Done(Order);
        await Pw();
        await Encryption("password", "%pw%");

        await Encrypt("order");

        await Assert.That((await Said()).Part).IsEqualTo("argon2id");
        await Open();
        await Holds("back");
    }

    [Test]
    public async Task AStepsPassword_TakesThePlaceOfTheRunsKey()
    {
        await Cheap();
        await Done(Order);
        await Pw();
        await Done("key.create(Name=\"work\")");
        await Encryption("key", "\"work\"");

        await Close();

        await Assert.That((await Said()).Part).IsEqualTo("argon2id");
        await Open();
        await Holds("back");
    }

    [Test]
    public async Task AStepsKey_TakesThePlaceOfTheRunsPassword_AndTheRunsAlgorithmStays()
    {
        if (!NSec.Cryptography.Aes256Gcm.IsSupported) return;
        await Cheap();
        await Done(Order);
        await Pw();
        await Done("key.create(Name=\"work\")");
        await Encryption("password", "%pw%");
        await Encryption("algorithm", "\"aes-256-gcm\"");

        await Encrypt("order", options: "key: \"work\"");

        await Assert.That(await Said()).IsEqualTo(("secret", "aes-256-gcm"));
        await Decrypt("secret");
        await Holds("back");
    }

    // what the step said is gone with the step
    [Test]
    public async Task WhatAStepSays_IsForThatStepAlone()
    {
        await Cheap();
        await Done(Order);
        await Pw();
        await Close();

        await Encrypt("order");

        await Assert.That((await Said()).Part).IsEqualTo("secret");
        await Assert.That(await Read("!crypto.setting.encryption.password")).IsNull();
    }

    [Test]
    public async Task TheRunsKeyAndPasswordTogether_IsAnError()
    {
        await Cheap();
        await Done(Order);
        await Pw();
        await Encryption("password", "%pw%");
        await Encryption("key", "\"work\"");

        await Refuses("crypto.encrypt(Value=%order%)", "KeyAndPassword");
    }

    // never the app's default key in the place of what the step meant
    [Test]
    [Arguments("%none%", "ValueRequired")]
    [Arguments("{key: %none%}", "ValueRequired")]
    [Arguments("{algorithm: %none%}", "ValueRequired")]
    [Arguments("{password: %none%}", "PasswordEmpty")]
    [Arguments("{pasword: \"correct horse battery\"}", "SettingUnknown")]
    public async Task AnOptionThatHoldsNothing_OrThereIsNone_IsRefused(string encryption, string key)
    {
        await Done(Order);
        await Done("crypto.encrypt(Value=%order%)");
        await Ctx.Variable.Set("none", null);

        await Refuses($"crypto.encrypt(Value=%order%, Encryption={encryption})", key);
    }

    // a saved setting answers the action's own option too, since they have one name: what the run says still counts
    [Test]
    public async Task ASavedSetting_IsUsed_AndTheRunLiesOverIt()
    {
        if (!NSec.Cryptography.Aes256Gcm.IsSupported) return;
        await Cheap();
        await Done(Order);
        await Done("key.create(Name=\"home\")");
        await Done("key.create(Name=\"work\")");
        await Encryption("key", "\"work\"");
        await Encryption("algorithm", "\"aes-256-gcm\"");
        await Done("setting.save(Setting=%!crypto.setting%)");
        await Encryption("algorithm", "\"xchacha20-poly1305\"");

        await Encrypt("order");

        await Assert.That(await Said()).IsEqualTo(("secret", "xchacha20-poly1305"));
        await Load("order.plang", "back");
        await Holds("back");
        // it was the saved key: archived, it closes nothing
        await Done("key.archive(Name=\"work\")");
        await Refuses("crypto.encrypt(Value=%order%)", "ArchivedKey");
        await Refuses("crypto.encrypt(Value=%order%, Encryption={algorithm: \"aes-256-gcm\"})", "ArchivedKey");
    }

    // a saved setting answers an option of its own name that a step leaves out: decrypt's password is none of them
    [Test]
    public async Task WithTheSettingSaved_AStepWithNoPassword_StillDecrypts()
    {
        await Cheap();
        await Done(Order);
        await Encrypt("order");
        await Done("setting.save(Setting=%!crypto.setting%)");

        await Decrypt("secret");

        await Holds("back");
    }

    // ---- a password the step writes in quotes ----

    private const string QuotedEncrypt = "crypto.encrypt(Value=%order%, Encryption={password: \"" + Password + "\"}); variable.set(Name=%secret%, Value=%!data%)";
    private const string QuotedSave = "file.save(Path=\"pw.plang\", Value=%order%, Encryption={password: \"" + Password + "\"})";

    [Test]
    [Arguments("encrypt %order% with password '" + Password + "', write to %secret%", QuotedEncrypt)]
    [Arguments("save %order% to 'pw.plang' with password '" + Password + "'", QuotedSave)]
    public async Task APasswordInQuotes_IsInTheAnswerTheBuildChecks(string text, string line)
    {
        await Goal("Close", line);
        var step = _app.goal.list.Items().Single(goal => goal.Name == "Close").Step[0];
        step.Text = text;

        await Assert.That(string.Join("\n", await step.Cover(Ctx))).IsEqualTo("");
    }

    // lost on the way through the .pr, the value would be closed by the app's own key without a word
    [Test]
    [Arguments(QuotedEncrypt)]
    [Arguments(QuotedSave)]
    public async Task APasswordInQuotes_ThroughThePr_IsWhatClosesTheValue(string line)
    {
        await Goal("Close", line);
        using var pr = new System.IO.MemoryStream();
        await (await _app.type.list["goal"].kind.Encode(pr, Ctx.Ok(_app.goal.list.Items().Single(goal => goal.Name == "Close")), Ctx, global::app.View.Store)).IsSuccess();
        var written = System.Text.Encoding.UTF8.GetString(pr.ToArray());
        System.IO.Directory.CreateDirectory(File(".build"));
        System.IO.File.WriteAllText(File(".build/close.pr"), written);
        await Assert.That(written).Contains(Password);
        await NextRun();
        await Cheap();
        await Done(Order);

        var loaded = await _app.goal.Load(File("Close.goal"));
        await loaded.IsSuccess();
        await (await ((Goal)(await loaded.Value())!).Start(Ctx)).IsSuccess();
        if (line == QuotedEncrypt) await Save("secret", "pw.plang");

        await Assert.That(Layer("pw.plang")["part"]!.GetValue<string>()).IsEqualTo("argon2id").Because(written);
        await Load("pw.plang", "got");
        await Pw();
        await Open("got", "opened");
        await Holds("opened");
    }

    // ---- a save ----

    // a save looks into what it saves to see whether it came encrypted: that look is the read, so a nonce counts once, and
    // the variable is as it was
    [Test]
    public async Task AFileOnlyLoaded_InASavedRun_IsReadOnceByItsSave()
    {
        await Done(Order);
        await Save("order", "order.plang");
        await NextRun();
        await Load("order.plang", "got");
        await SaveTheRunAndGoOn();

        await Save("got", "again.plang");

        await Assert.That((await Ctx.Variable.Get("got")).Signature).IsNull();
        await NextRun();
        await Load("again.plang", "kept");
        await Holds("kept");
    }

    // a text is written in a saved run as its characters alone, which would say nothing of what it came encrypted with
    [Test]
    public async Task ATextThatCameEncrypted_InASavedRun_IsEncryptedAgain()
    {
        await Done($"variable.set(Name=%note%, Value=\"{Content}\")");
        await Encrypt("note");
        await Save("secret", "note.plang");
        await NextRun();
        await Load("note.plang", "got");
        await Assert.That(await Read("got")).IsEqualTo(Content);
        await SaveTheRunAndGoOn();

        await Save("got", "again.plang");

        await Assert.That(Layer("again.plang")["part"]!.GetValue<string>()).IsEqualTo("secret");
    }

    [Test]
    public async Task ThePassword_IsInNoViewOfTheSetting()
    {
        await Pw();
        await Encryption("password", "%pw%");
        var setting = await _app.actor.list.User.Context.Setting.Get<global::app.module.crypto.setting.@this>();
        await Assert.That(setting.Encryption.Password).IsNotNull();

        foreach (var view in new[] { global::app.View.Out, global::app.View.Store, global::app.View.Debug })
            await Assert.That(await Written(new global::app.data.@this("setting", setting, context: Ctx), view)).DoesNotContain(Password);
    }
}
