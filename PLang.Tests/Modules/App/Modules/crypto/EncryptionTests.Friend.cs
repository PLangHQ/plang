using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// For a friend (stage 3 of the plan; decisions 34 and 35): Anna, the first app, hands out her public half, Bob encrypts
/// for it, and it opens at Anna's where it is read off the wire. A message is what the wire holds: what
/// <c>Encode</c> writes in <c>View.Out</c>, read back by <c>Decode</c> with no place or a url as its place.
/// </summary>
public partial class EncryptionTests
{
    private const string Anna = "first", Bob = "bob", Carol = "carol", Eve = "eve";
    private const string Message = "variable.set(Name=%message%, Value={\"total\": 42, \"buyer\": \"" + Content + "\"})";

    private readonly Dictionary<string, global::app.@this> _people = new();

    // the app of the one named, from here on the one the steps run in
    private void At(string who)
    {
        _people.TryAdd(Anna, _app);
        if (!_people.TryGetValue(who, out var app)) _people[who] = app = App(who);
        _app = app;
    }

    private async Task<string> PublicKey(string who)
    {
        At(who);
        return await Me();
    }

    // who's public half as a file of theirs, read by from into %name%
    private async Task Friend(string who, string from, string name = "key", string options = "")
    {
        At(who);
        await Into("mine", $"key.get({options})");
        await Save("mine", who + ".plang");
        var file = System.IO.File.ReadAllBytes(File(who + ".plang", who));
        At(from);
        System.IO.File.WriteAllBytes(File(who + ".plang", from), file);
        await Load(who + ".plang", name);
    }

    private async Task<byte[]> Wire(string name)
        => System.Text.Encoding.UTF8.GetBytes(await Written(name, global::app.View.Out));

    // %message%, as from writes it for the key read into %key%, as it goes on the wire
    private async Task<byte[]> Encrypted(string from, string key = "key", string options = "")
    {
        At(from);
        await Done(Message);
        await Into("secret", $"crypto.encrypt(Value=%message%, Encryption={{key: %{key}%{options}}})");
        return await Wire("secret");
    }

    // what Bob sends Anna
    private async Task<byte[]> FromBob(string options = "")
    {
        await Friend(Anna, Bob);
        return await Encrypted(Bob, options: options);
    }

    // a message arrives at who and is held in %name%
    private async Task Arrives(byte[] bytes, string who = Anna, string name = "got", string? url = null)
    {
        At(who);
        var read = await _app.type.list.Plang.Decode(bytes, Ctx, global::app.View.Out,
            origin: url == null ? null : global::app.type.item.path.@this.Resolve(url, Ctx));
        await Assert.That(read.Success).IsTrue().Because($"{read.Error?.Key}: {read.Error?.Message}");
        await Ctx.Variable.Set(name, read);
    }

    private static JsonObject LayerIn(byte[] message)
        => (JsonObject)Unsigned(JsonNode.Parse(message)!).DeepClone();

    // what lies under the signatures, however many there are
    private static JsonNode Unsigned(JsonNode node)
    {
        while (node["@schema"]?.GetValue<string>() == "signature") node = node["value"]!;
        return node;
    }

    private async Task Opens(string name)
    {
        await Holds(name);
        await Assert.That(await Read(name + "!encryption")).IsNotNull();
    }

    private async Task DecryptOpens(string name)
    {
        await Into("back", $"crypto.decrypt(Value=%{name}%)");
        await Holds("back");
    }

    // ---- it opens ----

