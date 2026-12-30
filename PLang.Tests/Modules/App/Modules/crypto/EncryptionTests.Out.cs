namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// Who wrote and who sent stay apart wherever a value goes (decision 55): through a plang-format channel, to a program
/// speaking plang's format, out of the cache, and one signature kept alone as a value.
/// </summary>
public partial class EncryptionTests
{
    // a channel of the app steps run in that writes plang's own format into the stream it answers
    private System.IO.MemoryStream Sink()
    {
        var written = new System.IO.MemoryStream();
        var channels = Ctx.Actor.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, "sink", written,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "application/plang" });
        return written;
    }

    // Bob wrote it, Anna accepts it: both, and what Anna said, are there for who reads it
    private async Task<string> AcceptedByAnna(string bob, byte[] bytes, string anna)
    {
        await Arrives(bytes, Carol, "arrived");
        await Assert.That(await Read("arrived!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Count("arrived")).IsEqualTo("2");
        await Assert.That(await Read("arrived!signature.list.last.identity")).IsEqualTo(anna);
        await Assert.That(await Sender("arrived")).IsEqualTo(anna);
        return (await Read("arrived!signature.list.last.contract"))!;
    }

    private async Task<string> FromBobToBeAccepted()
    {
        var bob = await PublicKey(Bob);
        await Done(Paper);
        await Arrives(await Wire("order"));
        await Into("got", "signing.sign(Data=%got%, Contract=[\"I accept\"], Expires=\"1h\")");
        return bob;
    }

    [Test]
    public async Task ThroughAPlangChannel_TheWriterAndTheStepsContractArrive()
    {
        var bob = await FromBobToBeAccepted();
        var anna = await Me();
        var written = Sink();

        await Done("output.write(Data=%got%, Channel=\"sink\")");

        await Assert.That(await AcceptedByAnna(bob, written.ToArray(), anna)).IsEqualTo("I accept");
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task ToAProgramInPlangsFormat_TheWriterAndTheStepsContractArrive()
    {
        var bob = await FromBobToBeAccepted();
        var anna = await Me();
        await _app.GivePrograms();
        await Into("program", "terminal.open(App=\"//bin/sh\", "
            + "Parameter=[\"-c\", \"cat > got.txt\", \"sh\", \"--channel.setting.format=plang\"])");

        await Done("terminal.send(Process=%program%, Data=%got%)");

        var path = File("got.txt", Anna);
        for (var wait = 0; wait < 100 && !(System.IO.File.Exists(path) && System.IO.File.ReadAllText(path).EndsWith('\n')); wait++)
            await Task.Delay(100);
        await Done("terminal.stop(Process=%program%)");
        await Assert.That(System.IO.File.Exists(path)).IsTrue().Because("the program wrote what it was sent");
        await Assert.That(await AcceptedByAnna(bob, System.IO.File.ReadAllBytes(path), anna)).IsEqualTo("I accept");
    }

    // the writer's signature is over the secret's characters: a channel that shows stars can't keep it, so it stops
    [Test]
    public async Task ASecretInAnothersMessage_WrittenToAPlangChannel_StopsTheWrite_AndNothingGoesOut()
    {
        const string pin = "4711-only-in-the-pin";
        await Friend(Anna, Bob);
        await Done($"variable.set(Name=%pw%, Value=\"{pin}\", Type={{name:\"sensitive\"}})");
        await Into("secret", "crypto.encrypt(Value={\"password\": %pw%}, Encryption={key: %key%})");
        await Arrives(await Wire("secret"));
        await Assert.That(await Read("got.password!type.name")).IsEqualTo("sensitive");
        var written = Sink();

        var sent = await Run("output.write(Data=%got%, Channel=\"sink\")");

        await Assert.That(sent.Error?.Key).IsEqualTo("SecretInside").Because(sent.Error?.Message ?? "it was written");
        await Assert.That(sent.Error!.Message).Contains("password");
        await Assert.That(sent.Error.Message).DoesNotContain(pin);
        await Assert.That(written.Length).IsEqualTo(0);
    }

    // ---- the cache ----

    // the same data by the same writer, sent directly and then sent on: a key that saw only the writer would answer the
    // second with the first
    [Test]
    [Arguments(null)]
    [Arguments(Carol)]
    public async Task TheCache_NeverAnswersWhatEveSentOn_WithWhatWasKeptForAnothersSending(string? first)
    {
        At(Bob);
        await Done(Paper);
        // signed anew for each, so neither arrival is a repeat of the other
        var bytes = await Wire("order");
        var kept = first == null ? bytes : await SentOnBy(first, bytes);
        At(Bob);
        var fromEve = await SentOnBy(Eve, await Wire("order"));
        var eve = await PublicKey(Eve);
        const string asked = "variable.get(Name=%message%); on.cache(Duration=\"60s\"); variable.set(Name=%out%, Value=%!data%)";

        await Arrives(kept, Anna, "message");
        await Step(asked);
        await Arrives(fromEve, Anna, "message");
        await Step(asked);

        await Assert.That(await Sender("out")).IsEqualTo(eve);
    }

    // %order% signed by writer, as Eve sends it on
    private async Task<byte[]> SignedByAndSentOnByEve(string writer)
    {
        At(writer);
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%)");
        return await SentOnBy(Eve, await Wire("order"));
    }

    // the same paper and the same sender, signed by another: what was kept for the first is not its answer
    [Test]
    public async Task TheCache_NeverAnswersOneWritersPaper_WithWhatWasKeptForAnothers()
    {
        var bobs = await SignedByAndSentOnByEve(Bob);
        var carols = await SignedByAndSentOnByEve(Carol);
        var carol = await PublicKey(Carol);
        const string asked = "variable.get(Name=%message%); on.cache(Duration=\"60s\"); variable.set(Name=%out%, Value=%!data%)";

        await Arrives(bobs, Anna, "message");
        await Step(asked);
        await Arrives(carols, Anna, "message");
        await Step(asked);

        await Assert.That(await Read("out!signature.identity")).IsEqualTo(carol);
    }

    // ---- one kept alone ----

    // %kept%: the last of so many, taken out of the list with all that lies under it
    private async Task KeptAloneOf(int many)
    {
        await Deep(1);
        await SignedBy(many);
        await Done("variable.set(Name=%kept%, Value=%order!signature.list.last%)");
    }

    // a signature as a value holds as many as fit in the json's 64 levels: what couldn't be read is never saved
    [Test]
    public async Task OneKeptAloneTooDeepForTheJson_IsRefusedAtTheSave()
    {
        await KeptAloneOf(100);

        var saved = await Run("file.save(Path=\"kept.plang\", Value=%kept%)");

        await Assert.That(saved.Error?.Key).IsEqualTo("ValueTooDeep").Because(saved.Error?.Message ?? "it was saved");
        await Assert.That(System.IO.File.Exists(File("kept.plang"))).IsFalse();
    }

    [Test]
    public async Task OneKeptAloneThatFits_IsSavedAndReadBack()
    {
        await KeptAloneOf(8);
        var last = await Read("order!signature.list.last.identity");

        await Save("kept", "kept.plang");
        await Load("kept.plang", "back");

        await Assert.That(await Read("back.identity")).IsEqualTo(last);
    }
}
