using System.Text.Json.Nodes;
using Identity = global::app.module.identity.Identity;
using binary = global::app.type.item.binary.@this;
using text = global::app.type.item.text.@this;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>What a list of signatures costs whoever reads it, what goes along when it is sent, and one of them kept as a
/// value.</summary>
public partial class EncryptionTests
{
    // the real signer, counting the signatures it checks
    private sealed class CountingSigner : global::app.module.signing.code.ISigning
    {
        private readonly global::app.module.signing.code.Ed25519 _signer = new();
        public string Name => "counting";
        public bool IsBuiltIn { get; set; } = true;
        public string? Source { get; set; }
        public int Checked;

        public (global::app.module.signing.code.KeyPair? keys, global::app.error.@this? error) GenerateKeyPair() => _signer.GenerateKeyPair();
        public binary Sign(binary bytes, text secret) => _signer.Sign(bytes, secret);
        public bool Verify(binary bytes, binary signature, text identity)
        {
            Checked++;
            return _signer.Verify(bytes, signature, identity);
        }
    }

    private CountingSigner Counted()
    {
        var counting = new CountingSigner();
        _app.Code.Register<global::app.module.signing.code.ISigning>(counting);
        _app.Code.SetDefault<global::app.module.signing.code.ISigning>(counting.Name);
        return counting;
    }

    // ---- what a check costs ----

    // each signature is math for who reads it, so a message seen before is told by the outermost alone
    [Test]
    public async Task OneOfManySignatures_SeenBefore_CostsTheMathOfOne()
    {
        await Deep(1);
        await SignedBy(9);
        var message = await Wire("order");
        At(Carol);
        var signer = Counted();
        await Arrives(message, Carol);
        await Assert.That(signer.Checked).IsEqualTo(10);
        signer.Checked = 0;

        var again = await _app.type.list.Plang.Decode(message, Ctx, global::app.View.Out);

        await Assert.That(again.Error?.Key).IsEqualTo("NonceReplay");
        await Assert.That(signer.Checked).IsEqualTo(1);
    }

    // a copy somebody damaged is refused by its hashes before its nonce counts, so the true one still arrives
    [Test]
    public async Task ADamagedCopyThatComesFirst_LeavesTheTrueOneItsNonce()
    {
        await Deep(1);
        await SignedBy(2);
        var message = await Wire("order");
        At(Carol);
        var text = System.Text.Encoding.UTF8.GetString(message);
        await Assert.That(text).Contains("\"value\":42}");
        var damaged = System.Text.Encoding.UTF8.GetBytes(text.Replace("\"value\":42}", "\"value\":43}"));

        var read = await _app.type.list.Plang.Decode(damaged, Ctx, global::app.View.Out);

        await Assert.That(read.Error?.Key).IsEqualTo("DataHashMismatch");
        await Arrives(message, Carol);
    }

    // %what% as who sends it, under a nonce who chose: none given, a new one
    private async Task<(byte[] wire, global::app.type.item.text.@this nonce)> SentUnderNonce(string who, global::app.type.item.text.@this? nonce = null)
    {
        At(who);
        var signed = await (await _app.Identity()).Sign(new global::app.data.@this("x", "from " + who, context: Ctx),
            null, null, null, Ctx);
        await signed.IsSuccess();
        if (nonce != null) signed = signed.UnderNonce(nonce);
        return (await signed.AsSigned(), signed.Signature!.Top.Nonce);
    }

    // a nonce is its signer's: another who uses it, by chance or to be first with it, takes nothing from them
    [Test]
    public async Task TwoSignersWithOneNonce_BothArrive()
    {
        var (bobs, nonce) = await SentUnderNonce(Bob);
        var (carols, same) = await SentUnderNonce(Carol, nonce);
        await Assert.That(same.ToString()).IsEqualTo(nonce.ToString());

        await Arrives(bobs, Anna, "first");
        await Holds(await Ctx.Variable.Get("first"));
        await Arrives(carols, Anna, "second");
        await Holds(await Ctx.Variable.Get("second"));

        // each still counts once for its own signer
        foreach (var again in new[] { bobs, carols })
        {
            var read = await _app.type.list.Plang.Decode(again, Ctx, global::app.View.Out);
            if (read.Success) await read.Value();
            await Assert.That(read.Error?.Key).IsEqualTo("NonceReplay");
        }
    }

