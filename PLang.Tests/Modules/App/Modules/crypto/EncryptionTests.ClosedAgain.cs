namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// What opens or goes on by itself is only what the app itself closed or saved. Somebody who holds a stolen file or run of
/// the app's can close it again for the app, and nothing a goal then does with it makes it the app's; what the app closes
/// itself opens as before.
/// </summary>
public partial class EncryptionTests
{
    // ---- the app's stolen file, closed again by Eve ----

    // Eve takes the file Anna closed for herself and closes it for Anna's public half; %key% is that half at Eve's
    private async Task<byte[]> ClosedAgainByEve(string holds = "%again%", string options = "key: %key%")
    {
        At(Anna);
        await Secret();
        await Save("secret", "own.plang");
        var stolen = System.IO.File.ReadAllBytes(File("own.plang"));
        return await EveCloses(stolen, holds, options);
    }

    // what bytes hold, closed by Eve and sent: alone, or inside what holds says
    private async Task<byte[]> EveCloses(byte[] bytes, string holds, string options)
    {
        await Friend(Anna, Eve);
        await Arrives(bytes, Eve, "stolen");
        await Into("again", $"crypto.encrypt(Value=%stolen%, Encryption={{{options}}})");
        await Done($"variable.set(Name=%sends%, Value={holds})");
        return await Wire("sends");
    }

