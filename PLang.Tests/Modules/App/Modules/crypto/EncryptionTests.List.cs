using System.Text.Json;
using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// Signing data and sending it are two things (decisions 53 to 56). Who signed stand in one list,
/// <c>%x!signature.list%</c>, from the data outwards, <c>%x!signature%</c> the first; who sent it is
/// <c>%x!sender%</c>. A send puts one of the app's on top and leaves those on the data as they are.
/// </summary>
public partial class EncryptionTests
{
    // how many may sign the data over each other (decision 55)
    private const int Limit = 256;

    private const string Paper = "variable.set(Name=%order%, Value={\"total\": 42})";

    private async Task<string> Count(string name) => (await Read(name + "!signature.list.count"))!;

    private Task<string?> Signer(string name, int at) => Read($"{name}!signature.list[{at}].identity");

    private Task<string?> Sender(string name) => Read($"{name}!sender.identity");

    // nothing signed it, as a goal sees it: the list is empty, and a foreach over it runs nothing
    private async Task NobodySigned(string name)
    {
        await Ctx.Variable.Set("read", null);
        await Done($"variable.set(Name=%read%, Value=%{name}!signature.list%)");
        await Assert.That(await (await Ctx.Variable.Get("read")).IsEmpty()).IsTrue();
        await Done("variable.set(Name=%ran%, Value=false)");
        await Step($"loop.foreach(Collection=%{name}!signature.list%, Item=%each%); variable.set(Name=%ran%, Value=true)");
        await Assert.That((await Read("ran"))?.ToLowerInvariant()).IsEqualTo("false");
    }

    // identities of the app steps run in, made by name; the public key of each
    private async Task<string> NewIdentity(string name)
    {
        await Done($"identity.create(Name=\"{name}\")");
        await Done($"identity.setDefault(Name=\"{name}\")");
        return await Me();
    }

    // %name% signed by the app's identity called as
    private async Task SignAs(string identity, string name = "order", string options = "")
    {
        await Done($"identity.setDefault(Name=\"{identity}\")");
        await Into(name, $"signing.sign(Data=%{name}%{options})");
    }

    // what who passes on of what arrived there
    private async Task<byte[]> SentOnBy(string who, byte[] bytes)
    {
        await Arrives(bytes, who, "passing");
        return await Wire("passing");
    }

