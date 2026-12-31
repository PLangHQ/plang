using System.Text.Json.Nodes;
using PLang.Tests.App.Types.PathTests.Http;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// A save that encrypts (decisions 42 to 44, rules 29 and 30): as the step's <c>Encryption</c> says, and with no word said
/// when what is saved came encrypted. A value saved open that its developer believes is encrypted is the worst there is
/// here, so every refusal is checked for the file it must not leave.
/// </summary>
public partial class EncryptionTests
{
    private const string SavesOrder = "file.save(Path=\"saved.plang\", Value=%order%, Encryption=";

    private bool Exists(string file) => System.IO.File.Exists(File(file));

    // written open: the content is there to read, and no encryption layer
    private async Task IsOpen(string written)
    {
        await Assert.That(written).Contains(Content);
        await Assert.That(written).DoesNotContain("\"encryption\"");
    }

    // ---- what the step says ----

    [Test]
    public async Task AnEmptyEncryption_EncryptsForTheAppItself()
    {
        await Done(Order);

        await Done(SavesOrder + "{})");

        await Assert.That(Layer("saved.plang")["part"]!.GetValue<string>()).IsEqualTo("secret");
    }

    [Test]
    public async Task TheStepsPassword_IsUsedForWhatCameEncryptedToo()
    {
        await Cheap();
        await CameEncrypted();
        await Pw();

        await Done("file.save(Path=\"saved.plang\", Value=%got%, Encryption={password: %pw%})");

        await Assert.That(Layer("saved.plang")["part"]!.GetValue<string>()).IsEqualTo("argon2id");
    }

    // never the app's default key, and never open, in the place of what the step meant
    [Test]
    [Arguments("%none%", "ValueRequired")]
    [Arguments("{key: %none%}", "ValueRequired")]
    [Arguments("{algorithm: %none%}", "ValueRequired")]
    [Arguments("{password: %none%}", "PasswordEmpty")]
    [Arguments("{password: \"\"}", "PasswordEmpty")]
    [Arguments("{pasword: \"correct horse battery\"}", "SettingUnknown")]
    [Arguments("%nothing%", "VariableNotFound")]
    public async Task ASaveWithAnOptionThatHoldsNothing_OrThereIsNone_SavesNothing(string encryption, string key)
    {
        await Done(Order);
        await Ctx.Variable.Set("none", null);

        await Refuses(SavesOrder + encryption + ")", key);

        await Assert.That(Exists("saved.plang")).IsFalse();
    }

    // only plang's own format holds it
    [Test]
    [Arguments("order.json", "{}")]
    [Arguments("order.json", "{password: %pw%}")]
    [Arguments("order.txt", "{}")]
    public async Task EncryptionAskedOfAFileThatIsNotPlang_SavesNothing(string file, string encryption)
    {
        await Cheap();
        await Done(Order);
        await Pw();

        await Refuses($"file.save(Path=\"{file}\", Value=%order%, Encryption={encryption})", "PlangFileNeeded");

        await Assert.That(Exists(file)).IsFalse();
    }

    [Test]
    [Arguments("")]
    [Arguments(".plang")]
    public async Task EncryptionAskedOfAUrl_SendsNothing(string extension)
    {
        using var server = new HttpTestServer();
        var url = server.NewResourceUrl() + extension;
        await _app.Give(Ctx.Url(url));
        await Done(Order);

        await Refuses($"file.save(Path=\"{url}\", Value=%order%, Encryption={{}})", "PlangFileNeeded");

        await Assert.That(server.Requests).IsEmpty();
    }

    [Test]
    [Arguments("{key: \"nobody\"}", "NotFound")]
    [Arguments("{key: \"work\"}", "ArchivedKey")]
    [Arguments("{key: \"home\", password: %pw%}", "KeyAndPassword")]
    public async Task AnEncryptionThatFails_LeavesTheFileThatWasThere(string encryption, string key)
    {
        await Done("key.create(Name=\"home\")");
        await Done("key.create(Name=\"work\")");
        await Done("key.archive(Name=\"work\")");
        await Pw();
        await Done("variable.set(Name=%before%, Value={\"there\": \"before\"})");
        await Save("before", "saved.plang");
        var there = System.IO.File.ReadAllBytes(File("saved.plang"));
        await Done(Order);

        await Refuses(SavesOrder + encryption + ")", key);

        await Assert.That(System.IO.File.ReadAllBytes(File("saved.plang")).SequenceEqual(there)).IsTrue();
    }