    [Test]
    [Arguments("xchacha20-poly1305")]
    [Arguments("aes-256-gcm")]
    public async Task AFriendsMessage_OpensByItself(string algorithm)
    {
        if (algorithm == "aes-256-gcm" && !NSec.Cryptography.Aes256Gcm.IsSupported) return;
        var bob = await PublicKey(Bob);
        var message = await FromBob($", algorithm: \"{algorithm}\"");
        var layer = LayerIn(message);
        await Assert.That(string.Join(",", layer.Select(each => each.Key).Order()))
            .IsEqualTo("@schema,check,ciphertext,identity,nonce,part,type,v,value");
        await Assert.That(layer["part"]!.GetValue<string>()).IsEqualTo("xwing-11");
        await Assert.That(layer["type"]!.GetValue<string>()).IsEqualTo(algorithm);
        await Assert.That(layer["identity"]!.GetValue<string>()).IsEqualTo(bob);
        await Assert.That(System.Text.Encoding.UTF8.GetString(message)).DoesNotContain(Content);

        await Arrives(message);

        await Opens("got");
        await Assert.That(await Read("got!encryption.identity.publicKey")).IsEqualTo(bob);
        // who wrote it, and who sent it
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Sender("got")).IsEqualTo(bob);
    }

    [Test]
    public async Task OneFromAUrlsContent_OpensByItself()
    {
        var message = await FromBob();

        await Arrives(message, url: "https://bob.example/message.plang");

        await Opens("got");
    }

    // sent on, the writer's stays next to the data and the app's goes over it
    [Test]
    public async Task AnOpenedMessage_SentOn_GoesUnderTheAppsOwn_OverTheWriters()
    {
        var bob = await PublicKey(Bob);
        await Arrives(await FromBob());
        await Holds("got");

        var sent = JsonNode.Parse(await Written("got", global::app.View.Out))!;

        await Assert.That(sent["identity"]!.GetValue<string>()).IsEqualTo(await Me());
        await Assert.That(sent["value"]!["identity"]!.GetValue<string>()).IsEqualTo(bob);
        // the one it came under doesn't go along
        await Assert.That(sent["value"]!["value"]!["@schema"]!.GetValue<string>()).IsNotEqualTo("signature");
    }

    [Test]
    public async Task AFriendsFile_StaysClosed_UntilDecrypt()
    {
        var message = await FromBob();
        At(Anna);
        System.IO.File.WriteAllBytes(File("message.plang"), message);
        await Load("message.plang", "got");

        await Closed("got");
        await DecryptOpens("got");
        await Assert.That(await Read("back!encryption")).IsNull();
        // the signature inside the encryption: who wrote it
        await Assert.That(await Read("back!signature.identity")).IsEqualTo(await PublicKey(Bob));
    }

    // the window and the nonce are the outer signature's: what is inside is checked with neither
    [Test]
    public async Task AFriendsFile_IsDecryptedTwice_LongAfterAMessagesWindow()
    {
        var message = await FromBob();
        At(Anna);
        await Done("variable.set(Name=%!signing.setting.expiry%, Value=\"1s\")");
        System.IO.File.WriteAllBytes(File("message.plang"), message);
        await Task.Delay(1500);
        await Load("message.plang", "got");

        await DecryptOpens("got");
        await Into("again", "crypto.decrypt(Value=%got%)");

        await Holds("again");
    }

    [Test]
    public async Task OneValueForTwoFriends_EachOpensTheirOwnAndNotTheOthers()
    {
        await Friend(Anna, Bob, "anna");
        await Friend(Carol, Bob, "carol");
        var forAnna = await Encrypted(Bob, "anna");
        var forCarol = await Encrypted(Bob, "carol");

        await Arrives(forAnna);
        await Opens("got");
        await Arrives(forCarol, Carol);
        await Opens("got");
        await Arrives(forAnna, Carol, "other");
        await Closed("other");
        await Fails("crypto.decrypt(Value=%other%)");
    }

    // what Bob passes on of what he got is Bob's own writing: Anna's signature doesn't travel with it
    [Test]
    public async Task WhatBobClosesAgainForCarol_IsWrittenByBob()
    {
        await Friend(Bob, Anna, "bob");
        var fromAnna = await Encrypted(Anna, "bob");
        await Arrives(fromAnna, Bob);
        await Holds("got");
        await Friend(Carol, Bob, "carol");
        await Into("onward", "crypto.encrypt(Value=%got%, Encryption={key: %carol%})");
        var onward = await Wire("onward");

        await Arrives(onward, Carol);

        await Assert.That(LayerIn(onward)["identity"]!.GetValue<string>()).IsEqualTo(await PublicKey(Bob));
        At(Carol);
        await Assert.That(await Read("got!encryption.identity.publicKey")).IsEqualTo(await PublicKey(Bob));
    }

    [Test]
    public async Task AnArchivedKey_StillOpensAFriendsMessage()
    {
        At(Anna);
        await Done("key.create(Name=\"home\")");
        await Done("key.create(Name=\"work\")");
        await Friend(Anna, Bob, options: "Name=\"work\"");
        var message = await Encrypted(Bob);
        At(Anna);
        await Done("key.archive(Name=\"work\")");

        await Arrives(message);

        await Opens("got");
    }

    // a key kept in a book or a database has no signature of its own, and encrypt takes it (decision 35)
    [Test]
    public async Task AKeyOutOfADict_IsAFriendsKey()
    {
        await Friend(Anna, Bob);
        await Done("variable.set(Name=%book%, Value={\"anna\": %key%})");

        var message = await Encrypted(Bob, "book.anna");

        await Arrives(message);
        await Opens("got");
    }

    [Test]
    public async Task AKeyOutOfASavedFile_IsAFriendsKey()
    {
        await Friend(Anna, Bob);
        await Done("variable.set(Name=%book%, Value={\"anna\": %key%})");
        await Save("book", "book.plang");
        await Load("book.plang", "kept");

        var message = await Encrypted(Bob, "kept.anna");

        await Arrives(message);
        await Opens("got");
    }

    // ---- what the step names ----

    [Test]
    public async Task ASecretTheStepNames_Goes_AndIsASecretAtTheFriends()
    {
        const string pin = "4711-only-in-the-pin";
        await Friend(Anna, Bob);
        await Done($"variable.set(Name=%pw%, Value=\"{pin}\", Type={{name:\"sensitive\"}})");
        await Into("secret", "crypto.encrypt(Value=%pw%, Encryption={key: %key%})");
        var message = await Wire("secret");

        await Arrives(message);

        await Assert.That(await Read("got!type.name")).IsEqualTo("sensitive");
        await Assert.That(await Written("got", global::app.View.Store)).Contains(pin);
        await Assert.That(await Written("got", global::app.View.Debug)).DoesNotContain(pin);
    }

    [Test]
    public async Task ASecretInsideSomethingBigger_StopsTheStep_AndIsNamed()
    {
        await Friend(Anna, Bob);
        await Done("variable.set(Name=%pw%, Value=\"4711\", Type={name:\"sensitive\"})");
        await Done("variable.set(Name=%box%, Value={\"in\": %pw%})");

        var made = await Run("crypto.encrypt(Value=%box%, Encryption={key: %key%})");

        await Assert.That(made.Success).IsFalse();
        await Assert.That(made.Peek().IsNull).IsTrue();
        await Assert.That(made.Error!.Message).Contains("box.in is a secret");
    }

    // the writer signs with plang's own word for who it is for, so a program can't say it
    [Test]
    [Arguments("plang encryption for abc")]
    [Arguments("Plang Encryption for abc")]
    [Arguments("PLANG ENCRYPTION")]
    [Arguments("plang snapshot")]
    [Arguments("Plang Snapshot")]
    public async Task ASignWithPlangsOwnContractWord_IsRefused(string contract)
    {
        await Done(Message);
        await Done("signing.sign(Data=%message%, Contract=[\"my own contract\"])");

        var signed = await Run($"signing.sign(Data=%message%, Contract=[\"{contract}\"])");

        await Assert.That(signed.Error?.Key).IsEqualTo("ContractReserved").Because($"'{contract}' was signed");
        await Assert.That(signed.Peek().IsNull).IsTrue();
    }

    // the words are plang's two, not every one that begins as they do
    [Test]
    public async Task ASignWithAContractThatOnlyBeginsWithPlang_IsSigned()
    {
        await Done(Message);

        await Done("signing.sign(Data=%message%, Contract=[\"plang meetup\"])");
    }

    // nor when the word is what a variable holds, alone, as the list, or as a row in one
    [Test]
    [Arguments("[%word%]", "plang encryption for abc")]
    [Arguments("%words%", "plang encryption for abc")]
    [Arguments("[\"I accept\", %word%]", "plang encryption for abc")]
    [Arguments("[%word%]", "plang snapshot")]
    [Arguments("%words%", "plang snapshot")]
    [Arguments("[\"I accept\", %word%]", "plang snapshot")]
    public async Task ASignWithPlangsOwnContractWord_OutOfAVariable_IsRefused(string contract, string word)
    {
        await Done(Message);
        await Done($"variable.set(Name=%word%, Value=\"{word}\")");
        await Done("variable.set(Name=%words%, Value=[%word%])");

        var signed = await Run($"signing.sign(Data=%message%, Contract={contract})");

        await Assert.That(signed.Error?.Key).IsEqualTo("ContractReserved").Because(signed.Error?.Message ?? "it was signed");
        await Assert.That(signed.Peek().IsNull).IsTrue();
    }

    // no hash covers a name, so whoever wrote the closed bytes could have put one there
    [Test]
    public async Task ANameInTheClosedBytes_IsDropped()
    {
        await Done(Order);
        // closed and opened through the Data's own two doors, so the name in the closed bytes is one the test knows:
        // a step would close its option's name and give the answer another
        var order = await Ctx.Variable.Get("order");
        await Assert.That(await Written(order, global::app.View.Store)).Contains("\"name\":\"order\"");
        var (keys, missing) = _app.Code.Get<global::app.module.key.code.IEncryption>();
        await Assert.That(keys).IsNotNull().Because(missing?.Message ?? "");
        var key = await (await keys!.Default(Ctx)).Value();
        var algorithm = (await Ctx.Setting.Get<global::app.module.crypto.setting.@this>()).Encryption.Algorithm.Value;
        var secret = await order.Encrypt(key!, algorithm);
        await secret.IsSuccess();

        var back = await secret.Decrypt();

        await back.IsSuccess();
        await Assert.That(back.Name).IsNotEqualTo("order");
    }
}
