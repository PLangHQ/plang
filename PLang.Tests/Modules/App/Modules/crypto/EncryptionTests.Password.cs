using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// With a password (stage 4 of the plan; decisions 37 and 38). Nothing but the password opens such a value: not the app's
/// keys, not the place it is read from. New values here are made at the floor (19 MiB, 2 passes), so the sweep stays quick.
/// </summary>
public partial class EncryptionTests
{
    private const string Password = "correct horse battery";

    private Task Setting(string name, string value) => Done($"variable.set(Name=%!crypto.setting.argon2id.{name}%, Value={value})");

    // the floor: the smallest numbers a new value is made with
    private async Task Cheap()
    {
        await Setting("memory", "\"19 MiB\"");
        await Setting("passes", "2");
    }

    // a password in %name%, as `ask ... secretly` leaves one
    private async Task Pw(string password = Password, string name = "pw")
        => await Ctx.Variable.Set(name, new global::app.type.item.sensitive.@this(password, _app.type.list[typeof(global::app.type.item.sensitive.@this)]));

    private Task<global::app.data.@this> Close(string value = "order", string name = "secret", string password = "pw", string options = "")
        => Into(name, $"crypto.encrypt(Value=%{value}%, Encryption={{password: %{password}%{options}}})");

    private Task<global::app.data.@this> Open(string value = "secret", string name = "back", string password = "pw")
        => Into(name, $"crypto.decrypt(Value=%{value}%, Password=%{password}%)");

    // %order%, closed with the password into %secret% and saved
    private async Task<JsonObject> Closed(int passes, string file = "order.plang")
    {
        await Cheap();
        await Setting("passes", passes.ToString());
        await Done(Order);
        await Pw();
        await Close();
        await Save("secret", file);
        // the file is in the folder of the app the steps run in, which may be a friend's
        var who = _people.FirstOrDefault(each => ReferenceEquals(each.Value, _app)).Key ?? Anna;
        return Layer($"../{who}/{file}");
    }

    private async Task<global::app.data.@this> Refuses(string formal, string? key = null)
    {
        var result = await Run(formal);
        await Assert.That(result.Success).IsFalse().Because($"{formal} went through");
        await Assert.That(result.Peek().IsNull).IsTrue().Because($"{formal} answered a value");
        if (key != null) await Assert.That(result.Error!.Key).IsEqualTo(key).Because(result.Error.Message);
        return result;
    }

    // ---- it opens ----

    [Test]
    [Arguments("xchacha20-poly1305")]
    [Arguments("aes-256-gcm")]
    public async Task WithAPassword_TheSameValueComesBack(string algorithm)
    {
        if (algorithm == "aes-256-gcm" && !NSec.Cryptography.Aes256Gcm.IsSupported) return;
        await Cheap();
        await Done(Order);
        await Pw();

        await Close(options: $", algorithm: \"{algorithm}\"");
        await Save("secret", "order.plang");

        var layer = Layer("order.plang");
        await Assert.That(string.Join(",", layer.Select(each => each.Key).Order()))
            .IsEqualTo("@schema,check,memory,nonce,part,passes,salt,type,v,value");
        await Assert.That(layer["part"]!.GetValue<string>()).IsEqualTo("argon2id");
        await Assert.That(layer["type"]!.GetValue<string>()).IsEqualTo(algorithm);
        await Assert.That(layer["memory"]!.GetValue<long>()).IsEqualTo(19456);
        await Assert.That(layer["passes"]!.GetValue<long>()).IsEqualTo(2);
        await Assert.That(System.Buffers.Text.Base64Url.DecodeFromChars(layer["salt"]!.GetValue<string>()).Length).IsEqualTo(16);
        await Assert.That(System.Buffers.Text.Base64Url.DecodeFromChars(layer["check"]!.GetValue<string>()).Length).IsEqualTo(32);
        await Open();
        await Holds("back");
        await Assert.That(await Read("back!encryption")).IsNull();
        // the signature inside the encryption: who wrote it
        await Assert.That(await Read("back!signature.identity")).IsEqualTo(await Me());
    }

