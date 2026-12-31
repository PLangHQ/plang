namespace app.data.schema;

using Data = global::app.data.@this;
using text = global::app.type.item.text.@this;
using binary = global::app.type.item.binary.@this;
using datetime = global::app.type.item.datetime.@this;
using hash = global::app.module.crypto.type.hash.@this;
using contract = global::app.type.item.signature.contract.@this;
using list = global::app.type.item.signature.list.@this;
using Identity = global::app.module.identity.Identity;
using Signature = global::app.type.item.signature.@this;

/// <summary>
/// The <c>@schema:signature</c> reader — an attestation layer wrapping inner data. STREAMS the
/// layer's fields off the reader and reads the inner <c>value</c> through the reader of the layer it is, and
/// answers that inner Data holding the signature, and those it is over when its value is another signature. It
/// verifies nothing: the read is sync, so the async door that started it (plang's Decode) checks the signatures it set
/// before answering.
/// </summary>
public sealed class signature : ISchemaReader
{
    public string Schema => Signature.WireSchemaSignature;

    public Data Read(ref global::app.type.item.kind.json.Reader reader)
    {
        var context = reader.Context;
        // the signatures over each other, the outermost first, read in a loop: the stack stays as it is however many there are
        var layers = new System.Collections.Generic.List<Fields> { new(context) };
        Data inner = context.Ok((object?)null);
        // what the innermost is over, as it stands: a copy, so no signature keeps the message it came in
        byte[]? record = null;

        reader.BeginObject();
        // the layer whose object is open; one that ended goes on in the one around it
        for (var open = 0; open >= 0;)
        {
            if (!reader.NextName(out var key))
            {
                reader.EndObject();
                open--;
                continue;
            }
            switch (key.ToLowerInvariant())
            {
                case "@schema": reader.Skip(); break;
                case "value":
                    // each layer has one value: a second could put a signature over what it isn't over
                    if (open != layers.Count - 1 || layers[open].HasValue)
                        throw new global::app.error.DeclinedException(new global::app.error.@this(
                            "a signature is over one value, and here one holds two", "SignatureInvalid", 400));
                    layers[open].HasValue = true;
                    var layer = Layer(reader);
                    if (layer.Schema != Schema)
                    {
                        // read by its own layer's reader, from the very bytes that are hashed
                        record = reader.Slice();
                        var utf8 = new System.Text.Json.Utf8JsonReader(record, isFinalBlock: true,
                            new System.Text.Json.JsonReaderState(reader.Inner.CurrentState.Options));
                        utf8.Read();
                        // the record right under the one that arrived is in its view, and may hold somebody's signed layer. One
                        // under more is what the first of them wrote for others, wherever it is kept
                        var isUnder = layers.Count == 1 || reader.Arrival == null;
                        var json = new global::app.type.item.kind.json.Reader(utf8, record, isUnder ? reader.View : global::app.View.Out, context, reader.Source)
                            { Arrival = isUnder ? reader.Arrival : null };
                        inner = layer.Read(ref json);
                        break;
                    }
                    // told before any of them is hashed: each costs its reader work, and whoever sends them chooses how many
                    // on the data, and the one it was sent or encrypted under over them
                    if (list.Refusal(layers.Count) is { } refused) throw new global::app.error.DeclinedException(refused);
                    reader.BeginObject();
                    layers.Add(new(context));
                    open++;
                    break;
                default: layers[open].Read(ref reader, key); break;
            }
        }

        // The outermost arrives by this read, in the view it is read in and from where its content was read: from another
        // actor (Out), a callback included, it arrives once, and when its signer named no expiry a message is good for the
        // signing setting's window, a file for good; from plang's own store it keeps what its signer signed and covers the
        // record as the store writes it. One under it, or one that is a value, was sent by nobody: it ends where its signer
        // said.
        Signature? signature = null;
        for (var i = layers.Count - 1; i >= 0; i--)
            signature = layers[i].Born(inner, (i == 0 ? reader.Arrival : null) ?? new Signature.Arrival(global::app.View.Out), signature,
                signature == null ? record : null, signature == null ? Written(inner, reader.View, reader.Arrival) : null);

        // The read stays sync: the Data born in this read holds the signatures it arrived under, which the door that
        // started the read checks before it answers.
        // The one that arrived is who sent it, and those under it, or in the record it is over, are on the data. Data nobody
        // had signed keeps its sender's as its own.
        inner.Signature = reader.Arrival == null ? new list(signature!)
            : new list(inner.Signature?.Top ?? signature!.Under ?? signature, signature);
        return inner;
    }