    // %order% as Bob sends it, his own signature on it ending an hour from now
    private async Task<byte[]> FromBobSignedWithAnEnd()
    {
        At(Bob);
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%, Expires=\"1h\")");
        return await Wire("order");
    }

    private async Task<(global::app.error.@this? error, long written)> Sending(string name)
    {
        using var bytes = new System.IO.MemoryStream();
        var sent = await _app.type.list.Plang.Encode(bytes, await Ctx.Variable.Get(name), Ctx, global::app.View.Out);
        return (sent.Error, bytes.Length);
    }

    // ---- who is in the list ----

    [Test]
    public async Task OneAfterAnother_TheyStandFromTheDataOutwards()
    {
        var work = await NewIdentity("work");
        var home = await NewIdentity("home");
        await Done(Paper);

        await SignAs("work");
        await SignAs("home");

        await Assert.That(await Count("order")).IsEqualTo("2");
        await Assert.That(await Signer("order", 0)).IsEqualTo(work);
        await Assert.That(await Signer("order", 1)).IsEqualTo(home);
        await Assert.That(await Read("order!signature.identity")).IsEqualTo(work);
        await Assert.That(await Read("order!signature.list.last.identity")).IsEqualTo(home);
        await Assert.That(await Read("order!sender")).IsNull();
    }

    [Test]
    public async Task SigningTwiceAsOne_IsOne_WithWhatWasSaidLast()
    {
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%, Contract=[\"I read it\"])");
        await Into("order", "signing.sign(Data=%order%, Contract=[\"I accept\"])");

        await Assert.That(await Count("order")).IsEqualTo("1");
        await Assert.That(await Read("order!signature.contract")).IsEqualTo("I accept");
    }

    // only the unbroken run on top is taken off: what somebody signed over stays
    [Test]
    [Arguments("a,b,c", 4)]
    [Arguments("a,c,b", 3)]
    public async Task SigningAgain_TakesOffOnlyOnesOwnOnTop(string signed, int after)
    {
        foreach (var name in signed.Split(',')) await NewIdentity(name);
        await Done(Paper);
        foreach (var name in signed.Split(',')) await SignAs(name);

        await SignAs("b");

        await Assert.That(await Count("order")).IsEqualTo(after.ToString());
    }

    // ---- a send ----

    // nobody signed it by a step: the one signature there is says both who wrote it and who sent it
    [Test]
    public async Task OneOnlySent_TheSendersIsAlsoTheWriters()
    {
        var bob = await PublicKey(Bob);
        At(Bob);
        await Done(Paper);

        await Arrives(await Wire("order"), Carol);

        await Assert.That(await Count("got")).IsEqualTo("1");
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Sender("got")).IsEqualTo(bob);
    }

    // Bob's, sent on by Carol and then by Eve: Carol, who only sent it, is nowhere
    [Test]
    public async Task SentOnAgain_TheMiddleSenderIsGone()
    {
        var bob = await PublicKey(Bob);
        var carol = await PublicKey(Carol);
        var eve = await PublicKey(Eve);
        At(Bob);
        await Done(Paper);
        var fromCarol = await SentOnBy(Carol, await Wire("order"));
        var fromEve = await SentOnBy(Eve, fromCarol);

        await Arrives(fromEve);

        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Sender("got")).IsEqualTo(eve);
        await Assert.That(await Count("got")).IsEqualTo("1");
        await Assert.That(System.Text.Encoding.UTF8.GetString(fromEve)).DoesNotContain(carol);
    }

    // the send asks nothing about whose are on the data: its own as another identity goes over the one before
    [Test]
    public async Task OneSignedAsAnotherIdentity_IsSentUnderTheOneUsedNow_WhichIsNotInTheList()
    {
        var work = await NewIdentity("work");
        var home = await NewIdentity("home");
        await Done(Paper);
        await SignAs("work");
        await Done("identity.setDefault(Name=\"home\")");

        await Arrives(await Wire("order"), Carol);

        await Assert.That(await Count("got")).IsEqualTo("1");
        await Assert.That(await Signer("got", 0)).IsEqualTo(work);
        await Assert.That(await Sender("got")).IsEqualTo(home);
    }

    [Test]
    public async Task ASignStepBeforeASend_ItsContractAndEndStandOnTheData()
    {
        var me = await Me();
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%, Contract=[\"I accept\"], Expires=\"1h\")");

        await Arrives(await Wire("order"), Carol);

        await Assert.That(await Count("got")).IsEqualTo("1");
        await Assert.That(await Read("got!signature.contract")).IsEqualTo("I accept");
        await Assert.That(await Read("got!signature.expires")).IsNotNull();
        await Assert.That(await Sender("got")).IsEqualTo(me);
        await Assert.That(await Read("got!sender.contract")).IsNull();
    }

    // the send opens nothing of the step's: it goes, and is refused by who reads it
    [Test]
    public async Task PastTheEndASignStepSaid_ItIsSent_AndExpiredWhereItArrives()
    {
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%, Expires=\"1s\")");
        await Task.Delay(1500);
        var message = await Wire("order");

        At(Carol);
        var read = await _app.type.list.Plang.Decode(message, Ctx, global::app.View.Out, origin: null);

        await Assert.That(read.Error?.Key).IsEqualTo("Expired").Because(read.Error?.Message ?? "it was read");
    }

    [Test]
    public async Task ASignatureThatIsAValue_StaysOneThroughASend()
    {
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%)");
        await Done("variable.set(Name=%kept%, Value=%order!signature%)");

        await Arrives(await Wire("kept"), Carol);

        await Done("signing.verify(Data=%got%)");
    }

    // ---- the app's own, read and posted ----

    // who signed each signature of what was written, the one on top first
    private static string Layers(byte[] message)
    {
        var identities = new List<string>();
        for (var node = JsonNode.Parse(message)!; node["@schema"]?.GetValue<string>() == "signature"; node = node["value"]!)
            identities.Add(node["identity"]!.GetValue<string>());
        return string.Join(",", identities);
    }

    // %order% saved by the app, read in a later run, and written for another
    private async Task<byte[]> SavedReadAndPosted()
    {
        await Save("order", "own.plang");
        await NextRun();
        await Load("own.plang", "kept");
        return await Wire("kept");
    }

    // the new one takes the last one's place
    [Test]
    public async Task TheAppsOwnSavedFile_ReadAndPosted_HasOneSignatureOfTheApps()
    {
        var anna = await PublicKey(Anna);
        At(Anna);
        await Done(Paper);

        var posted = await SavedReadAndPosted();

        await Assert.That(Layers(posted)).IsEqualTo(anna);
    }

    // a step signed it first: that one stays, and the app stands twice
    [Test]
    public async Task OneAStepSigned_SavedReadAndPosted_HasTheStepsUnderTheSends()
    {
        var anna = await PublicKey(Anna);
        At(Anna);
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%)");

        var posted = await SavedReadAndPosted();

        await Assert.That(Layers(posted)).IsEqualTo($"{anna},{anna}");
    }

    // another's stays, as the writer's
    [Test]
    public async Task AnothersValue_SavedReadAndPosted_StaysAsTheWriters()
    {
        var anna = await PublicKey(Anna);
        var bob = await PublicKey(Bob);
        At(Bob);
        await Done(Paper);
        await Arrives(await Wire("order"), Anna, "order");

        var posted = await SavedReadAndPosted();

        await Assert.That(Layers(posted)).IsEqualTo($"{anna},{bob}");
        await Arrives(posted, Carol);
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Sender("got")).IsEqualTo(anna);
    }

    // ---- an old one sent on ----

    [Test]
    public async Task OneSignedWithNoEnd_SentOnLongAfter_Arrives()
    {
        var bob = await PublicKey(Bob);
        var anna = await PublicKey(Anna);
        At(Bob);
        await Done(Paper);
        var bytes = await Wire("order");
        await Arrives(bytes, Anna, "passing");
        At(Carol);
        await Expiry("2s");
        await Task.Delay(2500);
        At(Anna);
        var onward = await Wire("passing");

        await Arrives(onward, Carol);

        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Sender("got")).IsEqualTo(anna);
    }

    [Test]
    public async Task OnePastItsNamedEnd_SentOnUnderANewSignature_IsExpired()
    {
        At(Bob);
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%, Expires=\"2s\")");
        var bytes = await Wire("order");
        await Arrives(bytes, Anna, "passing");
        await Task.Delay(2500);
        var onward = await Wire("passing");

        At(Carol);
        var read = await _app.type.list.Plang.Decode(onward, Ctx, global::app.View.Out, origin: null);

        await Assert.That(read.Error?.Key).IsEqualTo("Expired").Because(read.Error?.Message ?? "it was read");
    }

    // ---- the nonce: the one on top, and never one under it ----

    // an offer with an end, posted twice: two messages, and it arrives twice
    [Test]
    public async Task TheSameSignedOfferWithAnEnd_PostedTwice_ArrivesTwice()
    {
        var bob = await PublicKey(Bob);
        At(Bob);
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%, Expires=\"1h\")");
        var first = await Wire("order");
        var again = await Wire("order");

        await Arrives(first);
        await Arrives(again, name: "second");

        await Assert.That(await Read("second!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("second.total")).IsEqualTo("42");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheSameMessageTwice_IsNonceReplay(bool encrypted)
    {
        byte[] message;
        if (encrypted) message = await FromBob();
        else
        {
            At(Bob);
            await Done(Paper);
            message = await Wire("order");
        }
        await Arrives(message);

        await ArrivesRefused(message, "NonceReplay");
    }

    // what the send was put around, sent by itself: its own signature is the one on top then
    [Test]
    public async Task ASignedPaperSentBare_CountsOnce()
    {
        var bob = await PublicKey(Bob);
        var sent = await FromBobSignedWithAnEnd();
        using var wire = JsonDocument.Parse(sent);
        var paper = wire.RootElement.GetProperty("value");
        await Assert.That(paper.GetProperty("@schema").GetString()).IsEqualTo("signature").Because("the step's, under the send's");
        var bare = System.Text.Encoding.UTF8.GetBytes(paper.GetRawText());

        await Arrives(bare);
        await Assert.That(await Sender("got")).IsEqualTo(bob);

        await ArrivesRefused(bare, "NonceReplay");
    }

    // a copy that was damaged on the way, or changed: the true one still arrives after it
    [Test]
    [Arguments("the signature under")]
    [Arguments("the data")]
    public async Task ADamagedCopy_NeverSpendsTheNonceOfTheTrueOne(string damaged)
    {
        var underEve = await SentOnBy(Eve, await FromBobSignedWithAnEnd());
        var forged = JsonNode.Parse(underEve)!;
        var inner = forged["value"]!;
        await Assert.That(inner["@schema"]?.GetValue<string>()).IsEqualTo("signature").Because("the one under Eve's");
        if (damaged == "the data")
        {
            var text = forged.ToJsonString().Replace("\"value\":42}", "\"value\":43}");
            await Assert.That(text).IsNotEqualTo(forged.ToJsonString());
            forged = JsonNode.Parse(text)!;
        }
        else
        {
            var signature = inner["signature"]!.GetValue<string>();
            inner["signature"] = (signature[0] == 'A' ? "B" : "A") + signature[1..];
        }

        At(Anna);
        var read = await _app.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(forged.ToJsonString()), Ctx,
            global::app.View.Out, origin: null);
        await Assert.That(read.Success).IsFalse();

        await Arrives(underEve);
    }

    // sent on and saved twice by who got it, both files read: the one on the data is never counted
    [Test]
    public async Task SavedTwiceByWhoGotIt_BothFilesRead()
    {
        var bob = await PublicKey(Bob);
        await Arrives(await FromBobSignedWithAnEnd());
        await Save("got", "one.plang");
        await Save("got", "two.plang");

        await Load("one.plang", "one");
        await Load("two.plang", "two");

        await Assert.That(await Count("two")).IsEqualTo("1");
        await Assert.That(await Read("two!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Sender("two")).IsEqualTo(await PublicKey(Anna));
    }

    // ---- how many ----

    // %order% with so many signatures on it, by two identities taking turns, so none is taken off
    private async Task SignedBy(int many)
    {
        await NewIdentity("a");
        await NewIdentity("b");
        await Done("identity.create(Name=\"sender\")");
        await Done("variable.set(Name=%order%, Value=%deep%)");
        await SignInTurns(0, many);
        await Done("identity.setDefault(Name=\"sender\")");
    }

    // %order% signed by "a" and "b" in turns, from the one numbered to the one before `to`. Each identity is made the
    // default once and signs through what the sign step calls: switching it for every signature writes the store every
    // time, which is most of what hundreds of them cost.
    private async Task SignInTurns(int from, int to)
    {
        var turns = new List<global::app.data.@this<global::app.module.identity.Identity>>();
        foreach (var name in new[] { "a", "b" })
        {
            await Done($"identity.setDefault(Name=\"{name}\")");
            turns.Add(await _app.actor.list.System.Identity(Ctx));
        }
        for (var each = from; each < to; each++)
        {
            var order = await Ctx.Variable.Get("order");
            await order.Value();
            var signed = await turns[each % 2].Use(identity => identity.Sign(order, null, null, null, Ctx,
                over: signatures => signatures.Without(identity)));
            await Assert.That(signed.Success).IsTrue().Because($"{each}: {signed.Error?.Key}: {signed.Error?.Message}");
            await Ctx.Variable.Set("order", signed);
        }
    }

    // a value levels deep
    private async Task Deep(int levels)
        => await Done($"variable.set(Name=%deep%, Value={string.Concat(Enumerable.Repeat("{\"in\": ", levels))}42{new string('}', levels)})");

    // the sender's lies over them and isn't counted
    [Test]
    public async Task AsManyAsTheLimit_WithAValueSixtyDeep_AreSentAndRead()
    {
        // a dict in a dict is two levels of the wire: thirty of them are about sixty
        await Deep(30);
        await SignedBy(Limit);
        var sender = await Me();

        await Arrives(await Wire("order"), Carol);

        await Assert.That(await Count("got")).IsEqualTo(Limit.ToString());
        await Assert.That(await Sender("got")).IsEqualTo(sender);
    }

    [Test]
    public async Task AsManyAsTheLimit_WithAValueSixtyDeep_AreSavedAndReadBack()
    {
        await Deep(30);
        await SignedBy(Limit);

        await Save("order", "order.plang");
        await Load("order.plang", "kept");

        await Assert.That(await Count("kept")).IsEqualTo(Limit.ToString());
    }

    [Test]
    public async Task AFullPaper_IsSentOnByWhoGotIt()
    {
        var carol = await PublicKey(Carol);
        At(Anna);
        await Deep(1);
        await SignedBy(Limit);

        await Arrives(await SentOnBy(Carol, await Wire("order")), Eve);

        await Assert.That(await Count("got")).IsEqualTo(Limit.ToString());
        await Assert.That(await Sender("got")).IsEqualTo(carol);
    }

    // encrypt's own lies over them and isn't counted either, and comes off when it has opened
    [Test]
    public async Task AFullPaper_EncryptedForAFriendAndSent_OpensByItself()
    {
        await Friend(Bob, Anna);
        At(Anna);
        await Deep(1);
        await SignedBy(Limit);
        await Into("secret", "crypto.encrypt(Value=%order%, Encryption={key: %key%})");

        await Arrives(await Wire("secret"), Bob);

        await Assert.That(await Read("got.in")).IsEqualTo("42");
        await Assert.That(await Count("got")).IsEqualTo(Limit.ToString());
    }

    [Test]
    public async Task OneMoreThanTheLimit_IsRefusedAtTheSignStep()
    {
        await Deep(1);
        await SignedBy(Limit);

        var signed = await Run("signing.sign(Data=%order%)");

        await Assert.That(signed.Error?.Key).IsEqualTo("SignatureTooDeep").Because(signed.Error?.Message ?? "it was signed");
        await Assert.That(await Count("order")).IsEqualTo(Limit.ToString());
    }

    // the layer on top, put around the whole once more: refused before anything is hashed
    private static byte[] OneMore(byte[] message)
    {
        var text = System.Text.Encoding.UTF8.GetString(message);
        var top = (JsonObject)JsonNode.Parse(text, documentOptions: new JsonDocumentOptions { MaxDepth = 4096 })!;
        top.Remove("value");
        return System.Text.Encoding.UTF8.GetBytes(top.ToJsonString()[..^1] + ",\"value\":" + text + "}");
    }

    // a full paper as sent holds the limit and the sender's: one more is over
    [Test]
    public async Task OneMoreThanTheLimit_IsRefusedAsItArrives()
    {
        await Deep(1);
        await SignedBy(Limit);
        var message = await Wire("order");

        At(Carol);
        var read = await _app.type.list.Plang.Decode(OneMore(message), Ctx, global::app.View.Out, origin: null);

        await Assert.That(read.Error?.Key).IsEqualTo("SignatureTooDeep").Because(read.Error?.Message ?? "it was read");
    }

    // ---- verify, and resume ----

    // what Bob wrote for Anna says so in its contract: at Carol it wasn't written to her
    [Test]
    public async Task AnOpenedMessageSentOn_DoesNotVerifyAtAThird()
    {
        await Arrives(await FromBob());
        await Holds("got");
        var onward = await Wire("got");
        await Arrives(onward, Carol, "onward");

        var verified = await Run("signing.verify(Data=%onward%)");

        await Assert.That(verified.Error?.Key).IsEqualTo("ContractMismatch").Because(verified.Error?.Message ?? "it verified");
    }

    [Test]
    public async Task AfterDecrypt_WhatTheAppsKeyWasNamedFor_Verifies()
    {
        var message = await FromBob();
        At(Anna);
        System.IO.File.WriteAllBytes(File("message.plang"), message);
        await Load("message.plang", "got");
        await DecryptOpens("got");

        await Done("signing.verify(Data=%back%)");
    }

    // a password says nothing of whom a value is for
    [Test]
    public async Task AfterDecrypt_WhatAPasswordClosed_AnswersContractMismatch()
    {
        await Cheap();
        await Done(Order);
        await Pw();
        await Close();
        await Open();

        var verified = await Run("signing.verify(Data=%back%)");

        await Assert.That(verified.Error?.Key).IsEqualTo("ContractMismatch").Because(verified.Error?.Message ?? "it verified");
    }

    // %run%: a run the app took itself, between steps: it holds no frame
    private async Task SavedRun()
    {
        At(Anna);
        await Ctx.Variable.Set("run", await _app.Snapshot(Ctx));
    }

    // one that goes on is past whose it is, and finds it holds no frame
    private async Task Resumes(string name, bool goesOn)
    {
        var resumed = await Run($"snapshot.resume(Snapshot=%{name}%)");
        await Assert.That(resumed.Error?.Key).IsEqualTo(goesOn ? "NoFrameToResume" : "SnapshotNotTheApps")
            .Because(resumed.Error?.Message ?? "it went on");
    }

    // what shows that the refusals below can fail
    [Test]
    public async Task ASavedRun_SavedAndLoadedByTheAppAlone_GoesOn()
    {
        await SavedRun();
        await Save("run", "run.plang");
        await NextRun();
        await Load("run.plang", "got");

        await Resumes("got", goesOn: true);
    }

    [Test]
    public async Task ASavedRunSentOnByAnother_DoesNotGoOn()
    {
        await SavedRun();
        var onward = await SentOnBy(Eve, await Wire("run"));

        await Arrives(onward);

        await Resumes("got", goesOn: false);
    }

    [Test]
    public async Task ASavedRunSignedAgainWithAContract_GoesOn()
    {
        await SavedRun();
        await Into("run", "signing.sign(Data=%run%, Contract=[\"I have seen it\"])");

        // the first signature on it still says it is the app's run
        await Resumes("run", goesOn: true);
    }

    // what a goal edited has no signature, so the one with a contract is the first: it says the contract, not the word
    [Test]
    public async Task ASavedRunAGoalEdited_SignedWithAContract_DoesNotGoOn()
    {
        await SavedRun();
        await Done("variable.set(Name=%run!note%, Value=\"mine\")");
        await Into("run", "signing.sign(Data=%run%, Contract=[\"I have seen it\"])");

        await Resumes("run", goesOn: false);
    }

    // ---- encrypted, and kept again ----

    // %got%: %name% encrypted, by a step or by the save itself, and read in the next run
    private async Task EncryptedAndReadInTheNextRun(string name, string how)
    {
        if (how == "a step")
        {
            await Into("secret", $"crypto.encrypt(Value=%{name}%)");
            await Save("secret", "closed.plang");
        }
        else await Done($"file.save(Path=\"closed.plang\", Value=%{name}%, Encryption={{}})");
        await NextRun();
        await Load("closed.plang", "got");
    }

    [Test]
    [Arguments("a step", "a file")]
    [Arguments("a step", "a store row")]
    [Arguments("the save", "a file")]
    [Arguments("the save", "a store row")]
    public async Task TheAppsOwnRun_EncryptedAndKeptAgain_GoesOn(string how, string kept)
    {
        await SavedRun();
        await EncryptedAndReadInTheNextRun("run", how);
        var name = "got";
        if (kept == "a store row") name = await Through("got", "a store row");
        else
        {
            await Save("got", "again.plang");
            await NextRun();
            await Load("again.plang", name = "again");
        }

        await Resumes(name, goesOn: true);
    }

    [Test]
    [Arguments("a step")]
    [Arguments("the save")]
    public async Task APaperAStepSigned_EncryptedReadAndKeptInARow_KeepsBoth(string how)
    {
        var anna = await PublicKey(Anna);
        At(Anna);
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%)");
        await EncryptedAndReadInTheNextRun("order", how);

        var row = await Through("got", "a store row");

        await Assert.That(await Read(row + "!signature.identity")).IsEqualTo(anna);
        await Assert.That(await Read(row + "!encryption")).IsNotNull();
        await Done($"signing.verify(Data=%{row}%)");
    }

    // ---- signed many times ----

    [Test]
    public async Task ARunAStepSignsThreeHundredTimes_HoldsTwoSignatures_AndGoesOn()
    {
        await SavedRun();

        for (var time = 0; time < 300; time++) await Into("run", "signing.sign(Data=%run%)");

        await Assert.That(await Count("run")).IsEqualTo("2");
        await Resumes("run", goesOn: true);
    }

    [Test]
    public async Task ARunSignedByCarolInBetween_KeepsHers_AndDoesNotGoOn()
    {
        var carol = await PublicKey(Carol);
        await SavedRun();
        await Into("run", "signing.sign(Data=%run%)");
        await Arrives(await Wire("run"), Carol, "passing");
        await Into("passing", "signing.sign(Data=%passing%)");
        await Arrives(await Wire("passing"), Anna);

        for (var time = 0; time < 3; time++) await Into("got", "signing.sign(Data=%got%)");

        var count = int.Parse(await Count("got"));
        var signers = new List<string?>();
        for (var at = 0; at < count; at++) signers.Add(await Signer("got", at));
        await Assert.That(signers).Contains(carol);
        await Resumes("got", goesOn: false);
    }

    // encrypted by the app, sent in by another and decrypted by a step: it still says who sent it
    [Test]
    public async Task ASavedRunSentInEncrypted_AndDecrypted_DoesNotGoOn()
    {
        await SavedRun();
        await Into("closed", "crypto.encrypt(Value=%run%)");
        var onward = await SentOnBy(Eve, await Wire("closed"));
        await Arrives(onward);
        await Into("back", "crypto.decrypt(Value=%got%)");

        await Resumes("back", goesOn: false);
    }

    // ---- what Eve sends in stays Eve's, though a goal saves it ----

    [Test]
    public async Task TheAppsOwnEncryptedFile_SentInByEveAndSavedByAGoal_StaysClosed()
    {
        var eve = await PublicKey(Eve);
        At(Anna);
        await Secret();
        await Save("secret", "own.plang");
        var sent = await SentOnBy(Eve, System.IO.File.ReadAllBytes(File("own.plang")));
        await Arrives(sent);

        await Save("got", "kept.plang");
        await NextRun();
        await Load("kept.plang", "kept");

        await Closed("kept");
        await DecryptOpens("kept");
    }

    [Test]
    public async Task TheAppsOwnSavedRun_SentInByEveAndSavedByAGoal_DoesNotGoOn()
    {
        await SavedRun();
        var sent = await SentOnBy(Eve, await Wire("run"));
        await Arrives(sent);

        await Save("got", "kept.plang");
        await NextRun();
        await Load("kept.plang", "kept");

        await Resumes("kept", goesOn: false);
    }

    // a step between the arrival and the save makes it no more the app's

    [Test]
    public async Task TheAppsOwnEncryptedFile_SentInByEve_SignedByAStepAndSaved_StaysClosed()
    {
        await OwnFileSentInByEve();

        await Into("got", "signing.sign(Data=%got%)");

        await SavedStaysClosed("got");
    }

    [Test]
    public async Task TheAppsOwnEncryptedFile_SentInByEve_EncryptedDecryptedAndSaved_StaysClosed()
    {
        await OwnFileSentInByEve();

        await Into("secret2", "crypto.encrypt(Value=%got%)");
        await Into("back", "crypto.decrypt(Value=%secret2%)");

        await SavedStaysClosed("back");
    }

    [Test]
    public async Task TheAppsOwnSavedRun_SentInByEve_SignedByAStepAndSaved_DoesNotGoOn()
    {
        await SavedRun();
        var sent = await SentOnBy(Eve, await Wire("run"));
        await Arrives(sent);

        await Into("got", "signing.sign(Data=%got%)");
        await Save("got", "kept.plang");
        await NextRun();
        await Load("kept.plang", "kept");

        await Resumes("kept", goesOn: false);
    }

    // what Eve sends, put where the app reads its files: who sent it is in the file
    [Test]
    public async Task EvesWrappingOfTheAppsFile_PutWhereTheAppReadsFiles_StaysClosed()
    {
        var sent = await OwnFileSentInByEve();

        System.IO.File.WriteAllBytes(File("dropped.plang"), sent);
        await NextRun();
        await Load("dropped.plang", "dropped");

        await Closed("dropped");
        await DecryptOpens("dropped");
    }

    // %got%: the file Anna closed for herself, as Eve sends it to her
    private async Task<byte[]> OwnFileSentInByEve()
    {
        At(Anna);
        await Secret();
        await Save("secret", "own.plang");
        var sent = await SentOnBy(Eve, System.IO.File.ReadAllBytes(File("own.plang")));
        await Arrives(sent);
        return sent;
    }

    private async Task SavedStaysClosed(string name)
    {
        await Save(name, "kept.plang");
        await NextRun();
        await Load("kept.plang", "kept");

        await Closed("kept");
        await DecryptOpens("kept");
    }

    // the ordinary things a goal does with what came in: what it takes into a new variable is Eve's as what came was

    [Test]
    [Arguments("a list")]
    [Arguments("a dict")]
    [Arguments("a goal")]
    [Arguments("a foreach")]
    public async Task TheAppsOwnEncryptedFile_SentInByEve_TakenIntoANewVariableAndSaved_StaysClosed(string through)
    {
        await OwnFileSentInByEve();

        switch (through)
        {
            case "a list":
                await Done("variable.set(Name=%list%, Value=[%got%])");
                await Done("variable.set(Name=%back%, Value=%list[0]%)");
                break;
            case "a dict":
                await Done("variable.set(Name=%dict%, Value={\"form\": %got%})");
                await Done("variable.set(Name=%back%, Value=%dict.form%)");
                break;
            case "a goal":
                await Goal("Back", "goal.return(Data=%form%)");
                await Into("back", "goal.call(Name=\"Back\", Parameter=[{form: %got%}])");
                break;
            default:
                await Done("variable.set(Name=%list%, Value=[%got%])");
                await Step("loop.foreach(Collection=%list%, Item=%each%); variable.set(Name=%back%, Value=%each%)");
                break;
        }

        await SavedStaysClosed("back");
    }

    // saved while still inside, and taken out in the next run
    [Test]
    [Arguments("[%got%]", "kept[0]")]
    [Arguments("{\"form\": %got%}", "kept.form")]
    public async Task TheAppsOwnEncryptedFile_SentInByEve_SavedInsideAnother_StaysClosed(string holds, string inside)
    {
        await OwnFileSentInByEve();
        await Done($"variable.set(Name=%holds%, Value={holds})");

        await Save("holds", "kept.plang");
        await NextRun();
        await Load("kept.plang", "kept");
        await Done($"variable.set(Name=%one%, Value=%{inside}%)");

        await Closed("one");
        await DecryptOpens("one");
    }

    // a paper is no closed value and no run: Eve, who only sent it back, stands nowhere on it
    [Test]
    public async Task APaperTheAppSigned_SentBackByEveAndSaved_HasNoEveInItsList()
    {
        var anna = await PublicKey(Anna);
        At(Anna);
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%)");
        var sent = await SentOnBy(Eve, await Wire("order"));
        await Arrives(sent);

        await Save("got", "kept.plang");
        await NextRun();
        await Load("kept.plang", "kept");

        await Assert.That(await Count("kept")).IsEqualTo("1");
        await Assert.That(await Signer("kept", 0)).IsEqualTo(anna);
        await Assert.That(await Sender("kept")).IsEqualTo(anna);
    }

    // ---- who closed it, apart from who signed it ----

    // Anna's signed paper, as what lies inside a layer for Carol that says Anna closed it: as it is, and with a
    // contract for Carol's pair that somebody else put over it
    [Test]
    public async Task AnnasSignedPaper_ClosedForAnotherInAnnasName_DoesNotOpen()
    {
        var carols = await Half(Carol);
        var anna = (await Signer(Anna)).PublicKey;
        var paper = await Inner(Anna);

        await Refused(Forge(paper, carols, anna), Carol, Eve);

        var eves = await Signer(Eve);
        await Done("variable.set(Name=%contracts%, Value=[\"" + For(carols) + "\"])");
        await Arrives(paper, Eve, "paper");
        var over = await eves.Sign(await Ctx.Variable.Get("paper"), global::app.View.Out, null,
            new global::app.data.@this<global::app.type.item.list.@this>("Contracts",
                global::PLang.Tests.Shared.Make.List(new List<string> { For(carols) }, Ctx), context: Ctx), Ctx);
        await over.IsSuccess();
        await Ctx.Variable.Set("over", over);

        await Refused(Forge(await Wire("over"), carols, anna), Carol, Eve);
    }

    // closed by Bob in his own name it opens: Bob closed it, Anna signed it
    [Test]
    public async Task AnnasSignedPaper_ClosedByBob_SaysBobClosedIt_AndAnnaSigned()
    {
        var anna = await PublicKey(Anna);
        var bob = await PublicKey(Bob);
        await Friend(Carol, Bob);
        At(Anna);
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%)");
        await Arrives(await Wire("order"), Bob);
        await Into("secret", "crypto.encrypt(Value=%got%, Encryption={key: %key%})");

        await Arrives(await Wire("secret"), Carol);

        await Assert.That(await Read("got.total")).IsEqualTo("42");
        await Assert.That(await Read("got!encryption.identity.publicKey")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(anna);
        await Assert.That(await Count("got")).IsEqualTo("1");
        await Assert.That(await Sender("got")).IsEqualTo(bob);
    }

    // ---- encrypted and decrypted, what a signer said comes back ----

    [Test]
    public async Task ASignedPaper_EncryptedAndDecrypted_HoldsWhatItsSignerSaid()
    {
        var anna = await PublicKey(Anna);
        At(Anna);
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%, Contract=[\"I accept\"])");

        await Into("secret", "crypto.encrypt(Value=%order%)");
        await Into("back", "crypto.decrypt(Value=%secret%)");

        await Assert.That(await Read("back.total")).IsEqualTo("42");
        await Assert.That(await Count("back")).IsEqualTo("1");
        await Assert.That(await Signer("back", 0)).IsEqualTo(anna);
        await Assert.That(await Read("back!signature.contract")).IsEqualTo("I accept");
        await Done("signing.verify(Data=%back%, Contract=[\"I accept\"])");
    }

    // ---- through plang's own store, and on ----

    // Bob's data, kept in a row in one run and sent to Carol in the next: she sees him as who wrote it, and Anna as who
    // sent it. Whether anything had read it before it was kept makes no difference
    [Test]
    [Arguments("\"hello\"", null)]
    [Arguments("{\"total\": 42}", null)]
    [Arguments("{\"total\": 42}", "got.total")]
    public async Task AFriendsData_KeptInAStoreRowAndSentOn_StillSaysWhoWroteIt(string value, string? readFirst)
    {
        var bob = await PublicKey(Bob);
        At(Bob);
        await Done($"variable.set(Name=%order%, Value={value})");
        var message = await Wire("order");
        var anna = await PublicKey(Anna);
        await Arrives(message);
        if (readFirst != null) await Assert.That(await Read(readFirst)).IsEqualTo("42");
        await (await _app.store.Set("kept", "form", await Ctx.Variable.Get("got"))).IsSuccess();

        await NextRun();
        var rows = await _app.store.GetAll<global::app.type.item.@this>("kept");
        await Ctx.Variable.Set("kept", (await rows.Value())!.Items(Ctx).Single());
        await Arrives(await Wire("kept"), Carol, "onward");

        await Assert.That(await Signer("onward", 0)).IsEqualTo(bob);
        await Assert.That(await Count("onward")).IsEqualTo("1");
        await Assert.That(await Sender("onward")).IsEqualTo(anna);
    }

    // ---- what empties it ----

    [Test]
    public async Task AChangedValue_HasNoSignatureLeft_AndNoSender()
    {
        At(Bob);
        await Done(Paper);
        await Arrives(await Wire("order"));
        await Assert.That(await Count("got")).IsEqualTo("1");
        await Assert.That(await Sender("got")).IsNotNull();

        await Done("variable.set(Name=%got.total%, Value=43)");

        await NobodySigned("got");
        await Assert.That(await Read("got!sender")).IsNull();
    }
}
