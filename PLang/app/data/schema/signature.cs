namespace app.data.schema;

using Data = global::app.data.@this;

/// <summary>
/// The <c>@schema:signature</c> reader — an attestation layer wrapping inner data. STREAMS the
/// layer's fields off the reader and reads the inner <c>value</c> through the data reader, and
/// answers that inner Data holding the layer. It verifies nothing: trust is its truster's, which
/// verifies before it acts on the signer (the Out decode, a setting's own row, a resume, the
/// permission check, a signature member plang reads).
/// </summary>
public sealed class signature : ISchemaReader
{
    public string Schema => global::app.type.item.signature.@this.WireSchemaSignature;

    public Data Read(ref global::app.type.item.kind.json.Reader reader,
        global::app.type.reader.ReadContext ctx)
    {
        var context = ctx.Context;

        // Stream the layer's fields off the reader (no FromWire/DOM). The inner `value` IS a
        // Data — it reads through the data reader (recurse), so the verify re-hashes the same
        // reconstruction the writer produced.
        var text = context.App.type.list[typeof(global::app.type.item.text.@this)];
        global::app.type.item.text.@this algorithm = new("ed25519", text), nonce = new("", text);
        // the signer, read as a key (someone else's: it holds no private key)
        var identityType = context.App.type.list[typeof(global::app.module.identity.Identity)];
        var identity = new global::app.module.identity.Identity(identityType);
        System.DateTimeOffset created = default;
        System.DateTimeOffset? expires = null;
        // the hash's kind is what the layer says — none said, the signature is refused below, never a kind guessed
        string? hashAlgo = null;
        byte[] hashValue = System.Array.Empty<byte>();
        var binary = context.App.type.list[typeof(global::app.type.item.binary.@this)];
        global::app.type.item.binary.@this sig = new(System.Array.Empty<byte>(), binary);
        global::app.type.item.list.@this? contracts = null;
        // The inner data is born with the read's context (the data reader does the same) — the
        // verify re-hashes it through the wire, which needs the actor context.
        Data inner = context.Ok((object?)null);

        reader.BeginObject();
        while (reader.NextName(out var key))
        {
            switch (key.ToLowerInvariant())
            {
                case "@schema": reader.Skip(); break;
                case "type": algorithm = new(reader.String(), text); break;
                case "nonce": nonce = new(reader.String(), text); break;
                case "created": created = reader.DateTimeOffset(); break;
                case "expires": expires = reader.Null() ? null : reader.DateTimeOffset(); break;
                case "identity": identity = global::app.module.identity.Identity.Create(new global::app.type.item.text.@this(reader.String(), text), identityType)!; break;
                case "contracts":
                {
                    reader.BeginArray();
                    var items = new System.Collections.Generic.List<Data>();
                    while (reader.NextElement())
                        items.Add(context.Ok(new global::app.type.item.text.@this(reader.String(), text)));
                    reader.EndArray();
                    contracts = new global::app.type.item.list.@this(items, context.App.type.list["list"]);
                    break;
                }
                case "hash":
                {
                    reader.BeginObject();
                    while (reader.NextName(out var hk))
                    {
                        if (hk == "type") hashAlgo = reader.String();
                        else if (hk == "value") hashValue = global::app.type.item.signature.@this.SafeBase64(reader.String());
                        else reader.Skip();
                    }
                    reader.EndObject();
                    break;
                }
                case "signature": sig = new(global::app.type.item.signature.@this.SafeBase64(reader.String()), binary); break;
                case "value": inner = new global::app.data.reader.@this().Read(ref reader, ctx); break;
                default: reader.Skip(); break;
            }
        }
        reader.EndObject();

        // the signed hash's kind, as the layer names it: none named, or a name that is no kind of hash, is no signature
        // that can be checked
        if (string.IsNullOrEmpty(hashAlgo))
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                "a signature's hash names no kind (its hash.type) — it can't be checked", "SignatureInvalid", 400));
        // the hash type names its own kind
        if (context.App.type.list[typeof(global::app.module.crypto.type.hash.@this)].kind[hashAlgo]
            is not global::app.module.crypto.type.hash.kind.@this hashKind)
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                $"a signature's hash is of a kind there is none of: '{hashAlgo}'", "SignatureInvalid", 400));

        // A signature read live off the wire is good for the signing setting's window after it was made; one read
        // from plang's own store keeps only what its signer signed, and covers the value's stored form. A value whose
        // own type is written in a view of its own (a snapshot, its type inside the signed hash) is at rest wherever it
        // is carried; any other is judged by where it is read.
        var stored = ctx.View == global::app.View.Store || inner.Type?.View != null;
        var datetime = context.App.type.list[typeof(global::app.type.item.datetime.@this)];
        var layer = new global::app.type.item.signature.@this(
            context.App.type.list["signature"].Kinded(algorithm.ToString()),
            inner, algorithm, nonce, new global::app.type.item.datetime.@this(created, datetime), identity,
            new global::app.module.crypto.type.hash.@this(hashValue, hashKind,
                context.App.type.list["hash"].Kinded(hashKind.Name)), sig,
            expires is { } ex ? new global::app.type.item.datetime.@this(ex, datetime) : null, contracts,
            stored ? global::app.type.item.signature.Origin.Stored : global::app.type.item.signature.Origin.Live,
            stored ? null : ctx.Window);

        // The read doesn't decide trust: the Data born in this read is handed on holding the layer it arrived in, its
        // signature unverified. Whoever trusts it (its signer, its time) verifies it first.
        inner.Signature = layer;
        return inner;
    }
}