    // the provider and the channel must never answer differently whether a file is .plang
    [Test]
    public async Task EncryptionAskedOfAnUpperCasePlang_IsAnEncryptedFileOrAnError()
    {
        await Done(Order);

        var saved = await Run("file.save(Path=\"report.PLANG\", Value=%order%, Encryption={})");

        if (saved.Success) await Assert.That(Layer("report.PLANG")["part"]!.GetValue<string>()).IsEqualTo("secret");
        else
        {
            await Assert.That(saved.Error!.Key).IsEqualTo("PlangFileNeeded");
            await Assert.That(Exists("report.PLANG")).IsFalse();
        }
    }

    [Test]
    public async Task WhatCameEncrypted_SavedToAnUpperCasePlang_IsEncryptedIfTheChannelTakesItForOne()
    {
        // what the channel does with the name, asked with a value that was never encrypted
        await Done("variable.set(Name=%new%, Value={\"there\": \"before\"})");
        await Save("new", "new.PLANG");
        var takenForPlang = System.IO.File.ReadAllText(File("new.PLANG")).Contains("@schema");
        await CameEncrypted();

        await Save("got", "order.PLANG");

        if (takenForPlang) await Assert.That(Layer("order.PLANG")["part"]!.GetValue<string>()).IsEqualTo("secret");
        else await IsOpen(System.IO.File.ReadAllText(File("order.PLANG")));
    }

    // ---- what came encrypted, with no word said ----

    // an order read from a file the app encrypted, in a later run; nothing has looked inside it yet
    private async Task<JsonObject> CameEncrypted(string name = "got")
    {
        await Secret();
        await Save("secret", "order.plang");
        var layer = Layer("order.plang");
        await NextRun();
        await Load("order.plang", name);
        return layer;
    }

    // saved with no word said: encrypted in the file, and in a later run open with what it holds
    private async Task SavesEncrypted(string name, int total = 42)
    {
        await Save(name, "again.plang");

        await Assert.That(Layer("again.plang")["part"]!.GetValue<string>()).IsEqualTo("secret");
        await Assert.That(System.IO.File.ReadAllText(File("again.plang"))).DoesNotContain(Content);
        await NextRun();
        await Load("again.plang", "kept");
        await Assert.That(await Read("kept.buyer")).IsEqualTo(Content);
        await Assert.That(await Read("kept.total")).IsEqualTo(total.ToString());
    }

