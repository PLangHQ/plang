using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.signing;

/// <summary>
/// A plang file proves itself at its read: `read file 'x.plang'` reads the bytes and checks the signature there, failing
/// the read step on a refusal, while the value stays unparsed until it is used, and is decoded once. Any other format's
/// read lands its reference unread. On a fixed clock (NowUtc).
/// </summary>
public class PlangFileReadTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;
    private static readonly DateTimeOffset Now = new(2026, 10, 23, 12, 0, 0, TimeSpan.Zero);

    [Before(Test)]
    public async Task Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_fileread_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir);
        _app.TestIdentity();
        await Ctx.Variable.Set("NowUtc", new global::app.type.item.datetime.@this(Now, _app.type.list[typeof(global::app.type.item.datetime.@this)]));
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _app.DisposeAsync();
        if (System.IO.Directory.Exists(_tempDir)) System.IO.Directory.Delete(_tempDir, true);
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;
    private global::app.type.kind.@this Plang => _app.type.list.Mime("application/plang");

    // a signed order, as plang writes it to be sent: its bytes
    private async Task<byte[]> Signed()
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });
        var signed = await global::PLang.Tests.Shared.Make.Action(Ctx, "signing", "sign", ("Data", "%order%")).Start(Ctx);
        await signed.IsSuccess();
        using var wire = new System.IO.MemoryStream();
        await (await Plang.Encode(wire, signed, Ctx, global::app.View.Out)).IsSuccess();
        return wire.ToArray();
    }

    // the bytes with the signed value changed after signing
    private async Task<byte[]> Tampered()
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(await Signed())!;
        node["value"]!["value"]!["total"] = 500;
        return System.Text.Encoding.UTF8.GetBytes(node.ToJsonString());
    }

    // `read file '<name>'`: the path's read, as the file action asks it
    private async Task<Data> Read(string name, byte[] bytes)
    {
        await System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(_tempDir, name), bytes);
        return await Read(name);
    }

    private async Task<Data> Read(string name)
        => await global::app.type.item.path.@this.Resolve("/" + name, Ctx).Read(Ctx);

    private static global::app.type.item.content.@this Content(Data read) => (global::app.type.item.content.@this)read.Peek();

    // the read checked the signature, and the value it decoded is still unparsed; the first use opens it, from the one
    // decode the read made
    [Test]
    public async Task ASignedPlangFile_ReadsWithItsValueUnparsed_AndItsFirstUseOpensTheOneDecode()
    {
        var read = await Read("order.plang", await Signed());

        await read.IsSuccess();
        var content = Content(read);
        var decoded = await content.Decoded(Ctx);
        await Assert.That(decoded.Peek() is global::app.type.item.source).IsTrue();

        var value = await read.Value();

        await read.IsSuccess();
        await Assert.That(value.ToString()).Contains("5");
        await Assert.That(ReferenceEquals(await content.Decoded(Ctx), decoded)).IsTrue();
    }

    // a value changed after signing fails the read step itself
    [Test]
    public async Task ATamperedPlangFile_FailsAtTheRead()
    {
        var read = await Read("order.plang", await Tampered());

        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    // the same signed file read twice: its nonce is counted at the first read, so the second read is a replay
    [Test]
    public async Task TheSameSignedFile_ReadTwice_IsReplayAtTheSecondRead()
    {
        await (await Read("order.plang", await Signed())).IsSuccess();

        var again = await Read("order.plang");

        await again.IsFailure();
        await Assert.That(again.Error!.Key).IsEqualTo("NonceReplay");
    }

    // two first uses of one signed reference at once share its one decode: both pass, neither presents the nonce again
    [Test]
    public async Task TwoFirstUsesAtOnce_OfOneSignedReference_ShareItsOneDecode()
    {
        await System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(_tempDir, "order.plang"), await Signed());
        var reference = new global::app.type.item.file.@this(global::app.type.item.path.@this.Resolve("/order.plang", Ctx), Ctx);

        var both = await Task.WhenAll(
            Task.Run(async () => await reference.Decoded(Ctx)),
            Task.Run(async () => await reference.Decoded(Ctx)));

        await both[0].IsSuccess();
        await both[1].IsSuccess();
        await Assert.That(ReferenceEquals(both[0], both[1])).IsTrue();
    }

    // any other format lets the reference stand: nothing is read off the disk at the read
    [Test]
    [Arguments("order.json", "{\"total\": 5}")]
    [Arguments("order.csv", "total\n5\n")]
    public async Task AnotherFormatsRead_LeavesItsContentUnread(string name, string text)
    {
        var read = await Read(name, System.Text.Encoding.UTF8.GetBytes(text));

        await read.IsSuccess();
        await Assert.That(Content(read).IsLoaded).IsFalse();
    }
}
