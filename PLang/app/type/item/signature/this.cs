namespace app.type.item.signature;

using IWriter = global::app.type.format.IWriter;
using text = global::app.type.item.text.@this;
using datetime = global::app.type.item.datetime.@this;
using binary = global::app.type.item.binary.@this;
using hash = global::app.module.crypto.type.hash.@this;

/// <summary>
/// PLang <c>signature</c> value — the cryptographic-attestation <b>layer</b> that
/// wraps a Data. A signed value is not a Data with a sidecar <c>signature</c>
/// property; it is a <c>signature</c> layer whose <c>value</c> slot holds the
/// inner schema (the <c>data</c> being attested). Its self-describing wire form
/// is flat:
/// <code>
/// { "@schema":"signature", "type":"ed25519", "nonce":"…", "created":"…",
///   "identity":"…", "hash":{"type":"keccak256","value":"&lt;b64&gt;"},
///   "signature":"&lt;b64&gt;", "value":{ "@schema":"data", … } }
/// </code>
///
/// <para>OBP: the layer owns its <b>wire shape</b> (<see cref="Output"/> renders
/// the object via the <see cref="IWriter"/> object surface, each field rendering
/// ITSELF — Rule 9; the writer never type-switches on it). The cryptographic
/// <b>operation</b> (hash, sign, verify) is owned by the signing module, reached
/// at runtime via <c>App.Code.Get&lt;ISigning&gt;()</c> — never inlined here. The
/// signature is computed over the canonical bytes of the inner <c>value</c>;
/// because the inner data is a separate object, it hashes whole — no
/// exclude-self carve-out.</para>
///
/// <para>Born native: every field is a plang value type (<c>text</c>,
/// <c>datetime</c>, <c>binary</c>, <c>list</c>, <c>dict</c>, <c>hash</c>), not a
/// CLR primitive — each renders and behaves itself.</para>
/// </summary>
[global::app.Attributes.PlangType("signature")]
public sealed partial class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    public static string Shape => "object";

    /// <summary>The Data this signature attests — <c>%x!signature.data%</c>, the wire's <c>value</c> slot.</summary>
    public global::app.data.@this Data { get; }

    /// <summary>Signing algorithm — the layer's <c>algorithm</c> wire field (<c>ed25519</c> default).</summary>
    public text Algorithm { get; }

    /// <summary>Per-signature nonce (replay defence).</summary>
    public text Nonce { get; }

    /// <summary>When the signature was minted.</summary>
    public datetime Created { get; }

    // The expiry the signer signed — null is a permanent attestation. What the wire carries and the signing
    // bytes cover, unchanged by any reader.
    private readonly datetime? _expires;

    /// <summary>The expiry the signer signed — <c>%x!signature.expires%</c>; null when its signer named none.</summary>
    public datetime? Expires => _expires;

    // When the signature stops being good: the expiry its signer signed, else — arrived in a message — the arrival's window
    // after it was made. Null when neither ends it.
    private async System.Threading.Tasks.ValueTask<datetime?> End(global::app.actor.context.@this context)
        => _expires ?? (_arrival is { } arrival && (await arrival.Window(context)).Peek() is global::app.type.item.duration.@this window
            ? new datetime(Created.Value + (System.TimeSpan)window, Created.Type) : null);

    /// <summary>Whether the signature is past its end — the expiry its signer signed, else, for one that arrived in a
    /// message, its window — by the machine's clock, never by <c>%NowUtc%</c>, which a program can set:
    /// <c>%x!signature.expired%</c>.</summary>
    [global::app.LlmBuilder]
    public async System.Threading.Tasks.ValueTask<global::app.type.item.@bool.@this> Expired(global::app.actor.context.@this context)
    {
        var type = context.App.type.list[typeof(global::app.type.item.@bool.@this)];
        if (await End(context) is not { } end) return new(false, type);
        return new(System.DateTimeOffset.UtcNow > end.Value, type);
    }

    /// <summary>Why this signature, as it arrived, does not hold for <paramref name="bearer"/>, the Data its read made —
    /// null when it holds. Asked by the read that set it, before that read answers: what holds then holds for good (a
    /// change to the Data drops its signature), so no member refuses after. Its time stays a live fact
    /// (<see cref="Expired"/>), asked by whoever trusts a window. A signature signed here was born with its bytes: only its
    /// time is checked.</summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Check(global::app.data.@this bearer)
        => _arrival is { } arrival ? await Verify(bearer, arrival) : Late(bearer, await End(bearer.Context));

    /// <summary>Why this signature, as a value (kept, read back, or just made), does not hold for the
    /// <see cref="Data"/> under it — null when it holds: the end its signer signed, the hash, its signer's math. Its nonce
    /// and a message's window are its arrival's, so asked again it answers the same.</summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Check(global::app.actor.context.@this context)
        => Late(Data, _expires) ?? await Covers(Data, _arrival?.View.Arrived ?? global::app.View.Use, context);

    // The refusal of a signature past its end, or null while it is good
    private static global::app.error.@this? Late(global::app.data.@this bearer, datetime? end)
        => end is { } at && System.DateTimeOffset.UtcNow > at.Value
            ? Refused(bearer, $"Signature has expired (at {at.Value:O})", "Expired")
            : null;

    // Why this signature does not cover bearer: the hash of the Data, in the view of its own type (a snapshot's), else the
    // one given, and its signer's math over its signing bytes. Null when it does.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Covers(global::app.data.@this bearer, global::app.View view,
        global::app.actor.context.@this context)
    {
        if (Hash.Bytes.Length == 0) return Refused(bearer, "Missing data hash", "DataHashMismatch");
        if (Hash.Algorithm is not { } kind) return Refused(bearer, "The signed hash names no kind — it can't be checked", "DataHashMismatch");
        if (!(await bearer.Digest(bearer.Type?.View ?? view, kind, context)).DigestEquals(Hash))
            return Refused(bearer, "Data hash does not match signed hash", "DataHashMismatch");
        var (signer, missing) = context.App.Code.Get<global::app.module.signing.code.ISigning>();
        if (signer == null) return missing;
        return signer.Verify(new binary(ToSigningBytes(), Signature.Type), Signature,
                new text(Identity.PublicKey, context.App.type.list[typeof(text)]))
            ? null : Refused(bearer, "Signature verification failed", "SignatureInvalid");
    }

    // Whether this signature, as it arrived, holds for bearer: its time, that it covers it in the view it is read back in,
    // and — arrived from another actor — its nonce, once.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Verify(global::app.data.@this bearer, Arrival arrival)
    {
        var context = bearer.Context;
        // late, it is refused before its nonce is presented, so a late arrival never takes a nonce from one in time
        if (Late(bearer, await End(context)) is { } late) return late;
        if (await Covers(bearer, arrival.View.Arrived, context) is { } refused) return refused;
        if (arrival.View != global::app.View.Out) return null;
        // a message whose signer named no end and that has no window is refused; a file has none and is good
        if (_expires is null && (await arrival.Window(context)).Error is { } unbounded) return unbounded;
        // a read whose step ignores the nonce presents none: everything above still held
        if ((await context.Setting.Get<global::app.module.signing.setting.@this>()).Nonce.Value == global::app.module.signing.type.nonce.ignore)
            return null;
        // A replay is a wire arriving twice: an arrival presents its nonce once, remembered until the signature expires (one
        // with no end while the cache lives) — atomically, so of two reads of one wire only the first arrives. One
        // read from plang's own store presents the same nonce on every read, which isn't replay. The cache is the one the
        // app's origin answers: the app's own, but for a request, whose is that of the app that started its server.
        var remembered = await End(context) is { } end
            ? new global::app.goal.step.CacheSettings { DurationMs = (long)System.Math.Max(1, (end.Value - System.DateTimeOffset.UtcNow).TotalMilliseconds) }
            : null;
        return await context.App.origin.Cache(context.App).TryAddAsync($"nonce:{Nonce}", context.App.actor.list.System.Context.Ok(true), remembered)
            ? null : Refused(bearer, "Nonce has already been used", "NonceReplay");
    }

    // The refusal of bearer, carrying what arrived as its evidence: a plain value, holding no signature, so no claimed
    // signer is on it
    private static global::app.error.@this Refused(global::app.data.@this bearer, string message, string key)
    {
        var arrived = bearer.Copy();
        arrived.Signature = null;
        var list = new global::app.type.item.list.@this([arrived], bearer.Context.App.type.list["list"]);
        return new global::app.error.@this(message, key, 400)
        {
            Data = new global::app.data.@this<global::app.type.item.list.@this>("", list, context: bearer.Context)
        };
    }

    /// <summary>Who signed: <c>%x!signature.identity%</c>. On a Data that holds it, checked by the read that brought it; on a
    /// signature that is a value itself (kept, and read back), only what its characters say, until <c>verify</c> says it
    /// holds. The Identity itself, so it compares by its key: just signed, the one that signed; read off the wire, the one its key names,
    /// holding no private key. A signature points at its signer, written by its key (<see cref="Write"/>).</summary>
    [global::app.LlmBuilder]
    public global::app.module.identity.Identity Identity { get; }

    /// <summary>Contracts asserted by this signature (e.g. <c>["C0"]</c>).</summary>
    public global::app.type.item.list.@this? Contracts { get; }

    /// <summary>Whether this signature asserts exactly <paramref name="required"/>, case aside: none required, it asserts
    /// none. A secret among them stops the question.</summary>
    internal async System.Threading.Tasks.Task<bool> Asserts(global::app.type.item.list.@this? required, global::app.actor.context.@this context)
    {
        var asked = new System.Collections.Generic.HashSet<string>(
            required == null ? [] : await required.Words(context), System.StringComparer.OrdinalIgnoreCase);
        return asked.SetEquals(ContractStrings());
    }

    /// <summary>The digest the signature covers — the typed crypto hash (it owns
    /// its algorithm and bytes, so the module reads them off without a cast).</summary>
    public hash Hash { get; }

    /// <summary>The signature bytes over the digest (renders base64).</summary>
    public binary Signature { get; }

    /// <summary>A signature over <paramref name="value"/>, born holding <paramref name="type"/> — the app's
    /// <c>{signature, &lt;algorithm&gt;}</c>.</summary>
    public @this(
        global::app.type.@this type,
        global::app.data.@this value,
        text algorithm,
        text nonce,
        datetime created,
        global::app.module.identity.Identity identity,
        hash hash,
        binary signature,
        datetime? expires = null,
        global::app.type.item.list.@this? contracts = null)
        : this(type, value, algorithm, nonce, created, identity, hash, signature, expires, contracts, null)
    {
    }

    /// <summary>A signature made now over <paramref name="value"/>, born with its bytes: <paramref name="sign"/> is its
    /// signer's key math over the signing bytes of the fields it is born with — the identity signs, and its key never
    /// enters the signature.</summary>
    internal @this(
        global::app.type.@this type,
        global::app.data.@this value,
        text algorithm,
        text nonce,
        datetime created,
        global::app.module.identity.Identity identity,
        hash hash,
        System.Func<@this, binary> sign,
        datetime? expires,
        global::app.type.item.list.@this? contracts)
        : this(type, value, algorithm, nonce, created, identity, hash, null!, expires, contracts, null)
        => Signature = sign(this);

    /// <summary>A signature as it arrived by a read: <paramref name="arrival"/> is that read, which checks it before it
    /// answers. Every layer over another bearer (<see cref="Over"/>) shares it.</summary>
    internal @this(
        global::app.type.@this type,
        global::app.data.@this value,
        text algorithm,
        text nonce,
        datetime created,
        global::app.module.identity.Identity identity,
        hash hash,
        binary signature,
        datetime? expires,
        global::app.type.item.list.@this? contracts,
        Arrival? arrival)
        : base(type)
    {
        _arrival = arrival;
        Data = value;
        Algorithm = algorithm;
        Nonce = nonce;
        Created = created;
        Identity = identity;
        Hash = hash;
        Signature = signature;
        _expires = expires;
        Contracts = contracts;
    }

    /// <summary>This layer over <paramref name="bearer"/> — the Data that holds it, as it is now. What verify re-hashes and
    /// what a write sends, so a bearer changed after signing is one the signature doesn't cover.</summary>
    internal @this Over(global::app.data.@this bearer)
        => new(Type, bearer, Algorithm, Nonce, Created, Identity, Hash, Signature, _expires, Contracts, _arrival);

    // The read this signature arrived by, shared by every layer over it; none for one signed here
    private readonly Arrival? _arrival;

    /// <summary>The read a signature arrived by: the view it was read in and where from, which say how long it is good
    /// for.</summary>
    internal sealed class Arrival
    {
        /// <summary>An arrival read in <paramref name="view"/> off <paramref name="location"/>; null for a message.</summary>
        internal Arrival(global::app.View view, global::app.type.item.path.@this? location)
        {
            View = view;
            _location = location;
        }

        /// <summary>The view the signature was read in: plang's own store's, or another actor's (Out).</summary>
        internal global::app.View View { get; }

        // the file or url its content was read off; none for a message
        private readonly global::app.type.item.path.@this? _location;

        private System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.duration.@this>>? _window;

        /// <summary>How long after it was made the signature is good when its signer named no expiry, worked out for the
        /// first asker: a message's window is the signing setting's; one read off a location, what the location says; no
        /// duration for one read from plang's own store.</summary>
        internal System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.duration.@this>> Window(global::app.actor.context.@this context)
            => _window ??= Asked(context);

        private async System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.duration.@this>> Asked(global::app.actor.context.@this context)
        {
            if (View != global::app.View.Out) return context.Ok<global::app.type.item.duration.@this>(null!);
            var setting = await context.Setting.Get<global::app.module.signing.setting.@this>();
            return _location is { } location ? location.Window(setting, context) : setting.Window(context);
        }
    }

    /// <summary>Structural — the inner value is a nested record, not a leaf.</summary>
    public override bool IsLeaf => false;

    /// <summary>A signature is there: <c>if %x%</c> asks only that, never whether it holds.</summary>
    public override bool IsTruthy() => true;

    /// <summary>Two are equal when they are the same signing: the same bytes signed (who, when, over which hash), the same
    /// signature over them, and the same Data under each, by its digest in the view a signature is made in. The claims alone
    /// would let a copy with another value pass for the original: a signature that is a value was checked by nobody. A
    /// secret in either stops the question. They have no order.</summary>
    protected override async System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this other,
        global::app.actor.context.@this context)
    {
        if (other is not @this signature || Hash.Algorithm is not { } kind
            || !ToSigningBytes().AsSpan().SequenceEqual(signature.ToSigningBytes())
            || !Signature.Value.AsSpan().SequenceEqual(signature.Signature.Value)) return global::app.data.Comparison.NotEqual;
        var digest = await Data.Digest(Data.Type?.View ?? global::app.View.Use, kind, context);
        return digest.DigestEquals(await signature.Data.Digest(signature.Data.Type?.View ?? global::app.View.Use, kind, context))
            ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual;
    }

    /// <summary>The CLR exit door hands back the attested inner Data.</summary>
    internal override object? Clr(System.Type target)
        => target.IsAssignableFrom(typeof(global::app.data.@this)) ? Data : ClrConvert(Data, target);

    /// <summary>
    /// Renders the flat <c>{@schema:"signature", …fields…, value:&lt;inner&gt;}</c>
    /// layer object. The layer owns this layout; every leaf field renders ITSELF via
    /// its own <see cref="global::app.type.item.@this.Write"/> (text→String,
    /// datetime→DateTimeOffset, binary→Bytes), and the <c>value</c> slot recurses
    /// through <see cref="global::app.data.@this.Output"/> so the inner Data writes
    /// itself as a layer-level <c>@schema:"data"</c> record.
    /// </summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(IWriter w)
    {
        w.BeginObject();
        w.Name(global::app.data.@this.WireSchema); w.String(WireSchemaSignature);
        // `type` = the algorithm within this layer — uniform with every layer
        // ({@schema:archive, type:gzip}, {@schema:encryption, type:aes-…}).
        w.Name("type"); await Algorithm.Output(w);
        w.Name("nonce"); await Nonce.Output(w);
        w.Name("created"); await Created.Output(w);
        if (_expires is { } exp) { w.Name("expires"); await exp.Output(w); }
        // who signed, by what finds it — its public key; never the identity whole, so no view writes a private key
        w.Name("identity"); await (await Identity.Key(w.Context))!.Output(w);
        // Contracts are bare strings on the wire (and in ToSigningBytes), not
        // data records — emit the strings directly.
        if (Contracts is not null)
        {
            // bare strings, as signed: the list's own write gives each a Data record ({type, value}), not this slot's shape
            w.Name("contracts");
            w.BeginArray(-1);
            foreach (var c in ContractStrings()) w.String(c);
            w.EndArray();
        }
        // hash sub-object {type, value} — read straight off the typed hash.
        w.Name("hash");
        w.BeginObject();
        w.Name("type"); w.String(Hash.Algorithm?.Name ?? "");
        w.Name("value"); w.String(Hash.ToBase64());
        w.EndObject();
        w.Name("signature"); await Signature.Output(w);
        // The inner Data is a full layer-level payload (its own @schema:data).
        w.Name("value"); await Data.Output(w, layer: true);
        w.EndObject();
    }

    /// <summary>The <c>@schema</c> value identifying a signature layer.</summary>
    public const string WireSchemaSignature = "signature";
}
