using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace PLang.Tests.App.Modules.signing;

/// <summary>
/// What a key signs: the signer's words, each after its length in four bytes, the largest first, as their characters were
/// sent. Another language agrees by doing just that. The files under <c>vectors/</c> are what one writes (made by
/// <c>vectors/make.js</c>, with nothing of plang's code).
/// </summary>
public class SigningBytesTests : System.IAsyncDisposable
{
    private readonly string _dir = System.IO.Directory.CreateTempSubdirectory("plang-signing-bytes-").FullName;
    private readonly global::app.@this _app;

    public SigningBytesTests() => _app = global::PLang.Tests.Root.App(_dir);

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        System.IO.Directory.Delete(_dir, recursive: true);
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    private const string Characters = "þæö 😀 + < > & ' \" \\ \n";
    private const string Contract = "plang request GET http://a.is/?q=1+2&to='b' <þ😀> ` \" \\ \n \u001f \u007f";

    private static byte[] Vector(string name, [CallerFilePath] string here = "")
        => System.IO.File.ReadAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(here)!, "vectors", name + ".plang"));

    private async Task<Data> Read(byte[] message)
        => await _app.type.list.Plang.Decode(message, Ctx, global::app.View.Out);

    // ---- the words, built here as another language would build them ----

    private static byte[] Bound(params byte[][] fields)
    {
        using var bytes = new System.IO.MemoryStream();
        foreach (var field in fields)
        {
            var length = new byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(length, field.Length);
            bytes.Write(length);
            bytes.Write(field);
        }
        return bytes.ToArray();
    }

    private static byte[] Words(JsonElement layer)
    {
        static byte[] Of(string word) => Encoding.UTF8.GetBytes(word);
        string Said(string name) => layer.TryGetProperty(name, out var word) && word.ValueKind == JsonValueKind.String ? word.GetString()! : "";
        var hash = layer.GetProperty("hash");
        var contract = layer.TryGetProperty("contract", out var said)
            ? said.EnumerateArray().Select(each => Of(each.GetString()!)) : [];
        return Bound([Of("plang signature 1"), Of(Said("type")), Of(Said("nonce")), Of(Said("created")), Of(Said("expires")),
            Of(Said("identity")), Of(hash.GetProperty("type").GetString()!), Of(hash.GetProperty("value").GetString()!),
            .. contract]);
    }

    private static bool IsLayer(JsonElement element)
        => element.TryGetProperty("@schema", out var schema) && schema.GetString() == "signature";

    // ---- what another language writes ----

    [Test]
    [Arguments("plain", null)]
    [Arguments("contracted", Contract)]
    [Arguments("over", Contract)]
    public async Task WhatAnotherLanguageSigned_IsRead(string name, string? contract)
    {
        var read = await Read(Vector(name));

        await Assert.That(read.Success).IsTrue().Because($"{read.Error?.Key}: {read.Error?.Message}");
        await Assert.That((await read.Value())!.ToString()).IsEqualTo(Characters);
        var first = read.Signature!.First;
        await Assert.That(first.Identity.PublicKey).IsEqualTo("iojj3XQJ8ZX9UtstPLpdcspnCb8dlBIb83SIAbQPb1w");
        if (contract != null) await Assert.That(first.Contract!.ToString()).Contains(contract);
    }

    [Test]
    public async Task WhatAnotherLanguageSigned_WithAByteChanged_IsRefused()
    {
        var changed = Encoding.UTF8.GetString(Vector("plain")).Replace("þæö", "þæo");

        var read = await Read(Encoding.UTF8.GetBytes(changed));

        await Assert.That(read.Success).IsFalse();
    }

    // signed before the words: over json of the same fields
    [Test]
    public async Task ASignatureOverJson_IsRefused()
    {
        var read = await Read(Vector("signed-over-json"));

        await Assert.That(read.Error?.Key).IsEqualTo("SignatureInvalid").Because(read.Error?.Message ?? "it was read");
    }

    // ---- what plang signs ----

    // every layer of a message: what a step signed, and the one over it that the send adds
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheKeySigns_TheSignersWords_EachAfterItsLength(bool hasEnd)
    {
        var sign = new global::app.module.signing.sign(Ctx)
        {
            Data = new Data("", Characters, context: Ctx),
            Contract = new global::app.data.@this<global::app.type.item.list.@this>("",
                global::PLang.Tests.Shared.Make.List(new List<string> { Contract, "second" }, Ctx), context: Ctx),
            Expires = hasEnd ? Ctx.Ok<global::app.type.item.duration.@this>((global::app.type.item.duration.@this)TimeSpan.FromHours(1)) : null,
        };
        var signed = await new global::app.goal.step.action.composed.@this(sign, Ctx).Start(Ctx);
        await signed.IsSuccess();
        using var bytes = new System.IO.MemoryStream();
        await (await _app.type.list.Plang.Encode(bytes, signed, Ctx, global::app.View.Out)).IsSuccess();
        using var message = JsonDocument.Parse(bytes.ToArray());

        var layers = 0;
        for (var layer = message.RootElement; IsLayer(layer); layer = layer.GetProperty("value"), layers++)
        {
            var holds = new global::app.module.signing.code.Ed25519().Verify(
                new(Words(layer), _app.type.list[typeof(global::app.type.item.binary.@this)]),
                new(layer.GetProperty("signature").GetBytesFromBase64(), _app.type.list[typeof(global::app.type.item.binary.@this)]),
                Ctx.Text(layer.GetProperty("identity").GetString()!));
            await Assert.That(holds).IsTrue().Because($"layer {layers} isn't signed over its words: {layer.GetRawText()}");
        }
        await Assert.That(layers).IsEqualTo(2);
    }

    // what one over another signature is bound to: the words the one under signed, and its signature
    [Test]
    public async Task ASignatureOverASignature_IsOverTheWordsAndTheSignatureUnderIt()
    {
        var signed = await new global::app.goal.step.action.composed.@this(
            new global::app.module.signing.sign(Ctx) { Data = new Data("", "hello", context: Ctx) }, Ctx).Start(Ctx);
        await signed.IsSuccess();
        using var bytes = new System.IO.MemoryStream();
        await (await _app.type.list.Plang.Encode(bytes, signed, Ctx, global::app.View.Out)).IsSuccess();
        using var message = JsonDocument.Parse(bytes.ToArray());
        var over = message.RootElement;
        var under = over.GetProperty("value");
        await Assert.That(IsLayer(under)).IsTrue();

        var kind = (global::app.module.crypto.type.hash.kind.@this)_app.type.list[typeof(global::app.module.crypto.type.hash.@this)]
            .kind[over.GetProperty("hash").GetProperty("type").GetString()!];
        var expected = global::app.module.crypto.type.hash.@this.Of(Bound(
            Encoding.UTF8.GetBytes("plang signature over signature 1"), Words(under),
            under.GetProperty("signature").GetBytesFromBase64()), kind);

        await Assert.That(over.GetProperty("hash").GetProperty("value").GetString()).IsEqualTo(expected.ToBase64());
    }

    // two ways of cutting the same letters into fields are never the same words
    [Test]
    [Arguments("[\"ab\",\"c\"]", "[\"a\",\"bc\"]")]
    [Arguments("[\"abc\"]", "[\"ab\",\"c\"]")]
    [Arguments("[\"ab\"]", "[\"ab\",\"\"]")]
    public async Task AContractCutAnotherWay_IsNotWhatWasSigned(string signedAs, string changedTo)
    {
        var contract = JsonSerializer.Deserialize<List<string>>(signedAs)!;
        var signed = await new global::app.goal.step.action.composed.@this(new global::app.module.signing.sign(Ctx)
        {
            Data = new Data("", "hello", context: Ctx),
            Contract = new global::app.data.@this<global::app.type.item.list.@this>("",
                global::PLang.Tests.Shared.Make.List(contract, Ctx), context: Ctx),
        }, Ctx).Start(Ctx);
        await signed.IsSuccess();
        // the step's layer alone, with none over it that would be broken first
        var message = Encoding.UTF8.GetString(await global::PLang.Tests.Shared.SignatureExtensions.AsSigned(signed));
        await Assert.That(message).Contains($"\"contract\":{signedAs}");

        var read = await Read(Encoding.UTF8.GetBytes(message.Replace($"\"contract\":{signedAs}", $"\"contract\":{changedTo}")));

        await Assert.That(read.Error?.Key).IsEqualTo("SignatureInvalid").Because(read.Error?.Message ?? "it was read");
    }
}