    private static async Task Holds(global::app.data.@this arrived)
    {
        await arrived.Value();
        await arrived.IsSuccess();
    }

    // cut anywhere, a message at the limit is refused as any broken one is, and the whole one still arrives
    [Test]
    public async Task APaperAtTheLimit_CutOff_IsRefused()
    {
        await Deep(1);
        await SignedBy(Limit);
        var message = await Wire("order");
        At(Carol);

        foreach (var length in new[] { message.Length / 4, message.Length / 2, message.Length * 9 / 10, message.Length - 2 })
        {
            var read = await _app.type.list.Plang.Decode(message[..length], Ctx, global::app.View.Out);
            if (read.Success) await read.Value();

            await Assert.That(read.Success).IsFalse().Because($"cut at {length} of {message.Length} it was read");
        }
        await Arrives(message, Carol);
    }

    // the data is changed, and there is one signature too many: what is said is the count, so nothing was hashed
    [Test]
    public async Task OneMoreThanTheLimit_IsRefusedBeforeAnythingIsHashed()
    {
        await Deep(1);
        await SignedBy(Limit);
        var text = System.Text.Encoding.UTF8.GetString(await Wire("order"));
        // the data lies under them all, so its number is the last one there
        var at = text.LastIndexOf("42", StringComparison.Ordinal);
        var damaged = System.Text.Encoding.UTF8.GetBytes(text[..at] + "43" + text[(at + 2)..]);
        At(Carol);
        var control = await _app.type.list.Plang.Decode(damaged, Ctx, global::app.View.Out);
        if (control.Success) await control.Value();
        await Assert.That(control.Error?.Key).IsEqualTo("DataHashMismatch").Because(control.Error?.Message ?? "it was read");

        var read = await _app.type.list.Plang.Decode(OneMore(damaged), Ctx, global::app.View.Out);

        await Assert.That(read.Error?.Key).IsEqualTo("SignatureTooDeep").Because(read.Error?.Message ?? "it was read");
    }

    // The kinds of hash a signature takes. One over another binds what is under it by that hash alone, and which kind it is
    // is said by whoever signed, so a kind that is weak lets a stranger put another value under a signature. A new one
    // belongs here only if no two values of the same digest can be found.
    [Test]
    public async Task ASignatureTakesTheseKindsOfHash_AndNoOther()
    {
        var kinds = typeof(global::app.@this).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(global::app.module.crypto.type.hash.kind.@this).IsAssignableFrom(type))
            .Select(type => type.Namespace!.Split('.').Last()).Order();

