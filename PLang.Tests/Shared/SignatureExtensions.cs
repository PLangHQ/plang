namespace PLang.Tests.Shared;

/// <summary>Tests that forge or move a signature put it on a copy of a Data: production never does (a Data is signed by
/// its identity, or read holding its own).</summary>
public static class SignatureExtensions
{
    /// <summary>A copy of <paramref name="data"/> holding <paramref name="signature"/>.</summary>
    public static global::app.data.@this Holding(this global::app.data.@this data, global::app.type.item.signature.@this signature)
    {
        var copy = data.Copy();
        copy.Signature = signature;
        return copy;
    }

    /// <summary>A copy of <paramref name="signed"/>, a Data just signed here, as its signer would have signed it
    /// <paramref name="ago"/> earlier: its signature good, and that much nearer its end, the one its signer named or its
    /// window's.</summary>
    public static global::app.data.@this Earlier(this global::app.data.@this signed, TimeSpan ago)
    {
        var layer = signed.Signature!;
        var signer = signed.Context.App.Code.Get<global::app.module.signing.code.ISigning>().Item1!;
        var binary = signed.Context.App.type.list[typeof(global::app.type.item.binary.@this)];
        return signed.Holding(new global::app.type.item.signature.@this(layer.Type, layer.Data, layer.Algorithm, layer.Nonce,
            new global::app.type.item.datetime.@this(layer.Created.Value - ago, layer.Created.Type), layer.Identity, layer.Hash,
            unsigned => signer.Sign(new global::app.type.item.binary.@this(unsigned.ToSigningBytes(), binary), signed.Context.Text(layer.Identity.Secret!.Characters)),
            layer.Expires is { } end ? new global::app.type.item.datetime.@this(end.Value - ago, end.Type) : null, layer.Contracts));
    }

    /// <summary>A program's own <c>set %NowUtc% = "…" as datetime</c>, run in <paramref name="context"/>.</summary>
    public static async Task SetNowUtc(this global::app.actor.context.@this context, DateTimeOffset at)
        => await (await (await context.Action($"variable.set(Name=%NowUtc%, Value=\"{at.UtcDateTime:o}\", Type=\"datetime\")")).Start(context)).IsSuccess();
}
