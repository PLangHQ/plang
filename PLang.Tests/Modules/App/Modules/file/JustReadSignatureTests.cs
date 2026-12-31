using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;

namespace PLang.Tests.App.Modules.file;

/// <summary>Who signed what was just read (<c>%config!signature%</c>): the reference answers from the content it has
/// decoded. Asking binds nothing, a changed value names nobody, and a value that isn't a reference is never opened for
/// it.</summary>
public class JustReadSignatureTests : schema.SchemaFixture
{
    private static string Read(string path = "order.plang")
        => $"file.read(Path=\"{path}\"); variable.set(Name=%config%, Value=%!data%)";

    // order.plang holds {total: 5}, signed by this app
    private Task Saved(string value = "{\"total\": 5}")
        => Succeeds($"variable.set(Name=%order%, Value={value})", "file.save(Path=\"order.plang\", Value=%order%)");

    private async Task<global::app.data.@this> Asked(string path)
        => await new global::app.type.item.variable.@this(path, App.type.list).Start(Ctx);

    private async Task IsMine(string variable)
    {
        var signature = await Asked($"{variable}!signature");
        await Assert.That(signature.Success).IsTrue().Because(Why(signature));
        await Assert.That(await Text($"{variable}!signature.identity.publickey"))
            .IsEqualTo(await Text("MyIdentity.publickey")).And.IsNotNull();
    }

    private async Task NamesNobody(string variable)
    {
        var signature = await Asked($"{variable}!signature");
        await Assert.That(signature.Success).IsTrue().Because(Why(signature));
        await Assert.That((await signature.Value())?.IsNull ?? true).IsTrue();
    }

    // ── 4: asked, used, verified ──

    [Test]
    public async Task AskedThenUsedThenVerified_AllSucceed_AndTheNonceIsCountedOnce()
    {
        await Saved();
        await Succeeds(Read());

        await IsMine("config");
        await IsMine("config");
        await Assert.That(await Text("config.total")).IsEqualTo("5");
        await IsMine("config");
        await Succeeds("signing.verify(Data=%config%)");

        // it was counted: the same file read again is a replay
        await Assert.That((await Run(Read())).Error?.Key).IsEqualTo("NonceReplay");
    }

    // ── 5: asking binds nothing ──

    [Test]
    public async Task Asking_LeavesTheTypeAndTheVariableAsTheyWere()
    {
        await Saved();
        await Succeeds(Read());
        var before = await Type("config");
        var value = (await Ctx.Variable.Get("config")).Peek();

        await Asked("config!signature");

        await Assert.That(await Type("config")).IsEqualTo(before);
        var config = await Ctx.Variable.Get("config");
        await Assert.That(ReferenceEquals(config.Peek(), value)).IsTrue();
        await Assert.That(config.Signature).IsNull();
    }

    // the variable's signature is the answer when it has one; the file's is asked for only when it has none
    [Test]
    public async Task ASignatureTheVariableHolds_AnswersBeforeTheFiles()
    {
        await Saved();
        await Succeeds("file.save(Path=\"other.plang\", Value=%order%)", "file.read(Path=\"other.plang\"); variable.set(Name=%other%, Value=%!data%)", Read());
        var signature = (global::app.type.item.signature.@this)(await (await Asked("other!signature")).Value())!;
        (await Ctx.Variable.Get("config")).Signature = new global::app.type.item.signature.list.@this(signature);

        await Assert.That(ReferenceEquals(await (await Asked("config!signature")).Value(), signature)).IsTrue();
    }

    // ── 3, the edges: a changed value ──

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AChangedValue_NamesNobody_AskedBeforeOrNot(bool asked)
    {
        await Saved();
        await Succeeds(Read());
        if (asked) await IsMine("config");

        await Succeeds("variable.set(Name=%config.total%, Value=9)");

        await NamesNobody("config");
        await Assert.That(await Text("config.total")).IsEqualTo("9");
    }

    [Test]
    public async Task ATextAPropertyWasAddedTo_NamesNobody()
    {
        await Saved("\"made-up words\"");
        await Succeeds(Read());

        await Succeeds("variable.set(Name=%config.lang%, Value=\"is\")");

        await NamesNobody("config");
    }

