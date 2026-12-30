using System.Text.Json.Nodes;
using PLang.Tests.App.Types.PathTests.Http;
using Signature = global::app.type.item.signature.@this;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// A signature is asked of what it signs, and opening strips none (decisions 48, 49 and 55): <c>%x!signature%</c> is the
/// one next to the data, inside the encryption, who wrote it; <c>%x!signature.list%</c> all of them from there outwards,
/// so <c>%x!signature.list.last%</c> is who sent it. Neither is what an opened value goes out under: the app signs it
/// anew.
/// </summary>
public partial class EncryptionTests
{
    // the signature a path reads; null when it reads none
    private async Task<Signature?> SignatureAt(string path)
    {
        await Ctx.Variable.Set("read", null);
        await Done($"variable.set(Name=%read%, Value=%{path}%)");
        return await (await Ctx.Variable.Get("read")).Value() as Signature;
    }

    // Bob's message for Anna, arrived at Anna's and opened by itself; what the wire held
    private async Task<JsonObject> FromBobOpened()
    {
        var message = await FromBob();
        await Arrives(message);
        await Holds("got");
        return JsonNode.Parse(message)!.AsObject();
    }

    [Test]
    public async Task AFriendsOpenedMessage_HoldsTwoSignatures_WhoWroteItAndWhoSentIt()
    {
        var bob = await PublicKey(Bob);
        var arrived = await FromBobOpened();

        var writer = await SignatureAt("got!signature");
        var sender = await SignatureAt("got!signature.list.last");

        await Assert.That(writer).IsNotNull();
        await Assert.That(sender).IsNotNull();
        await Assert.That(writer!.Identity.PublicKey).IsEqualTo(bob);
        await Assert.That(sender!.Identity.PublicKey).IsEqualTo(bob);
        await Assert.That(writer.Nonce.ToString()).IsNotEqualTo(sender.Nonce.ToString());
        // the sender's is the one on top of the wire
        await Assert.That(sender.Created.Value).IsEqualTo(System.DateTimeOffset.Parse(arrived["created"]!.ToString(),
            System.Globalization.CultureInfo.InvariantCulture));
        await Assert.That(await Read("got!signature.list.last.identity")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.list.count")).IsEqualTo("2");
    }

    // a goal asks who signed a message the same way, encrypted or not
    [Test]
    public async Task AMessageThatWasNeverEncrypted_SaysWhoWroteItTheSameWay()
    {
        var bob = await PublicKey(Bob);
        At(Bob);
        await Done(Message);
        var open = await Wire("message");

        await Arrives(open);

        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.list.last.identity")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.list.count")).IsEqualTo("1");
    }

    [Test]
    public async Task AFriendsOpenedMessage_Verifies()
    {
        await FromBobOpened();

        await Into("verified", "signing.verify(Data=%got%)");
    }

    [Test]
    public async Task AChangedValue_LosesWhoWroteIt_AndStillSaysItWasEncrypted()
    {
        await FromBobOpened();
        await Assert.That(await SignatureAt("got!signature")).IsNotNull();

        await Done("variable.set(Name=%got.total%, Value=9)");

        await Assert.That(await Read("got!signature")).IsNull();
        await NobodySigned("got");
        await Assert.That(await Read("got!encryption")).IsNotNull();
    }

    [Test]
    public async Task AfterAResume_ItStillSaysItWasEncrypted_AndKeepsNeitherSignature()
    {
        await FromBobOpened();
        await Assert.That(await SignatureAt("got!signature")).IsNotNull();
        await Assert.That(await SignatureAt("got!signature.list.last")).IsNotNull();

        var saved = await _app.Snapshot(Ctx).Saved().Text(Ctx);
        await _app.DisposeAsync();
        _apps.Remove(_app);
        _people[Anna] = _app = App(Anna);
        await _app.Restore(await Ctx.Snapshot(saved), Ctx);

        await Holds("got");
        await Assert.That(await Read("got!encryption")).IsNotNull();
        await Assert.That(await SignatureAt("got!signature")).IsNull();
        await NobodySigned("got");
    }

    // ---- on a value still closed ----

    // what lies next to a closed value's signature is the encryption, so the list holds that one signature alone
    private async Task TheTwoAreOne(string at)
        => await Assert.That((await SignatureAt(at + "!signature"))?.Nonce.ToString())
            .IsEqualTo((await SignatureAt(at + "!signature.list.last"))?.Nonce.ToString());

    // the signature answers, and nothing under it gives away what is closed
    private async Task GivesNothingAway(string at)
    {
        var looked = await Run($"variable.set(Name=%found%, Value=%{at}!signature.data.buyer%)");
        if (looked.Success) await Assert.That((await (await Ctx.Variable.Get("found")).Value())?.ToString()).IsNotEqualTo(Content);
        var signature = await Run($"variable.set(Name=%top%, Value=%{at}!signature.list%)");
        if (signature.Success) await Assert.That(await Written("top", global::app.View.Debug)).DoesNotContain(Content);
    }

    [Test]
    public async Task APasswordsValueStillClosed_SaysWhoSentIt_AndGivesNothingAway()
    {
        await Cheap();
        await Done(Order);
        await Pw();
        await Close();
        await Save("secret", "pw.plang");
        var me = await Me();
        await NextRun();
        await Load("pw.plang", "got");

        await Assert.That(await Read("got!signature.list.last.identity")).IsEqualTo(me);
        await TheTwoAreOne("got");

        await GivesNothingAway("got");
        await Closed("got");
    }

    [Test]
    public async Task AFriendsFileStillClosed_SaysWhoSentIt_AndGivesNothingAway()
    {
        var bob = await PublicKey(Bob);
        var message = await FromBob();
        At(Anna);
        System.IO.File.WriteAllBytes(File("message.plang"), message);
        await Load("message.plang", "got");

        await Assert.That(await Read("got!signature.list.last.identity")).IsEqualTo(bob);
        await TheTwoAreOne("got");

        await GivesNothingAway("got");
        await Closed("got");
    }

    // a closed value in a literal may say nothing of who sent it; it never says another
    [Test]
    public async Task AClosedValueInADict_GivesNothingAway()
    {
        var bob = await PublicKey(Bob);
        var message = await FromBob();
        At(Anna);
        System.IO.File.WriteAllBytes(File("message.plang"), message);
        await Load("message.plang", "got");
        await Read("got!signature.list.last.identity");

        await Done("variable.set(Name=%box%, Value={\"form\": %got%})");

        await GivesNothingAway("box.form");
        var asked = await Run("variable.set(Name=%who%, Value=%box.form!signature.list.last.identity%)");
        if (asked.Success) await Assert.That(await Read("who")).IsEqualTo(bob);
        await Closed("box.form");
    }

    // ---- what decrypt opens keeps the one inside ----

    // what Bob encrypted, signed over by a third: the two differ
    [Test]
    public async Task HandedInByAThirdAndDecrypted_TheWriterIsInside_AndTheSenderOnTop()
    {
        var bob = await PublicKey(Bob);
        await FromBob();
        var sent = await Under(Eve);
        var eve = await PublicKey(Eve);
        await Arrives(sent);

        await DecryptOpens("got");

        await Assert.That(await Read("back!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.list.last.identity")).IsEqualTo(eve);
        // the step's answer lists them all, as when it opens by itself
        await Assert.That(await Read("back!signature.list.count")).IsEqualTo("2");
        await Assert.That(await Read("back!signature.list.last.identity")).IsEqualTo(eve);
    }

    // one that stayed closed, decrypted by a step: the writer, then who the file was signed by
    [Test]
    public async Task AFriendsFileDecrypted_ListsTheWriterAndTheSender()
    {
        var bob = await PublicKey(Bob);
        var message = await FromBob();
        At(Anna);
        System.IO.File.WriteAllBytes(File("message.plang"), message);
        await Load("message.plang", "got");

        await DecryptOpens("got");

        await Assert.That(await Read("back!signature.list.count")).IsEqualTo("2");
        await Assert.That(await Read("back!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("back!signature.list.last.identity")).IsEqualTo(bob);
    }

    // ---- sent on, the writer's goes along and the app's goes over it ----

    private static IEnumerable<string> AsWritten(Signature signature)
    {
        var bytes = signature.Signature.Value.ToArray();
        yield return System.Convert.ToBase64String(bytes).TrimEnd('=');
        yield return System.Buffers.Text.Base64Url.EncodeToString(bytes);
    }

    // the two signatures the opened message holds, as a writer would spell them: the writer's, and the one over the
    // encryption it came in
    private async Task<(List<string> writer, List<string> over)> Theirs(JsonObject arrived)
    {
        var writer = await SignatureAt("got!signature");
        var over = await SignatureAt("got!signature.list.last");
        await Assert.That(writer).IsNotNull();
        await Assert.That(over).IsNotNull();
        // the spelling is the wire's: the one on top is found in it
        await Assert.That(AsWritten(over!).Any(each => arrived["signature"]!.ToString().StartsWith(each))).IsTrue();
        return ([.. AsWritten(writer!)], [.. AsWritten(over)]);
    }

    // what was written is under the app's signature, with the writer's next to the data; the one that lay over the
    // encryption doesn't go along
    private async Task IsUnderTheApps(string written, (List<string> writer, List<string> over) theirs, string bob)
    {
        At(Anna);
        var top = JsonNode.Parse(written)!;
        await Assert.That(top["identity"]!.GetValue<string>()).IsEqualTo(await Me());
        await Assert.That(top["value"]!["identity"]!.GetValue<string>()).IsEqualTo(bob);
        await Assert.That(theirs.writer.Any(written.Contains)).IsTrue().Because(written);
        foreach (var each in theirs.over) await Assert.That(written).DoesNotContain(each);
    }

    private async Task ReadsBackAtCarols(string written, string bob)
    {
        var anna = await PublicKey(Anna);
        await Arrives(System.Text.Encoding.UTF8.GetBytes(written), Carol, "onward");
        await Holds("onward");
        await Assert.That(await Read("onward!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("onward!signature.list.last.identity")).IsEqualTo(anna);
        await Assert.That(await Read("onward!signature.list.count")).IsEqualTo("2");
        At(Anna);
    }

    [Test]
    public async Task SentOnInAMessage_TheAppsGoesOverTheWriters()
    {
        var bob = await PublicKey(Bob);
        var theirs = await Theirs(await FromBobOpened());

        var written = System.Text.Encoding.UTF8.GetString(await Wire("got"));

        await IsUnderTheApps(written, theirs, bob);
        await ReadsBackAtCarols(written, bob);
    }

    [Test]
    public async Task SentOnInAnHttpBody_TheAppsGoesOverTheWriters()
    {
        using var server = new HttpTestServer();
        var url = server.NewResourceUrl();
        var bob = await PublicKey(Bob);
        var theirs = await Theirs(await FromBobOpened());
        await _app.Give(Ctx.Url(url));

        await Done($"http.request(Url=\"{url}\", Method=\"POST\", Body=%got%, Header={{\"Content-Type\": \"application/plang\"}})");

        using var http = new System.Net.Http.HttpClient();
        var written = await http.GetStringAsync(url);
        await IsUnderTheApps(written, theirs, bob);
        await ReadsBackAtCarols(written, bob);
    }

    [Test]
    public async Task SentOnInAFile_TheAppsGoesOverTheWriters()
    {
        var bob = await PublicKey(Bob);
        var theirs = await Theirs(await FromBobOpened());

        await Save("got", "onward.plang");

        await IsUnderTheApps(System.IO.File.ReadAllText(File("onward.plang")), theirs, bob);
        var me = await Me();
        await NextRun();
        await Load("onward.plang", "kept");
        await Holds("kept");
        await Assert.That(await Read("kept!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("kept!signature.list.last.identity")).IsEqualTo(me);
        await Assert.That(await Read("kept!signature.list.count")).IsEqualTo("2");
    }

    // a store row is no send: it keeps what the value held, and nothing is signed over it
    [Test]
    public async Task KeptInAStoreRow_ItReadsBackUnderTheWritersSignature()
    {
        var bob = await PublicKey(Bob);
        await FromBobOpened();
        await Done("variable.set(Name=%!terminal.setting.environment%, Value={\"form\": %got%})");

        await Done("setting.save(Setting=%!terminal.setting%)");
        await NextRun();

        await Into("kept", "variable.set(Name=%kept%, Value=%!terminal.setting.environment%)");
        await Holds("kept.form");
        await Assert.That(await Read("kept.form!signature.identity")).IsEqualTo(bob);
    }

    // the step signs over the writer's as a send does, and a send after it leaves one of the app's, not two
    [Test]
    public async Task SignedAgainByAStep_ItGoesOverTheWriters_AndASendLeavesOneOfTheApps()
    {
        var bob = await PublicKey(Bob);
        var theirs = await Theirs(await FromBobOpened());
        var me = await Me();

        await Into("got", "signing.sign(Data=%got%, Contract=[\"approved by anna\"])");

        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.list.count")).IsEqualTo("2");
        var written = System.Text.Encoding.UTF8.GetString(await Wire("got"));
        await IsUnderTheApps(written, theirs, bob);
        await Arrives(System.Text.Encoding.UTF8.GetBytes(written), Carol, "onward");
        await Holds("onward");
        await Assert.That(await Read("onward!signature.list.count")).IsEqualTo("2");
        await Assert.That(await Read("onward!signature.list.last.identity")).IsEqualTo(me);
        await Assert.That(await Read("onward!signature.list.last.contract")).IsEqualTo("approved by anna");
    }
}
