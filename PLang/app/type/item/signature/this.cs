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

    // How long after Created a signature read live off the wire is good, given at birth by its reader with its
    // origin; it counts only for a live one.
    private readonly global::app.type.item.duration.@this? _window;

    /// <summary>Where the signature came from — <c>%x!signature.origin%</c>: just signed, read live off the wire, or
    /// read from plang's own store. Born with it; it decides the window, the nonce check and the hash's view.</summary>
    public global::app.type.item.choice.@this<global::app.type.item.signature.Origin> Origin { get; }

    /// <summary>When the signature stops being good — <c>%x!signature.expires%</c>: the expiry the signer signed,
    /// or, for a signature read live, its window after <see cref="Created"/> if that comes first. Null when
    /// neither ends it.</summary>
    public datetime? Expires
    {
        get
        {
            if (Origin.Value != global::app.type.item.signature.Origin.Live || _window is not { } window) return _expires;
            var live = Created.Value + (System.TimeSpan)window;
            return _expires is { } signed && signed.Value <= live ? signed : new datetime(live, Created.Type);
        }
    }

    /// <summary>Whether the signature is past its <see cref="Expires"/> by the clock <paramref name="context"/>
    /// reads — <c>%x!signature.expired%</c>, read as its asker's.</summary>
    [global::app.LlmBuilder]
    public async System.Threading.Tasks.ValueTask<global::app.type.item.@bool.@this> Expired(global::app.actor.context.@this context)
    {
        var type = context.App.type.list[typeof(global::app.type.item.@bool.@this)];
        if (Expires is not { } expires) return new(false, type);
        var now = await (await context.Variable.Get("NowUtc")).Clr<System.DateTimeOffset>(System.DateTimeOffset.UtcNow);
        return new(now > expires.Value, type);
    }

    /// <summary>One step down: a signature says something only of a Data it verifies — the Data it is read off (its
    /// bearer) is verified first, and a verify that fails is the answer, never the member. Its signer, its times, its
    /// contracts and its hash are claims until then. Its time (<c>expires</c>, <c>expired</c>) is said of a late one too:
    /// a verify that answers Expired is checked first, before the bytes, so the time says the signature is no good, never
    /// that it is.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
    {
        var verified = await Verified(parent, key);
        var late = verified.Error?.Key == "Expired"
            && (string.Equals(key, nameof(Expires), System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, nameof(Expired), System.StringComparison.OrdinalIgnoreCase));
        if (!verified.Success && !late) return verified;
        return await base.Get(parent, key);
    }

    /// <summary>The signature read whole (<c>%x!signature%</c>) says what its members say, so it opens through the same
    /// door: the Data it is read off verifies first, and a verify that fails is the answer.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
    {
        if (await Verified(data, "signature") is { Success: false } refused) data.Fail(refused.Error!);
        return this;
    }

    // The verify of the Data this signature is read off (its bearer), as the one reading it asks
    private static async System.Threading.Tasks.ValueTask<global::app.data.@this> Verified(global::app.data.@this parent, string key)
    {
        if (parent.Parent is not { } bearer)
            return parent.Context.Error(new global::app.error.@this(
                $"a signature's {key} is read off the Data it signs (%x!signature.{key}%)", "SignatureInvalid", 400));
        return await new global::app.goal.step.action.composed.@this(
            new global::app.module.signing.verify(parent.Context) { Data = bearer }, parent.Context).Start(parent.Context);
    }

    /// <summary>Who signed: <c>%x!signature.identity%</c>, read only after the Data it signs verifies (as every member
    /// plang reads is). The Identity
    /// itself, so it compares by its key: just signed, the one that signed; read off the wire, the one its key names,
    /// holding no private key. A signature points at its signer, written by its key (<see cref="Write"/>).</summary>
    [global::app.LlmBuilder]
    public global::app.module.identity.Identity Identity { get; }

    /// <summary>The view the value is re-hashed in to verify it: the one its own type is written in (a snapshot's), else
    /// the one its origin says — plang's own store's, else the wire's.</summary>
    internal global::app.View Hashed
        => Data.Type?.View ?? (Origin.Value == global::app.type.item.signature.Origin.Stored ? global::app.View.Store : global::app.View.Out);

    /// <summary>Contracts asserted by this signature (e.g. <c>["C0"]</c>).</summary>
    public global::app.type.item.list.@this? Contracts { get; }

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
        global::app.type.item.list.@this? contracts = null,
        global::app.type.item.signature.Origin origin = global::app.type.item.signature.Origin.Signed,
        global::app.type.item.duration.@this? window = null)
        : this(type, value, algorithm, nonce, created, identity, hash, signature, expires, contracts, origin, window, new Arrival())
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
        : this(type, value, algorithm, nonce, created, identity, hash, null!, expires, contracts,
            global::app.type.item.signature.Origin.Signed, null, new Arrival())
        => Signature = sign(this);

    // Born holding the arrival it is a copy of — every Copy shares the one its first layer was born with.
    private @this(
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
        global::app.type.item.signature.Origin origin,
        global::app.type.item.duration.@this? window,
        Arrival arrival)
        : base(type)
    {
        _arrival = arrival;
        // a signature read live is good only for its window: without one it would never end, and verify could not
        // say how long its nonce is remembered
        if (origin == global::app.type.item.signature.Origin.Live && window == null)
            throw new global::app.error.AppException(new global::app.error.@this(
                "a signature read live needs the window it is good for (the signing setting's expiry)",
                "LiveSignatureNeedsWindow", 500));
        Origin = origin;
        Data = value;
        Algorithm = algorithm;
        Nonce = nonce;
        Created = created;
        Identity = identity;
        Hash = hash;
        Signature = signature;
        _expires = expires;
        Contracts = contracts;
        _window = window;
    }

    /// <summary>This layer over <paramref name="bearer"/> — the Data that holds it, as it is now. What verify re-hashes and
    /// what a write sends, so a bearer changed after signing is one the signature doesn't cover.</summary>
    internal @this Over(global::app.data.@this bearer)
        => new(Type, bearer, Algorithm, Nonce, Created, Identity, Hash, Signature, _expires, Contracts, Origin.Value, _window, _arrival);

    // The read this layer arrived by, shared by every copy of it: whether its nonce was presented, and the answer.
    private readonly Arrival _arrival;

    /// <summary>This arrival's nonce, presented once: the first caller runs <paramref name="add"/> (the atomic add of the
    /// nonce, true when it was not there); every later or concurrent caller — on this layer or any copy of it — awaits
    /// that same answer. A replayed arrival is a replay on every verify; one presented first, never one.</summary>
    internal System.Threading.Tasks.Task<bool> Present(System.Func<System.Threading.Tasks.Task<bool>> add) => _arrival.Present(add);

    // One read off the wire: its nonce's answer, settled once.
    private sealed class Arrival
    {
        private System.Threading.Tasks.Task<bool>? _presented;

        internal async System.Threading.Tasks.Task<bool> Present(System.Func<System.Threading.Tasks.Task<bool>> add)
        {
            var mine = new System.Threading.Tasks.TaskCompletionSource<bool>(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
            if (System.Threading.Interlocked.CompareExchange(ref _presented, mine.Task, null) is { } first) return await first;
            // an add that throws is every caller's answer, so none waits on it forever
            try { mine.SetResult(await add()); }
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