    // The view the record of inner was written in, where the bytes say it: none, for the one the read is in. One read as our
    // store's is the store's. Else one that holds somebody's signed layer is what an app keeps in a file, and one that is a
    // value and says what only plang keeps is a store's
    private global::app.View? Written(Data inner, global::app.View view, Signature.Arrival? arrival)
        => ReferenceEquals(arrival?.View, global::app.View.Store) ? null
            : inner.Signature != null ? global::app.View.File
            : view.Keeps && (inner.Name.Length > 0 || inner.HasProperties || inner.Encryption != null) ? global::app.View.Store : null;

    // The reader of the layer a signature's value says it is: a record, a closed value, or another signature
    private ISchemaReader Layer(global::app.type.item.kind.json.Reader probe)
        => probe.Peek() == global::app.type.format.TokenKind.Object && probe.NextName(out var first) && first == Data.WireSchema
            ? @this.Instance.Reader(probe.String()) : new global::app.data.reader.@this();

    // One signature's own fields, as they are read off the layer
    private sealed class Fields
    {
        private readonly global::app.actor.context.@this _context;
        private readonly global::app.type.@this _text;
        private readonly global::app.type.@this _binary;
        private text _algorithm;
        private text _nonce;
        // the signer, read as a key (someone else's: it holds no private key)
        private Identity _identity;
        private System.DateTimeOffset _created;
        private System.DateTimeOffset? _expires;
        private byte[] _hash = [];
        // these as the characters the signer signed. The hash's kind is what the layer says — none said, the signature is
        // refused, never a kind guessed
        private Signature.Word _word = new("", "", "", "");
        private binary _signature;
        private contract? _contract;

        // whether what it is over was read
        internal bool HasValue { get; set; }

        internal Fields(global::app.actor.context.@this context)
        {
            _context = context;
            _text = context.App.type.list[typeof(text)];
            _binary = context.App.type.list[typeof(binary)];
            _algorithm = new("ed25519", _text);
            _nonce = new("", _text);
            _identity = new Identity(context.App.type.list[typeof(Identity)]);
            _signature = new([], _binary);
        }

        internal void Read(ref global::app.type.item.kind.json.Reader reader, string key)
        {
            switch (key.ToLowerInvariant())
            {
                case "type": _algorithm = new(reader.String(), _text); break;
                case "nonce": _nonce = new(reader.String(), _text); break;
                case "created":
                    _created = reader.DateTimeOffset();
                    _word = _word with { Created = reader.String() };
                    break;
                case "expires":
                    _expires = reader.Null() ? null : reader.DateTimeOffset();
                    _word = _word with { Expires = _expires == null ? "" : reader.String() };
                    break;
                case "identity": _identity = Identity.Create(new text(reader.String(), _text), _identity.Type)!; break;
                case "contract":
                    var words = new System.Collections.Generic.List<string>();
                    reader.BeginArray();
                    while (reader.NextElement()) words.Add(reader.String());
                    reader.EndArray();
                    _contract = new(words, _context.App.type.list[typeof(contract)]);
                    break;
                case "hash":
                    reader.BeginObject();
                    while (reader.NextName(out var name))
                    {
                        if (name == "type") _word = _word with { Kind = reader.String() };
                        else if (name == "value")
                        {
                            _word = _word with { Hash = reader.String() };
                            _hash = Signature.SafeBase64(_word.Hash);
                        }
                        else reader.Skip();
                    }
                    reader.EndObject();
                    break;
                case "signature": _signature = new(Signature.SafeBase64(reader.String()), _binary); break;
                default: reader.Skip(); break;
            }
        }

        // the signature these are, over value, whose bytes are record, written in view (none: the arrival's), or over the one
        // under it
        internal Signature Born(Data value, Signature.Arrival arrival, Signature? under, byte[]? record, global::app.View? view)
        {
            // the signed hash's kind, as the layer names it: none named, or a name that is no kind of hash, is no signature
            // that can be checked
            if (_word.Kind.Length == 0)
                throw new global::app.error.DeclinedException(new global::app.error.@this(
                    "a signature's hash names no kind (its hash.type) — it can't be checked", "SignatureInvalid", 400));
            var types = _context.App.type.list;
            // the hash type names its own kind
            if (types[typeof(hash)].kind[_word.Kind] is not global::app.module.crypto.type.hash.kind.@this kind)
                throw new global::app.error.DeclinedException(new global::app.error.@this(
                    $"a signature's hash is of a kind there is none of: '{_word.Kind}'", "SignatureInvalid", 400));
            var datetime = types[typeof(datetime)];
            return new(types["signature"].Kinded(_algorithm.ToString()), value, _algorithm, _nonce, new datetime(_created, datetime),
                _identity, new hash(_hash, kind, types["hash"].Kinded(kind.Name)), _signature,
                _expires is { } expires ? new datetime(expires, datetime) : null, _contract, arrival, under, view, record, _word);
        }
    }
}