        await Assert.That(string.Join(", ", kinds)).IsEqualTo("keccak256, sha256");
    }

    // ---- one kept as a value ----

    // it holds all it lies over, each a level down: as many as fit are saved, sent and read back, and one more is refused
    // where it is written, never first where it is read
    [Test]
    public async Task OneOverManyKeptAsAValue_IsReadBackOrRefusedWhereItIsWritten()
    {
        At(Anna);
        await Deep(1);
        await SignedBy(0);
        int signed = 0, saved = 0, refused = 0;
        foreach (var many in new[] { 40, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, Limit })
        {
            At(Anna);
            await SignInTurns(signed, many);
            signed = many;
            await Done("identity.setDefault(Name=\"sender\")");
            await Done("variable.set(Name=%kept%, Value=%order!signature.list.last%)");
            await Done("variable.set(Name=%form%, Value={\"by\": %kept%})");

            var result = await Run($"file.save(Path=\"form{many}.plang\", Value=%form%)");
            var (error, written) = await Sending("form");

            await Assert.That(error?.Key).IsEqualTo(result.Error?.Key).Because($"{many}: {error?.Message}");
            if (result.Success)
            {
                saved++;
                await Load($"form{many}.plang", "back");
                await Done("signing.verify(Data=%back.by%)");
                await Arrives(await Wire("form"), Carol);
                await Done("signing.verify(Data=%got.by%)");
                continue;
            }
            refused++;
            await Assert.That(error!.Key).IsEqualTo("ValueTooDeep").Because($"{many}: {error.Message}");
            await Assert.That(written).IsEqualTo(0);
            await Assert.That(System.IO.File.Exists(File($"form{many}.plang"))).IsFalse();
        }
        await Assert.That(saved).IsGreaterThan(0);
        await Assert.That(refused).IsGreaterThan(0);
    }

    // the whole list of a paper at the limit holds each with all it lies over
    [Test]
    public async Task TheListOfAPaperAtTheLimit_SavedWhole_IsRefused_AndThePaperIsNot()
    {
        await Deep(1);
        await SignedBy(Limit);
        await Done("variable.set(Name=%signers%, Value=%order!signature.list%)");

        var result = await Run("file.save(Path=\"signers.plang\", Value=%signers%)");

        await Assert.That(result.Error?.Key).IsEqualTo("ValueTooDeep").Because(result.Error?.Message ?? "it was saved");
        await Save("order", "order.plang");
        await Load("order.plang", "back");
        await Assert.That(await Count("back")).IsEqualTo(Limit.ToString());
    }

    // ---- what goes along ----

    // a closed value of the app's own, posted as it was read from its file, is still the layer its signature is over
    [Test]
    public async Task AClosedValueFromTheAppsOwnFile_SentOn_ArrivesAsItsLayer()
    {
        await Friend(Bob, Anna);
        At(Anna);
        await Done(Message);
        await Into("secret", "crypto.encrypt(Value=%message%, Encryption={key: %key%})");
        await Save("secret", "forbob.plang");
        await Load("forbob.plang", "held");
        await Closed("held");

        var message = await Wire("held");

        await Assert.That(JsonNode.Parse(message)!["value"]!["@schema"]!.GetValue<string>()).IsEqualTo("encryption");
        await Arrives(message, Bob);
        await Opens("got");
    }

    // a secret in what somebody sent goes out in no message, whoever signed it
    [Test]
    public async Task ASecretPutIntoWhatSomebodySent_IsNotSentOn()
    {
        At(Bob);
        await Done(Paper);
        await Arrives(await Wire("order"));
        await Pw();
        await Done("variable.set(Name=%got.password%, Value=%pw%)");

        var written = await Written("got", global::app.View.Out);

        await Assert.That(written).DoesNotContain(Password);
    }

    // ---- who sent it ----

    // who sent a value is plang's to say: a property of that name, and a row of it, came from whoever sent them
    [Test]
    public async Task APropertyNamedSender_NeverAnswersForTheSender()
    {
        var bob = await PublicKey(Bob);
        At(Bob);
        await Done("variable.set(Name=%order%, Value={\"total\": 42, \"sender\": {\"identity\": \"eve\"}})");
        (await Ctx.Variable.Get("order")).Properties["sender"] = "eve";

        var made = await (await Ctx.Action("variable.set(Name=%who%, Value=%order!sender%)")).Start(Ctx);
        await Arrives(await Wire("order"));

        await Assert.That(made.Success && !made.Peek().IsNull).IsFalse();
        await Assert.That((await Ctx.Variable.Get("got")).Properties.ContainsKey("sender")).IsFalse();
        await Assert.That(await Read("got.sender.identity")).IsEqualTo("eve");
        await Assert.That(await Sender("got")).IsEqualTo(bob);
        await Assert.That((await Run("variable.set(Name=%got!sender%, Value=\"eve\")")).Error?.Key).IsEqualTo("VariableNotWritable");
    }

    // what the app closed for itself, sent back by somebody else, is not the app's to open because a goal saved it
    [Test]
    public async Task WhatTheAppClosed_SentBackAndSaved_StaysClosed()
    {
        At(Anna);
        await Done(Order);
        await Encrypt("order");
        await Save("secret", "order.plang");
        var sent = await SentOnBy(Eve, System.IO.File.ReadAllBytes(File("order.plang")));
        await Arrives(sent);
        await Closed("got");

        await Save("got", "back.plang");
        await Load("back.plang", "kept");

        await Closed("kept");
    }

    // %wrapped% at Eve: the file Anna closed for herself, which Eve got hold of, closed again by Eve
    private async Task<byte[]> ClosedAgainByEve(bool password, bool form)
    {
        await Friend(Anna, Eve);
        At(Anna);
        await Done(Order);
        await Encrypt("order");
        await Save("secret", "order.plang");
        await Arrives(System.IO.File.ReadAllBytes(File("order.plang")), Eve, "stolen");
        await Pw();
        await Into("wrapped", $"crypto.encrypt(Value=%stolen%, Encryption={{{(password ? "password: %pw%" : "key: %key%")}}})");
        if (form) await Done("variable.set(Name=%wrapped%, Value={\"form\": %wrapped%})");
        return await Wire("wrapped");
    }

    // what somebody closed again for the app opens to the app's own closed value: read, not made here, so a save says
    // nothing of it
    [Test]
    [Arguments(null)]
    [Arguments("signing.sign(Data=%got%)")]
    public async Task WhatTheAppClosed_ClosedAgainByAnotherAndSaved_StaysClosed(string? step)
    {
        await Arrives(await ClosedAgainByEve(password: false, form: false));

        if (step != null) await Into("got", step);
        await Save("got", "back.plang");
        await NextRun();
        await Load("back.plang", "kept");

        await Closed("kept");
        await DecryptOpens("kept");
    }

    // the same out of a field, by a step: who sent it is not on it at all
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WhatTheAppClosed_ClosedAgainInAField_DecryptedAndSaved_StaysClosed(bool password)
    {
        await Arrives(await ClosedAgainByEve(password, form: true));

        await Pw();
        await Into("out", $"crypto.decrypt(Value=%got.form%{(password ? ", Password=%pw%" : "")})");
        await Save("out", "back.plang");
        await NextRun();
        await Load("back.plang", "kept");

        await Closed("kept");
        await DecryptOpens("kept");
    }

    // what the app sent comes back as it left, the app's own signature outermost: kept in plang's store it is signed anew
    [Test]
    public async Task WhatTheAppClosedAndSent_SentBackAsItWas_StaysClosedInTheStore()
    {
        At(Anna);
        await Done(Order);
        await Encrypt("order");
        await Arrives(await Wire("secret"));
        await Closed("got");

        await (await _app.store.Set("kept", "back", await Ctx.Variable.Get("got"))).IsSuccess();
        await (await _app.store.Set("own", "order", await Ctx.Variable.Get("secret"))).IsSuccess();

        await Ctx.Variable.Set("back", (await (await _app.store.GetAll<global::app.type.item.@this>("kept")).Value())!.Items(Ctx).Single());
        await Ctx.Variable.Set("mine", (await (await _app.store.GetAll<global::app.type.item.@this>("own")).Value())!.Items(Ctx).Single());
        await Closed("back");
        await Holds("mine");
    }

    // the app says of what it closed for itself that it did, and nothing of what it closed for others: who can open that is
    // nobody's to read
    [Test]
    [Arguments("", true)]
    [Arguments("key: %key%", false)]
    [Arguments("password: %pw%", false)]
    public async Task TheAppsSignature_SaysOnlyOfItsOwn_ThatItClosedIt(string options, bool says)
    {
        await Friend(Bob, Anna);
        await Pw();
        await Done(Order);
        await Into("secret", $"crypto.encrypt(Value=%order%{(options == "" ? "" : $", Encryption={{{options}}}")})");

        var wire = System.Text.Encoding.UTF8.GetString(await Wire("secret"));

        await Assert.That(wire.Contains("\"plang encryption for ")).IsEqualTo(says).Because(wire);
        await Assert.That(wire.Contains("\"plang encryption with")).IsFalse();
    }

    // the word is of the very key that closed the value: another of the app's keys' opens nothing by itself
    [Test]
    [Arguments("work", true)]
    [Arguments("default", false)]
    public async Task TheAppsWord_IsOfTheKeyThatClosedIt(string key, bool opens)
    {
        At(Anna);
        await Done(Order);
        await Encrypt("order");
        await Done("key.create(Name=\"work\")");
        await Into("other", "crypto.encrypt(Value=%order%, Encryption={key: \"work\"})");
        var wire = JsonNode.Parse(await Wire(key == "work" ? "other" : "secret"))!;
        var contract = wire["contract"]!.AsArray().Select(each => each!.GetValue<string>()).ToList();
        var signed = await (await Mine()).Sign(await Ctx.Variable.Get("other"), null, null,
            new global::app.data.@this<global::app.type.item.list.@this>("Contracts",
                global::PLang.Tests.Shared.Make.List(contract, Ctx), context: Ctx), Ctx);
        System.IO.File.WriteAllBytes(File("other.plang"), await global::PLang.Tests.Shared.SignatureExtensions.AsSigned(signed));

        await Load("other.plang", "got");

        if (opens) await Holds("got");
        else await Closed("got");
    }

    // nor because the goal signed it or encrypted it on the way: a value that was read is none the app closed, whichever
    // signature the app makes
    [Test]
    [Arguments("signing.sign(Data=%got%)")]
    [Arguments("signing.sign(Data=%got%); signing.sign(Data=%got%)")]
    [Arguments("signing.sign(Data=%got%, Expires=\"PT5M\")")]
    [Arguments("crypto.encrypt(Value=%got%); crypto.decrypt(Value=%got%)")]
    [Arguments("crypto.encrypt(Value=%got%); crypto.decrypt(Value=%got%); signing.sign(Data=%got%)")]
    public async Task WhatTheAppClosed_SentBack_StaysClosed_WhateverTheAppSigns(string steps)
    {
        At(Anna);
        await Done(Order);
        await Encrypt("order");
        await Save("secret", "order.plang");
        await Arrives(await SentOnBy(Eve, System.IO.File.ReadAllBytes(File("order.plang"))));

        foreach (var step in steps.Split("; ")) await Into("got", step);
        await Save("got", "back.plang");
        await NextRun();
        await Load("back.plang", "kept");

        await Closed("kept");
        // the step that says so makes it the goal's
        await Decrypt("kept");
        await Holds("back");
    }

    // a row of plang's store is signed as the store writes it: what is sent on, or closed, of one is signed as it crosses
    [Test]
    public async Task ARowOfTheStore_SentOnOrClosed_Holds()
    {
        At(Anna);
        await Done(Order);
        await (await _app.store.Set("kept", "order", await Ctx.Variable.Get("order"))).IsSuccess();
        var rows = await _app.store.GetAll<global::app.type.item.@this>("kept");
        await Ctx.Variable.Set("row", (await rows.Value())!.Items(Ctx).Single());
        await Holds("row");

        // kept again once it was read
        await (await _app.store.Set("kept", "order", await Ctx.Variable.Get("row"))).IsSuccess();
        await Ctx.Variable.Set("again", (await (await _app.store.GetAll<global::app.type.item.@this>("kept")).Value())!.Items(Ctx).Single());
        await Holds("again");

        await Into("secret", "crypto.encrypt(Value=%row%)");
        await Save("secret", "row.plang");
        await Load("row.plang", "back");
        await Holds("back");
        await Into("signed", "signing.sign(Data=%row%)");
        await Arrives(await Wire("signed"), Carol);
        await Holds("got");
        At(Anna);
        await Arrives(await Wire("row"), Carol);
        await Holds("got");
    }

    // what only plang's store writes of a value (its secrets) is closed with it, and comes back whole
    [Test]
    public async Task AnIdentityAndAKey_ClosedWithTheAppsOwnKey_ComeBackWhole()
    {
        var me = await Mine();
        var key = (global::app.module.crypto.type.encryption.key.@this)(await (await
            _app.Code.Get<global::app.module.key.code.IEncryption>().Item1!.Default(Ctx)).Value())!;
        await Assert.That(me.Secret).IsNotNull();
        await Assert.That(key.Secret).IsNotNull();
        await Ctx.Variable.Set("me", new global::app.data.@this("me", me, context: Ctx));
        await Ctx.Variable.Set("mykey", new global::app.data.@this("mykey", key, context: Ctx));
        foreach (var name in new[] { "me", "mykey" })
        {
            await Into("closed", $"crypto.encrypt(Value=%{name}%)");
            await Save("closed", name + ".plang");
        }
        await NextRun();

        await Load("me.plang", "me");
        await Load("mykey.plang", "mykey");
        var identity = await (await Ctx.Variable.Get("me")).Value() as Identity;
        var back = await (await Ctx.Variable.Get("mykey")).Value() as global::app.module.crypto.type.encryption.key.@this;

        await Assert.That(identity?.PublicKey).IsEqualTo(me.PublicKey);
        await Assert.That(identity?.Secret?.Characters == me.Secret!.Characters).IsTrue();
        await Assert.That(back?.Id).IsEqualTo(key.Id);
        await Assert.That(back?.Secret?.Characters == key.Secret!.Characters).IsTrue();
        await Assert.That(back?.PrivateKey?.Characters == key.PrivateKey!.Characters).IsTrue();
    }

    // what a friend encrypted, encrypted by the app for itself: opened again, it came out of the app's own
    [Test]
    public async Task WhatCameEncrypted_EncryptedAgain_SaysTheLastOne()
    {
        await Arrives(await FromBob());
        await Opens("got");
        await Assert.That((await Ctx.Variable.Get("got")).Encryption!.Part).IsEqualTo("xwing-11");

        await Into("again", "crypto.encrypt(Value=%got%)");
        await Save("again", "again.plang");
        await NextRun();
        await Load("again.plang", "kept");

        await Holds("kept");
        var kept = await Ctx.Variable.Get("kept");
        var encryption = kept.Peek() is global::app.type.item.file.@this file ? (await file.Decoded(Ctx)).Encryption : kept.Encryption;
        await Assert.That(encryption!.Part).IsEqualTo("secret");
    }

    // %run%: the run as the app takes it, no frame in it, so one that goes on says NoFrameToResume
    private async Task TakenRun()
    {
        At(Anna);
        var taken = await _app.Snapshot(Ctx);
        await taken.IsSuccess();
        await Ctx.Variable.Set("run", taken);
    }

    private async Task GoesOn(string name, bool goesOn)
    {
        var resumed = await Run($"snapshot.resume(Snapshot=%{name}%)");
        await Assert.That(resumed.Error?.Key).IsEqualTo(goesOn ? "NoFrameToResume" : "SnapshotNotTheApps")
            .Because(resumed.Error?.Message ?? "it went on");
    }

    // an identity provider whose list fails, or is a success that holds nothing
    private sealed class NoList(bool fails) : global::PLang.Tests.Shared.OneIdentity("no-list"), global::app.module.identity.code.IIdentity
    {
        public new Task<global::app.data.@this<global::app.module.identity.type.list>> List(global::app.actor.context.@this context)
            => Task.FromResult(fails
                ? context.Error<global::app.module.identity.type.list>(new global::app.error.@this("no list today", "NoListToday", 503))
                : context.Ok<global::app.module.identity.type.list>(null!));
    }

    // with no list of the app's identities nobody can say whose run it is: it doesn't go on, and nothing is written of it,
    // so its word isn't either
    [Test]
    [Arguments(true, "NoListToday")]
    [Arguments(false, "IdentitiesMissing")]
    public async Task ARun_WithNoListOfTheAppsIdentities_NeitherGoesOnNorIsSaved(bool fails, string key)
    {
        At(Anna);
        await _app.Code.Register<global::app.module.identity.code.IIdentity>(new NoList(fails)).IsSuccess();
        await _app.Code.SetDefault<global::app.module.identity.code.IIdentity>("no-list").IsSuccess();
        await TakenRun();

        var resumed = await Run("snapshot.resume(Snapshot=%run%)");
        var saved = await Run("file.save(Path=\"run.plang\", Value=%run%)");

        await Assert.That(resumed.Error?.Key).IsEqualTo(key).Because(resumed.Error?.Message ?? "it went on");
        await Assert.That(saved.Error?.Key).IsEqualTo(key).Because(saved.Error?.Message ?? "it was saved");
        if (System.IO.File.Exists(File("run.plang")))
            await Assert.That(System.IO.File.ReadAllText(File("run.plang"))).DoesNotContain("plang snapshot");
    }

    // the app signs as another now than when it saved the run, in use still or archived: what the earlier one says of the
    // run goes too when somebody else sent it
    [Test]
    [Arguments(null, false)]
    [Arguments("signing.sign(Data=%got%)", false)]
    [Arguments(null, true)]
    public async Task ARunSavedUnderAnEarlierIdentity_SentBackByAnother_AndSaved_DoesNotGoOn(string? step, bool archived)
    {
        await TakenRun();
        await Save("run", "run.plang");
        var stolen = System.IO.File.ReadAllBytes(File("run.plang"));
        await NewIdentity("second");
        if (archived) await Done("identity.archive(Name=\"default\")");
        await Load("run.plang", "mine");
        await GoesOn("mine", goesOn: !archived);
        await Arrives(await SentOnBy(Eve, stolen));

        if (step != null) await Into("got", step);
        await Save("got", "back.plang");
        await NextRun();
        if (archived) await Done("identity.unarchive(Name=\"default\")");
        await Load("back.plang", "kept");

        await GoesOn("kept", goesOn: false);
    }

    // a run taken out of a form names no sender, and kept in a row it has none of the app's making either
    [Test]
    public async Task TheAppsRun_ClosedAgainInAField_DecryptedAndKeptInAStoreRow_DoesNotGoOn()
    {
        await TakenRun();
        await Save("run", "run.plang");
        await Arrives(await EveCloses(System.IO.File.ReadAllBytes(File("run.plang")), "{\"form\": %again%}", "key: %key%"));
        await Into("out", "crypto.decrypt(Value=%got.form%)");

        await GoesOn("out", goesOn: false);
        await GoesOn(await Through("out", "a store row"), goesOn: false);
    }

    // what a step said of a run that isn't the app's is still on it when it is sent
    [Test]
    public async Task AnothersRun_SignedByAStepWithAContract_IsSentWithIt()
    {
        await TakenRun();
        await Arrives(await Wire("run"), Eve);
        await Into("got", "signing.sign(Data=%got%, Contract=[\"I looked at it\"])");

        var sent = System.Text.Encoding.UTF8.GetString(await Wire("got"));

        await Assert.That(sent).Contains("I looked at it");
    }

    // saved again, a run keeps one signature of the app's over those on it, however often
    [Test]
    public async Task ARunSavedManyTimes_HoldsAsManyAsAfterTheFirst_AndGoesOn()
    {
        await TakenRun();
        await Save("run", "run.plang");
        await Load("run.plang", "got");
        var first = await Count("got");

        for (var each = 0; each < 3; each++)
        {
            await Save("got", "run.plang");
            await Load("run.plang", "got");
        }

        await Assert.That(await Count("got")).IsEqualTo(first);
        await GoesOn("got", goesOn: true);
    }

    // what a row says its value came encrypted with is under its signature: one put there by hand is a changed row, also
    // on the row of somebody the app trusts
    [Test]
    public async Task ARowOfATrustedSigner_WithAMarkPutOnIt_IsRefused()
    {
        var mark = await LayerOfSecret();
        var other = App("other");
        var identity = (Identity)(await (await other.actor.list.System.Identity(other.actor.list.System.Context)).Value())!;
        await Done($"variable.set(Name=%!crypto.setting.trust%, Value=[\"{identity.PublicKey}\"])");
        await Done("variable.set(Name=%theirs%, Value={\"total\": 1, \"buyer\": \"Bob\"})");
        var signed = await identity.Sign((await Ctx.Variable.Get("theirs")).Copy(), global::app.View.Store, null, null, Ctx);
        await signed.IsSuccess();
        var row = JsonNode.Parse(await signed.AsSigned(global::app.View.Store))!;
        Unsigned(row).AsObject()["encryption"] = mark;

        var read = await Bare(row.ToJsonString());

        await Assert.That(read.Error?.Key).IsEqualTo("DataHashMismatch").Because(read.Error?.Message ?? "it was read");
    }

    // each save encrypts what was read under a signature of the app's, and the one from the save before goes
    [Test]
    public async Task ReadAndSavedManyTimes_ItHoldsAsManyAsAfterTheFirst()
    {
        await Secret();
        await Save("secret", "order.plang");
        await Load("order.plang", "got");
        await Holds("got");
        var first = await Count("got");

        for (var each = 0; each < 3; each++)
        {
            await Save("got", "order.plang");
            await Load("order.plang", "got");
            await Holds("got");
        }

        await Assert.That(await Count("got")).IsEqualTo(first);
    }
}
