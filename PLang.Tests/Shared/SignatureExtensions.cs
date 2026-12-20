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
}
