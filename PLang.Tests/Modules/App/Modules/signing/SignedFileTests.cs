using PLang.Tests.App.Types.PathTests.Http;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.signing;

/// <summary>
/// How long a signature is good when its signer named no end is asked of where it was read from: a file is kept, so it is
/// good for good; anything else (a url's content, a line, an archive that came in a message) is a message, good for the
/// signing setting's expiry. The signer's own end, the hash and the nonce hold for both.
/// </summary>
public class SignedFileTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_signedfile_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir);
        _app.TestIdentity();
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _app.DisposeAsync();
        if (System.IO.Directory.Exists(_tempDir)) System.IO.Directory.Delete(_tempDir, true);
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;
    private global::app.type.kind.@this Plang => _app.type.list.Mime("application/plang");

    // past a message's window
    private static readonly TimeSpan Old = TimeSpan.FromMinutes(6);

    // an order signed that long ago, as plang writes it, with the end its signer named, if any
    private async Task<byte[]> Order(TimeSpan ago, string? expires = null)
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });
        var signed = await (await Ctx.Action(expires == null ? "signing.sign(Data=%order%)" : $"signing.sign(Data=%order%, Expires=\"{expires}\")")).Start(Ctx);
        await signed.IsSuccess();
        return await signed.Earlier(ago).AsSigned();
    }

    private async Task<byte[]> Written(Data data)
    {
        using var wire = new System.IO.MemoryStream();
        await (await Plang.Encode(wire, data, Ctx, global::app.View.Out)).IsSuccess();
        return wire.ToArray();
    }

    private async Task Keep(string name, byte[] bytes)
        => await System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(_tempDir, name), bytes);

    private async Task<Data> Run(string line) => await (await Ctx.Action(line)).Start(Ctx);

    // `read file 'order.plang'`, with `ignore nonce` or without
    private Task<Data> Read(bool ignore = false)
        => Run(ignore ? "file.read(Path=\"/order.plang\", Signature={nonce: \"ignore\"})" : "file.read(Path=\"/order.plang\")");

    private static async Task Refuses(Data read, string key)
    {
        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo(key);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AFile_SignedPastAMessagesWindow_Reads(bool ignore)
    {
        await Keep("order.plang", await Order(Old));

        var read = await Read(ignore);

        await read.IsSuccess();
        await Assert.That(await (await read.Value())!.Letters(Ctx)).Contains("5");
    }

    // its nonce is remembered with no end to remember it by
    [Test]
    public async Task AnOldFile_ReadTwice_IsAReplay_UnlessTheStepIgnoresTheNonce()
    {
        await Keep("order.plang", await Order(Old));
        await (await Read()).IsSuccess();

        await Refuses(await Read(), "NonceReplay");
        await (await Read(ignore: true)).IsSuccess();
    }

    [Test]
    public async Task AnOldFile_Changed_IsRefused()
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(await Order(Old))!;
        node["value"]!["value"]!["total"] = 500;
        await Keep("order.plang", System.Text.Encoding.UTF8.GetBytes(node.ToJsonString()));

        await Refuses(await Read(), "DataHashMismatch");
    }

    [Test]
    public async Task AFile_PastItsSignersEnd_IsRefused()
    {
        await Keep("order.plang", await Order(Old, expires: "PT5M"));

        await Refuses(await Read(), "Expired");
    }

    // as plang writes a file, the signer's own lies under the app's send: its end is asked there too
    [Test]
    public async Task AFile_PastTheEndOfASignatureUnderTheSends_IsRefused()
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });
        var signed = await Run("signing.sign(Data=%order%, Expires=\"PT5M\")");
        await signed.IsSuccess();
        var file = await Written(signed.Earlier(Old));
        await Assert.That(global::PLang.Tests.Shared.WireLayers.Signatures(file)).IsEqualTo(2);
        await Keep("order.plang", file);

        await Refuses(await Read(), "Expired");
    }

    // `verify` asks the end again, after the read, and hears the same
    [Test]
    public async Task AnOldFilesValue_Verifies()
    {
        await Keep("order.plang", await Order(Old));
        var read = await Read();
        await read.Value();
        await Ctx.Variable.Set("kept", read);

        await (await Run("signing.verify(Data=%kept%)")).IsSuccess();
    }

    // `read file 'order.plang', write to %kept%`, then `verify %kept%`: nothing has opened it in between
    [Test]
    public async Task AFilesValue_Verifies_RightAfterTheRead_AndAgain()
    {
        await Keep("order.plang", await Order(TimeSpan.Zero));
        await Ctx.Variable.Set("kept", await Read());

        await (await Run("signing.verify(Data=%kept%)")).IsSuccess();
        await (await Run("signing.verify(Data=%kept%)")).IsSuccess();
    }

    // what can't be read says why, whoever asks first
    [Test]
    public async Task AFileThatCantBeRead_AnswersItsOwnError()
    {
        await Keep("broken.json", System.Text.Encoding.UTF8.GetBytes("{\"total\": "));
        await Ctx.Variable.Set("kept", await Run("file.read(Path=\"/broken.json\")"));

        await Refuses(await Run("signing.verify(Data=%kept%)"), "MaterializeFailed");
        await Refuses(await Run("signing.verify(Data=%kept%)"), "MaterializeFailed");
    }

    // `read file 'order.plang'` as a task runs it: in a context of its own, which ends with it
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private async Task<WeakReference> ReadInATask()
    {
        using var task = Ctx.Child(Ctx.Actor, CancellationToken.None);
        var read = await (await task.Action("file.read(Path=\"/order.plang\")")).Start(task);
        await read.IsSuccess();
        return new WeakReference(task);
    }

    // a nonce with no end is remembered as long as the app runs, and holds nothing of the one who read the file
    [Test]
    public async Task ANonceWithNoEnd_LetsItsReaderGo()
    {
        await Keep("order.plang", await Order(Old));

        var task = await ReadInATask();
        // the read's continuations ran on pool threads, which let go of what they ran in a moment: a collection is tried
        // for a while; a real hold keeps it alive throughout
        for (var i = 0; i < 40 && task.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(50);
        }

        await Assert.That(task.IsAlive).IsFalse();
        await Refuses(await Read(), "NonceReplay");
    }

    // the same bytes with no location are a message
    [Test]
    public async Task TheSameBytes_AsAMessage_AreExpired()
        => await Refuses(await Plang.Decode(await Order(Old), Ctx, global::app.View.Out), "Expired");

    // a message is always good for a time: with no end named and a saved signing setting that holds no expiry, it is
    // refused, never taken as good for good
    [Test]
    public async Task AMessage_WithNoEndAndNoWindow_IsRefused()
    {
        var setting = (global::app.module.signing.setting.@this)(await Ctx.Setting.Get<global::app.module.signing.setting.@this>()).Copy();
        setting.Expiry = null!;
        await (await Ctx.Setting.Save(setting)).IsSuccess();

        await Refuses(await Plang.Decode(await Order(TimeSpan.Zero), Ctx, global::app.View.Out), "LiveSignatureNeedsWindow");
    }

    [Test]
    public async Task TheSameBytes_FromAUrl_AreExpired()
    {
        using var server = new HttpTestServer();
        var address = server.MapStoredBody(await Order(Old), "application/plang");
        await _app.Give(Ctx.Url(address));

        var read = await Run($"file.read(Path=\"{address}\")");
        if (read.Success) await read.Value();

        await Refuses(read, "Expired");
    }

    // what was read from a file and sent on goes out under a signature of now, the app's: it is a message of now, sent
    // by the app, however old what it holds
    [Test]
    public async Task AnOldFilesValue_SentOn_Arrives_SentByTheApp()
    {
        await Keep("order.plang", await Order(Old));
        var read = await Read(ignore: true);
        await read.Value();
        await read.IsSuccess();
        await Assert.That(read.Signature).IsNotNull();

        var arrived = await Plang.Decode(await Written(read), Ctx, global::app.View.Out);
        await arrived.Value();
        await arrived.IsSuccess();

        await Ctx.Variable.Set("got", arrived);
        await (await Run("variable.set(Name=%who%, Value=%got!sender.identity%)")).IsSuccess();
        var me = (global::app.module.identity.Identity)(await (await _app.actor.list.System.Identity(Ctx)).Value())!;
        await Assert.That((await (await Ctx.Variable.Get("who")).Value())?.ToString()).IsEqualTo(me.PublicKey.ToString());
    }

    // the value an archive holds has no location of its own
    [Test]
    public async Task AnArchivedValue_SignedPastItsWindow_IsExpired()
    {
        var held = new global::app.module.archive.type.archive.held.@this(_app.type.list[typeof(global::app.module.archive.type.archive.held.@this)], "data");
        var archive = new global::app.module.archive.type.archive.@this(await Zipped(await Order(Old)), held, _app.type.list["archive"].Kinded("gzip"));

        await Refuses(await Unpack(archive), "Expired");
    }

    private static async Task<byte[]> Zipped(byte[] bytes)
    {
        using var packed = new System.IO.MemoryStream();
        await using (var gzip = new System.IO.Compression.GZipStream(packed, System.IO.Compression.CompressionLevel.Fastest)) await gzip.WriteAsync(bytes);
        return packed.ToArray();
    }

    private async Task<Data> Unpack(object archive)
    {
        await Ctx.Variable.Set("archived", archive);
        return await Run("archive.unpack(Value=%archived%)");
    }
}
