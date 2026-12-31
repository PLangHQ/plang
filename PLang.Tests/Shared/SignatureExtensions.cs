namespace PLang.Tests.Shared;

/// <summary>Tests that forge or move a signature put it on a copy of a Data: production never does (a Data is signed by
/// its identity, or read holding its own).</summary>
public static class SignatureExtensions
{
    /// <summary>A copy of <paramref name="data"/> holding <paramref name="signature"/>.</summary>
    public static global::app.data.@this Holding(this global::app.data.@this data, global::app.type.item.signature.@this signature)
    {
        var copy = data.Copy();
        copy.Signature = new global::app.type.item.signature.list.@this(signature);
        return copy;
    }

    /// <summary><paramref name="signed"/> on the wire under the signatures it holds, as whoever made them would put it there:
    /// plang's own encode signs what it sends as the app, so it writes nobody else's as the outermost. In
    /// <paramref name="view"/>, else as it crosses.</summary>
    public static async Task<byte[]> AsSigned(this global::app.data.@this signed, global::app.View? view = null)
    {
        using var bytes = new System.IO.MemoryStream();
        await using (var utf8 = new System.Text.Json.Utf8JsonWriter(bytes,
            new System.Text.Json.JsonWriterOptions { MaxDepth = signed.Signature!.Top.Depth }))
            await signed.Signature.Top.Output(
                new global::app.type.item.wire.kind.plang.Writer(utf8, signed.Type?.View ?? view ?? global::app.View.Out,signed.Context));
        return bytes.ToArray();
    }

    private const string RecordStart = "{\"@schema\":\"data\"";

    /// <summary>The bytes <paramref name="signed"/>'s signature is over, for a test that rebuilds the signature with one
    /// claim changed: the record stays the one that was signed.</summary>
    public static byte[] Recorded(this global::app.data.@this signed)
        => System.Text.Encoding.UTF8.GetBytes(Record(signed.AsSigned().GetAwaiter().GetResult()));

    /// <summary>The record in a message, as it stands there: from its <c>{</c> to its <c>}</c>.</summary>
    public static string Record(byte[] message)
    {
        var text = System.Text.Encoding.UTF8.GetString(message);
        var start = text.IndexOf(RecordStart, System.StringComparison.Ordinal);
        var depth = 0;
        var quoted = false;
        for (var at = start; ; at++)
        {
            if (quoted)
            {
                if (text[at] == '\\') at++;
                else if (text[at] == '"') quoted = false;
                continue;
            }
            if (text[at] == '"') quoted = true;
            else if (text[at] == '{') depth++;
            else if (text[at] == '}' && --depth == 0) return text[start..(at + 1)];
        }
    }

    /// <summary>A message holding exactly <paramref name="record"/>, under <paramref name="signed"/>'s signature made again
    /// over those bytes, whatever they say: what somebody who wrote them would send. <paramref name="signed"/> is a Data
    /// just signed here.</summary>
    public static async Task<byte[]> Over(this global::app.data.@this signed, byte[] record)
    {
        var layer = signed.Signature!.Top;
        var app = signed.Context.App;
        var signer = app.Code.Get<global::app.module.signing.code.ISigning>().Item1!;
        var binary = app.type.list[typeof(global::app.type.item.binary.@this)];
        var forged = new global::app.type.item.signature.@this(layer.Type, layer.Data, layer.Algorithm,
            signed.Context.Text(System.Guid.NewGuid().ToString()), layer.Created, layer.Identity,
            global::app.module.crypto.type.hash.@this.Of(record, layer.Hash.Algorithm!),
            unsigned => signer.Sign(new global::app.type.item.binary.@this(unsigned.ToSigningBytes(), binary),
                signed.Context.Text(layer.Identity.Secret!.Characters)),
            layer.Expires, layer.Contract);
        var written = System.Text.Encoding.UTF8.GetString(await signed.Holding(forged).AsSigned());
        var head = written[..written.IndexOf("\"value\":" + RecordStart, System.StringComparison.Ordinal)];
        return [.. System.Text.Encoding.UTF8.GetBytes(head + "\"value\":"), .. record, (byte)'}'];
    }

    /// <summary>A message holding exactly <paramref name="record"/>, signed by the app <paramref name="context"/> is in.
    /// </summary>
    public static async Task<byte[]> Signing(this global::app.actor.context.@this context, byte[] record)
    {
        var signed = await (await context.App.Identity()).Sign(new global::app.data.@this("x", "x", context: context),
            null, null, null, context);
        return await signed.Over(record);
    }

    public static Task<byte[]> Signing(this global::app.actor.context.@this context, string record)
        => context.Signing(System.Text.Encoding.UTF8.GetBytes(record));

    /// <summary>A copy of <paramref name="signed"/>, a Data just signed here, as its signer would have signed it
    /// <paramref name="ago"/> earlier: its signature good, and that much nearer its end, the one its signer named or its
    /// window's.</summary>
    public static global::app.data.@this Earlier(this global::app.data.@this signed, TimeSpan ago)
        => signed.SignedAgain(ago, signed.Signature!.Top.Nonce);

    /// <summary>A copy of <paramref name="signed"/>, a Data just signed here, as its signer would have signed it with
    /// <paramref name="nonce"/>: its signature good.</summary>
    public static global::app.data.@this UnderNonce(this global::app.data.@this signed, global::app.type.item.text.@this nonce)
        => signed.SignedAgain(TimeSpan.Zero, nonce);

    private static global::app.data.@this SignedAgain(this global::app.data.@this signed, TimeSpan ago,
        global::app.type.item.text.@this nonce)
    {
        var layer = signed.Signature!.Top;
        var signer = signed.Context.App.Code.Get<global::app.module.signing.code.ISigning>().Item1!;
        var binary = signed.Context.App.type.list[typeof(global::app.type.item.binary.@this)];
        return signed.Holding(new global::app.type.item.signature.@this(layer.Type, layer.Data, layer.Algorithm, nonce,
            new global::app.type.item.datetime.@this(layer.Created.Value - ago, layer.Created.Type), layer.Identity, layer.Hash,
            unsigned => signer.Sign(new global::app.type.item.binary.@this(unsigned.ToSigningBytes(), binary), signed.Context.Text(layer.Identity.Secret!.Characters)),
            layer.Expires is { } end ? new global::app.type.item.datetime.@this(end.Value - ago, end.Type) : null, layer.Contract));
    }

    /// <summary>A program's own <c>set %NowUtc% = "…" as datetime</c>, run in <paramref name="context"/>.</summary>
    public static async Task SetNowUtc(this global::app.actor.context.@this context, DateTimeOffset at)
        => await (await (await context.Action($"variable.set(Name=%NowUtc%, Value=\"{at.UtcDateTime:o}\", Type=\"datetime\")")).Start(context)).IsSuccess();
}
