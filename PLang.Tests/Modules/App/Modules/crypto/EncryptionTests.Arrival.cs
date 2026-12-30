using PLang.Tests.App.Types.PathTests.Http;
using PLang.Tests.Shared;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// What a friend encrypted, as it arrives (decisions 50, 52 and 54): it opens whoever sent it. One that is late, or was
/// seen before, is an error at the step that reads it, as any message is, and the error holds it still encrypted, so the
/// goal's <c>on error</c> decrypts it. Late is the signature on top past the setting's time, or the one inside past an
/// end its signer named: one that named none never ends.
/// </summary>
public partial class EncryptionTests
{
    // a message arrives at Anna and the read refuses it
    private async Task ArrivesRefused(byte[] bytes, string key)
    {
        At(Anna);
        var read = await _app.type.list.Plang.Decode(bytes, Ctx, global::app.View.Out, origin: null);
        await Assert.That(read.Error?.Key).IsEqualTo(key).Because(read.Error?.Message ?? "it was read");
    }

    private Task Expiry(string time) => Done($"variable.set(Name=%!signing.setting.expiry%, Value=\"{time}\")");

    // what Bob sends Anna, signed by him first with an end of its own
    private async Task<byte[]> FromBobWithAnEnd(string end)
    {
        await Friend(Anna, Bob);
        At(Bob);
        await Done(Message);
        await Into("signed", $"signing.sign(Data=%message%, Expires=\"{end}\")");
        await Into("secret", $"crypto.encrypt(Value=%signed%, Encryption={{key: %key%}})");
        return await Wire("secret");
    }

    private async Task<string?> Expired(string name)
        => (await Read(name + "!signature.expired"))?.ToLowerInvariant();

    // ---- it opens whoever sent it ----