    [Test]
    public async Task TheAppsNumbers_AsItShips()
    {
        await Assert.That(await Read("!crypto.setting.argon2id.passes")).IsEqualTo("3");
        await Assert.That(await Read("!crypto.setting.argon2id.parallel")).IsEqualTo("2");
        await Done(Order);
        await Pw();
        await Close();
        await Save("secret", "order.plang");

        var layer = Layer("order.plang");

        await Assert.That(layer["memory"]!.GetValue<long>()).IsEqualTo(65536);
        await Assert.That(layer["passes"]!.GetValue<long>()).IsEqualTo(3);
    }

    // one value, one salt: the same password twice makes two that share nothing
    [Test]
    public async Task TwiceWithOnePassword_HasItsOwnSaltAndNonce()
    {
        var one = await Closed(2, "one.plang");
        var other = await Closed(2, "other.plang");

        foreach (var field in new[] { "salt", "check", "nonce", "value" })
            await Assert.That(one[field]!.GetValue<string>()).IsNotEqualTo(other[field]!.GetValue<string>()).Because(field);
    }

    // rule 22: each decrypt proves its password again
    [Test]
    public async Task AFile_IsDecryptedTwice_AndAWrongPasswordBetweenIsStillRefused()
    {
        await Closed(2);
        await Load("order.plang", "got");
        await Pw("another", "wrong");

        await Open("got", "one");
        await Refuses("crypto.decrypt(Value=%got%, Password=%wrong%)", "DecryptFailed");
        await Open("got", "two");

        await Holds("one");
        await Holds("two");
    }

