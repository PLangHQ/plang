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

    // When the signature stops being good: the expiry its signer signed, else — arrived from another actor — the arrival's
    // window after it was made. Null when neither ends it.
    private async System.Threading.Tasks.ValueTask<datetime?> End(global::app.actor.context.@this context)
        => _expires ?? (_arrival is { } arrival && await arrival.Window(context) is { } window
            ? new datetime(Created.Value + (System.TimeSpan)window, Created.Type) : null);

    /// <summary>Whether the signature is past its end — the expiry its signer signed, else, for one that arrived from
    /// another actor, its window — by the clock <paramref name="context"/> reads: <c>%x!signature.expired%</c>, read as
    /// its asker's.</summary>
    [global::app.LlmBuilder]
    public async System.Threading.Tasks.ValueTask<global::app.type.item.@bool.@this> Expired(global::app.actor.context.@this context)
    {
        var type = context.App.type.list[typeof(global::app.type.item.@bool.@this)];
        if (await End(context) is not { } end) return new(false, type);
        var now = await (await context.Variable.Get("NowUtc")).Clr<System.DateTimeOffset>(System.DateTimeOffset.UtcNow);
        return new(now > end.Value, type);
    }

    /// <summary>One step down: a signature says something only of a Data it holds for — the Data it is read off (its
    /// bearer) is checked first, and a check that refuses is the answer, never the member. Its signer, its times, its
    /// contracts and its hash are claims until then. Its time (<c>expires</c>, <c>expired</c>) is said of a late one too:
    /// the check answers Expired first, before the bytes, so the time says the signature is no good, never that it
    /// is.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
    {
        var refused = await Refusal(parent, key);
        var late = refused?.Key == "Expired"
            && (string.Equals(key, nameof(Expires), System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, nameof(Expired), System.StringComparison.OrdinalIgnoreCase));
        if (refused != null && !late) return parent.Context.Error(refused);
        return await base.Get(parent, key);
    }

    /// <summary>The signature read whole (<c>%x!signature%</c>) says what its members say, so it opens through the same
    /// door: the Data it is read off is checked first, and a check that refuses is the answer.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
    {
        if (await Refusal(data, "signature") is { } refused) data.Fail(refused);
        return this;
    }

    // The check of the Data this signature is read off (its bearer), as the one reading it asks
    private async System.Threading.Tasks.ValueTask<global::app.error.@this?> Refusal(global::app.data.@this parent, string key)
        => parent.Parent is { } bearer
            ? await Check(bearer)
            : new global::app.error.@this($"a signature's {key} is read off the Data it signs (%x!signature.{key}%)", "SignatureInvalid", 400);

    /// <summary>Why this signature does not hold for <paramref name="bearer"/>, the Data that holds it — null when it holds.
    /// What it covers is a fact: one signed here was born with its bytes, and one that arrived is checked once, on the Data
    /// as it arrived, every copy of that arrival sharing the one answer. Time changes: a past expiry is refused at every
    /// ask, born here or arrived.</summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Check(global::app.data.@this bearer)
    {
        if (_arrival is { } arrival && await arrival.Answer(() => Verify(bearer, arrival)) is { } refused) return refused;
        return await Late(bearer);
    }

    // The refusal of a signature past its end, or null while it is good
    private async System.Threading.Tasks.ValueTask<global::app.error.@this?> Late(global::app.data.@this bearer)
        => (await Expired(bearer.Context)).Value
            ? Refused(bearer, $"Signature has expired (at {(await End(bearer.Context))!.Value:O})", "Expired")
            : null;

    // Whether this signature, as it arrived, holds for bearer: its time, the hash of the Data in the view it is read back
    // in, its signer's math over its signing bytes, and — arrived from another actor — its nonce, once.
    private async System.Threading.Tasks.Task<global::app.error.@this?> Verify(global::app.data.@this bearer, Arrival arrival)
    {
        var context = bearer.Context;
        // late, it is refused before its nonce is presented, so a late arrival never takes a nonce from one in time
        if (await Late(bearer) is { } late) return late;
        if (Hash.Bytes.Length == 0) return Refused(bearer, "Missing data hash", "DataHashMismatch");
        if (Hash.Algorithm is not { } kind) return Refused(bearer, "The signed hash names no kind — it can't be checked", "DataHashMismatch");
        // re-hashed in the view it is read back in: its own type's (a snapshot's), else the one it was read in
        if (!(await bearer.Digest(bearer.Type?.View ?? arrival.View, kind, context)).DigestEquals(Hash))
            return Refused(bearer, "Data hash does not match signed hash", "DataHashMismatch");
        var (signer, missing) = context.App.Code.Get<global::app.module.signing.code.ISigning>();
        if (signer == null) return missing;
        if (!signer.Verify(new binary(ToSigningBytes(), Signature.Type), Signature,
                new text(Identity.PublicKey, context.App.type.list[typeof(text)])))
            return Refused(bearer, "Signature verification failed", "SignatureInvalid");
        if (arrival.View != global::app.View.Out) return null;
        // A replay is a wire arriving twice: an arrival presents its nonce once, remembered until the signature expires —
        // atomically, so of two reads of one wire only the first arrives. One read from plang's own store presents the same
        // nonce on every read, which isn't replay.
        if (await End(context) is not { } end)
            return Refused(bearer, "a signature that arrived needs the window it is good for (the signing setting's expiry)", "LiveSignatureNeedsWindow");
        var now = await (await context.Variable.Get("NowUtc")).Clr<System.DateTimeOffset>(System.DateTimeOffset.UtcNow);
        var remembered = (long)System.Math.Max(1, (end.Value - now).TotalMilliseconds);
        return await context.App.Cache.TryAddAsync($"nonce:{Nonce}", context.Ok(true), new global::app.goal.step.CacheSettings { DurationMs = remembered })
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

    /// <summary>Who signed: <c>%x!signature.identity%</c>, read only after the Data it signs verifies (as every member
    /// plang reads is). The Identity
    /// itself, so it compares by its key: just signed, the one that signed; read off the wire, the one its key names,
    /// holding no private key. A signature points at its signer, written by its key (<see cref="Write"/>).</summary>
    [global::app.LlmBuilder]
    public global::app.module.identity.Identity Identity { get; }

    /// <summary>Contracts asserted by this signature (e.g. <c>["C0"]</c>).</summary>
    public global::app.type.item.list.@this? Contracts { get; }

    /// <summary>Whether this signature asserts exactly <paramref name="required"/>, case aside: none required, it asserts
    /// none.</summary>
    internal bool Asserts(global::app.type.item.list.@this? required, global::app.actor.context.@this context)
    {
        var asked = required == null
            ? new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
            : new System.Collections.Generic.HashSet<string>(
                System.Linq.Enumerable.Select(required.Items(context), d => d.Peek().ToString() ?? ""), System.StringComparer.OrdinalIgnoreCase);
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

    /// <summary>A signature as it arrived by a read: <paramref name="arrival"/> is that read, which the Data holding it checks
    /// at its first open. Every layer over another bearer (<see cref="Over"/>) shares it.</summary>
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

    /// <summary>The read a signature arrived by: the view it was read in, and the one answer to whether the signature
    /// holds — settled once, on the Data as it arrived, for every copy of it.</summary>
    internal sealed class Arrival
    {
        private System.Threading.Tasks.Task<global::app.error.@this?>? _answer;

        /// <summary>An arrival read in <paramref name="view"/>.</summary>
        internal Arrival(global::app.View view) => View = view;

        /// <summary>The view the signature was read in: plang's own store's, or another actor's (Out).</summary>
        internal global::app.View View { get; }

        private System.Threading.Tasks.Task<global::app.type.item.duration.@this?>? _window;

        /// <summary>How long after it was made a signature that arrived from another actor is good when its signer named no
        /// expiry — its replay window, the signing setting's, read by the first asker; none for one read from plang's own
        /// store.</summary>
        internal System.Threading.Tasks.Task<global::app.type.item.duration.@this?> Window(global::app.actor.context.@this context)
            => _window ??= Expiry(context);

        // The signing setting's window, for an arrival from another actor
        private async System.Threading.Tasks.Task<global::app.type.item.duration.@this?> Expiry(global::app.actor.context.@this context)
            => View == global::app.View.Out ? (await context.Setting.Get<global::app.module.signing.setting.@this>()).Expiry : null;

        /// <summary>The answer, settled once: the first asker runs <paramref name="check"/>; every later or concurrent
        /// asker awaits that same answer.</summary>
        internal async System.Threading.Tasks.Task<global::app.error.@this?> Answer(System.Func<System.Threading.Tasks.Task<global::app.error.@this?>> check)
        {
            var mine = new System.Threading.Tasks.TaskCompletionSource<global::app.error.@this?>(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
            if (System.Threading.Interlocked.CompareExchange(ref _answer, mine.Task, null) is { } first) return await first;
            // a check that throws is every asker's answer, so none waits on it forever
            try { mine.SetResult(await check()); }
            catch (System.Exception ex) { mine.SetException(ex); }
            return await mine.Task;
        }
    }

    /// <summary>Structural — the inner value is a nested record, not a leaf.</summary>
    public override bool IsLeaf => false;

    /// <summary>A signature is always a present, truthy attestation.</summary>
    public override bool IsTruthy() => true;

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
