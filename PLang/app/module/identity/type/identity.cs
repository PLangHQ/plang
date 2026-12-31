using app;
using app.Attributes;
using Encryption = global::app.module.crypto.type.encryption.@this;
using Signatures = global::app.type.item.signature.list.@this;

namespace app.module.identity;

/// <summary>
/// Represents a PLang identity: a name and an Ed25519 public key, and for the app's own its private key, saved with it in
/// the identity row. What finds an identity is its public key.
/// </summary>
[PlangType("identity")]
public sealed class Identity : global::app.type.item.@this, global::app.type.item.ICreate<Identity>,
    System.IEquatable<Identity>, global::app.module.setting.named.INamed<Identity>
{
    /// <summary>An identity, born holding <paramref name="type"/> — the app's identity.</summary>
    public Identity(global::app.type.@this type) : base(type) { }
    public Identity(string name, global::app.type.@this type) : base(type) { Name = name; }

    /// <summary>A new identity, holding its private key from its birth.</summary>
    internal Identity(string name, global::app.type.item.sensitive.@this? secret, global::app.type.@this type) : base(type)
    {
        Name = name;
        Secret = secret;
    }

    // the same identity, its key, secret and creation its own, born with the name
    Identity global::app.module.setting.named.INamed<Identity>.Rename(string name)
        => new(name, Secret, Type) { PublicKey = PublicKey, Created = Created };

    /// <summary>What the app calls the identity (e.g., "default", "work"). It never leaves the app: kept, never sent. Empty
    /// for one that isn't the app's. Set at birth only.</summary>
    [LlmBuilder, Store] public string Name { get; init; } = "";

    /// <summary>The Ed25519 public key, URL-safe base64 (- and _, no =) — what the identity is, used as it is as a path
    /// segment, a URL part or a file name. A key in the standard alphabet reads in that form. Set at birth only: it is
    /// what the identity is.</summary>
    [LlmBuilder, Out, Store] public string PublicKey
    {
        get => _publicKey;
        // a record may hold null there: as none
        init => _publicKey = (value ?? "").Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
    private string _publicKey = "";

    /// <summary>When this identity was created (UTC).</summary>
    [LlmBuilder, Store] public global::app.type.item.datetime.@this? Created { get; init; }

    /// <summary>The Ed25519 private key, base64, a secret: saved with the identity in its row, never written where a secret
    /// isn't kept, and shown as <c>****</c>. Null for an identity that isn't the app's (one read from a signature, a
    /// text).</summary>
    [Store, Sensitive] public global::app.type.item.sensitive.@this? Secret { get; init; }

    /// <summary><paramref name="data"/> signed by this identity: settled in <paramref name="view"/> (none: what crosses to
    /// others, which a secret inside stops), a step's literal opened when nobody has signed it and the view doesn't keep it as
    /// written, written once in that view, the bytes hashed and kept to be written out — and the signature, born with its bytes by this identity's key, set on that Data: the Data
    /// it signs, never a copy. <paramref name="expires"/> and <paramref name="contract"/> are opened here, where they are
    /// used. It is hashed with <paramref name="hash"/> (none: the app's signing setting's). It goes over what
    /// <paramref name="over"/> answers of the signatures the data holds, and in plang's own store over a record of the app's
    /// that holds the data under them; none given, it covers the data alone and they go. With
    /// no contract given it asserts what <paramref name="asserted"/> answers of the value. One with no private key here
    /// (another's, read off a signature) can't sign.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Sign(global::app.data.@this data, global::app.View? view,
        global::app.data.@this<global::app.type.item.duration.@this>? expires, global::app.data.@this<global::app.type.item.list.@this>? contract,
        global::app.actor.context.@this context, global::app.module.crypto.type.hash.kind.@this? hash = null,
        System.Func<Signatures, Signatures?>? over = null,
        System.Func<global::app.type.item.@this, System.Collections.Generic.IEnumerable<string>?>? asserted = null)
    {
        // an end or contracts given are read whole: one that doesn't read fails the signing with its own error, never
        // signing as if none were given
        return expires is { IsInitialized: true } ? await expires.Use(Contracted) : await Contracted(null);

        System.Threading.Tasks.Task<global::app.data.@this> Contracted(global::app.type.item.duration.@this? lasts)
            => contract is { IsInitialized: true }
                ? contract.Use(contracts => Lasting(lasts, contracts))
                : Signed(data, view, context, hash, lasts, asserted ?? (_ => null), over);

        async System.Threading.Tasks.Task<global::app.data.@this> Lasting(global::app.type.item.duration.@this? lasts,
            global::app.type.item.list.@this contracts)
        {
            // a contract goes out readable, so the signature is born with their letters: a secret stops the sign
            System.Collections.Generic.IEnumerable<string> words;
            try { words = await contracts.Words(context); }
            catch (global::app.type.item.sensitive.InsideException inside)
            {
                return context.Error(new global::app.error.@this(
                    $"a contract goes out readable in the signature, and one of these holds a secret: {inside.Error.Message}",
                    "SecretInContract", 400) { list = [inside.Error] });
            }
            catch (global::app.error.AppException exception) { return context.Error(exception.Error); }

            return await Signed(data, view, context, hash, lasts, _ => words, over);
        }
    }

    /// <summary><paramref name="data"/> under the signature the app sends or saves it with, settled in
    /// <paramref name="view"/>: over those on the data, whoever made them, and in place of the one it came in under. That one
    /// stays when it is the only one there is and somebody else's, since it says who wrote the data. One it made with its
    /// signature of the file the data came in is as that one: nobody else signed the data. Over an encrypted value it asserts
    /// what that one says: that the app closed it for itself.</summary>
    internal System.Threading.Tasks.Task<global::app.data.@this> Send(global::app.data.@this data, global::app.View view,
        global::app.actor.context.@this context)
        => Signed(data, view, context, null, null, value => value is Encryption { Asserted: { } asserted } ? [asserted] : null, signatures =>
            signatures.Sender is { } sender && sender.Identity.Equals(this) && signatures.Top is { Under: null } top
                && top.Identity.Equals(this) && top.Nonce.Equals(sender.Nonce) ? null : signatures);

    // the data signed: until it has lasted as long as it says (none: for good), asserting what `asserted` answers of the
    // value it holds, and over what `over` answers of the signatures on it. No `over`: it covers the data alone, and those
    // the data held go
    private async System.Threading.Tasks.Task<global::app.data.@this> Signed(global::app.data.@this data, global::app.View? view,
        global::app.actor.context.@this context, global::app.module.crypto.type.hash.kind.@this? hash,
        global::app.type.item.duration.@this? lasts,
        System.Func<global::app.type.item.@this, System.Collections.Generic.IEnumerable<string>?> asserted,
        System.Func<Signatures, Signatures?>? over)
    {
        if (Secret is not { } secret)
            return context.Error(new global::app.error.@this(
                $"The identity {PublicKey} has no private key in this app: it is not one of the app's identities.",
                "NoPrivateKey", 404));
        var (signer, missing) = context.App.Code.Get<global::app.module.signing.code.ISigning>();
        if (signer == null) return context.Error(missing!);

        // the machine's, never %NowUtc% and %GUID%, which a program can set
        var now = System.DateTimeOffset.UtcNow;
        var nonce = System.Guid.NewGuid().ToString();

        // the data as the view it is signed in takes it, settled once — plang's own store as written, anything that
        // crosses a copy of what it names: the variable changing afterwards changes nothing it holds
        global::app.data.@this settled;
        // whether the signature is over the app's own record in its store, which holds the data as those before it signed it
        var isStored = ReferenceEquals(view, global::app.View.Store);
        try
        {
            settled = await data.Settle(view ?? global::app.View.Use);
            // a file has the app's record when there is something about the value to say in it, around the value signed as it
            // is sent; with nothing to say it is written as a message
            var file = view is { Keeps: true } && ReferenceEquals(view.Shown, global::app.View.Out) ? view : null;
            // the view the data is signed in by itself
            var sent = file?.Sent ?? view;
            if (file != null && (settled.Type?.View != null
                || !settled.HasProperties && new global::app.data.inside.@this(settled, context).IsEmpty)) file = null;
            // content nobody has used yet says who signed it, and is read for them to stay
            if (over != null && settled.Signature == null
                && await settled.Peek().Fact(nameof(global::app.data.@this.Signature), settled) != null)
            {
                await settled.Value();
                if (!settled.Success) return context.Error(settled.Error!);
            }
            var signatures = settled.Signature;
            var under = signatures == null || over == null ? null
                : settled.Type?.View != null && await settled.Value() is global::app.snapshot.@this run
                    ? await run.Under(settled, signatures, over, context) : over(signatures);
            // as many as may stand on the data can be sent and encrypted: the signature of that lies over them, uncounted
            if (under != null && Signatures.Refusal(under.All.Length) is { } refused) return context.Error(refused);
            // one made for a row of plang's store is over what is about the value too, which only the app sees: it goes no
            // further
            if (under?.First is { } row && ReferenceEquals(row.View, global::app.View.Store)) under = settled.Signature = null;
            // the signatures it held are not this one's to cover, and an encrypted value that arrived in them is a value now:
            // both go before the hash is made of what will be written
            if (over == null || settled.Signature == null) settled.Signature = null;
            // written in the app's own record, the data is under those this one goes with and no other
            else if (isStored) settled.Signature = under == null ? null : new Signatures(under.Top, settled.Sender);
            // sending a value on doesn't use it, so content nobody has read crosses as it came. Only what a step wrote is
            // opened: nobody has signed it, and it is signed as the value it stands for, the form every later read of it
            // holds. What plang keeps stays as written
            if (settled.Signature == null && settled.Error == null && sent is not { Keeps: true }
                && settled.Peek() is global::app.type.item.source { IsBuilt: true })
            {
                await settled.Value();
                if (!settled.Success) return context.Error(settled.Error!);
            }
            var kind = hash ?? (await context.Setting.Get<global::app.module.signing.setting.@this>()).Hash.Value;
            // those under it go on over the bytes they signed, a secret's characters with them, so what is sent is asked for one
            // first: it stops the send, unless the step named it. A type written in its own view (a snapshot) leaves every
            // secret out
            if (under != null && sent is { Keeps: false } && settled.Type?.View == null)
            {
                var crossing = sent == global::app.View.Out ? global::app.View.Use : sent;
                await crossing.Look((global::app.type.item.@this?)settled.Error ?? settled.Peek(), context);
                if (settled.HasProperty) await crossing.Look(settled.Property, context);
            }
            // The signature is set on `settled` itself, which is the step's own Data when Settle answers it unchanged: no
            // other run holds it, since each run's Data is its own, over its own copy of the step's value
            // (type/property/this.cs, Data), and a variable set from another binds its own copy, so signing it in
            // place changes nothing another run or variable reads.
            var top = under?.Top;
            if (!isStored && (file == null || top == null))
            {
                var signature = top == null ? await Over(sent ?? global::app.View.Use) : Made(top.Digest(kind), top, null, sent);
                settled.Signature = new Signatures(signature, settled.Sender);
                top = signature;
            }
            if (isStored || file != null)
            {
                if (top != null) settled.Signature = new Signatures(top, settled.Sender);
                var signature = await Over(file ?? view!);
                settled.Signature = top == null ? new Signatures(signature) : new Signatures(top, signature);
            }
            return settled;

            // the signature over the record itself, written once: what is hashed is what is written
            async System.Threading.Tasks.Task<global::app.type.item.signature.@this> Over(global::app.View view)
            {
                using var stream = new System.IO.MemoryStream();
                await using (var utf8 = new System.Text.Json.Utf8JsonWriter(stream,
                    new System.Text.Json.JsonWriterOptions { MaxDepth = global::app.type.item.kind.json.Writer.Deepest + (top?.Chain.Length + 1 ?? 0) }))
                    await settled.Output(new global::app.type.item.wire.kind.plang.Writer(utf8, view, context), layer: true);
                var record = stream.ToArray();
                return Made(global::app.module.crypto.type.hash.@this.Of(record, kind), null, record, view);
            }
        }
        // a secret inside: the field, by the name the step gave what holds it
        catch (global::app.type.item.sensitive.InsideException inside)
        {
            return context.Error(inside.Of((await data.Follow(context)).Name).Error);
        }
        catch (global::app.error.AppException exception) { return context.Error(exception.Error); }

        // this identity's signature with that hash: over the one under it, or a record as it was written in view. All made
        // here are one act, with one nonce and time
        global::app.type.item.signature.@this Made(global::app.module.crypto.type.hash.@this digest,
            global::app.type.item.signature.@this? under, byte[]? record, global::app.View? view)
        {
            var datetime = context.App.type.list[typeof(global::app.type.item.datetime.@this)];
            var text = context.App.type.list[typeof(global::app.type.item.text.@this)];
            var binary = context.App.type.list[typeof(global::app.type.item.binary.@this)];
            try
            {
                return new global::app.type.item.signature.@this(
                    context.App.type.list["signature"].Kinded(signer.Name), settled,
                    new global::app.type.item.text.@this(signer.Name, text),
                    new global::app.type.item.text.@this(nonce, text),
                    new global::app.type.item.datetime.@this(now, datetime),
                    this, digest,
                    // a signer may be another's code, which can't open a secret: it is handed the key's characters
                    unsigned => signer.Sign(new global::app.type.item.binary.@this(unsigned.ToSigningBytes(), binary),
                        new global::app.type.item.text.@this(secret.Characters, text)),
                    lasts is { } duration ? new global::app.type.item.datetime.@this(now.Add(duration.Value), datetime) : null,
                    asserted(settled.Peek()) is not { } contract ? null : new global::app.type.item.signature.contract.@this(contract,
                        context.App.type.list[typeof(global::app.type.item.signature.contract.@this)]),
                    under, view, record);
            }
            // the key's math refuses a key that isn't one (NSec's own throw, which carries no Error)
            catch (System.Exception ex)
            {
                throw new global::app.error.AppException(global::app.error.ActionError.FromException(ex, "SigningError", 500));
            }
        }
    }

    /// <summary>What finds an identity: its public key, as text.</summary>
    internal override System.Threading.Tasks.ValueTask<global::app.type.item.@this?> Key(global::app.actor.context.@this context)
        => new(new global::app.type.item.text.@this(PublicKey, context.App.type.list[typeof(global::app.type.item.text.@this)]));

    /// <summary>String context returns the public key — %MyIdentity% in a string gives the public key.</summary>
    public override string ToString() => PublicKey;

    /// <summary>An identity in text is its public key, what it is: its name is whatever its app chose, and is reached by
    /// navigation (<c>%MyIdentity.Name%</c>).</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.item.text.Writer writer)
    {
        writer.String(PublicKey);
        return default;
    }

    /// <summary>Just above text (as tag is), so with a text on either side of <c>is</c> the identity drives: the text is
    /// read as a public key.</summary>
    public override int Rank => 120;

    /// <summary>An identity is its public key: two are the same when their keys are, exactly (a key's case is part of it).
    /// A text is read as a key (<see cref="Create(object?, global::app.type.@this)"/>); anything else is incomparable.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this item,
        global::app.actor.context.@this context)
    {
        if (Create(item, Type) is not { } identity) return new(global::app.data.Comparison.Incomparable);
        if (Equals(identity)) return new(global::app.data.Comparison.Equal);
        var order = string.CompareOrdinal(PublicKey, identity.PublicKey);
        // two with no key are not the same identity, and neither comes first
        return new(order < 0 ? global::app.data.Comparison.Less
            : order > 0 ? global::app.data.Comparison.Greater
            : global::app.data.Comparison.NotEqual);
    }

    /// <summary>Two identities are the same when their keys are, exactly; one with no key is the same as none.</summary>
    public bool Equals(Identity? other)
        => other is not null && PublicKey.Length > 0 && string.Equals(PublicKey, other.PublicKey, System.StringComparison.Ordinal);
    public override bool Equals(object? obj) => Equals(obj as Identity);
    public override int GetHashCode() => PublicKey.GetHashCode(System.StringComparison.Ordinal);
    public static bool operator ==(Identity? a, Identity? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(Identity? a, Identity? b) => !(a == b);

    /// <summary>An identity as <paramref name="raw"/> holds it: an identity itself, a text read as its public key, or a
    /// record, of which the public key alone is taken (a name in it is what somebody calls themselves); null for anything
    /// else.</summary>
    public static Identity? Create(object? raw, global::app.type.@this type) => raw switch
    {
        Identity identity => identity,
        global::app.type.item.text.@this text => new Identity(type) { PublicKey = text.ToString() },
        string key => new Identity(type) { PublicKey = key },
        global::app.type.item.dict.@this record when record.Has("publicKey") && record.Clr("publicKey", typeof(object)) is string { Length: > 0 } key
            => new Identity(type) { PublicKey = key },
        _ => null,
    };

    /// <summary>Why a record's identity is none, null when it is one: it has a public key.</summary>
    internal global::app.error.@this? Wrong => PublicKey.Length > 0 ? null
        : new global::app.error.@this("This record is no identity: it has no publicKey.", "CreateItemDeclined", 400);

    /// <summary>An identity as <paramref name="raw"/> holds it, for <paramref name="data"/>, which is told when it holds
    /// none.</summary>
    static Identity? global::app.type.item.ICreate<Identity>.Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        var types = data.Context.App.type.list;
        if (Create(raw, types[typeof(Identity)]) is { } identity) return identity;
        data.Fail(raw is global::app.type.item.dict.@this ? new Identity(types[typeof(Identity)]).Wrong! : new global::app.error.@this(
            $"%{data.Name}% holds a {(raw as global::app.type.item.@this)?.Type.Name ?? raw?.GetType().Name} — 'identity' cannot be created from it.",
            "CreateItemDeclined", 400));
        return null;
    }

    /// <summary>An identity from its <paramref name="record"/>, each member <paramref name="view"/> shows: from the app's
    /// own store all of it; from anywhere else its public key, so a name or a secret in what arrived is dropped. A record
    /// no identity can be made of (<see cref="Create(object?, global::app.type.@this)"/>) declines, whoever wrote it.</summary>
    internal static Identity Read(global::app.type.item.dict.@this record, global::app.actor.context.@this context, global::app.View view)
    {
        var type = context.App.type.list[typeof(Identity)];
        if (Create(record, type) is not { } identity) throw new global::app.error.DeclinedException(new Identity(type).Wrong!);
        return (Identity)((global::app.type.item.kind.reflection.@this)context.App.type.list["item"].kind["*"]!)
            .Read(record, identity, context, view);
    }
}