    [Test]
    public async Task ReadAndSavedUntouched_IsEncryptedAgain()
    {
        await CameEncrypted();

        await SavesEncrypted("got");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Changed_IsEncryptedAgain(bool looked)
    {
        await CameEncrypted();
        if (looked) await Holds("got");

        await Done("variable.set(Name=%got.total%, Value=9)");

        await SavesEncrypted("got", total: 9);
    }

    [Test]
    public async Task GivenAProperty_IsEncryptedAgain()
    {
        await CameEncrypted();

        await Done("variable.set(Name=%got!note%, Value=\"seen\")");

        await SavesEncrypted("got");
    }

    [Test]
    [Arguments("variable.set(Name=%copy%, Value=%got%)", 42)]
    [Arguments("variable.set(Name=%copy%, Value=%got%); variable.set(Name=%copy.total%, Value=9)", 9)]
    [Arguments("variable.set(Name=%all%, Value=[]); list.add(ListName=%all%, Value=%got%); variable.set(Name=%copy%, Value=%all[0]%)", 42)]
    [Arguments("variable.set(Name=%all%, Value={\"form\": %got%}); variable.set(Name=%copy%, Value=%all.form%)", 42)]
    public async Task Copied_IsEncryptedAgain(string copies, int total)
    {
        await CameEncrypted();

        foreach (var step in copies.Split("; ")) await Done(step);

        await SavesEncrypted("copy", total);
    }

    [Test]
    public async Task AListThatCameEncrypted_AndIsAddedTo_IsEncryptedAgain()
    {
        await Done($"variable.set(Name=%items%, Value=[\"{Content}\", 2])");
        await Encrypt("items");
        await Save("secret", "items.plang");
        await NextRun();
        await Load("items.plang", "got");

        await Done("list.add(ListName=%got%, Value=3)");
        await Save("got", "again.plang");

        await Assert.That(Layer("again.plang")["part"]!.GetValue<string>()).IsEqualTo("secret");
        await NextRun();
        await Load("again.plang", "kept");
        await Assert.That(await Read("kept.count")).IsEqualTo("3");
    }

    private async Task Goal(string name, string line)
    {
        var goal = new Goal(_app.type.list) { Name = name, Path = global::app.type.item.path.@this.Resolve($"/{name}.goal", Ctx) };
        var step = new Step(_app.type.list) { Goal = goal, List = goal.Step, Index = 0, Text = line };
        var read = await new global::app.goal.step.action.formal.Reader(step, _app.module).Read(line, Ctx);
        await read.IsSuccess();
        foreach (var action in ((global::app.goal.step.action.list.@this)read.Peek()).Items()) step.Code.Add(action);
        step.Code.Attach();
        goal.Step.Add(step);
        _app.goal.list.Add(goal);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PassedToAGoalAndBack_IsEncryptedAgain(bool looked)
    {
        await CameEncrypted();
        if (looked) await Holds("got");
        await Goal("Back", "goal.return(Data=%form%)");

        await Into("answer", "goal.call(Name=\"Back\", Parameter=[{form: %got%}])");

        await SavesEncrypted("answer");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InARunSavedAndGoneOnWith_IsEncryptedAgain(bool looked)
    {
        await CameEncrypted();
        if (looked) await Holds("got");
        await SaveTheRunAndGoOn();

        await SavesEncrypted("got");
    }

    [Test]
    public async Task ThroughTheCache_IsEncryptedAgain()
    {
        await CameEncrypted();
        await _app.Cache.SetAsync("order", await Ctx.Variable.Get("got"),
            new global::app.goal.step.CacheSettings { DurationMs = 60_000 });

        await Ctx.Variable.Set("cached", await _app.Cache.GetAsync("order"));

        await SavesEncrypted("cached");
    }

    // taking it off is said with decrypt
    [Test]
    public async Task Decrypted_IsSavedOpen()
    {
        await CameEncrypted();
        await Into("open", "crypto.decrypt(Value=%got%)");

        await Save("open", "open.plang");

        await IsOpen(System.IO.File.ReadAllText(File("open.plang")));
    }

    // what a friend closed opened by itself here, so it is closed again by the app's own key
    [Test]
    public async Task WhatAFriendEncrypted_IsSavedEncryptedWithTheAppsOwnKey()
    {
        await Arrives(await FromBob());
        await Opens("got");

        await Save("got", "friend.plang");

        await Assert.That(Layer("friend.plang")["part"]!.GetValue<string>()).IsEqualTo("secret");
        await Assert.That(System.IO.File.ReadAllText(File("friend.plang"))).DoesNotContain(Content);
    }

    // with the default it would be closed twice, and no longer open by the password alone
    [Test]
    public async Task AValueStillClosed_IsSavedAsItStands()
    {
        await Cheap();
        await Done(Order);
        await Pw();
        await Close();
        await Save("secret", "pw.plang");
        var closed = Layer("pw.plang");
        await NextRun();
        await Load("pw.plang", "got");

        await Save("got", "again.plang");

        // one encryption layer, the one there was, wherever the save puts it under its signature
        var layers = EncryptionLayers(JsonNode.Parse(System.IO.File.ReadAllText(File("again.plang")))).ToList();
        await Assert.That(layers.Count).IsEqualTo(1);
        foreach (var field in new[] { "part", "nonce", "value" })
            await Assert.That(layers[0][field]!.ToJsonString()).IsEqualTo(closed[field]!.ToJsonString()).Because(field);
        await NextRun();
        await Cheap();
        await Pw();
        await Load("again.plang", "kept");
        await Open("kept", "opened");
        await Holds("opened");
    }

    private static IEnumerable<JsonObject> EncryptionLayers(JsonNode? node)
    {
        if (node is JsonObject held && held["@schema"]?.ToString() == "encryption") yield return held;
        var children = node is JsonObject map ? map.Select(entry => entry.Value) : node as JsonArray;
        foreach (var child in children ?? [])
            foreach (var found in EncryptionLayers(child)) yield return found;
    }

    // as encrypt does with a closed value: a layer over it, and each decrypt takes off one
    [Test]
    public async Task AValueStillClosed_SavedWithEncryption_HasTwoLayers()
    {
        await Cheap();
        await Done(Order);
        await Pw();
        await Close();
        await Save("secret", "pw.plang");
        await NextRun();
        await Load("pw.plang", "got");

        await Done("file.save(Path=\"again.plang\", Value=%got%, Encryption={})");

        await Assert.That(Layer("again.plang")["part"]!.GetValue<string>()).IsEqualTo("secret");
        await NextRun();
        await Cheap();
        await Pw();
        await Load("again.plang", "kept");
        await Closed("kept");
        await Open("kept", "opened");
        await Holds("opened");
    }

    // ---- a run saved and gone on with ----

    private async Task SaveTheRunAndGoOn()
    {
        var saved = await _app.Snapshot(Ctx).Saved().Text(Ctx);
        await NextRun();
        await _app.Restore(await Ctx.Snapshot(saved), Ctx);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AfterAResume_EncryptionAnswersWhatItDidBefore(bool looked)
    {
        // what it answers is asked in a run of its own, so that the one nothing has looked at stays that way
        await CameEncrypted("first");
        await Holds("first");
        var algorithm = await Read("first!encryption.algorithm");
        var key = await Read("first!encryption.key");
        await Assert.That(key).IsNotNull();
        await NextRun();
        await Load("order.plang", "got");
        if (looked) await Holds("got");

        await SaveTheRunAndGoOn();

        await Holds("got");
        await Assert.That(await Read("got!encryption.algorithm")).IsEqualTo(algorithm);
        await Assert.That(await Read("got!encryption.key")).IsEqualTo(key);
    }

    [Test]
    public async Task AfterAResume_WhatWasNeverEncrypted_SaysNothing()
    {
        await Done(Order);

        await SaveTheRunAndGoOn();

        await Holds("order");
        await Assert.That(await Read("order!encryption")).IsNull();
    }

    private static IEnumerable<JsonNode> Fields(JsonNode? node, string name)
    {
        if (node is JsonObject map)
            foreach (var (key, child) in map)
            {
                if (key == name && child != null) yield return child;
                foreach (var found in Fields(child, name)) yield return found;
            }
        if (node is JsonArray list)
            foreach (var child in list)
                foreach (var found in Fields(child, name)) yield return found;
    }

    // a mark set from outside would be worse than one that is lost: a saved run is the only place it is read, so the
    // very field a saved run writes says nothing on a record from a file or a message
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TheMarkASavedRunWrites_OnARecordFromOutside_SaysNothing(bool message)
    {
        await CameEncrypted();
        await Holds("got");
        var run = await _app.Snapshot(Ctx).Saved().Text(Ctx);
        var mark = Fields(JsonNode.Parse(run), "encryption").FirstOrDefault();
        await Assert.That(mark).IsNotNull().Because(run);
        await Done("variable.set(Name=%plain%, Value={\"total\": 42, \"buyer\": \"" + Content + "\"})");
        await Save("plain", "plain.plang");
        var root = JsonNode.Parse(System.IO.File.ReadAllText(File("plain.plang")))!.AsObject();
        Unsigned(root)["encryption"] = mark!.DeepClone();
        System.IO.File.WriteAllBytes(File("plain.plang"), await Ctx.Signing(Unsigned(root).ToJsonString()));
        await NextRun();

        if (message) await Arrives(System.IO.File.ReadAllBytes(File("plain.plang")), name: "outside");
        else await Load("plain.plang", "outside");

        await Holds("outside");
        await Assert.That(await Read("outside!encryption")).IsNull();
    }

    // ---- where it goes open ----

    [Test]
    public async Task WhatCameEncrypted_SavedToJson_IsOpen()
    {
        await CameEncrypted();

        await Save("got", "plain.json");

        await IsOpen(System.IO.File.ReadAllText(File("plain.json")));
    }

    [Test]
    [Arguments("")]
    [Arguments(".plang")]
    public async Task WhatCameEncrypted_SentToAUrl_IsOpen(string extension)
    {
        using var server = new HttpTestServer();
        var url = server.NewResourceUrl() + extension;
        await CameEncrypted();
        await _app.Give(Ctx.Url(url));

        await Done($"file.save(Path=\"{url}\", Value=%got%)");

        using var http = new System.Net.Http.HttpClient();
        await IsOpen(await http.GetStringAsync(url));
    }

    // ---- with which key ----

    // else a file would stop opening by itself with no step saying so
    [Test]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task WhatCameEncrypted_IsEncryptedWithTheAppsDefaultKey_WhateverTheRunsSettingNames(bool key, bool password)
    {
        await Cheap();
        var first = await CameEncrypted();
        await Done("key.create(Name=\"work\")");
        await Pw();
        if (key) await Encryption("key", "\"work\"");
        if (password) await Encryption("password", "%pw%");

        await Save("got", "again.plang");

        var again = Layer("again.plang");
        await Assert.That(again["part"]!.GetValue<string>()).IsEqualTo("secret");
        await Assert.That(again["key"]!.GetValue<string>()).IsEqualTo(first["key"]!.GetValue<string>());
    }

    [Test]
    public async Task WhatWasClosedWithAnotherKey_IsEncryptedAgainWithTheDefault()
    {
        await Done("key.create(Name=\"home\")");
        await Done("key.create(Name=\"work\")");
        await Done(Order);
        await Encrypt("order");
        await Save("secret", "home.plang");
        await Encrypt("order", "other", "key: \"work\"");
        await Save("other", "work.plang");
        await NextRun();
        await Load("work.plang", "got");

        await Save("got", "again.plang");

        await Assert.That(Layer("again.plang")["key"]!.GetValue<string>()).IsEqualTo(Layer("home.plang")["key"]!.GetValue<string>());
    }

    [Test]
    public async Task WhatCameEncrypted_IsEncryptedByTheSettingsAlgorithm()
    {
        if (!NSec.Cryptography.Aes256Gcm.IsSupported) return;
        await CameEncrypted();
        await Encryption("algorithm", "\"aes-256-gcm\"");

        await Save("got", "again.plang");

        await Assert.That(Layer("again.plang")["type"]!.GetValue<string>()).IsEqualTo("aes-256-gcm");
    }

    // ---- a key that can't be used stops the save (rule 30) ----

    // the lock set is one not loaded, or one that isn't the key's own
    [Test]
    [Arguments("nolock", false)]
    [Arguments("other", true)]
    public async Task AKeyThatIsLocked_StopsTheSave_AndNothingIsWrittenOpen(string name, bool loaded)
    {
        await Loaded("mine");
        await Lock("mine");
        await Secret();
        await Save("secret", "order.plang");
        await NextRun();
        await Loaded("mine");
        await Lock("mine");
        await Load("order.plang", "got");
        await Holds("got");
        if (loaded) await Loaded(name);
        await Lock(name);
        await Done(Order);
        var encrypted = await Run("crypto.encrypt(Value=%order%)");
        await Assert.That(encrypted.Success).IsFalse();

        await Refuses("file.save(Path=\"again.plang\", Value=%got%)", encrypted.Error!.Key);

        await Assert.That(Exists("again.plang")).IsFalse();
    }

    // a sub app has keys of its own, and closes with those
    [Test]
    public async Task FromASubApp_ItIsSavedEncryptedByTheSubAppsOwnKey()
    {
        var first = await CameEncrypted();
        await Holds("got");
        var got = await Ctx.Variable.Get("got");
        var sub = _app.actor.list.User.Sub(System.IO.Directory.CreateDirectory(File("sub")).FullName);
        _apps.Insert(0, sub);
        var maker = _app;
        _app = sub;
        await Ctx.Variable.Set("form", got.Copy("form"));

        await Done("file.save(Path=\"again.plang\", Value=%form%)");

        _app = maker;
        // wherever the sub app's root puts it
        var written = System.IO.Directory.GetFiles(_dir, "again.plang", System.IO.SearchOption.AllDirectories);
        await Assert.That(written.Length).IsEqualTo(1);
        var again = Layer(System.IO.Path.GetRelativePath(System.IO.Path.Combine(_dir, Anna), written[0]));
        await Assert.That(again["part"]!.GetValue<string>()).IsEqualTo("secret");
        await Assert.That(again["key"]!.GetValue<string>()).IsNotEqualTo(first["key"]!.GetValue<string>());
        await Assert.That(System.IO.File.ReadAllText(written[0])).DoesNotContain(Content);
    }

    // ---- the setting and decrypt ----

    [Test]
    public async Task AfterTheCryptoSettingIsSaved_DecryptStillOpens()
    {
        await Secret();
        await Done("setting.save(Setting=%!crypto.setting%)");

        await Decrypt("secret");

        await Holds("back");
    }
}