    // %name% saved: a closed value in the file, and closed still in the next run
    private async Task SavedStaysEves(string name)
    {
        await Save(name, "kept.plang");
        await Assert.That(System.IO.File.ReadAllText(File("kept.plang"))).Contains("\"@schema\":\"encryption\"");
        await NextRun();
        await Load("kept.plang", "kept");
        await Closed("kept");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheAppsFileClosedAgainByEve_Saved_StaysClosed(bool signed)
    {
        await Arrives(await ClosedAgainByEve());
        if (signed) await Into("got", "signing.sign(Data=%got%)");

        await SavedStaysEves("got");
    }

    // Eve's closing is taken off by the step, and what was under it is still nothing the app closed here
    [Test]
    [Arguments("key: %key%", "crypto.decrypt(Value=%got.form%)")]
    [Arguments("password: \"eves own\"", "crypto.decrypt(Value=%got.form%, Password=%pw%)")]
    public async Task TheAppsFileClosedAgainByEve_DecryptedOutOfAFormAndSaved_StaysClosed(string closing, string decrypt)
    {
        var sent = await ClosedAgainByEve("{\"form\": %again%}", closing);
        await Arrives(sent);
        await Done("variable.set(Name=%pw%, Value=\"eves own\")");

        await Into("opened", decrypt);

        await SavedStaysEves("opened");
    }

    [Test]
    public async Task TheAppsFileClosedAgainByEve_KeptInAStoreRow_StaysClosed()
    {
        await Arrives(await ClosedAgainByEve());
        await (await _app.store.Set("kept", "form", await Ctx.Variable.Get("got"))).IsSuccess();

        await NextRun();
        var rows = await _app.store.GetAll<global::app.type.item.@this>("kept");
        await Ctx.Variable.Set("kept", (await rows.Value())!.Items(Ctx).Single());

        await Closed("kept");
    }

    // ---- the app's stolen run, closed again by Eve ----

    // refused: and not by having gone on, which a run with no frame says as NoFrameToResume
    private async Task DoesNotGoOnFromTheNextRun(string name)
    {
        await Save(name, "kept.plang");
        await NextRun();
        await Load("kept.plang", "kept");

        var resumed = await Run("snapshot.resume(Snapshot=%kept%)");

        await Assert.That(resumed.Success).IsFalse();
        await Assert.That(resumed.Error!.Key).IsNotEqualTo("NoFrameToResume").Because("it went on");
    }

    private async Task<byte[]> RunClosedByEve(string holds)
    {
        await SavedRun();
        await Save("run", "run.plang");
        return await EveCloses(System.IO.File.ReadAllBytes(File("run.plang")), holds, "key: %key%");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheAppsRunClosedByEve_Saved_DoesNotGoOn(bool signed)
    {
        await Arrives(await RunClosedByEve("%again%"));
        if (signed) await Into("got", "signing.sign(Data=%got%)");

        await DoesNotGoOnFromTheNextRun("got");
    }

    [Test]
    public async Task TheAppsRunClosedByEve_DecryptedOutOfAFormAndSaved_DoesNotGoOn()
    {
        await Arrives(await RunClosedByEve("{\"form\": %again%}"));

        await Into("opened", "crypto.decrypt(Value=%got.form%)");

        await DoesNotGoOnFromTheNextRun("opened");
    }

    // ---- what the app closes itself goes on opening ----

    // %name% taken out of where it is put; a store row is kept in one run and read in the next
    private async Task<string> Through(string name, string through)
    {
        switch (through)
        {
            case "a list":
                await Done($"variable.set(Name=%list%, Value=[%{name}%])");
                await Done("variable.set(Name=%back%, Value=%list[0]%)");
                return "back";
            case "a dict":
                await Done($"variable.set(Name=%dict%, Value={{\"form\": %{name}%}})");
                await Done("variable.set(Name=%back%, Value=%dict.form%)");
                return "back";
            case "a store row":
                await (await _app.store.Set("own", "form", await Ctx.Variable.Get(name))).IsSuccess();
                await NextRun();
                var rows = await _app.store.GetAll<global::app.type.item.@this>("own");
                await Ctx.Variable.Set("back", (await rows.Value())!.Items(Ctx).Single());
                return "back";
            default:
                return name;
        }
    }

    private async Task OpensByItselfInTheNextRun(string file)
    {
        await NextRun();
        await Load(file, "kept");
        await Holds("kept");
    }

    [Test]
    [Arguments("a variable")]
    [Arguments("a list")]
    [Arguments("a dict")]
    [Arguments("a store row")]
    public async Task WhatTheAppEncryptedAndSaved_OpensByItself(string through)
    {
        At(Anna);
        await Secret();

        var name = await Through("secret", through);
        if (through == "a store row") await Holds(name);
        await Save(name, "own.plang");

        await OpensByItselfInTheNextRun("own.plang");
    }

    [Test]
    [Arguments("a variable")]
    [Arguments("a list")]
    [Arguments("a dict")]
    public async Task WhatTheAppSavedUsingEncryption_OpensByItself(string through)
    {
        At(Anna);
        await Done(Order);

        var name = await Through("order", through);
        await Done($"file.save(Path=\"own.plang\", Value=%{name}%, Encryption={{}})");

        await Assert.That(System.IO.File.ReadAllText(File("own.plang"))).DoesNotContain(Content);
        await OpensByItselfInTheNextRun("own.plang");
    }

    // what was read from such a file, kept in a row, read in the next run and saved with encryption again
    [Test]
    public async Task WhatTheAppSavedUsingEncryption_OutOfAStoreRow_SavedUsingEncryption_OpensByItself()
    {
        At(Anna);
        await Done(Order);
        await Done("file.save(Path=\"own.plang\", Value=%order%, Encryption={})");
        await NextRun();
        await Load("own.plang", "got");

        var name = await Through("got", "a store row");

        await Holds(name);
        await Done($"file.save(Path=\"again.plang\", Value=%{name}%, Encryption={{}})");
        await Assert.That(System.IO.File.ReadAllText(File("again.plang"))).DoesNotContain(Content);
        await OpensByItselfInTheNextRun("again.plang");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheAppsOwnFile_ReadAndSavedAgain_OpensByItself(bool looked)
    {
        At(Anna);
        await Secret();
        await Save("secret", "own.plang");
        await NextRun();
        await Load("own.plang", "got");
        if (looked) await Holds("got");

        await Save("got", "again.plang");

        await OpensByItselfInTheNextRun("again.plang");
    }

    // ---- what the app sent, sent back bare ----

    // %got%: a value Anna closed for herself and sent, as Eve sends it in again, nothing of Eve's on it
    private async Task SentBackBare()
    {
        At(Anna);
        await Secret();
        var sent = await Wire("secret");
        await Arrives(sent);
    }

    [Test]
    public async Task WhatTheAppSent_SentBackBare_Saved_StaysClosed()
    {
        await SentBackBare();

        await SavedStaysEves("got");
    }

    [Test]
    public async Task WhatTheAppSent_SentBackBare_KeptInAStoreRow_StaysClosed()
    {
        await SentBackBare();

        var name = await Through("got", "a store row");

        await Closed(name);
        await DecryptOpens(name);
    }

    // ---- a step over a closed value ----

    // what the step closed here is the app's and opens; what was closed already and arrived is inside it, still closed
    [Test]
    public async Task AnArrivedClosedValue_EncryptedAndSaved_OpensOnlyTheOuter()
    {
        await SentBackBare();
        await Into("outer", "crypto.encrypt(Value=%got%)");
        await Save("outer", "kept.plang");

        await NextRun();
        await Load("kept.plang", "kept");
        await Closed("kept");
        // one decrypt is enough: the outer opened by itself at the read
        await DecryptOpens("kept");

        await Save("kept", "again.plang");
        await NextRun();
        await Load("again.plang", "later");
        await Closed("later");
        await DecryptOpens("later");
    }

    [Test]
    public async Task ASignStepOverTheAppsOwnClosedValue_Saved_OpensByItself()
    {
        At(Anna);
        await Secret();
        await Into("secret", "signing.sign(Data=%secret%)");
        await Save("secret", "own.plang");

        await OpensByItselfInTheNextRun("own.plang");
    }

    [Test]
    public async Task ASignStepOverAnArrivedClosedValue_Saved_StaysClosed()
    {
        await SentBackBare();
        await Into("got", "signing.sign(Data=%got%)");

        await SavedStaysEves("got");
    }

    // ---- kept in a row, a value still says it came encrypted ----

    // out of a row in the next run it says how it came, and a save that says nothing closes it
    private async Task SavedClosedOutOfARow(string name)
    {
        var row = await Through(name, "a store row");

        await Assert.That(await Read(row + "!encryption")).IsNotNull();
        await SavesEncrypted(row);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReadFromAnEncryptedFile_KeptInAStoreRow_IsSavedEncrypted(bool looked)
    {
        await CameEncrypted();
        if (looked) await Holds("got");

        await SavedClosedOutOfARow("got");
    }

    [Test]
    public async Task WhatAFriendEncrypted_KeptInAStoreRow_IsSavedEncrypted()
    {
        await Arrives(await FromBob());
        await Opens("got");

        await SavedClosedOutOfARow("got");
    }

    // each says how it came: the order by the app's own key, the card inside it by Bob
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AFriendsCardInsideAnOrderTheAppEncrypts_StillSaysItIsTheFriends(bool looked)
    {
        var bob = await PublicKey(Bob);
        await Arrives(await FromBob());
        if (looked) await Holds("got");
        await Done("variable.set(Name=%order%, Value={\"number\": 7, \"card\": %got%})");
        await Encrypt("order");
        await Save("secret", "order.plang");

        await NextRun();
        await Load("order.plang", "order");

        // the app's own names nobody
        await Assert.That(await Read("order!encryption")).IsNotNull();
        await Assert.That((await Run("variable.set(Name=%who%, Value=%order!encryption.identity%)")).Success).IsFalse();
        await Assert.That(await Read("order.card!encryption.identity")).IsEqualTo(bob);
        await Holds("order.card");
    }

    [Test]
    public async Task NeverEncrypted_KeptInAStoreRow_SaysNothing_AndIsSavedOpen()
    {
        At(Anna);
        await Done(Order);

        var row = await Through("order", "a store row");

        await Assert.That(await Read(row + "!encryption")).IsNull();
        await Save(row, "plain.plang");
        var file = System.IO.File.ReadAllText(File("plain.plang"));
        await Assert.That(file).Contains(Content);
        await Assert.That(file).DoesNotContain("\"@schema\":\"encryption\"");
    }
}
