using System.Text.Json;
using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// All who signed a value stand in one list (decisions 53 to 55): <c>%x!signature%</c> the one next to the data,
/// <c>%x!signature.list%</c> all of them from there outwards. A signature of somebody else's is kept and the app's goes
/// over it; its own is replaced, with what a sign step said.
/// </summary>
public partial class EncryptionTests
{
    // how many may lie over each other (decision 55)
    private const int Limit = 256;

    private const string Paper = "variable.set(Name=%order%, Value={\"total\": 42})";

    private async Task<string> Count(string name) => (await Read(name + "!signature.list.count"))!;

    private Task<string?> Signer(string name, int at) => Read($"{name}!signature.list[{at}].identity");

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

    // %order% as Bob sends it, his signature ending an hour from now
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

    [Test]
    public async Task OneSignedAsAnotherIdentity_IsSentUnderTheOneSignedAsNow()
    {
        var work = await NewIdentity("work");
        var home = await NewIdentity("home");
        await Done(Paper);
        await SignAs("work");
        await Done("identity.setDefault(Name=\"home\")");

        await Arrives(await Wire("order"), Carol);

        await Assert.That(await Count("got")).IsEqualTo("2");
        await Assert.That(await Signer("got", 0)).IsEqualTo(work);
        await Assert.That(await Signer("got", 1)).IsEqualTo(home);
    }

    [Test]
    public async Task ASignStepBeforeASend_ItsContractAndEndArrive_InOneSignature()
    {
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%, Contract=[\"I accept\"], Expires=\"1h\")");

        await Arrives(await Wire("order"), Carol);

        await Assert.That(await Count("got")).IsEqualTo("1");
        await Assert.That(await Read("got!signature.contract")).IsEqualTo("I accept");
        await Assert.That(await Read("got!signature.expires")).IsNotNull();
    }

    [Test]
    public async Task PastTheEndASignStepSaid_NothingIsSent()
    {
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%, Expires=\"1s\")");
        await Task.Delay(1500);

        var (error, written) = await Sending("order");

        await Assert.That(error?.Key).IsEqualTo("Expired").Because(error?.Message ?? "it was sent");
        await Assert.That(written).IsEqualTo(0);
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

    // ---- an old one sent on ----

    [Test]
    public async Task OneSignedWithNoEnd_SentOnLongAfter_Arrives()
    {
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

        await Assert.That(await Count("got")).IsEqualTo("2");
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

    // ---- nonces, from the outside in ----

    // refused for the one on top, it has spent nothing that lies under it. A file counts the top one and not the
    // one inside, so reading the file first leaves the top seen and the inner not
    [Test]
    public async Task RefusedForTheOneOnTop_ItSpendsNoneUnderIt()
    {
        var bytes = await FromBobSignedWithAnEnd();
        var underEve = await SentOnBy(Eve, bytes);
        var underCarol = await SentOnBy(Carol, bytes);
        At(Anna);
        System.IO.File.WriteAllBytes(File("message.plang"), underEve);
        await Load("message.plang", "kept");
        await Assert.That(await Count("kept")).IsEqualTo("2");
        await ArrivesRefused(underEve, "NonceReplay");

        await Arrives(underCarol);

        await Assert.That(await Count("got")).IsEqualTo("2");
    }

    [Test]
    public async Task ARepeatedOneUnderIsRefused_AndTheSameDataSignedAnewArrives()
    {
        var bytes = await FromBobSignedWithAnEnd();
        var underEve = await SentOnBy(Eve, bytes);
        await Arrives(bytes);

        await ArrivesRefused(underEve, "NonceReplay");

        var anew = await SentOnBy(Eve, await FromBobSignedWithAnEnd());
        await Arrives(anew);
        await Assert.That(await Count("got")).IsEqualTo("2");
    }

    [Test]
    public async Task OneUnderThatDoesntHold_RefusesTheWhole_AndSpendsNoNonce()
    {
        var underEve = await SentOnBy(Eve, await FromBobSignedWithAnEnd());
        var forged = JsonNode.Parse(underEve)!;
        var inner = forged["value"]!;
        await Assert.That(inner["@schema"]?.GetValue<string>()).IsEqualTo("signature").Because("the one under Eve's");
        var signature = inner["signature"]!.GetValue<string>();
        inner["signature"] = (signature[0] == 'A' ? "B" : "A") + signature[1..];

        At(Anna);
        var read = await _app.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(forged.ToJsonString()), Ctx,
            global::app.View.Out, origin: null);
        await Assert.That(read.Success).IsFalse();

        await Arrives(underEve);
    }

    // sent on and saved twice by who got it, both files read: the one inside isn't counted from a file
    [Test]
    public async Task SavedTwiceByWhoGotIt_BothFilesRead()
    {
        await Arrives(await FromBobSignedWithAnEnd());
        await Save("got", "one.plang");
        await Save("got", "two.plang");

        await Load("one.plang", "one");
        await Load("two.plang", "two");

        await Assert.That(await Count("two")).IsEqualTo("2");
    }

    // ---- how many ----

    // %order% with so many signatures on it, by two identities taking turns, so none is taken off
    private async Task SignedBy(int many)
    {
        await NewIdentity("a");
        await NewIdentity("b");
        await Done("identity.create(Name=\"sender\")");
        await Done("variable.set(Name=%order%, Value=%deep%)");
        for (var each = 0; each < many; each++) await SignAs(each % 2 == 0 ? "a" : "b");
        await Done("identity.setDefault(Name=\"sender\")");
    }

