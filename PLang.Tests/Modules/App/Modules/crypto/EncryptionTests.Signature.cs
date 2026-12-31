using System.Text.Json.Nodes;
using PLang.Tests.App.Types.PathTests.Http;
using Signature = global::app.type.item.signature.@this;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// A signature is asked of what it signs (decisions 48, 49, 55 and 56): <c>%x!signature%</c> is the one next to the
/// data, inside the encryption, who wrote it; <c>%x!sender%</c> the one the message or file came under, who sent it. An
/// opened value goes out under the app's own, over the writer's.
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
        var sender = await SignatureAt("got!sender");

        await Assert.That(writer).IsNotNull();
        await Assert.That(sender).IsNotNull();
        await Assert.That(writer!.Identity.PublicKey).IsEqualTo(bob);
        await Assert.That(sender!.Identity.PublicKey).IsEqualTo(bob);
        await Assert.That(writer.Nonce.ToString()).IsNotEqualTo(sender.Nonce.ToString());
        // the sender's is the one on top of the wire
        await Assert.That(sender.Created.Value).IsEqualTo(System.DateTimeOffset.Parse(arrived["created"]!.ToString(),
            System.Globalization.CultureInfo.InvariantCulture));
        await Assert.That(await Sender("got")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.list.count")).IsEqualTo("1");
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
        await Assert.That(await Sender("got")).IsEqualTo(bob);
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
        await Assert.That(await SignatureAt("got!sender")).IsNotNull();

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

    // a closed value read from a file holds one signature: it is both
    private async Task TheTwoAreOne(string at)
        => await Assert.That((await SignatureAt(at + "!signature"))?.Nonce.ToString())
            .IsEqualTo((await SignatureAt(at + "!sender"))?.Nonce.ToString());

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

        await Assert.That(await Sender("got")).IsEqualTo(me);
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

        await Assert.That(await Sender("got")).IsEqualTo(bob);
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
        await Sender("got");

        await Done("variable.set(Name=%box%, Value={\"form\": %got%})");

        await GivesNothingAway("box.form");
        var asked = await Run("variable.set(Name=%who%, Value=%box.form!sender.identity%)");
        if (asked.Success) await Assert.That(await Read("who")).IsEqualTo(bob);
        await Closed("box.form");
    }

    // ---- what decrypt opens keeps the one inside ----

    // what Bob encrypted, sent in by a third: the two differ
    [Test]
    public async Task HandedInByAThirdAndDecrypted_ItSaysWhoWroteIt_AndWhoSentIt()
    {
        var bob = await PublicKey(Bob);
        await FromBob();
        var sent = await Under(Eve);
        var eve = await PublicKey(Eve);
        await Arrives(sent);

        await DecryptOpens("got");

        await Assert.That(await Read("back!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Sender("got")).IsEqualTo(eve);
        // the step's answer says both, as when it opens by itself
        await Assert.That(await Read("back!signature.list.count")).IsEqualTo("1");
        await Assert.That(await Sender("back")).IsEqualTo(eve);
    }

    // one that stayed closed, decrypted by a step: the writer, and who sent the file
    [Test]
    public async Task AFriendsFileDecrypted_SaysWhoWroteItAndWhoSentIt()
    {
        var bob = await PublicKey(Bob);
        var message = await FromBob();
        At(Anna);
        System.IO.File.WriteAllBytes(File("message.plang"), message);
        await Load("message.plang", "got");

        await DecryptOpens("got");

        await Assert.That(await Read("back!signature.list.count")).IsEqualTo("1");
        await Assert.That(await Read("back!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Sender("back")).IsEqualTo(bob);
    }

    // ---- sent on, the writer's stays on the data and the app's goes over it ----

    private static IEnumerable<string> AsWritten(Signature signature)
    {
        var bytes = signature.Signature.Value.ToArray();
        yield return System.Convert.ToBase64String(bytes).TrimEnd('=');
        yield return System.Buffers.Text.Base64Url.EncodeToString(bytes);
    }

    // the two signatures the opened message holds, as a writer would spell them: the writer's, and the one it was
    // sent under
    private async Task<(List<string> writer, List<string> over)> Theirs(JsonObject arrived)
    {
        var writer = await SignatureAt("got!signature");
        var over = await SignatureAt("got!sender");
        await Assert.That(writer).IsNotNull();
        await Assert.That(over).IsNotNull();
        // the spelling is the wire's: the one on top is found in it
        await Assert.That(AsWritten(over!).Any(each => arrived["signature"]!.ToString().StartsWith(each))).IsTrue();
        return ([.. AsWritten(writer!)], [.. AsWritten(over)]);
    }

    // what was written is under the app's signature, with the writer's next to the data; the one it was sent under
    // doesn't go along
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
        await Assert.That(await Sender("onward")).IsEqualTo(anna);
        await Assert.That(await Read("onward!signature.list.count")).IsEqualTo("1");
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

    // what came encrypted is encrypted again as it is saved (decision 46), so the file is asked by reading it
    [Test]
    public async Task SentOnInAFile_ItReadsBackSayingWhoWroteIt_AndTheAppSentIt()
    {
        var bob = await PublicKey(Bob);
        await FromBobOpened();

        await Save("got", "onward.plang");

        At(Anna);
        var me = await Me();
        await NextRun();
        await Load("onward.plang", "kept");
        await Holds("kept");
        await Assert.That(await Read("kept!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Sender("kept")).IsEqualTo(me);
        await Assert.That(await Read("kept!signature.list.count")).IsEqualTo("1");
    }

    // a store row is no send: it keeps what the value held, and nothing is signed over it
    [Test]
    public async Task KeptInAStoreRow_ItReadsBackUnderTheWritersSignature()
    {
        var bob = await PublicKey(Bob);
        await FromBobOpened();

        // the value is the row: one kept inside a dict never holds a signature
        await (await _app.store.Set("kept", "form", await Ctx.Variable.Get("got"))).IsSuccess();

        await NextRun();

        var rows = await _app.store.GetAll<global::app.type.item.@this>("kept");
        await Ctx.Variable.Set("kept", (await rows.Value())!.Items(Ctx).Single());
        await Holds("kept");
        await Assert.That(await Read("kept!signature.identity")).IsEqualTo(bob);
    }

    // the step signs over the writer's, and a send after it is no signing: it isn't in the list
    [Test]
    public async Task SignedAgainByAStep_ItStandsOverTheWriters_AndASendIsNotInTheList()
    {
        var bob = await PublicKey(Bob);
        var theirs = await Theirs(await FromBobOpened());
        var me = await Me();

        await Into("got", "signing.sign(Data=%got%, Contract=[\"approved by anna\"])");

        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.list.count")).IsEqualTo("2");
        var written = System.Text.Encoding.UTF8.GetString(await Wire("got"));
        foreach (var each in theirs.over) await Assert.That(written).DoesNotContain(each);
        await Arrives(System.Text.Encoding.UTF8.GetBytes(written), Carol, "onward");
        await Holds("onward");
        await Assert.That(await Sender("onward")).IsEqualTo(me);
        await Assert.That(await Read("onward!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("onward!signature.list.count")).IsEqualTo("2");
        await Assert.That(await Read("onward!signature.list.last.identity")).IsEqualTo(me);
        await Assert.That(await Read("onward!signature.list.last.contract")).IsEqualTo("approved by anna");
    }
}
