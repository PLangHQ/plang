using System.Text.Json;

namespace PLang.Tests.App.Serialization;

// The @schema layer model — a signed value is a `signature` LAYER wrapping the
// inner `data`, not a Data with a sidecar `signature` property. This pins the
// confirmed flat wire shape that signature.@this.Write renders through the
// IWriter object surface. Format confirmation (Ingi, 2026-06-15).

public class SchemaLayerFormatTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Parent.App("/tmp/SchemaLayer-" + System.Guid.NewGuid().ToString("N")[..6]).Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    // Render a value through the json IWriter exactly as the wire writer's
    // value-slot dispatch does (case item.@this v: v.Write(this)).
    private async Task<string> Render(global::app.type.item.@this value)
    {
        using var ms = new MemoryStream();
        using (var jw = new System.Text.Json.Utf8JsonWriter(ms))
        {
            var writer = new global::app.type.item.wire.kind.plang.Writer(jw, global::app.View.Out, app.actor.list.System.Context);
            await value.Output(writer);
        }
        return System.Text.Encoding.UTF8.GetString(ms.ToArray());
    }

    [Test] public async Task SignatureLayer_RendersFlat_SchemaSignature_WrappingInnerData()
    {
        var inner = new global::app.data.@this("user", "Ingi", app.actor.list.User.Context.App.type.list["text"], context: app.actor.list.User.Context);
        var sig = new global::app.type.item.signature.@this(
            type: app.type.list[new global::app.type.@this("signature", "ed25519"), app.actor.list.User.Context],
            value: inner,
            algorithm: app.actor.list.User.Context.Text("ed25519"),
            nonce: app.actor.list.User.Context.Text("9f"),
            created: new global::app.type.item.datetime.@this(new System.DateTimeOffset(2026, 6, 15, 10, 0, 0, System.TimeSpan.Zero), app.type.list[typeof(global::app.type.item.datetime.@this)]),
            identity: global::app.module.identity.Identity.Create("alice", app.type.list[typeof(global::app.module.identity.Identity)])!,
            hash: new global::app.module.crypto.type.hash.@this(System.Convert.FromBase64String("ZGlnZXN0"), (global::app.module.crypto.type.hash.kind.keccak256.@this)app.type.list[typeof(global::app.module.crypto.type.hash.@this)].kind["keccak256"]!),
            signature: new global::app.type.item.binary.@this(System.Convert.FromBase64String("c2ln"), app.type.list[typeof(global::app.type.item.binary.@this)]));

        var json = await Render(sig);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // The outer object IS the signature layer — flat fields, @schema:signature.
        await Assert.That(root.GetProperty("@schema").GetString()).IsEqualTo("signature");
        // `type` carries the algorithm — uniform with archive's {@schema:archive, type:gzip}.
        await Assert.That(root.GetProperty("type").GetString()).IsEqualTo("ed25519");
        await Assert.That(root.GetProperty("identity").GetString()).IsEqualTo("alice");
        await Assert.That(root.GetProperty("signature").GetString()).IsEqualTo("c2ln");
        // hash is a flat sub-object {type, value}.
        await Assert.That(root.GetProperty("hash").GetProperty("type").GetString()).IsEqualTo("keccak256");
        await Assert.That(root.GetProperty("hash").GetProperty("value").GetString()).IsEqualTo("ZGlnZXN0");

        // value holds the inner schema — itself a @schema:data record.
        var value = root.GetProperty("value");
        await Assert.That(value.GetProperty("@schema").GetString()).IsEqualTo("data");
        await Assert.That(value.GetProperty("value").GetString()).IsEqualTo("Ingi");
    }

    // (The signature LAYER reconstruction is now the @schema:signature reader, which streams
    // the layer + verifies + peels — no FromWire no-verify rebuild to inspect field-by-field.
    // The streamed reconstruction is covered end-to-end by the round-trip + verify tests, e.g.
    // WireConverterSigningTests / Cut2_SignThenCompressTests / Cut1_NavigatedConfigJson: a
    // mis-streamed field fails verify there.)

    [Test] public async Task SignatureLayer_OmitsExpiresAndContracts_WhenAbsent()
    {
        var inner = new global::app.data.@this("x", "y", app.actor.list.User.Context.App.type.list["text"], context: app.actor.list.User.Context);
        var sig = new global::app.type.item.signature.@this(
            type: app.type.list[new global::app.type.@this("signature", "ed25519"), app.actor.list.User.Context],
            value: inner,
            algorithm: app.actor.list.User.Context.Text("ed25519"),
            nonce: app.actor.list.User.Context.Text("n"),
            created: new global::app.type.item.datetime.@this(System.DateTimeOffset.UnixEpoch, app.type.list[typeof(global::app.type.item.datetime.@this)]),
            identity: global::app.module.identity.Identity.Create("id", app.type.list[typeof(global::app.module.identity.Identity)])!,
            hash: new global::app.module.crypto.type.hash.@this(new byte[] { 0x68 }, (global::app.module.crypto.type.hash.kind.keccak256.@this)app.type.list[typeof(global::app.module.crypto.type.hash.@this)].kind["keccak256"]!),
            signature: new global::app.type.item.binary.@this(new byte[] { 0x01 }, app.type.list[typeof(global::app.type.item.binary.@this)]));

        using var doc = JsonDocument.Parse(await Render(sig));
        await Assert.That(doc.RootElement.TryGetProperty("expires", out _)).IsFalse();
        await Assert.That(doc.RootElement.TryGetProperty("contracts", out _)).IsFalse();
    }
}