    // ── 6: an address ──

    // what the server holds at an address of its own, signed by this app; a test puts it there
    private async Task<(string Url, byte[] Signed)> Served()
    {
        await Rooted();
        var url = _server.NewResourceUrl() + ".plang";
        await App.Give(global::app.type.item.path.@this.Resolve(url, Ctx), global::app.type.item.path.verb.read);
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });
        using var bytes = new System.IO.MemoryStream();
        await (await App.type.list.Plang.Encode(bytes, await Ctx.Variable.Get("order"), Ctx, global::app.View.Out)).IsSuccess();
        await Succeeds(Read(url));
        await Assert.That(_server.Requests.Count).IsEqualTo(0);
        return (url, bytes.ToArray());
    }

    private async Task Puts(string url, byte[] body)
    {
        using var client = new System.Net.Http.HttpClient();
        (await client.PutAsync(url, new System.Net.Http.ByteArrayContent(body))).EnsureSuccessStatusCode();
    }

    private int Fetched => _server.Requests.Count(request => request.Method == "GET");

    private readonly HttpTestServer _server = new();

    [After(Test)]
    public void Closed() => _server.Dispose();

    [Test]
    public async Task AnAddress_IsFetchedOnce_ByTheAsk()
    {
        var (url, signed) = await Served();
        await Puts(url, signed);

        await IsMine("config");
        await (await Ctx.Variable.Get("config")).Value();
        await Assert.That(await Text("config.total")).IsEqualTo("5");
        await IsMine("config");

        await Assert.That(Fetched).IsEqualTo(1);
    }

    [Test]
    public async Task AFailedFetch_IsTheAsksError_AndTheNextAskSucceeds()
    {
        var (url, signed) = await Served();

        var asked = await Asked("config!signature.identity");
        await Assert.That(asked.Error?.Key).IsEqualTo("NotFound").Because(Why(asked));
        await Assert.That(asked.Error!.Message).Contains("404");
        await Assert.That((await Ctx.Variable.Get("config")).Success).IsTrue();

        await Puts(url, signed);
        await IsMine("config");
    }

    // what doesn't hold names nobody and isn't empty: the ask says why, each time
    [Test]
    public async Task AnAddressWhoseContentWasChanged_AnswersThatItDoesntHold()
    {
        var (url, signed) = await Served();
        var text = System.Text.Encoding.UTF8.GetString(signed);
        var changed = text.Replace("\"value\":5", "\"value\":6");
        await Assert.That(changed).IsNotEqualTo(text);
        await Puts(url, System.Text.Encoding.UTF8.GetBytes(changed));

        await Assert.That((await Asked("config!signature.identity")).Error?.Key).IsEqualTo("DataHashMismatch");
        await Assert.That((await Asked("config!signature")).Error?.Key).IsEqualTo("DataHashMismatch");
    }

    // ── a property that says who signed: the sender's words, never the answer ──

    private const string Anna = "made-up-key-of-annas";

    // {total: 5} with a property `signature` naming Anna written into its record, and signed by this app, as a sender
    // would
    private async Task<byte[]> Claiming()
    {
        var order = Ctx.Ok(new Dictionary<string, object?> { ["total"] = 5L }).Copy("order");
        using var bytes = new System.IO.MemoryStream();
        await (await App.type.list.Plang.Encode(bytes, order, Ctx, global::app.View.Out)).IsSuccess();
        var message = System.Text.Json.Nodes.JsonNode.Parse(bytes.ToArray())!;
        var record = message["value"]!;
        record["properties"] = new System.Text.Json.Nodes.JsonObject
        {
            ["signature"] = new System.Text.Json.Nodes.JsonObject { ["identity"] = Anna },
            ["note"] = "put-in",
        };
        return await Ctx.Signing(record.ToJsonString());
    }

    private Task Written(byte[] bytes) => System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(Dir, "order.plang"), bytes);

    [Test]
    public async Task AFileWithAPropertyNamingAnother_NamesItsSigner()
    {
        await Written(await Claiming());
        await Succeeds(Read());

        await IsMine("config");
        await Assert.That(await Text("config.total")).IsEqualTo("5");
        await IsMine("config");
        await Assert.That(await Text("config!Signature.identity.publickey")).IsEqualTo(await Text("MyIdentity.publickey"));
        // what was put in is skipped: it is under no signature, so it is nobody's
        await Assert.That(await Text("config!note")).IsNull();
    }

    [Test]
    public async Task AMessageWithAPropertyNamingAnother_NamesItsSigner()
    {
        var arrived = await App.type.list.Plang.Decode(await Claiming(), Ctx, global::app.View.Out, "config");
        await arrived.IsSuccess();
        await Assert.That(arrived.Properties.ContainsKey("signature")).IsFalse();
        await Ctx.Variable.Set("config", arrived);

        await IsMine("config");
    }

    // a .plang file nobody signed, written by hand, is refused by its read: no program gets one
    [Test]
    public async Task AnUnsignedFileWithAPropertyNamingAnother_IsNotRead()
    {
        using var signed = System.Text.Json.JsonDocument.Parse(await Claiming());
        await Written(System.Text.Encoding.UTF8.GetBytes(signed.RootElement.GetProperty("value").GetRawText()));

        await Assert.That((await Run(Read())).Error?.Key).IsEqualTo("UnsignedPlang");
    }

    [Test]
    public async Task AnUnsignedValueWithAPropertyNamingAnother_NamesNobody()
    {
        var order = Ctx.Ok("made-up words").Copy("config");
        order.Properties["signature"] = new Dictionary<string, object?> { ["identity"] = Anna };
        await Ctx.Variable.Set("config", order);
        await Assert.That((await Ctx.Variable.Get("config")).Properties.ContainsKey("signature")).IsTrue();

        await NamesNobody("config");
    }

    [Test]
    [Arguments("signature")]
    [Arguments("Signature")]
    [Arguments("signature.identity")]
    public async Task WhoSignedAValue_CantBeSet(string name)
    {
        await Saved();
        await Succeeds(Read());

        var refused = await Run($"variable.set(Name=%config!{name}%, Value=\"{Anna}\")");

        await Assert.That(refused.Success).IsFalse();
        await Assert.That((await Ctx.Variable.Get("config")).Properties.ContainsKey(name)).IsFalse();
        await IsMine("config");
    }

    // ── 7: a file whose format carries none ──

    [Test]
    public async Task AJsonFile_AnswersEmpty_AndIsNotRead()
    {
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(Dir, "order.json"), "{\"total\": 5}");
        await Succeeds(Read("order.json"));

        await NamesNobody("config");

        var file = (global::app.type.item.content.@this)(await Ctx.Variable.Get("config")).Peek();
        await Assert.That(file.IsLoaded).IsFalse();
        await Assert.That(await Text("config.total")).IsEqualTo("5");
    }

    // ── 8: a raw text ──

    [Test]
    public async Task ARawTextNamingAVariableNeverSet_AnswersEmpty_AndStaysUsable()
    {
        var types = App.type.list;
        var text = new Data("text", new global::app.type.item.source("hi %nobody%",
            types[new global::app.type.@this("text", template: new global::app.type.item.template.kind.plang.@this()), Ctx],
            new global::app.type.item.variable.parser.@this("hi %nobody%", types).Variable, built: true), context: Ctx);

        var signature = await text.Get("!signature");
        await Assert.That(signature.Success).IsTrue().Because(Why(signature));
        await Assert.That((await signature.Value())?.IsNull ?? true).IsTrue();
        await Assert.That(text.Success).IsTrue();

        await Ctx.Variable.Set("nobody", "you");
        await Assert.That((await text.Value())?.ToString()).IsEqualTo("hi you");
    }

    // ── 9: in a list ──

    [Test]
    public async Task AFileInAList_SaysWhoSignedIt()
    {
        await Saved();
        await Succeeds("variable.set(Name=%files%, Value=[])", $"{Read()}; list.add(ListName=%files%, Value=%config%)");

        await IsMine("files[0]");
    }

    // a row nobody has used holds the reference itself
    [Test]
    public async Task AFileARowHoldsUnused_SaysWhoSignedIt()
    {
        await Saved();
        await Succeeds(Read());
        await Ctx.Variable.Set("files", new List<object?> { await Ctx.Variable.Get("config") });

        await IsMine("files[0]");
    }
}
