using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.signing;

/// <summary>What another language signed goes on as its characters came: passed on, or kept and read back, it still holds.
/// The words themselves are <see cref="SigningBytesTests"/>'.</summary>
public class PassedOnWordsTests : System.IAsyncDisposable
{
    private readonly string _dir = System.IO.Directory.CreateTempSubdirectory("plang-passed-words-").FullName;
    private readonly global::app.@this _app;

    public PassedOnWordsTests() => _app = global::PLang.Tests.Root.App(_dir);

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        System.IO.Directory.Delete(_dir, recursive: true);
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    private static byte[] Vector(string name, [CallerFilePath] string here = "")
        => System.IO.File.ReadAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(here)!, "vectors", name + ".plang"));

    private async Task<Data> Read(byte[] message, global::app.View view)
    {
        var read = await _app.type.list.Plang.Decode(message, Ctx, view);
        await Assert.That(read.Success).IsTrue().Because($"{read.Error?.Key}: {read.Error?.Message}");
        return read;
    }

    private async Task<byte[]> Written(Data data, global::app.View view)
    {
        using var bytes = new System.IO.MemoryStream();
        await (await _app.type.list.Plang.Encode(bytes, data, Ctx, view)).IsSuccess();
        return bytes.ToArray();
    }

    // the vectors' dates end in .000Z, which plang writes in no date of its own
    [Test]
    [Arguments("plain", false)]
    [Arguments("contracted", false)]
    [Arguments("over", false)]
    [Arguments("plain", true)]
    [Arguments("contracted", true)]
    [Arguments("over", true)]
    public async Task WhatAnotherLanguageSigned_GoesOnAsItCame(string name, bool isKept)
    {
        var view = isKept ? global::app.View.Store : global::app.View.Out;
        var message = Vector(name);

        var written = await Written(await Read(message, global::app.View.Out), view);

        // theirs, whole, under whatever the app put over it: who sent it is not passed on, where somebody else had signed it
        var theirs = JsonNode.Parse(message)!;
        if (name == "over") theirs = theirs["value"]!;
        var layer = JsonNode.Parse(written);
        while (layer != null && !JsonNode.DeepEquals(layer, theirs)) layer = layer is JsonObject at ? at["value"] : null;
        await Assert.That(layer).IsNotNull().Because(Encoding.UTF8.GetString(written));

        await Assert.That((await (await Read(written, view)).Value())!.ToString()).IsEqualTo("þæö 😀 + < > & ' \" \\ \n");
    }

    // words another language may choose: a hash's kind in capitals, a date with an offset, escapes no writer needs, and a
    // date that isn't said
    [Test]
    [Arguments("SHA256", "2026-12-31T10:00:00+01:00", "h\\u0065llo-1")]
    [Arguments("sha256", "2026-12-31T10:00:00.5Z", "/\\/\\u002f")]
    [Arguments("sha256", null, "undated")]
    public async Task WordsWrittenAnotherWay_Hold_AndGoOn(string kind, string? created, string nonce)
    {
        const string record = "{\"@schema\":\"data\",\"type\":{\"name\":\"text\"},\"value\":\"hi\"}";
        const string expires = "2126-12-31T10:00:00Z";
        var hash = System.Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(record)));
        using var key = NSec.Cryptography.Key.Create(NSec.Cryptography.SignatureAlgorithm.Ed25519);
        var identity = System.Buffers.Text.Base64Url.EncodeToString(key.PublicKey.Export(NSec.Cryptography.KeyBlobFormat.RawPublicKey));
        using var words = new System.IO.MemoryStream();
        foreach (var word in new[] { "plang signature 1", "ed25519", JsonSerializer.Deserialize<string>($"\"{nonce}\"")!, created ?? "", expires, identity, kind, hash })
        {
            var length = new byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(length, Encoding.UTF8.GetByteCount(word));
            words.Write(length);
            words.Write(Encoding.UTF8.GetBytes(word));
        }
        var signature = System.Convert.ToBase64String(NSec.Cryptography.SignatureAlgorithm.Ed25519.Sign(key, words.ToArray()));
        var message = $"{{\"@schema\":\"signature\",\"type\":\"ed25519\",\"nonce\":\"{nonce}\","
            + (created == null ? "" : $"\"created\":\"{created}\",") + $"\"expires\":\"{expires}\",\"identity\":\"{identity}\","
            + $"\"hash\":{{\"type\":\"{kind}\",\"value\":\"{hash}\"}},\"signature\":\"{signature}\",\"value\":{record}}}";

        var read = await Read(Encoding.UTF8.GetBytes(message), global::app.View.Out);

        await Read(await Written(read, global::app.View.Out), global::app.View.Out);
        await Read(await Written(read, global::app.View.Store), global::app.View.Store);
    }
}