    // caught before Anna read it, and sent in by another: it opens, and says who wrote it and who sent it
    [Test]
    [Arguments(Carol)]
    [Arguments(Eve)]
    public async Task CaughtBeforeItWasRead_AndSentInByAnother_ItOpens(string who)
    {
        var bob = await PublicKey(Bob);
        var sender = await PublicKey(who);
        await FromBob();
        var sent = await Under(who);

        await Arrives(sent);

        await Opens("got");
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Sender("got")).IsEqualTo(sender);
    }

    // the nonce is the message's: one that has opened is open to the goal as often as it looks
    [Test]
    public async Task OneThatHasOpened_IsOpenEachTimeTheGoalReadsIt()
    {
        await Arrives(await FromBob());

        await Holds("got");
        await Done("variable.set(Name=%again%, Value=%got%)");
        await Holds("again");
        await Holds("got");
    }

    // ---- the time of the one inside ----

    // what was written is older than a message may be, what was sent is new: the one inside names no end
    [Test]
    public async Task OneWrittenLongAgo_ThatNamesNoEnd_Opens()
    {
        await FromBob();
        At(Anna);
        await Expiry("2s");
        await Task.Delay(2500);
        At(Bob);
        var sent = await Under(Eve);

        await Arrives(sent);

        await Opens("got");
        await Assert.That(await Expired("got")).IsEqualTo("false");
    }

    [Test]
    public async Task AFriendsOldFile_ThatNamesNoEnd_HasNotExpired()
    {
        var message = await FromBob();
        At(Anna);
        await Expiry("1s");
        System.IO.File.WriteAllBytes(File("message.plang"), message);
        await Task.Delay(1500);
        await Load("message.plang", "got");

        await DecryptOpens("got");

        await Assert.That(await Expired("back")).IsEqualTo("false");
    }

    // its signer named an end and it is past: late, however new what carries it
    [Test]
    public async Task OnePastTheEndItsSignerNamed_IsExpired()
    {
        await FromBobWithAnEnd("2s");
        await Task.Delay(2500);
        var sent = await Under(Eve);

        await ArrivesRefused(sent, "Expired");
    }

    // ---- the one inside, seen before ----

    // the one inside named an end, so it counts once: under a new signature, its sender's or another's, it is the same one
    [Test]
    [Arguments(Bob)]
    [Arguments(Carol)]
    [Arguments(Eve)]
    public async Task OneThatNamedAnEnd_AgainUnderANewSignature_IsNonceReplay(string who)
    {
        var message = await FromBobWithAnEnd("1h");
        var again = await Under(who);
        await Arrives(message);
        await Opens("got");

        await ArrivesRefused(again, "NonceReplay");

        await Holds("got");
    }

    // one that named none is a document: it may come many times under a new sender
    [Test]
    [Arguments(Bob)]
    [Arguments(Carol)]
    [Arguments(Eve)]
    public async Task OneThatNamedNoEnd_AgainUnderANewSignature_Opens(string who)
    {
        var sender = await PublicKey(who);
        var message = await FromBob();
        var again = await Under(who);
        await Arrives(message);
        await Opens("got");

        await Arrives(again, name: "second");

        await Opens("second");
        await Assert.That(await Sender("second")).IsEqualTo(sender);
    }

    // the one inside is never counted from a file, before it arrives or after; each delivery here has its own on top
    [Test]
    public async Task OneThatNamedAnEnd_ReadFromAFile_DoesNotCountTheOneInside()
    {
        var message = await FromBobWithAnEnd("1h");
        var arriving = await Under(Eve);
        var later = await Under(Carol);
        At(Anna);
        System.IO.File.WriteAllBytes(File("message.plang"), message);
        await Load("message.plang", "first");
        await DecryptOpens("first");

        await Arrives(arriving);
        await Opens("got");

        System.IO.File.WriteAllBytes(File("later.plang"), later);
        await Load("later.plang", "after");
        await DecryptOpens("after");
    }

    // ---- late on top ----

    // refused as late, it has used up no nonce: an app that takes messages for longer still opens it
    [Test]
    public async Task ALateOne_UsesUpNoNonce()
    {
        var message = await FromBob();
        At(Anna);
        await Expiry("2s");
        await Task.Delay(2500);
        await ArrivesRefused(message, "Expired");

        await Expiry("1h");
        await Arrives(message);

        await Opens("got");
    }

    // ---- what stays encrypted, with no error ----

    [Test]
    public async Task OneThatStaysClosedForAnotherReason_UsesUpNoNonce()
    {
        var message = await FromBobWithAnEnd("1h");
        At(Anna);
        await Done("variable.set(Name=%!crypto.setting.max%, Value=\"10b\")");
        await Arrives(message);
        await Closed("got");

        await Done("variable.set(Name=%!crypto.setting.max%, Value=\"100mb\")");
        At(Bob);
        await Arrives(await Under(Bob));

        await Opens("got");
    }

    // neither the writer nor the sender is the app itself: the writer here is Anna, whoever hands it in
    [Test]
    public async Task WhatTheAppClosedForItsOwnKey_SentInByAnother_StaysClosed()
    {
        await Friend(Anna, Anna);
        await Encrypted(Anna);
        var sent = await Under(Eve);

        await Arrives(sent);

        await Closed("got");
        await DecryptOpens("got");
    }

    // ---- the step that reads it ----

    // one step holding formal's actions, its on.error with them, run as a goal runs it
    private async Task Step(string formal)
    {
        var step = new global::app.goal.step.@this(_app.type.list) { Text = formal };
        var code = await new global::app.goal.step.action.formal.Reader(step, _app.module).Read(formal, Ctx);
        await code.IsSuccess();
        var actions = ((global::app.goal.step.action.list.@this)code.Peek()).Items(Ctx)
            .Select(row => (global::app.goal.step.action.@this)row.Peek()).ToArray();
        var goal = await RealGoalLoad.ViaChannel(_app, Make.Goal(Ctx, "Start", "/Start.goal", Make.Step(formal, actions)));
        _app.goal.list.Add(goal);
        var result = await goal.Start(Ctx);
        await Assert.That(result.Success).IsTrue().Because($"{formal} → {result.Error?.Key}: {result.Error?.Message}");
    }

    // Anna's next read of url gets a message she refuses: seen before, late, or past the end its signer named
    private async Task<string> Refusable(HttpTestServer server, string how)
    {
        var message = how == "ended" ? await FromBobWithAnEnd("2s") : await FromBob();
        At(Anna);
        var url = server.MapStoredBody(message, "application/plang");
        await _app.Give(Ctx.Url(url));
        if (how == "seen") await Into("first", $"http.request(Url=\"{url}\")");
        else
        {
            if (how == "late") await Expiry("2s");
            await Task.Delay(2500);
        }
        return url;
    }

    private static string KeyOf(string how) => how == "seen" ? "NonceReplay" : "Expired";

    [Test]
    [Arguments("seen")]
    [Arguments("late")]
    public async Task WithNoOnError_TheStepThatReadsItStops(string how)
    {
        using var server = new HttpTestServer();
        var url = await Refusable(server, how);

        var read = await Run($"http.request(Url=\"{url}\")");

        await Assert.That(read.Error?.Key).IsEqualTo(KeyOf(how)).Because(read.Error?.Message ?? "it was read");
        await Assert.That(read.Peek().IsNull).IsTrue();
    }

    [Test]
    [Arguments("seen", "false")]
    [Arguments("late", "false")]
    [Arguments("ended", "true")]
    public async Task OnError_DecryptsWhatTheErrorHolds_AndTheStepGivesIt(string how, string expired)
    {
        var bob = await PublicKey(Bob);
        using var server = new HttpTestServer();
        var url = await Refusable(server, how);

        await Step($"http.request(Url=\"{url}\"); on.error(Key=\"{KeyOf(how)}\", Recovery=[crypto.decrypt(Value=%!error.data[0]%)]); variable.set(Name=%order%, Value=%!data%)");

        await Holds("order");
        await Assert.That(await Read("order!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Expired("order")).IsEqualTo(expired);
    }

    // the error holds it closed: what was in it stands nowhere, though the app has the key
    [Test]
    [Arguments("seen")]
    [Arguments("late")]
    [Arguments("ended")]
    public async Task NothingOfTheMessage_StandsInTheError(string how)
    {
        using var server = new HttpTestServer();
        var url = await Refusable(server, how);
        // the read that opened the first time holds it open: that one is let go of
        await Done("variable.set(Name=%first%, Value=0)");
        var key = KeyOf(how);

        var read = await Run($"http.request(Url=\"{url}\")");
        await Assert.That(read.Error?.Key).IsEqualTo(key).Because(read.Error?.Message ?? "it was read");
        await Assert.That(read.Error!.ToString()).DoesNotContain(Content);

        // one past the end its signer named has spent the nonces over that signature, so the next read is of another
        if (how == "ended") url = await Refusable(server, how);

        await Step($"http.request(Url=\"{url}\"); on.error(Key=\"{key}\", Recovery=[variable.set(Name=%caught%, Value=%!error%)])");

        await Assert.That(await Read("caught.data[0]!type.name")).IsEqualTo("encryption");
        foreach (var view in new[] { global::app.View.Debug, global::app.View.Store, global::app.View.Out })
        {
            var written = await Written("caught", view);
            await Assert.That(written).Contains(key);
            await Assert.That(written).DoesNotContain(Content);
        }
        var run = await _app.Snapshot(Ctx).Saved().Text(Ctx);
        await Assert.That(run).DoesNotContain(Content);
    }
}
