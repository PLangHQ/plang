namespace app.module.identity.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for an identity: a record as the read's view shows it, so
/// the app's own store gives its identity whole and what arrives gives its public key alone, whatever else is in it, and
/// a record with no public key is refused; any other token is the identity's own birth's.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    /// <summary>A record is read where it stands, so a signature over it is checked against what was taken from it: one
    /// that covers a name doesn't hold.</summary>
    public bool IsEager => true;

    public bool Reads(global::app.type.format.TokenKind token) => token == global::app.type.format.TokenKind.Object;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        if (reader.Peek() != global::app.type.format.TokenKind.Object)
            return new global::app.type.reader.Record("identity").Read(ref reader, kind);
        var record = (global::app.type.item.dict.@this)new global::app.type.item.dict.serializer.Reader().Read(ref reader, null);
        var identity = Identity.Read(record, reader.Context, reader.View);
        if (identity.PublicKey.Length == 0)
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                "This record is no identity: it has no publicKey.", "CreateItemDeclined", 400));
        return identity;
    }
}
