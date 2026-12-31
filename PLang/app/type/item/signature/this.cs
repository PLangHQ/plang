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

    /// <summary>The record that was signed, byte for byte: what its hash is over, and what is written under it, wherever it
    /// goes. The one next to the data holds it, a copy of its own that no message is kept for, and one over it asks that
    /// one.</summary>
    internal byte[]? Record => Under == null ? _record : Under.Record;
    private readonly byte[]? _record;

    /// <summary>The view the record it is over was written in: plang's own store's or a file's, for what the app keeps, else as
    /// the app sends it. What the app keeps stays with it, since what is about the value is in those bytes.</summary>
    internal global::app.View View { get; }

    /// <summary>Whether it was made for a row of plang's own store: here, or it came off one.</summary>
    internal bool IsRow => ReferenceEquals(View, global::app.View.Store) && _arrival is not { IsTop: false };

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
            if (signature.Covers(bearer) is { } uncovered) return uncovered;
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
    internal global::app.error.@this? Check(global::app.actor.context.@this context) => Due(Data) ?? Holds(Data, context);

    /// <summary>Why this signature and those it is over do not cover <paramref name="bearer"/>, their time aside: the
    /// hashes, from the data outwards, and the math. Null when they do.</summary>
    internal global::app.error.@this? Holds(global::app.data.@this bearer, global::app.actor.context.@this context)
    {
        foreach (var signature in Chain)
            if (signature.Covers(bearer) is { } uncovered) return uncovered;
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

    // Why its hash is not what it is over, the signature under it, else the record that was signed; null when it is
    private global::app.error.@this? Covers(global::app.data.@this bearer)
    {
        if (Hash.Algorithm is not { } kind) return Refused(bearer, "The signed hash names no kind — it can't be checked", "DataHashMismatch");
        if (Hash.Bytes.Length == 0) return Refused(bearer, "Missing data hash", "DataHashMismatch");
        var digest = Under?.Digest(kind) ?? (_record is { } record ? hash.Of(record, kind) : null);
        return digest?.DigestEquals(Hash) == true ? null : Refused(bearer, "Data hash does not match signed hash", "DataHashMismatch");
    }

    /// <summary>What one over this signs: a form no record begins with, everything this one's signer signed, and its
    /// signature's own bytes. The data is bound by the hash in there, so it isn't hashed again.</summary>
    internal hash Digest(global::app.module.crypto.type.hash.kind.@this kind)
        => hash.Of(new global::app.module.crypto.type.bound.@this("plang signature over signature 1", ToSigningBytes(),
            Signature.Value).Bytes, kind);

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
    /// as it stood where it was read, written in <paramref name="view"/> (none: the one the read is in).
    /// <paramref name="word"/> is what its signer wrote; none for one made here, whose words are what it is made of.</summary>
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
        byte[]? record = null,
        Word? word = null)
        : base(type)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        _word = word ?? new(created.Value.ToString("O", culture), expires?.Value.ToString("O", culture) ?? "",
            hash.Algorithm?.Name ?? "", hash.ToBase64());
        _arrival = arrival;
        _record = record;
        // written in any other than plang's own store's or a file's, it is the data as the app sends it; a run says itself what
        // of it is written
        View = (view ?? arrival?.View) switch
        {
            var store when ReferenceEquals(store, global::app.View.Store) => global::app.View.Store,
            { Keeps: true } file when ReferenceEquals(file.Shown, global::app.View.Out) => global::app.View.File,
            _ => global::app.View.Out,
        };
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
            IsTop = true;
        }

        /// <summary>One read in <paramref name="view"/> under the signature that arrived, or inside an encryption: what it
        /// signs wasn't sent by it, so it ends only where its signer named an end.</summary>
        internal Arrival(global::app.View view)
        {
            View = view;
        }

        /// <summary>The view the signature was read in: plang's own store's, or another actor's (Out).</summary>
        internal global::app.View View { get; }

        /// <summary>Whether it is the one over the whole content.</summary>
        internal bool IsTop { get; }

        /// <summary>Whether it crossed from an actor to be read here, in a message or in a file: its nonce counts once. One
        /// off plang's own store, or under another, did not.</summary>
        internal bool HasCrossed => IsTop && View == global::app.View.Out;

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
    /// signature over them, and the same bytes of the record under each. The claims alone would let a copy with another
    /// value pass for the original: a signature that is a value was checked by nobody. They have no order.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this other,
        global::app.actor.context.@this context)
        => new(ReferenceEquals(this, other) || other is @this { Record: { } signed } signature && Record is { } record
            && ToSigningBytes().AsSpan().SequenceEqual(signature.ToSigningBytes())
            && Signature.Value.AsSpan().SequenceEqual(signature.Signature.Value) && record.AsSpan().SequenceEqual(signed)
            ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual);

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
        await (crosses || writer.View.Keeps && !ReferenceEquals(writer.View.Shown, global::app.View.Out) ? Signed(writer) : Write((IWriter)writer));
    }

    // Whether what is written in view goes to others, under the bytes that were signed: what the app keeps never does
    private bool Crosses(global::app.View view) => Record != null && !Chain[0].View.Keeps
        && ReferenceEquals(view.Shown, global::app.View.Out);

    /// <summary>This one and those under it on the wire, around the bytes that were signed; with none here, around the data
    /// written by itself. Whoever writes it out has asked the view whether it takes what is in them.</summary>
    internal async System.Threading.Tasks.ValueTask Signed(global::app.type.item.wire.kind.plang.Writer writer)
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

    // This one's own fields, inside the object that is open: its signer's words, as they were signed
    private async System.Threading.Tasks.ValueTask Fields(IWriter w)
    {
        w.Name(global::app.data.@this.WireSchema); w.String(WireSchemaSignature);
        // `type` = the algorithm within this layer — uniform with every layer
        // ({@schema:archive, type:gzip}, {@schema:encryption, type:aes-…}).
        w.Name("type"); await Algorithm.Output(w);
        w.Name("nonce"); await Nonce.Output(w);
        // a time that wasn't said is left out, so what is written can be read
        if (_word.Created.Length > 0) { w.Name("created"); w.String(_word.Created); }
        if (_word.Expires.Length > 0) { w.Name("expires"); w.String(_word.Expires); }
        // who signed, by what finds it — its public key; never the identity whole, so no view writes a private key
        w.Name("identity"); await (await Identity.Key(w.Context))!.Output(w);
        if (Contract is { } contract) { w.Name("contract"); await contract.Output(w); }
        w.Name("hash");
        w.BeginObject();
        w.Name("type"); w.String(_word.Kind);
        w.Name("value"); w.String(_word.Hash);
        w.EndObject();
        w.Name("signature"); await Signature.Output(w);
    }

    /// <summary>The <c>@schema</c> value identifying a signature layer.</summary>
    public const string WireSchemaSignature = "signature";
}
