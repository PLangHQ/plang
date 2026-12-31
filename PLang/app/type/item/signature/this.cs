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
    [global::app.LlmBuilder]
    public datetime Created { get; }

    // The expiry the signer signed — null is a permanent attestation. What the wire carries and the signing
    // bytes cover, unchanged by any reader.
    private readonly datetime? _expires;

    /// <summary>The expiry the signer signed — <c>%x!signature.expires%</c>; null when its signer named none.</summary>
    [global::app.LlmBuilder]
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

    /// <summary>The signature this one is over; none when it is over the data itself.</summary>
    internal @this? Under { get; }

    /// <summary>The record that was signed, byte for byte: what its hash is over, and what is sent on under it. The one next
    /// to the data holds it, a copy of its own that no message is kept for, and one over it asks that one. None where plang
    /// keeps the data in its own form: the record is then written again to be checked.</summary>
    private byte[]? Record => Under == null ? _record : Under.Record;
    private readonly byte[]? _record;

    /// <summary>The view what it is over was signed in, and is held to it in: one made here, as plang's own store writes it
    /// when it was made for a row there, else as the app sends it; one that was read, as its read says.</summary>
    internal global::app.View View => _arrival?.Over ?? _view;
    private readonly global::app.View _view = global::app.View.Use;

    /// <summary>Whether it came off a row of plang's own store, over it as the store wrote it.</summary>
    internal bool IsRow => Arrived && ReferenceEquals(View, global::app.View.Store);

    /// <summary>It was read, not made here.</summary>
    internal bool Arrived => _arrival != null;

    /// <summary>This one and those under it, from the data outwards.</summary>
    internal @this[] Chain
    {
        get
        {
            if (Under == null) return [this];
            var chain = new System.Collections.Generic.List<@this>();
            for (var signature = this; signature != null; signature = signature.Under) chain.Add(signature);
            chain.Reverse();
            return [.. chain];
        }
    }

    /// <summary>How deep a json writer goes to write it: as deep as it goes by itself, and a level for each signature under
    /// it.</summary>
    internal int Depth => global::app.type.item.kind.json.Writer.Deepest + Chain.Length - 1;

    /// <summary>Why this signature, as it arrived, and those it is over do not hold for <paramref name="bearer"/>, the Data
    /// its read made — null when they all hold. Asked by the read that set it, before that read answers: what holds then
    /// holds for good (a change to the Data drops its signature), so no member refuses after. Its time stays a live fact
    /// (<see cref="Expired"/>), asked by whoever trusts a window. A signature signed here was born with its bytes: only its
    /// time is checked.
    ///
    /// <para>The times come first and then the hashes, from the data outwards, so a damaged copy spends no nonce of the
    /// true one; then this one's math and its nonce, so a repeat costs one signature's math however many lie under it;
    /// then the others' math. The nonce stops a message from coming twice, so only this one's counts: what lies under it
    /// may come as often as somebody sends it.</para></summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Check(global::app.data.@this bearer)
    {
        var context = bearer.Context;
        var chain = Chain;
        foreach (var signature in chain)
            if (Late(bearer, await signature.End(context)) is { } late) return late;
        if (_arrival is not { } arrival) return null;
        foreach (var signature in chain)
            if (await signature.Covers(bearer, context) is { } uncovered) return uncovered;
        if (Proven(bearer, context) is { } unproven) return unproven;

        // a message whose signer named no end and that has no window is refused; a file has none and is good
        if (arrival.HasCrossed && _expires is null && (await arrival.Window(context)).Error is { } unbounded) return unbounded;
        // one read from plang's own store presents the same nonce on every read, which isn't replay
        if (arrival.HasCrossed && await Once(bearer, context) is { } seen) return seen;
        foreach (var signature in chain[..^1])
            if (signature.Proven(bearer, context) is { } forged) return forged;
        return null;
    }

    /// <summary>Why this signature, as a value (kept, read back, or just made), and those it is over do not hold for the
    /// <see cref="Data"/> under them — null when they all hold: the ends their signers signed, the hashes, the math. A
    /// nonce and a message's window are an arrival's, so asked again it answers the same.</summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Check(global::app.actor.context.@this context)
    {
        return Due(Data) ?? await Holds(Data, context);
    }

    /// <summary>Why this signature and those it is over do not cover <paramref name="bearer"/>, their time aside: the
    /// hashes, from the data outwards, and the math. Null when they do.</summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Holds(global::app.data.@this bearer,
        global::app.actor.context.@this context)
    {
        foreach (var signature in Chain)
            if (await signature.Covers(bearer, context) is { } uncovered) return uncovered;
        foreach (var signature in Chain)
            if (signature.Proven(bearer, context) is { } forged) return forged;
        return null;
    }

    /// <summary>Why this signature and those it is over are not good now: one is past the end its signer named. Null when
    /// they are.</summary>
    internal global::app.error.@this? Due(global::app.data.@this bearer)
    {
        foreach (var signature in Chain)
            if (Late(bearer, signature._expires) is { } late) return late;
        return null;
    }

    // The refusal of a signature past its end, or null while it is good
    private static global::app.error.@this? Late(global::app.data.@this bearer, datetime? end)
        => end is { } at && System.DateTimeOffset.UtcNow > at.Value
            ? Refused(bearer, $"Signature has expired (at {at.Value:O})", "Expired")
            : null;

    // Why its hash is not what it is over: the signature under it, else the record that was signed, else bearer written in
    // the view it was signed in
    private System.Threading.Tasks.Task<global::app.error.@this?> Covers(global::app.data.@this bearer, global::app.actor.context.@this context)
        => _record is { } record && Hash.Algorithm is { } kind
            ? System.Threading.Tasks.Task.FromResult(Covers(bearer, hash.Of(record, kind))) : Covers(bearer, View, context);

    /// <summary>Why this one's hash is not what it is over: the signature under it, else <paramref name="bearer"/> written in
    /// the view of its own type (a snapshot's), else in <paramref name="view"/>. Null when it is.</summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Covers(global::app.data.@this bearer, global::app.View view,
        global::app.actor.context.@this context)
    {
        if (Hash.Algorithm is not { } kind) return Refused(bearer, "The signed hash names no kind — it can't be checked", "DataHashMismatch");
        return Covers(bearer, Under?.Digest(kind) ?? await bearer.Digest(bearer.Type?.View ?? view, kind, context));
    }

    // Why its hash is not digest, or null when it is
    private global::app.error.@this? Covers(global::app.data.@this bearer, hash digest)
        => Hash.Bytes.Length == 0 ? Refused(bearer, "Missing data hash", "DataHashMismatch")
            : digest.DigestEquals(Hash) ? null : Refused(bearer, "Data hash does not match signed hash", "DataHashMismatch");

    /// <summary>What one over this signs: a tag no Data's digest begins with, everything this one's signer signed, and its
    /// signature. The data is bound by the hash in there, so it isn't hashed again.</summary>
    internal hash Digest(global::app.module.crypto.type.hash.kind.@this kind)
    {
        var digest = kind.Digest();
        digest.Add("plang signature over signature 1", System.Text.Encoding.UTF8.GetString(ToSigningBytes()),
            System.Convert.ToBase64String(Signature.Value));
        return digest.Hash;
    }

    // Why this one's signature isn't its signer's over its signing bytes, or null when it is
    private global::app.error.@this? Proven(global::app.data.@this bearer, global::app.actor.context.@this context)
    {
        var (signer, missing) = context.App.Code.Get<global::app.module.signing.code.ISigning>();
        if (signer == null) return missing;
        // another algorithm's is refused for what it says it is, never tried by this one's math. One that replaces the app's
        // signer is asked for ed25519's too, whatever it is called
        var type = Algorithm.ToString();
        if (type != "ed25519" && type != signer.Name)
            return Refused(bearer, $"This signature is of the type '{type}', which this app can't check", "SignatureInvalid");
        return signer.Verify(new binary(ToSigningBytes(), Signature.Type), Signature,
                new text(Identity.PublicKey, context.App.type.list[typeof(text)]))
            ? null : Refused(bearer, "Signature verification failed", "SignatureInvalid");
    }

    // Presents this one's nonce: its refusal when it was seen before
    private async System.Threading.Tasks.Task<global::app.error.@this?> Once(global::app.data.@this bearer,
        global::app.actor.context.@this context)
    {
        // a read whose step ignores the nonce presents none
        if ((await context.Setting.Get<global::app.module.signing.setting.@this>()).Nonce.Value == global::app.module.signing.type.nonce.ignore)
            return null;
        // A replay is a wire arriving twice: an arrival presents its nonce once, remembered until the signature expires (one
        // with no end while the app's cache lives) — atomically, so of two reads of one wire only the first arrives. It is
        // its signer's: the nonce is whatever a signer chose, and nobody uses up another's by signing with it first. The
        // entry is the app's (its System's context), as the cache is, so it holds nothing of the reader.
        var remembered = await End(context) is { } end
            ? new global::app.goal.step.CacheSettings { DurationMs = (long)System.Math.Max(1, (end.Value - System.DateTimeOffset.UtcNow).TotalMilliseconds) }
            : null;
        return await context.App.Cache.TryAddAsync($"nonce:{Identity.PublicKey}:{Nonce}", context.App.actor.list.System.Context.Ok(true), remembered)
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

    /// <summary>What its signer asserted by it — <c>%x!signature.contract%</c> the first, <c>.contract.list</c> all; null
    /// when nothing.</summary>
    [global::app.LlmBuilder]
    public contract.@this? Contract { get; }

    /// <summary>Whether this signature asserts exactly <paramref name="required"/>, case aside: none required, it asserts
    /// none. A secret among them stops the question.</summary>
    internal async System.Threading.Tasks.Task<bool> Asserts(global::app.type.item.list.@this? required, global::app.actor.context.@this context)
    {
        var asked = new System.Collections.Generic.HashSet<string>(
            required == null ? [] : await required.Words(context), System.StringComparer.OrdinalIgnoreCase);
        return asked.SetEquals(Contract?.Text ?? []);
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
        contract.@this? contract = null)
        : this(type, value, algorithm, nonce, created, identity, hash, signature, expires, contract, null)
    {
    }

    /// <summary>A signature made now over <paramref name="value"/>, or over the signature <paramref name="under"/> it, born
    /// with its bytes: <paramref name="sign"/> is its signer's key math over the signing bytes of the fields it is born
    /// with — the identity signs, and its key never enters the signature. <paramref name="view"/> is the one the value was
    /// hashed in, and <paramref name="record"/> the bytes that were hashed, when it is over the value.</summary>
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
        contract.@this? contract,
        @this? under = null,
        global::app.View? view = null,
        byte[]? record = null)
        : this(type, value, algorithm, nonce, created, identity, hash, null!, expires, contract, null, under, view, record)
        => Signature = sign(this);

    /// <summary>A signature as it arrived by a read: <paramref name="arrival"/> is that read, which checks it before it
    /// answers, and <paramref name="under"/> the signature it is over; over none, <paramref name="record"/> is what it is over
    /// as it stood where it was read.</summary>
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
        contract.@this? contract,
        Arrival? arrival,
        @this? under = null,
        global::app.View? view = null,
        byte[]? record = null)
        : base(type)
    {
        _arrival = arrival;
        _record = record;
        // made in any other than plang's own store's, it is over the data as the app sends it
        if (ReferenceEquals(view, global::app.View.Store)) _view = view;
        Under = under;
        Data = value;
        Algorithm = algorithm;
        Nonce = nonce;
        Created = created;
        Identity = identity;
        Hash = hash;
        Signature = signature;
        _expires = expires;
        Contract = contract;
    }

    /// <summary>This layer and those under it over <paramref name="bearer"/> — the Data that holds it, as it is now, written
    /// by itself and not as it was signed: how plang keeps it, with what is about it.</summary>
    internal @this Over(global::app.data.@this bearer)
        => new(Type, bearer, Algorithm, Nonce, Created, Identity, Hash, Signature, _expires, Contract, _arrival, Under?.Over(bearer), _view);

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
            _top = true;
        }

        /// <summary>One read in <paramref name="view"/> under the signature that arrived, or inside an encryption: what it
        /// signs wasn't sent by it, so it ends only where its signer named an end.</summary>
        internal Arrival(global::app.View view)
        {
            View = view;
        }

        /// <summary>The view the signature was read in: plang's own store's, or another actor's (Out).</summary>
        internal global::app.View View { get; }

        // whether it is the one over the whole content
        private readonly bool _top;

        /// <summary>The view what it is over is held to it in. The one over the whole content was made for the view it was
        /// read in, so the one on a row of plang's own store is over the row as the store writes it; one under another, or
        /// inside an encryption, is over the data as it crosses, wherever it is kept.</summary>
        internal global::app.View Over => (_top ? View : global::app.View.Out).Arrived;

        /// <summary>Whether it crossed from an actor to be read here, in a message or in a file: its nonce counts once. One
        /// off plang's own store, or under another, did not.</summary>
        internal bool HasCrossed => _top && View == global::app.View.Out;

        /// <summary>Whether it was sent to the app (a message, a url), so of those that crossed, one not read from where things
        /// are kept (a file): what the app closed for itself doesn't open there.</summary>
        internal async System.Threading.Tasks.Task<bool> Sent(global::app.actor.context.@this context)
            => HasCrossed
               && (_location?.Window(await context.Setting.Get<global::app.module.signing.setting.@this>(), context)
                   is not { Success: true } window || !window.Peek().IsNull);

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
            if (!HasCrossed) return context.Ok<global::app.type.item.duration.@this>(null!);
            var setting = await context.Setting.Get<global::app.module.signing.setting.@this>();
            return _location is { } location ? location.Window(setting, context) : setting.Window(context);
        }
    }

    /// <summary>Structural — the inner value is a nested record, not a leaf.</summary>
    public override bool IsLeaf => false;

    /// <summary>A signature is there: <c>if %x%</c> asks only that, never whether it holds.</summary>
    public override bool IsTruthy() => true;

    /// <summary>Two are equal when they are the same signing: the same bytes signed (who, when, over which hash), the same
    /// signature over them, and the same record under each, by its digest: of the bytes that were signed, else of the Data
    /// as a signature is made over it, where a secret stops the question. The claims alone would let a copy with another
    /// value pass for the original: a signature that is a value was checked by nobody. They have no order.</summary>
    protected override async System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this other,
        global::app.actor.context.@this context)
    {
        if (other is not @this signature || Hash.Algorithm is not { } kind
            || !ToSigningBytes().AsSpan().SequenceEqual(signature.ToSigningBytes())
            || !Signature.Value.AsSpan().SequenceEqual(signature.Signature.Value)) return global::app.data.Comparison.NotEqual;
        return (await Recorded(kind, context)).DigestEquals(await signature.Recorded(kind, context))
            ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual;
    }

    // The digest of the record these are over: of its bytes, else of the Data written as a signature is made over it
    private async System.Threading.Tasks.ValueTask<hash> Recorded(global::app.module.crypto.type.hash.kind.@this kind,
        global::app.actor.context.@this context)
        => Record is { } record ? hash.Of(record, kind) : await Data.Digest(Data.Type?.View ?? global::app.View.Use, kind, context);

    /// <summary>The CLR exit door hands back the attested inner Data.</summary>
    internal override object? Clr(System.Type target)
        => target.IsAssignableFrom(typeof(global::app.data.@this)) ? Data : ClrConvert(Data, target);

    /// <summary>
    /// Renders the flat <c>{@schema:"signature", …fields…, value:&lt;inner&gt;}</c>
    /// layer object. The layer owns this layout; every leaf field renders ITSELF via
    /// its own <see cref="global::app.type.item.@this.Write"/> (text→String,
    /// datetime→DateTimeOffset, binary→Bytes), and the <c>value</c> slot recurses
    /// through <see cref="global::app.data.@this.Output"/> so the inner Data writes
    /// itself as a layer-level <c>@schema:"data"</c> record. One over another signature has that one's layer in its
    /// <c>value</c>; they are written in a loop, so the stack stays as it is however many there are.
    /// </summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(IWriter w)
    {
        await Begin(w);
        // The inner Data is a full layer-level payload (its own @schema:data).
        await Data.Output(w, layer: true);
        End(w);
    }

    /// <summary>In plang's own format a signature that is a value goes on with the bytes that were signed, to others and where
    /// plang keeps it. In a dump, and where a secret is in what it is over, it is written by itself, as the view shows
    /// it.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.item.wire.kind.plang.Writer writer)
    {
        var crosses = Crosses(writer.View);
        if (crosses)
            try { await global::app.View.Use.Look(this, writer.Context); }
            catch (global::app.type.item.sensitive.InsideException) { crosses = false; }
        await (crosses || writer.View.Keeps ? Signed(writer) : Write((IWriter)writer));
    }

    /// <summary>This one and those under it on the wire, around <paramref name="data"/>, which holds them: what crosses is
    /// the bytes that were signed, once the view took what is in them; what plang keeps, or dumps, is the data as it is
    /// now.</summary>
    internal System.Threading.Tasks.ValueTask Layer(global::app.type.item.wire.kind.plang.Writer writer, global::app.data.@this data)
        => Crosses(writer.View) ? Signed(writer) : Over(data).Write((IWriter)writer);

    // Whether what is written in view goes to others, under the bytes that were signed
    private bool Crosses(global::app.View view) => Record != null && ReferenceEquals(view.Shown, global::app.View.Out);

    // This one and those under it around the bytes that were signed; with none here, around the data written by itself
    private async System.Threading.Tasks.ValueTask Signed(global::app.type.item.wire.kind.plang.Writer writer)
    {
        if (Record is not { } record)
        {
            await Write((IWriter)writer);
            return;
        }
        await Begin(writer);
        writer.Raw(record);
        End(writer);
    }

    // This one and those it is over, opened down to where what they are over goes, and closed after it
    private async System.Threading.Tasks.ValueTask Begin(IWriter w)
    {
        for (var signature = this; signature != null; signature = signature.Under)
        {
            w.BeginObject();
            await signature.Fields(w);
            w.Name("value");
        }
    }

    private void End(IWriter w)
    {
        for (var signature = this; signature != null; signature = signature.Under) w.EndObject();
    }

    // This one's own fields, inside the object that is open
    private async System.Threading.Tasks.ValueTask Fields(IWriter w)
    {
        w.Name(global::app.data.@this.WireSchema); w.String(WireSchemaSignature);
        // `type` = the algorithm within this layer — uniform with every layer
        // ({@schema:archive, type:gzip}, {@schema:encryption, type:aes-…}).
        w.Name("type"); await Algorithm.Output(w);
        w.Name("nonce"); await Nonce.Output(w);
        w.Name("created"); await Created.Output(w);
        if (_expires is { } exp) { w.Name("expires"); await exp.Output(w); }
        // who signed, by what finds it — its public key; never the identity whole, so no view writes a private key
        w.Name("identity"); await (await Identity.Key(w.Context))!.Output(w);
        if (Contract is { } contract) { w.Name("contract"); await contract.Output(w); }
        // hash sub-object {type, value} — read straight off the typed hash.
        w.Name("hash");
        w.BeginObject();
        w.Name("type"); w.String(Hash.Algorithm?.Name ?? "");
        w.Name("value"); w.String(Hash.ToBase64());
        w.EndObject();
        w.Name("signature"); await Signature.Output(w);
    }

    /// <summary>The <c>@schema</c> value identifying a signature layer.</summary>
    public const string WireSchemaSignature = "signature";
}
