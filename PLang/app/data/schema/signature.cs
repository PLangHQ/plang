namespace app.data.schema;

using Data = global::app.data.@this;

/// <summary>
/// The <c>@schema:signature</c> reader — an attestation layer wrapping inner data. STREAMS the
/// layer's fields off the reader and reads the inner <c>value</c> through the reader of the layer it is, and
/// answers that inner Data holding the signature. It verifies nothing: the read is sync, so the async door that
/// started it (plang's Decode) checks the signature it set before answering.
/// </summary>
public sealed class signature : ISchemaReader
{
    public string Schema => global::app.type.item.signature.@this.WireSchemaSignature;

    public Data Read(ref global::app.type.item.kind.json.Reader reader)
    {
        var context = reader.Context;

        // Stream the layer's fields off the reader (no FromWire/DOM). The inner `value` IS a
        // Data, read by its own layer's reader, so the verify re-hashes the same reconstruction the
        // writer produced.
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
                case "value": inner = Under(ref reader); break;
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

        // The signature arrives by this read, in the view it is read in and from where its content was read: from another
        // actor (Out), a callback included, it arrives once, and when its signer named no expiry a message is good for the
        // signing setting's window, a file for good; from plang's own store it keeps what its signer signed and covers the
        // value's stored form.
        var datetime = context.App.type.list[typeof(global::app.type.item.datetime.@this)];
        var layer = new global::app.type.item.signature.@this(
            context.App.type.list["signature"].Kinded(algorithm.ToString()),
            inner, algorithm, nonce, new global::app.type.item.datetime.@this(created, datetime), identity,
            new global::app.module.crypto.type.hash.@this(hashValue, hashKind,
                context.App.type.list["hash"].Kinded(hashKind.Name)), sig,
            expires is { } ex ? new global::app.type.item.datetime.@this(ex, datetime) : null, contracts,
            new global::app.type.item.signature.@this.Arrival(reader.View, reader.Location));

        // The read stays sync: the Data born in this read holds the layer it arrived in, which the door that started the
        // read checks before it answers.
        inner.Signature = layer;
        return inner;
    }

    // What the signature is over, read by the layer it says it is: a record, or a closed value. Never another signature.
    private Data Under(ref global::app.type.item.kind.json.Reader reader)
    {
        var probe = reader;
        ISchemaReader layer = new global::app.data.reader.@this();
        if (probe.Peek() == global::app.type.format.TokenKind.Object
            && probe.NextName(out var first) && first == Data.WireSchema) layer = @this.Instance.Reader(probe.String());
        if (layer.Schema == Schema)
            throw new global::app.error.DeclinedException(new global::app.error.@this(
                "a signature is over a value, never over another signature", "SignatureInvalid", 400));
        return layer.Read(ref reader);
    }
}
