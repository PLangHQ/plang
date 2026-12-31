namespace PLang.Tests.App.Modules.encrypting;

/// <summary>What is about a value (<c>%x!note%</c>) beside its signatures and its encryption.</summary>
public partial class EncryptionTests
{
    // Anna can't open what Bob closed for Carol; she notes something about it and keeps it, and it is still Bob's to Carol
    [Test]
    public async Task WhatStaysClosed_WithANote_KeptInAStoreRow_IsStillWhatWasSent()
    {
        var bob = await PublicKey(Bob);
        await Friend(Carol, Bob);
        await Arrives(await Encrypted(Bob));
        await Closed("got");
        await Done("variable.set(Name=%got!note%, Value=\"for Carol\")");
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);

        var row = await Through("got", "a store row");

        await (await Ctx.Variable.Get(row)).IsSuccess();
        await Assert.That(await Read(row + "!note")).IsEqualTo("for Carol");
        await Assert.That(await Read(row + "!signature.identity")).IsEqualTo(bob);
        await Closed(row);
        await Arrives(await Wire(row), Carol);
        await DecryptOpens("got");
    }

    // a permission's signature is over the note that says what it gives, which stays in the app: sent, it is a path with
    // no giver, and it arrives
    [Test]
    public async Task APermissionJustGiven_SentOn_IsAPathNobodyElseSigned()
    {
        At(Anna);
        var me = await Mine();
        await Ctx.Variable.Set("me", new global::app.data.@this("me", me, context: Ctx));
        await Into("given", "permission.give(Identity=%me%, Path=\"/data/a.txt\")");
        await Assert.That((await Ctx.Variable.Get("given")).Signature!.All.Length).IsEqualTo(1);

        var message = await Wire("given");

        await Assert.That(System.Text.Encoding.UTF8.GetString(message)).DoesNotContain("permission");
        await Arrives(message, Carol);
        await Assert.That((await Ctx.Variable.Get("got")).HasProperties).IsFalse();
    }

    // the note on a permission just given is under its signature, as it is on one read back from the store
    [Test]
    public async Task ANoteOnAPermissionJustGiven_TakesItsSignature()
    {
        At(Anna);
        await Ctx.Variable.Set("me", new global::app.data.@this("me", await Mine(), context: Ctx));
        await Into("given", "permission.give(Identity=%me%, Path=\"/data/a.txt\")");

        await Done("variable.set(Name=%given!note%, Value=\"mine\")");

        await Assert.That((await Ctx.Variable.Get("given")).Signature).IsNull();
    }

    // a dict of somebody's own with a field of that name is no row, and arrives with it
    [Test]
    public async Task AFieldNamedProperties_InADict_Arrives()
    {
        At(Bob);
        await Done("variable.set(Name=%order%, Value={\"form\": {\"type\": \"object\", \"properties\": {\"total\": 42}}})");

        await Arrives(await Wire("order"));

        await Assert.That(await Read("got.form.properties.total")).IsEqualTo("42");
    }

    // what the app closed for itself holds what is about the value and opens with it; what it closes for a friend doesn't
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ANote_IsClosedWithTheValue_ForTheAppAlone(bool friend)
    {
        await Friend(Bob, Anna);
        await Done(Order);
        await Done("variable.set(Name=%order!note%, Value=\"mine\")");
        await Into("secret", $"crypto.encrypt(Value=%order%{(friend ? ", Encryption={key: %key%}" : "")})");
        await Arrives(await Wire("secret"), friend ? Bob : Anna);

        await Into("back", "crypto.decrypt(Value=%got%)");

        await Assert.That((await Ctx.Variable.Get("back")).HasProperties).IsEqualTo(!friend);
        await Holds("back");
    }

    // a run holds what is about it wherever it is written, so a secret there stops the step that saves it, by its name
    [Test]
    public async Task ASecretAboutARun_StopsTheSave_AndIsNamed()
    {
        await SavedRun();
        await Pw();
        await Done("variable.set(Name=%run!token%, Value=%pw%)");

        var saved = await Run("file.save(Path=\"run.plang\", Value=%run%)");

        await Assert.That(saved.Error?.Key).IsEqualTo("SecretInside");
        await Assert.That(saved.Error!.Message).Contains("!token");
    }

    // a list is signed over the run in it with what is about that run, so a note on the run is a change of the list, and
    // one on the list isn't
    [Test]
    public async Task ANoteOnARunInASignedList_DropsTheListsSignature()
    {
        await SavedRun();
        await Done("variable.set(Name=%box%, Value=[])");
        await Done("list.add(ListName=%box%, Value=%run%)");
        await Into("box", "signing.sign(Data=%box%)");
        await Done("variable.set(Name=%box!note%, Value=\"mine\")");
        await Assert.That((await Ctx.Variable.Get("box")).Signature).IsNotNull();

        await Done("variable.set(Name=%box[0]!note%, Value=\"mine\")");

        await NobodySigned("box");
    }

    // what somebody says is about a value, in a part of what they sent that nobody has opened, is a field no reader reads:
    // it isn't there when the message was changed and kept, in a row or in a file closed with the app's own key
    [Test]
    [Arguments("a store row")]
    [Arguments("a closed file")]
    public async Task ANoteSomebodySent_InAPartNobodyOpened_IsntThereWhenKept(string kept)
    {
        At(Bob);
        await Ctx.Variable.Set("box", new global::app.data.@this("box", new global::app.type.item.wire.@this(
            """[{"type":{"name":"text"},"value":"hello","properties":{"note":"eve-says"}}]""",
            _app.type.list["list"], _app.type.list.Plang, global::app.View.Out), context: Ctx));
        var bytes = await Wire("box");
        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes)).Contains("eve-says");
        await Arrives(bytes);
        await Done("list.add(ListName=%got%, Value=\"mine\")");

        var back = "back";
        if (kept == "a store row") back = await Through("got", kept);
        else
        {
            await Done("file.save(Path=\"kept.plang\", Value=%got%, Encryption={})");
            await NextRun();
            await Load("kept.plang", back);
        }

        await Assert.That(await Read(back + "[0]")).IsEqualTo("hello");
        await NotThere(back + "[0]!note");
    }

    // a message kept as it came, its signer's field in it one no reader reads: closed with the app's own key it holds the
    // bytes they signed, so it opens, signed by them
    [Test]
    [Arguments("foo")]
    [Arguments("properties")]
    public async Task AMessageHoldingAFieldNobodyReads_EncryptedForTheApp_OpensWithItsSigner(string field)
    {
        var eve = await PublicKey(Eve);
        await Arrives(await FromEveHolding(field), Anna);

        await Into("secret", "crypto.encrypt(Value=%got%)");
        await Into("back", "crypto.decrypt(Value=%secret%)");

        await Assert.That(await Read("back.form.total")).IsEqualTo("5");
        await Assert.That(await Read("back!signature.identity")).IsEqualTo(eve);
    }

    // for somebody else it is closed as it crosses, so it opens, signed by whoever wrote it
    [Test]
    [Arguments("{key: %key%}", "")]
    [Arguments("{password: %pw%}", ", Password=%pw%")]
    public async Task AMessageHoldingAFieldNobodyReads_EncryptedForSomebodyElse_OpensWithItsSigner(string encryption, string opening)
    {
        var eve = await PublicKey(Eve);
        await Friend(Carol, Anna);
        await Pw();
        await Arrives(await FromEveHolding("foo"), Anna);
        await Into("secret", $"crypto.encrypt(Value=%got%, Encryption={encryption})");

        await Arrives(await Wire("secret"), who: Carol);
        await Pw();
        await Into("back", $"crypto.decrypt(Value=%got%{opening})");

        await Assert.That(await Read("back.form.total")).IsEqualTo("5");
        await Assert.That(await Read("back!signature.identity")).IsEqualTo(eve);
    }

    // what is about a value in a list stays in the app as one on its own does
    [Test]
    public async Task ANoteOnAValueInAList_IsNotSent()
    {
        At(Bob);
        await Done(Order);
        await Done("variable.set(Name=%order!note%, Value=\"mine\")");
        await Done("variable.set(Name=%box%, Value=[])");
        await Done("list.add(ListName=%box%, Value=%order%)");
        await Assert.That(await Read("box[0]!note")).IsEqualTo("mine");

        var bytes = await Wire("box");
        await Arrives(bytes);

        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes)).DoesNotContain("mine");
        await Assert.That(await Read("got[0].buyer")).IsEqualTo(Content);
    }

    // one put on what the app closed, kept in a row: the row opens by itself, with it
    [Test]
    public async Task ANoteOnWhatTheAppClosed_KeptInAStoreRow_IsOnWhatOpens()
    {
        At(Anna);
        await Done(Order);
        await Encrypt("order");
        await Done("variable.set(Name=%secret!note%, Value=\"mine\")");

        var row = await Through("secret", "a store row");

        await Holds(row);
        await Assert.That(await Read(row + "!note")).IsEqualTo("mine");
    }
}
