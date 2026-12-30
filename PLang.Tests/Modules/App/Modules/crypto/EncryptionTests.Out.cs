using System.Text.Json;
using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// Who wrote and who sent stay apart wherever a value goes (decision 55): through a plang-format channel, to a program
/// speaking plang's format, out of the cache, and kept as a value.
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

        await Assert.That(await Read("out!signature.identity")).IsEqualTo(eve);
    }

    // ---- kept as a value ----

    // the layer on top of this one, around it again and again until more lie over each other than may
    private static JsonNode Stacked(JsonNode layer)
    {
        var options = new JsonDocumentOptions { MaxDepth = 4096 };
        var header = (JsonObject)JsonNode.Parse(layer.ToJsonString(), documentOptions: options)!;
        header.Remove("value");
        var open = header.ToJsonString()[..^1] + ",\"value\":";
        var text = new System.Text.StringBuilder();
        for (var each = 0; each < Limit; each++) text.Append(open);
        text.Append(layer.ToJsonString()).Append('}', Limit);
        return JsonNode.Parse(text.ToString(), documentOptions: options)!;
    }

    [Test]
    public async Task OneMoreThanTheLimit_KeptAsAValue_IsRefusedByItsOwnError()
    {
        await Done(Paper);
        await Into("order", "signing.sign(Data=%order%)");
        await Done("variable.set(Name=%box%, Value={\"kept\": %order!signature%})");
        var message = JsonNode.Parse(await Wire("box"))!;
        var data = message["@schema"]?.GetValue<string>() == "signature" ? message["value"]! : message;
        var box = data["value"]!.AsObject();
        var kept = box["kept"]!.AsObject();
        await Assert.That(kept["value"]?["@schema"]?.GetValue<string>()).IsEqualTo("signature").Because(box.ToJsonString());
        kept["value"] = Stacked(kept["value"]!);

        At(Carol);
        var bytes = System.Text.Encoding.UTF8.GetBytes(data.ToJsonString(new JsonSerializerOptions { MaxDepth = 4096 }));
        var read = await _app.type.list.Plang.Decode(bytes, Ctx, global::app.View.Out, origin: null);

        await Assert.That(read.Error?.Key).IsEqualTo("SignatureTooDeep").Because(read.Error?.Message ?? "it was read");
    }
}