    // a value levels deep
    private async Task Deep(int levels)
        => await Done($"variable.set(Name=%deep%, Value={string.Concat(Enumerable.Repeat("{\"in\": ", levels))}42{new string('}', levels)})");

    [Test]
    public async Task AsManyAsTheLimit_WithAValueSixtyDeep_AreSentAndRead()
    {
        // a dict in a dict is two levels of the wire: thirty of them are about sixty
        await Deep(30);
        await SignedBy(Limit - 1);

        await Arrives(await Wire("order"), Carol);

        await Assert.That(await Count("got")).IsEqualTo(Limit.ToString());
    }

    // the app that saves is the last on it, so its save adds none over the limit
    [Test]
    public async Task AsManyAsTheLimit_WithAValueSixtyDeep_AreSavedAndReadBack()
    {
        await Deep(30);
        await SignedBy(Limit - 1);
        await SignAs("sender");

        await Save("order", "order.plang");
        await Load("order.plang", "kept");

        await Assert.That(await Count("kept")).IsEqualTo(Limit.ToString());
    }

    [Test]
    public async Task OneMoreThanTheLimit_IsRefusedAtTheSend()
    {
        await Deep(1);
        await SignedBy(Limit);

        var (error, written) = await Sending("order");

        await Assert.That(error?.Key).IsEqualTo("SignatureTooDeep").Because(error?.Message ?? "it was sent");
        await Assert.That(written).IsEqualTo(0);
    }

    // the layer on top, put around the whole once more: refused before anything is hashed
    private static byte[] OneMore(byte[] message)
    {
        var text = System.Text.Encoding.UTF8.GetString(message);
        var top = (JsonObject)JsonNode.Parse(text, documentOptions: new JsonDocumentOptions { MaxDepth = 4096 })!;
        top.Remove("value");
        return System.Text.Encoding.UTF8.GetBytes(top.ToJsonString()[..^1] + ",\"value\":" + text + "}");
    }

    [Test]
    public async Task OneMoreThanTheLimit_IsRefusedAsItArrives()
    {
        await Deep(1);
        await SignedBy(Limit - 1);
        var message = await Wire("order");

        At(Carol);
        var read = await _app.type.list.Plang.Decode(OneMore(message), Ctx, global::app.View.Out, origin: null);

        await Assert.That(read.Error?.Key).IsEqualTo("SignatureTooDeep").Because(read.Error?.Message ?? "it was read");
    }

    // those inside an encryption and those over it are counted each by itself: the limit inside (the last of them
    // encrypt's own) and one more over it are read
    [Test]
    public async Task AsManyAsTheLimitInside_EncryptedForAFriendAndSent_OpensByItself()
    {
        await Friend(Bob, Anna);
        At(Anna);
        await Deep(1);
        await SignedBy(Limit - 1);
        await Into("secret", "crypto.encrypt(Value=%order%, Encryption={key: %key%})");

        await Arrives(await Wire("secret"), Bob);

        await Assert.That(await Read("got.in")).IsEqualTo("42");
        await Assert.That(await Count("got")).IsEqualTo((Limit + 1).ToString());
    }

    // encrypt's own signature counts as any does
    [Test]
    public async Task APaperAtTheLimit_IsRefusedAtTheEncrypt_AndStaysAsItWas()
    {
        await Friend(Bob, Anna);
        At(Anna);
        await Deep(1);
        await SignedBy(Limit);

        var made = await Run("crypto.encrypt(Value=%order%, Encryption={key: %key%})");

        await Assert.That(made.Error?.Key).IsEqualTo("SignatureTooDeep").Because(made.Error?.Message ?? "it was encrypted");
        await Assert.That(made.Peek().IsNull).IsTrue();
        await Assert.That(await Count("order")).IsEqualTo(Limit.ToString());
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

    // %run%: a saved run of the app's own
    private async Task SavedRun()
    {
        At(Anna);
        var text = await _app.Snapshot(Ctx).Saved().Text(Ctx);
        await Ctx.Variable.Set("run", await Ctx.Snapshot(text));
    }

    private async Task Resumes(string name, bool goesOn)
    {
        var resumed = await Run($"snapshot.resume(Snapshot=%{name}%)");
        await Assert.That(resumed.Error?.Key).IsEqualTo(goesOn ? null : "SnapshotNotTheApps")
            .Because(resumed.Error?.Message ?? "it went on");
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
    public async Task ASavedRunSignedAgainWithAContract_DoesNotGoOn()
    {
        await SavedRun();
        await Into("run", "signing.sign(Data=%run%, Contract=[\"I have seen it\"])");

        await Resumes("run", goesOn: false);
    }

    // encrypted by the app, sent in by another and decrypted by a step: the list still says who sent it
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

    // ---- what empties it ----

    [Test]
    public async Task AChangedValue_HasNoSignatureLeft()
    {
        At(Bob);
        await Done(Paper);
        await Arrives(await Wire("order"));
        await Assert.That(await Count("got")).IsEqualTo("1");

        await Done("variable.set(Name=%got.total%, Value=43)");

        await NobodySigned("got");
    }
}
