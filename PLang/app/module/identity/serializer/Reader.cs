namespace app.module.identity.serializer;

/// <summary>
/// Typed (<see cref="app.type.reader.ITypeReader"/>) pull reader for
/// <see cref="app.module.identity.Identity"/> — the read-back mirror of
/// <see cref="app.module.identity.Identity.Output"/>. Streams the identity's fields off the
/// single decode pass into a typed <c>Identity</c> so a stored identity reconstructs as itself
/// (not a generic property-bag whose view-blind output would diverge from the signed hash).
/// Field set is the Store wire: {name, publicKey, created, secret}; the private key is there only where a view keeps a
/// secret (the store), so a value read from the wire has none.
/// </summary>
public sealed class Reader : global::app.type.reader.ITypeReader
{
    public string Kind => global::app.type.reader.@this.AnyKind;

    public global::app.type.item.@this Read<TReader>(ref TReader reader, string? kind,
        global::app.type.reader.ReadContext ctx)
        where TReader : global::app.type.format.IReader, allows ref struct
    {
        if (reader.Null()) return new global::app.type.item.@null.@this(ctx.Context.App.type.list[new global::app.type.@this("identity", kind), ctx.Context]);
        reader.BeginObject();
        var id = new global::app.module.identity.Identity(ctx.Context.App.type.list[typeof(global::app.module.identity.Identity)]);
        while (reader.NextName(out var name))
        {
            switch (name.ToLowerInvariant())
            {
                case "name":       id.Name = reader.String(); break;
                case "publickey":  id.PublicKey = reader.String(); break;
                case "created":    id.Created = reader.DateTimeOffset(); break;
                case "secret":     id.Secret = new global::app.type.item.text.@this(reader.String(),
                                       ctx.Context.App.type.list[typeof(global::app.type.item.text.@this)]); break;
                default:           reader.Skip(); break;
            }
        }
        reader.EndObject();
        return id;
    }
}