    [Test]
    public async Task ASecretFromAskSecretly_IsAPassword()
    {
        var channel = _app.actor.list.User.Channel;
        channel.Register(new global::app.channel.type.stream.@this(channel, "input",
            new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(Password + "\n")),
            global::app.channel.ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" });
        await Cheap();
        await Done(Order);
        await Into("pw", "output.ask(Question=\"password?\", Sensitive=true)");
        await Assert.That(await Read("pw!type.name")).IsEqualTo("sensitive");

        await Close();

        await Pw(name: "same");
        await Open(password: "same");
        await Holds("back");
    }

    [Test]
    public async Task ATextIsAPasswordToo()
    {
        await Cheap();
        await Done(Order);

        await Into("secret", "crypto.encrypt(Value=%order%, Encryption={password: \"in the goal itself\"})");

        await Into("back", "crypto.decrypt(Value=%secret%, Password=\"in the goal itself\")");
        await Holds("back");
    }

    [Test]
    public async Task TheSamePasswordInItsOtherForm_Opens()
    {
        await Cheap();
        await Done(Order);
        await Pw("pass\u00e1", "composed");
        await Pw("passa\u0301", "parts");

        await Close(password: "composed");
        await Open(password: "parts");
        await Close(name: "other", password: "parts");
        await Open("other", "again", "composed");

        await Holds("back");
        await Holds("again");
    }

    // the numbers that open a value are its own, not the setting's
    [Test]
    [Arguments("\"64 MiB\"", "3")]
    [Arguments("\"8 MiB\"", "1")]
    public async Task AnAppWhoseSettingHasChanged_StillOpens(string memory, string passes)
    {
        await Closed(2);
        await Setting("memory", memory);
        await Setting("passes", passes);
        await Load("order.plang", "got");

        await Open("got");

        await Holds("back");
    }

    [Test]
    public async Task AnotherAppsFile_OpensWithThePassword()
    {
        At(Bob);
        await Closed(2);
        var file = System.IO.File.ReadAllBytes(File("order.plang", Bob));
        At(Anna);
        System.IO.File.WriteAllBytes(File("order.plang"), file);
        await Cheap();
        await Pw();
        await Load("order.plang", "got");

        await Open("got");

        await Holds("back");
    }

    // rule 15
    [Test]
    public async Task ASecretClosedWithAPassword_IsASecretAgain()
    {
        await Cheap();
        await Pw();
        await Pw("4711-only-in-the-pin", "pin");

        await Close("pin");
        await Open();

        await Assert.That(await Read("back!type.name")).IsEqualTo("sensitive");
        await Assert.That(await Written("back", global::app.View.Store)).Contains("4711-only-in-the-pin");
        await Assert.That(await Written("back", global::app.View.Debug)).DoesNotContain("4711");
    }

    [Test]
    public async Task ASecretInsideSomethingBigger_StopsAPasswordsEncryptToo()
    {
        await Cheap();
        await Pw();
        await Pw("4711", "pin");
        await Done("variable.set(Name=%box%, Value={\"in\": %pin%})");

        var made = await Refuses("crypto.encrypt(Value=%box%, Encryption={password: %pw%})");

        await Assert.That(made.Error!.Message).Contains("box.in is a secret");
    }

    // ---- it never opens by itself (rule 21) ----

    [Test]
    public async Task FromAFile_ItNeverOpensByItself()
    {
        await Closed(2);
        await NextRun();
        await Cheap();

        await Load("order.plang", "got");

        await Closed("got");
        await Pw();
        await Open("got");
        await Holds("back");
    }

    [Test]
    [Arguments(null)]
    [Arguments("https://bob.example/message.plang")]
    public async Task FromAMessage_ItNeverOpensByItself(string? url)
    {
        At(Bob);
        await Closed(2);
        var message = await Wire("secret");

        await Arrives(message, url: url);

        await Closed("got");
        await Cheap();
        await Pw();
        await Open("got");
        await Holds("back");
    }

    // ---- refused ----

    [Test]
    [Arguments("correct horse batterY")]
    [Arguments("correct horse battery ")]
    [Arguments(" correct horse battery")]
    [Arguments("another")]
    public async Task AWrongPassword_IsDecryptFailed(string wrong)
    {
        await Cheap();
        await Done(Order);
        await Pw();
        await Close();
        await Pw(wrong, "wrong");

        await Refuses("crypto.decrypt(Value=%secret%, Password=%wrong%)", "DecryptFailed");
    }

    [Test]
    public async Task WithNoPassword_ItSaysOneIsNeeded()
    {
        await Closed(2);
        await Load("order.plang", "got");

        await Refuses("crypto.decrypt(Value=%secret%)", "PasswordNeeded");
        await Refuses("crypto.decrypt(Value=%got%)", "PasswordNeeded");
    }

    // a password proves nothing of a value it did not close
    [Test]
    public async Task APasswordOnWhatTheAppsKeyClosed_IsDecryptFailed()
    {
        await Secret();
        await Save("secret", "order.plang");
        await Load("order.plang", "open");
        await Holds("open");
        await Pw();

        await Refuses("crypto.decrypt(Value=%secret%, Password=%pw%)", "DecryptFailed");
        // one that is open already, and says it came encrypted
        await Refuses("crypto.decrypt(Value=%open%, Password=%pw%)", "DecryptFailed");
    }

    // rule 15: refused, and never the app's own key in its place
    [Test]
    [Arguments("\"\"")]
    [Arguments("%none%")]
    public async Task APasswordThatIsEmptyOrHoldsNothing_IsRefused(string password)
    {
        await Cheap();
        await Secret();
        // set, to nothing
        await Ctx.Variable.Set("none", null);

        await Refuses($"crypto.encrypt(Value=%order%, Encryption={{password: {password}}})", "PasswordEmpty");
        await Refuses($"crypto.decrypt(Value=%secret%, Password={password})", "PasswordEmpty");
    }

    // never set, it is missing as any option's variable is, and named
    [Test]
    public async Task APasswordInAVariableNeverSet_IsVariableNotFound()
    {
        await Cheap();
        await Secret();

        var made = await Refuses("crypto.encrypt(Value=%order%, Encryption={password: %nothing%})", "VariableNotFound");
        var opened = await Refuses("crypto.decrypt(Value=%secret%, Password=%nothing%)", "VariableNotFound");

        await Assert.That(made.Error!.Message).Contains("nothing");
        await Assert.That(opened.Error!.Message).Contains("nothing");
    }

    // half of a pair makes no text: written as bytes, many broken passwords would be one
    [Test]
    public async Task HalfOfAPair_IsRefused()
    {
        await Cheap();
        await Done(Order);
        await Pw("pass\ud800word");

        await Refuses("crypto.encrypt(Value=%order%, Encryption={password: %pw%})", "PasswordNotText");
    }

    [Test]
    public async Task AKeyAndAPasswordInOneStep_IsAnError()
    {
        await Cheap();
        await Done(Order);
        await Pw();
        await Done("key.create(Name=\"work\")");
        // each alone goes through
        await Done("crypto.encrypt(Value=%order%, Encryption={key: \"work\"})");
        await Done("crypto.encrypt(Value=%order%, Encryption={password: %pw%})");

        await Refuses("crypto.encrypt(Value=%order%, Encryption={key: \"work\", password: %pw%})", "KeyAndPassword");
    }

    [Test]
    [Arguments("memory", "\"18 MiB\"")]
    [Arguments("passes", "1")]
    [Arguments("memory", "\"2 GiB\"")]
    [Arguments("passes", "11")]
    [Arguments("memory", "\"20000000 b\"")]
    public async Task NumbersNoValueIsMadeWith_StopTheStep(string name, string value)
    {
        await Cheap();
        await Done(Order);
        await Pw();
        await Done("crypto.encrypt(Value=%order%, Encryption={password: %pw%})");
        await Setting(name, value);

        var made = await Refuses("crypto.encrypt(Value=%order%, Encryption={password: %pw%})", "PasswordSetting");

        await Assert.That(made.Error!.Message).Contains(name);
    }

    [Test]
    public async Task AsMuchAsFourTimesTheSetting_Opens_AndMoreNamesTheSetting()
    {
        await Closed(4, "four.plang");
        await Closed(5, "five.plang");
        await Setting("passes", "1");
        await Load("four.plang", "four");
        await Load("five.plang", "five");

        await Open("four");
        var refused = await Refuses("crypto.decrypt(Value=%five%, Password=%pw%)", "PasswordTooCostly");

        await Holds("back");
        await Assert.That(refused.Error!.Message).Contains("crypto.setting.argon2id");
    }

    // the numbers are the writer's: what asks for more than four times the setting costs no work at all
    [Test]
    [Arguments(262145, 2, 3)]
    [Arguments(19456, 10, 2)]
    [Arguments(1048576, 10, 3)]
    public async Task MoreThanFourTimesTheSetting_IsRefusedWithNothingWorkedOut(int memory, int passes, int allowed)
    {
        var layer = await Closed(2);
        await Setting("memory", "\"64 MiB\"");
        await Setting("passes", allowed.ToString());
        var provider = Counting.Into(_app);
        // the count counts: one within the limit is worked out once
        await (await Bare(layer.ToJsonString())).IsSuccess();
        await Open("got");
        await Assert.That(provider.Worked).IsEqualTo(1);
        layer["memory"] = memory;
        layer["passes"] = passes;
        await (await Bare(layer.ToJsonString())).IsSuccess();

        var refused = await Refuses("crypto.decrypt(Value=%got%, Password=%pw%)", "PasswordTooCostly");

        await Assert.That(refused.Error!.Message).Contains("crypto.setting.argon2id");
        await Assert.That(provider.Worked).IsEqualTo(1);
    }

    [Test]
    [Arguments("xchacha20-poly1305")]
    [Arguments("aes-256-gcm")]
    public async Task OneChangeInAnyFieldOfAPasswords_IsDecryptFailed(string algorithm)
    {
        if (algorithm == "aes-256-gcm" && !NSec.Cryptography.Aes256Gcm.IsSupported) return;
        await Cheap();
        await Done(Order);
        await Pw();
        await Close(options: $", algorithm: \"{algorithm}\"");
        await Save("secret", "order.plang");
        var layer = Layer("order.plang");
        // the control for every change: as it is, it opens
        await (await Bare(layer.ToJsonString())).IsSuccess();
        await Open("got");
        var changes = Changed(layer).ToList();
        await Assert.That(changes.Select(each => each.where)).Contains("memory").And.Contains("passes")
            .And.Contains("salt").And.Contains("check").And.Contains("nonce").And.Contains("value");

        foreach (var (where, changed) in changes)
        {
            var read = await Bare(changed.ToJsonString());
            await Assert.That(read.Success).IsTrue().Because($"a changed {where} is not a malformed layer: {read.Error?.Message}");
            var opened = await Run("crypto.decrypt(Value=%got%, Password=%pw%)");
            await Assert.That(opened.Error?.Key).IsEqualTo("DecryptFailed").Because($"{where} changed: {opened.Error?.Message ?? "it opened"}");
        }
    }

    [Test]
    public async Task EveryMalformedPasswordsLayer_IsTheOneError()
    {
        var layer = await Closed(2);
        await (await Bare(layer.ToJsonString())).IsSuccess();
        await Open("got");

        string With(System.Action<JsonObject> change)
        {
            var changed = (JsonObject)layer.DeepClone();
            change(changed);
            return changed.ToJsonString();
        }
        string Rewritten(string field, string json) => layer.ToJsonString()
            .Replace($"\"{field}\":{layer[field]!.ToJsonString()}", $"\"{field}\":{json}");
        var wrong = new List<(string how, string bytes)>();
        foreach (var field in new[] { "v", "type", "part", "memory", "passes", "salt", "check", "nonce", "value" })
        {
            wrong.Add(($"no {field}", With(l => l.Remove(field))));
            var row = $"\"{field}\":{layer[field]!.ToJsonString()}";
            wrong.Add(($"{field} twice", layer.ToJsonString().Replace(row, row + "," + row)));
        }
        foreach (var field in new[] { "surprise", "key", "identity", "lanes", "name" }) wrong.Add(($"a {field}", With(l => l[field] = "AAAA")));
        foreach (var field in new[] { "salt", "check", "nonce" })
            wrong.Add(($"a short {field}", With(l => l[field] = l[field]!.GetValue<string>()[..^4])));
        foreach (var (field, json) in new[]
                 {
                     ("memory", "\"19456\""), ("memory", "-19456"), ("memory", "19456.5"),
                     ("memory", "1048577"), ("memory", "7"), ("memory", "0"), ("memory", "99999999999999999999"),
                     ("passes", "\"2\""), ("passes", "11"), ("passes", "0"), ("passes", "-1"), ("passes", "2.0"),
                 })
            wrong.Add(($"{field} {json}", Rewritten(field, json)));
        wrong.Add(("a later way's part", With(l => l["part"] = "argon2i")));
        wrong.Add(("a friend's part", With(l => l["part"] = "xwing-11")));
        wrong.Add(("the app's own part", With(l => l["part"] = "secret")));

        var mine = await LayerOfSecret("mine.plang");
        mine["surprise"] = "x";
        var one = (await Bare(mine.ToJsonString(), "bad")).Error!;

        foreach (var (how, bytes) in wrong)
        {
            await Assert.That(bytes).IsNotEqualTo(layer.ToJsonString()).Because(how);
            var read = await Bare(bytes, "bad");
            await Assert.That(read.Success).IsFalse().Because($"a layer with {how} was read");
            await Assert.That(read.Error!.Key).IsEqualTo(one.Key).Because($"{how}: {read.Error.Message}");
            await Assert.That(read.Error.Message).IsEqualTo(one.Message).Because(how);
        }

        // a number written with a zero before it is no JSON: refused where the JSON is read, before there is a layer
        foreach (var (field, json) in new[] { ("memory", "019456"), ("passes", "02") })
        {
            var bytes = Rewritten(field, json);
            await Assert.That(bytes).IsNotEqualTo(layer.ToJsonString()).Because($"{field} {json}");
            await Assert.That((await Bare(bytes, "bad")).Success).IsFalse().Because($"a layer with {field} {json} was read");
        }
    }

    // rule 10
    [Test]
    public async Task OneOverTheSizeCap_WithAPassword_IsDecryptFailed_WithNoWork()
    {
        var layer = await Closed(2);
        var provider = Counting.Into(_app);
        await (await Bare(layer.ToJsonString())).IsSuccess();
        await Open("got");
        await Assert.That(provider.Worked).IsEqualTo(1);
        await Done("variable.set(Name=%!crypto.setting.max%, Value=\"10b\")");

        await Refuses("crypto.decrypt(Value=%got%, Password=%pw%)", "DecryptFailed");

        await Assert.That(provider.Worked).IsEqualTo(1);
    }

    // ---- the password is nowhere ----

    [Test]
    public async Task ThePassword_IsInNoValueNoErrorAndNoDump()
    {
        const string said = "hunter-two-and-a-half";
        await Cheap();
        await Done(Order);
        await Pw(said);
        await Close();
        await Save("secret", "order.plang");
        await Pw(said + "x", "wrong");

        await Assert.That(System.IO.File.ReadAllText(File("order.plang"))).DoesNotContain(said);
        await Assert.That(await Written("secret", global::app.View.Debug)).DoesNotContain(said);
        await Assert.That(await Read("secret!encryption") ?? "").DoesNotContain(said);
        var errors = new List<global::app.data.@this>
        {
            await Refuses("crypto.decrypt(Value=%secret%, Password=%wrong%)", "DecryptFailed"),
            // a password written in the step itself, in each error that step can give
            await Refuses($"crypto.decrypt(Value=%secret%, Password=\"{said}x\")", "DecryptFailed"),
        };
        await Setting("passes", "1");
        errors.Add(await Refuses($"crypto.encrypt(Value=%order%, Encryption={{password: \"{said}\"}})"));
        errors.Add(await Refuses("crypto.encrypt(Value=%order%, Encryption={password: %pw%})"));
        foreach (var error in errors)
        {
            await Assert.That(error.Error!.Message).DoesNotContain(said);
            foreach (var view in new[] { global::app.View.Out, global::app.View.Store, global::app.View.Debug })
                await Assert.That(await Written(error, view)).DoesNotContain(said);
            await Assert.That(error.Error.ToString()).DoesNotContain(said);
        }
    }

    // ---- how many at once ----

    [Test]
    [Arguments("0")]
    [Arguments("-1")]
    public async Task FewerThanOneAtOnce_IsPasswordSetting(string parallel)
    {
        await Closed(2);
        await Setting("parallel", parallel);

        var made = await Refuses("crypto.encrypt(Value=%order%, Encryption={password: %pw%})", "PasswordSetting");
        var opened = await Refuses("crypto.decrypt(Value=%secret%, Password=%pw%)", "PasswordSetting");

        await Assert.That(made.Error!.Message).Contains("parallel");
        await Assert.That(opened.Error!.Message).Contains("parallel");
    }

    // one that takes seconds holds its place, and one that takes a moment is asked after it. It goes by which is done
    // first, so it runs with nothing beside it
    [Test]
    [NotInParallel]
    [Arguments(1, true)]
    [Arguments(2, false)]
    public async Task NoMoreThanTheSettingsNumber_AreWorkedOutAtOnce(int parallel, bool waits)
    {
        await Setting("memory", "\"256 MiB\"");
        await Setting("passes", "10");
        await Done(Order);
        await Pw();
        await Close(name: "slow");
        await Cheap();
        await Close(name: "quick");
        // the opener's setting lets both be opened
        await Setting("memory", "\"64 MiB\"");
        await Setting("passes", "3");
        await Setting("parallel", parallel.ToString());
        var slow = await Ctx.Action("crypto.decrypt(Value=%slow%, Password=%pw%)");
        var quick = await Ctx.Action("crypto.decrypt(Value=%quick%, Password=%pw%)");

        var first = System.Threading.Tasks.Task.Run(async () => await slow.Start(Ctx));
        await System.Threading.Tasks.Task.Delay(300);
        var second = System.Threading.Tasks.Task.Run(async () => await quick.Start(Ctx));
        var done = await System.Threading.Tasks.Task.WhenAny(first, second);

        await (await first).IsSuccess();
        await (await second).IsSuccess();
        await Assert.That(done == first).IsEqualTo(waits);
    }
}
