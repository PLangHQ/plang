using System.Text.Json.Nodes;
using app.module.crypto.code;
using Binary = global::app.type.item.binary.@this;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// <c>encrypt</c> and <c>decrypt</c> for the app itself, and a file the app encrypted opening where it is read (stage 2a
/// of the plan; a rule's number is the plan's). Steps are written in formal and run on a real app, its stores and files on
/// the disk. Nothing names a member of the encrypted value: its layer is met as the bytes a file holds.
/// </summary>
public partial class EncryptionTests : System.IAsyncDisposable
{
    // what only the content holds: seen anywhere, the value was written open
    private const string Content = "Anna Secretson";
    private const string Order = "variable.set(Name=%order%, Value={\"total\": 42, \"buyer\": \"" + Content + "\"})";

    private readonly string _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-enc-" + System.Guid.NewGuid().ToString("N")[..10]);
    private readonly List<global::app.@this> _apps = new();
    private global::app.@this _app = null!;

    public EncryptionTests()
    {
        System.IO.Directory.CreateDirectory(_dir);
        _app = App("first");
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        foreach (var app in _apps) await app.DisposeAsync();
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    // an app in the folder named, a new run of it when one was there before
    private global::app.@this App(string folder)
    {
        var path = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, folder)).FullName;
        var app = global::PLang.Tests.Root.App(path);
        _apps.Add(app);
        return app;
    }

    // the first app's run ends, and the next begins on its folder
    private async Task NextRun()
    {
        await _app.DisposeAsync();
        _apps.Remove(_app);
        _app = App("first");
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    private async Task<global::app.data.@this> Run(string formal) => await (await Ctx.Action(formal)).Start(Ctx);

    private async Task<global::app.data.@this> Done(string formal)
    {
        var result = await Run(formal);
        await Assert.That(result.Success).IsTrue().Because($"{formal} → {result.Error?.Key}: {result.Error?.Message}");
        return result;
    }

    // an action's answer held in %name%
    private async Task<global::app.data.@this> Into(string name, string formal)
    {
        var result = await Done(formal);
        await Ctx.Variable.Set(name, result);
        return await Ctx.Variable.Get(name);
    }

    private Task<global::app.data.@this> Encrypt(string value, string name = "secret", string? options = null)
        => Into(name, options == null ? $"crypto.encrypt(Value=%{value}%)" : $"crypto.encrypt(Value=%{value}%, Encryption={{{options}}})");

    private Task<global::app.data.@this> Decrypt(string value, string name = "back")
        => Into(name, $"crypto.decrypt(Value=%{value}%)");

    // %order%, encrypted into %secret%
    private async Task<global::app.data.@this> Secret()
    {
        await Done(Order);
        return await Encrypt("order");
    }

    // what a path reads, as text; null when there is nothing there
    private async Task<string?> Read(string path)
    {
        await Ctx.Variable.Set("read", null);
        await Done($"variable.set(Name=%read%, Value=%{path}%)");
        var item = await (await Ctx.Variable.Get("read")).Value();
        return item is null || item.IsNull ? null : item.ToString();
    }

    private async Task<string> Written(global::app.data.@this data, global::app.View view)
    {
        using var bytes = new System.IO.MemoryStream();
        await (await _app.type.list.Plang.Encode(bytes, data, Ctx, view)).IsSuccess();
        return System.Text.Encoding.UTF8.GetString(bytes.ToArray());
    }

    private async Task<string> Written(string name, global::app.View view) => await Written(await Ctx.Variable.Get(name), view);

    private string File(string name, string app = "first") => System.IO.Path.Combine(_dir, app, name);

    private Task<global::app.data.@this> Save(string value, string file) => Done($"file.save(Path=\"{file}\", Value=%{value}%)");

    private Task<global::app.data.@this> Load(string file, string name) => Into(name, $"file.read(Path=\"{file}\")");

    // the encryption layer a saved file holds, inside the signature around it
    private JsonObject Layer(string file)
    {
        var root = JsonNode.Parse(System.IO.File.ReadAllText(File(file)))!.AsObject();
        if (root["@schema"]!.GetValue<string>() != "signature") throw new System.InvalidOperationException($"no signature around {root}");
        var layer = Unsigned(root).AsObject();
        if (layer["@schema"]!.GetValue<string>() != "encryption") throw new System.InvalidOperationException($"no encryption layer: {layer}");
        return (JsonObject)layer.DeepClone();
    }

    private async Task<JsonObject> LayerOfSecret(string file = "order.plang")
    {
        await Secret();
        await Save("secret", file);
        return Layer(file);
    }

    // bytes read with no signature around them: plang's store view is the door for that
    private async Task<global::app.data.@this> Bare(string json, string name = "got")
    {
        var read = await _app.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(json), Ctx, global::app.View.Store);
        if (read.Success) await Ctx.Variable.Set(name, read);
        return read;
    }

    // the value is there to use: what the order holds
    private async Task Holds(string name)
    {
        await Assert.That(await Read(name + ".buyer")).IsEqualTo(Content);
        await Assert.That(await Read(name + ".total")).IsEqualTo("42");
    }

    // still closed: a step reaching into it finds nothing (that opens a file that hasn't been), and nothing of it shows
    private async Task Closed(string name)
    {
        var look = await Run($"variable.set(Name=%look%, Value=%{name}.buyer%)");
        if (look.Success)
        {
            var found = await Run("variable.set(Name=%found%, Value=%look%)");
            if (found.Success)
                await Assert.That((await (await Ctx.Variable.Get("found")).Value())?.ToString()).IsNotEqualTo(Content)
                    .Because($"%{name}% is open");
        }
        // the store holds root names, so the dump is of the whole the value sits in
        await Assert.That(await Written(name.Split('.', '[', '!')[0], global::app.View.Debug)).DoesNotContain(Content);
    }

    private async Task Fails(string formal, string key = "DecryptFailed")
    {
        var result = await Run(formal);
        await Assert.That(result.Error?.Key).IsEqualTo(key).Because(result.Error?.Message ?? "it went on");
        await Assert.That(result.Peek().IsNull).IsTrue();
    }

    // ---- the same value comes back ----

    [Test]
    public async Task AnOrder_ComesBack()
    {
        await Secret();

        await Decrypt("secret");

        await Holds("back");
        await Assert.That(await Read("back!type.name")).IsEqualTo(await Read("order!type.name"));
    }

    [Test]
    [Arguments("19.99", "{name:\"number\", kind:\"decimal\"}")]
    [Arguments("\"hello\"", "\"text\"")]
    [Arguments("[1, \"two\", true]", "\"list\"")]
    [Arguments("\"notes/x.txt\"", "\"path\"")]
    public async Task AValue_ComesBackAsItsType(string value, string type)
    {
        await Done($"variable.set(Name=%x%, Value={value}, Type={type})");
        await Encrypt("x");

        await Decrypt("secret");

        await Assert.That(await Read("back!type.name")).IsEqualTo(await Read("x!type.name"));
        await Assert.That(await Read("back!type.kind")).IsEqualTo(await Read("x!type.kind"));
        // equal as plang compares them: a list by what it holds
        await Done("assert.compare(Left=%back%, Operator=\"==\", Right=%x%)");
    }

    // characters a person typed that look like a variable are characters, however they come back
    [Test]
    public async Task ATypedTextHoldingAVariablesName_ComesBackAsThoseCharacters()
    {
        const string typed = "my password is %secret% and stays so";
        const string other = "what the variable holds";
        System.IO.File.WriteAllText(File("typed.txt"), typed);
        await Done($"variable.set(Name=%secret%, Value=\"{other}\")");
        await Load("typed.txt", "x");
        await Assert.That(await Read("x")).IsEqualTo(typed);
        await Encrypt("x", "closed");
        await Save("closed", "typed.plang");

        await Decrypt("closed");

        await Assert.That(await Read("back")).IsEqualTo(typed);
        await NextRun();
        await Done($"variable.set(Name=%secret%, Value=\"{other}\")");
        await Load("typed.plang", "again");
        await Assert.That(await Read("again")).IsEqualTo(typed);
    }

    // rule 22: what was read out is kept, and nothing is a replay
    [Test]
    public async Task TheSameValue_IsDecryptedTwice()
    {
        await Secret();

        await Decrypt("secret");
        await Decrypt("secret", "again");

        await Holds("again");
    }

    // rule 16
    [Test]
    public async Task AnAlgorithmThereIsNone_StopsTheStep_AndNothingIsAnswered()
    {
        await Done(Order);
        await Done("crypto.encrypt(Value=%order%)");

        // the option is a choice of the kinds, so it is refused where it is read or where it runs
        try
        {
            var made = await Run("crypto.encrypt(Value=%order%, Encryption={algorithm: \"rot13\"})");
            await Assert.That(made.Success).IsFalse();
            await Assert.That(made.Peek().IsNull).IsTrue();
        }
        catch (System.InvalidOperationException refused) { await Assert.That(refused.Message).Contains("Algorithm"); }
    }

    // rule 16: what plang can't write, it can't encrypt, and it says so with the write's own error
    [Test]
    public async Task AValueThatCantBeWritten_StopsEncryptWithThatError()
    {
        Ctx.Actor!.Channel.Register(new global::app.channel.type.stream.@this(Ctx.Actor.Channel, "audit",
            new System.IO.MemoryStream()));
        var saved = await Run("file.save(Path=\"audit.plang\", Value=%!channel.audit%)");
        await Assert.That(saved.Error?.Key).IsEqualTo("NoWireContract");

        await Fails("crypto.encrypt(Value=%!channel.audit%)", "NoWireContract");
    }

    [Test]
    public async Task WhatWasNeverEncrypted_IsNotDecrypted()
    {
        await Done(Order);
        await Done("crypto.encrypt(Value=%order%)");

        await Fails("crypto.decrypt(Value=%order%)", "NotEncrypted");
    }

    // rule 22: one decrypt takes off one layer, never two
    [Test]
    public async Task ADecrypt_TakesOffOneLayer()
    {
        await Secret();
        await Encrypt("secret", "twice");

        await Decrypt("twice", "once");

        await Assert.That(await Read("once!type.name")).IsEqualTo("encryption");
        await Closed("once");
        await Decrypt("once");
        await Holds("back");
    }

    // what a variable holds is closed, never the characters %n%
    [Test]
    public async Task WhatAVariableHolds_IsClosed()
    {
        await Done("variable.set(Name=%n%, Value=\"" + Content + "\")");
        await Done("variable.set(Name=%x%, Value={\"who\": %n%})");
        await Encrypt("x");
        await Done("variable.set(Name=%n%, Value=\"somebody else\")");

        await Decrypt("secret");

        await Assert.That(await Read("back.who")).IsEqualTo(Content);
    }

    // rule 23
    [Test]
    public async Task AfterADecrypt_TheSecretIsStillTheEncryptedValue()
    {
        await Secret();
        await Assert.That(await Read("secret!type.name")).IsEqualTo("encryption");
        await Save("secret", "before.plang");
        var before = Layer("before.plang").ToJsonString();

        await Decrypt("secret");

        await Assert.That(await Read("secret!type.name")).IsEqualTo("encryption");
        await Closed("secret");
        await Assert.That(await Written("secret", global::app.View.Out)).DoesNotContain(Content);
        await Save("secret", "after.plang");
        await Assert.That(Layer("after.plang").ToJsonString()).IsEqualTo(before);
    }

    // rule 24
    [Test]
    public async Task EncryptSignsACopy_TheValueKeepsTheSignatureItHad()
    {
        await Done(Order);
        await Into("order", "signing.sign(Data=%order%)");
        // asked of the value, not of a write: each send signs anew. A signing over again would say a new time
        var signed = await Read("order!signature.created");

        await Encrypt("order");

        await Assert.That(await Read("order!signature.created")).IsEqualTo(signed);
        await Holds("order");
    }

    // rule 6
    [Test]
    public async Task TheEncryptedValue_CarriesNothingOfWhatIsInIt()
    {
        await Done(Order);
        await Done("variable.set(Name=%order!note%, Value=\"a note on the order\")");
        await Encrypt("order");
        await Save("secret", "order.plang");

        var saved = System.IO.File.ReadAllText(File("order.plang"));
        var layer = Layer("order.plang");

        await Assert.That(saved).DoesNotContain(Content);
        await Assert.That(saved).DoesNotContain("a note on the order");
        await Assert.That(saved).DoesNotContain("buyer");
        await Assert.That(layer.ContainsKey("name") || layer.ContainsKey("properties") || layer.ContainsKey("signature")).IsFalse();
        await Assert.That(layer["value"]!.GetValueKind()).IsEqualTo(System.Text.Json.JsonValueKind.String);
    }

    // rule 32
    [Test]
    public async Task ADumpOfAnOpenedValue_SaysHowItWasEncrypted_NotWhatIsInIt()
    {
        await Secret();
        await Save("secret", "order.plang");
        await NextRun();
        await Load("order.plang", "back");

        var dumped = await Written("back", global::app.View.Debug);

        await Assert.That(dumped).Contains("xchacha20-poly1305");
        await Assert.That(dumped).DoesNotContain(Content);
    }

    // rule 15
    [Test]
    public async Task ASecretInside_IsASecretAfterDecrypt_AndShownAsStars()
    {
        const string pin = "4711-only-in-the-pin";
        await Done($"variable.set(Name=%pin%, Value=\"{pin}\", Type={{name:\"sensitive\"}})");
        await Done("variable.set(Name=%x%, Value={\"pin\": %pin%})");
        await Encrypt("x");
        await Save("secret", "x.plang");
        await Assert.That(System.IO.File.ReadAllText(File("x.plang"))).DoesNotContain(pin);
        await Assert.That(await Written("secret", global::app.View.Debug)).DoesNotContain(pin);

        await Decrypt("secret");

        await Assert.That(await Read("back.pin!type.name")).IsEqualTo("sensitive");
        var dumped = await Written("back", global::app.View.Debug);
        await Assert.That(dumped).Contains("****");
        await Assert.That(dumped).DoesNotContain(pin);
    }

    // ---- the algorithms ----

    [Test]
    public async Task WithNothingSaid_TheAlgorithmIsXChaCha()
        => await Assert.That((await LayerOfSecret())["type"]!.GetValue<string>()).IsEqualTo("xchacha20-poly1305");

    [Test]
    public async Task AnAlgorithmSaidOnTheStep_IsTheOneUsed_AndDecryptNeedsNoWord()
    {
        await Done(Order);
        await Encrypt("order", options: "algorithm: \"aes-256-gcm\"");
        await Save("secret", "order.plang");

        await Assert.That(Layer("order.plang")["type"]!.GetValue<string>()).IsEqualTo("aes-256-gcm");
        await Assert.That(await Read("secret!type.kind")).IsEqualTo("aes-256-gcm");
        await Decrypt("secret");
        await Holds("back");
    }

    [Test]
    public async Task TheSettingSaysTheAlgorithm_AndAValueIsOpenedByItsOwn()
    {
        await Done("variable.set(Name=%!crypto.setting.encryption.algorithm%, Value=\"aes-256-gcm\")");
        await Secret();
        await Save("secret", "order.plang");
        await Assert.That(Layer("order.plang")["type"]!.GetValue<string>()).IsEqualTo("aes-256-gcm");

        await Done("variable.set(Name=%!crypto.setting.encryption.algorithm%, Value=\"xchacha20-poly1305\")");

        await Decrypt("secret");
        await Holds("back");
    }

    // ---- the key ----

    [Test]
    public async Task TheFirstEncrypt_MakesTheDefaultKey()
    {
        await Secret();

        await Into("keys", "key.list()");
        await Assert.That(await Read("keys.count")).IsEqualTo("1");
        await Assert.That(await Read("keys[0].name")).IsEqualTo("default");
    }

    // rule 12
    [Test]
    public async Task FirstEncryptsAtOnce_MakeOneDefaultKey()
    {
        await Done(Order);

        var made = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => Run("crypto.encrypt(Value=%order%)"))));

        foreach (var each in made) await Assert.That(each.Success).IsTrue().Because($"{each.Error?.Key}: {each.Error?.Message}");
        await Into("keys", "key.list()");
        await Assert.That(await Read("keys.count")).IsEqualTo("1");
    }

    // decision 6: a renamed or archived key still opens what it closed
    [Test]
    public async Task ARenamedAndArchivedKey_StillOpensWhatItClosed()
    {
        await Done("key.create(Name=\"home\")");
        await Done("key.create(Name=\"work\")");
        await Done(Order);
        await Encrypt("order", options: "key: \"work\"");

        await Done("key.rename(Name=\"work\", NewName=\"office\")");
        await Done("key.archive(Name=\"office\")");

        await Decrypt("secret");
        await Holds("back");
    }

    [Test]
    public async Task AnArchivedKey_ClosesNothingNew()
    {
        await Done("key.create(Name=\"home\")");
        await Done("key.create(Name=\"work\")");
        await Done(Order);
        await Done("crypto.encrypt(Value=%order%, Encryption={key: \"work\"})");
        await Done("key.archive(Name=\"work\")");

        var made = await Run("crypto.encrypt(Value=%order%, Encryption={key: \"work\"})");

        await Assert.That(made.Success).IsFalse();
        await Assert.That(made.Peek().IsNull).IsTrue();
    }

    [Test]
    public async Task AKeyNamedOnTheStep_ClosesWithThatKey_AndItsNameIsNowhere()
    {
        await Done("key.create(Name=\"home\")");
        await Done("key.create(Name=\"workkey\")");
        await Done(Order);

        await Encrypt("order", options: "key: \"workkey\"");
        await Save("secret", "order.plang");

        await Assert.That(System.IO.File.ReadAllText(File("order.plang"))).DoesNotContain("workkey");
        await Decrypt("secret");
        await Holds("back");
    }

    [Test]
    public async Task AKeyNameThereIsNone_StopsTheStep()
    {
        await Done(Order);
        await Done("key.create(Name=\"home\")");

        await Fails("crypto.encrypt(Value=%order%, Encryption={key: \"nobody\"})", "NotFound");
    }

    // rule 11
    [Test]
    public async Task TwoEncryptsOfOneValue_AreNeverTheSame_WhateverTheProgramSetsGuidTo()
    {
        await Done("variable.set(Name=%GUID%, Value=\"11111111-1111-1111-1111-111111111111\")");
        await Done(Order);

        await Encrypt("order", "one");
        await Encrypt("order", "two");
        await Save("one", "one.plang");
        await Save("two", "two.plang");

        var (one, two) = (Layer("one.plang"), Layer("two.plang"));
        await Assert.That(one["value"]!.ToJsonString()).IsNotEqualTo(two["value"]!.ToJsonString());
        await Assert.That(one.ToJsonString()).DoesNotContain("11111111-1111");
    }

    // ---- saved, and read back ----

    [Test]
    public async Task AFileTheAppEncrypted_IsOpenWhereItIsRead_InANewRun()
    {
        await Secret();
        await Save("secret", "order.plang");
        await NextRun();

        await Load("order.plang", "back");

        await Holds("back");
        await Assert.That(await Written((await Into("how", "variable.set(Name=%how%, Value=%back!encryption%)")), global::app.View.Out))
            .Contains("xchacha20-poly1305");
    }

    // rule 31: asked before anybody has opened what the file holds
    [Test]
    public async Task EncryptionAnswers_ForAFileNobodyHasOpenedYet()
    {
        await Secret();
        await Save("secret", "order.plang");
        await NextRun();
        await Load("order.plang", "back");

        await Into("how", "variable.set(Name=%how%, Value=%back!encryption%)");

        await Assert.That(await Written("how", global::app.View.Out)).Contains("xchacha20-poly1305");
    }

    // a .json file is not read for it: one that would not parse is asked and answers
    [Test]
    public async Task AJsonFile_IsNotReadForItsEncryption()
    {
        System.IO.File.WriteAllText(File("broken.json"), "{ this is no json");
        await Load("broken.json", "x");

        await Assert.That(await Read("x!encryption")).IsNull();
    }

    [Test]
    public async Task ACopiedAndMovedFile_StillOpens()
    {
        await Secret();
        await Save("secret", "order.plang");
        await NextRun();
        System.IO.Directory.CreateDirectory(File("elsewhere"));
        System.IO.File.Move(File("order.plang"), File("elsewhere/moved.plang"));

        await Load("elsewhere/moved.plang", "back");

        await Holds("back");
    }

    [Test]
    public async Task SavedToJson_AnOpenedValueIsPlain()
    {
        await Secret();
        await Save("secret", "order.plang");
        await NextRun();
        await Load("order.plang", "back");

        await Save("back", "order.json");

        var json = System.IO.File.ReadAllText(File("order.json"));
        await Assert.That(json).Contains(Content);
        await Assert.That(json).DoesNotContain("encryption");
    }

    // decrypt takes the encryption off, so the next save is open
    [Test]
    public async Task ADecryptedValue_HasNoEncryption_AndIsSavedOpen()
    {
        await Secret();
        await Save("secret", "order.plang");
        await NextRun();
        await Load("order.plang", "order");

        await Decrypt("order");

        await Holds("back");
        await Assert.That(await Read("back!encryption")).IsNull();
        await Save("back", "open.plang");
        await Assert.That(System.IO.File.ReadAllText(File("open.plang"))).Contains(Content);
    }

    [Test]
    public async Task PlangsOwnStore_GivesTheValueOpen()
    {
        await Secret();
        await (await _app.store.Set("kept", "order", await Ctx.Variable.Get("secret"))).IsSuccess();
        await NextRun();

        var row = await _app.store.Get<global::app.type.item.dict.@this>("kept", "order");

        await Assert.That(row.Success).IsTrue().Because($"{row.Error?.Key}: {row.Error?.Message}");
        await Ctx.Variable.Set("back", row);
        await Holds("back");
    }

    // ---- !encryption is the Data's own answer (rule 31) ----

    [Test]
    public async Task AValueThatWasNeverEncrypted_HasAnEmptyEncryption()
    {
        await Done(Order);

        await Assert.That(await Read("order!encryption")).IsNull();
    }

    [Test]
    public async Task EncryptionIsNotSetByAProgram()
    {
        await Done(Order);

        var set = await Run("variable.set(Name=%order!encryption%, Value=\"x\")");

        await Assert.That(set.Error?.Key).IsEqualTo("VariableNotWritable").Because(set.Error?.Message ?? "it went on");
    }

    // rule 26: the signature holds, since a field the record has no place for is not read
    [Test]
    public async Task AnEncryptionFieldOnADataRecord_IsIgnored()
    {
        await Done(Order);
        await Save("order", "order.plang");
        var root = JsonNode.Parse(System.IO.File.ReadAllText(File("order.plang")))!.AsObject();
        Unsigned(root)["encryption"] = JsonNode.Parse("{\"@schema\":\"encryption\",\"type\":\"xchacha20-poly1305\"}");
        System.IO.File.WriteAllBytes(File("order.plang"), await Ctx.Signing(Unsigned(root).ToJsonString()));
        await NextRun();

        await Load("order.plang", "back");

        await Holds("back");
        await Assert.That(await Read("back!encryption")).IsNull();
    }
}
