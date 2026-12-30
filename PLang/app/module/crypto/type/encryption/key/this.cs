using System.Buffers.Text;
using System.Security.Cryptography;
using app.Attributes;
using app.module.crypto.code;
using Binary = global::app.type.item.binary.@this;
using Encryption = global::app.module.crypto.type.encryption.@this;
using Identity = global::app.module.identity.Identity;
using Sensitive = global::app.type.item.sensitive.@this;

namespace app.module.crypto.type.encryption.key;

/// <summary>
/// An encryption key: one of the app's, by the name a step gives it (<c>encrypt %order% with key 'work'</c>), or a
/// friend's, which is its public half alone. One of the app's has two secrets: one of its own making, for what the app keeps
/// for itself, and the secret half of a pair, for what a friend closes with the public half. Both are kept as its lock closed
/// them.
/// </summary>
[PlangType("encryption.key")]
public class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, System.IEquatable<@this>,
    global::app.module.setting.named.INamed<@this>
{
    /// <summary>A key, born holding <paramref name="type"/> — the app's.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>The same key under <paramref name="name"/>, its secrets as given.</summary>
    private protected @this(@this key, string name, Sensitive? secret, Sensitive? privateKey) : base(key.Type)
    {
        Name = name;
        Id = key.Id;
        Lock = key.Lock;
        Algorithm = key.Algorithm;
        PublicKey = key.PublicKey;
        Created = key.Created;
        Secret = secret;
        PrivateKey = privateKey;
    }

    /// <summary>A structure, not a single-token leaf.</summary>
    public override bool IsLeaf => false;

    /// <summary>What the app calls the key. It never leaves the app: kept, never sent.</summary>
    [LlmBuilder, Store]
    public string Name { get; init; } = "";

    /// <summary>What a value closed with the key's secret says it was closed with: random, and it says nothing about the
    /// key: <see cref="IdLength"/> bytes, base64url. Kept, never sent.</summary>
    [LlmBuilder, Store] public string Id { get; init; } = "";

    /// <summary>How many bytes an id is.</summary>
    internal const int IdLength = 16;

    /// <summary>The kind of pair the public half is of: a half of one kind closes nothing for another, though they look the
    /// same.</summary>
    [Out, Store] public string Algorithm { get; init; } = "";

    /// <summary>The public half of the pair, URL-safe base64 (- and _, no =): what a friend closes with. One in the standard
    /// alphabet reads in that form.</summary>
    [LlmBuilder, Out, Store] public string PublicKey
    {
        get => _publicKey;
        // a record may hold null there: as none
        init => _publicKey = (value ?? "").Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
    private string _publicKey = "";

    /// <summary>The name of the lock that closed the two secrets, the only one that opens them.</summary>
    [Store] public string Lock { get; init; } = "";

    /// <summary>When the key was made (UTC).</summary>
    [LlmBuilder, Store] public global::app.type.item.datetime.@this? Created { get; init; }

    /// <summary>What closes for the app itself, as its lock closed it. Null for a public half alone.</summary>
    [Store, Sensitive] public Sensitive? Secret { get; init; }

    /// <summary>The secret half of the pair, as its lock closed it. Null for a public half alone.</summary>
    [Store, Sensitive] public Sensitive? PrivateKey { get; init; }

    /// <summary>The public half alone: a key that closes for this app, with no name and no secret.</summary>
    internal @this Public => new Public(Type) { Id = Id, Algorithm = Algorithm, PublicKey = PublicKey };

    /// <summary>The SHA-256 of the public half's bytes: which key a value is for.</summary>
    private protected byte[] Hash => SHA256.HashData(Base64Url.DecodeFromChars(PublicKey));

    /// <summary>What the signature inside a value closed for this key's public half asserts: that it was written for this
    /// one.</summary>
    internal string Contract => $"{Encryption.Contract} for {Base64Url.EncodeToString(Hash)}";

    /// <summary>The view a Data closed with this key is written in: what the app keeps for itself is written as its store
    /// writes it.</summary>
    internal virtual global::app.View View => global::app.View.Store;

    /// <summary>What the signature inside asserts; null for nothing.</summary>
    internal virtual data.@this<global::app.type.item.list.@this>? Contracts(actor.context.@this context) => null;

    /// <summary>This key holding <paramref name="secret"/> and <paramref name="privateKey"/>, each closed by
    /// <paramref name="lock"/>; why, when the lock can't close one. The bytes given are wiped, whatever the answer.</summary>
    internal async Task<data.@this<@this>> Close(ILock @lock, byte[] secret, byte[] privateKey, actor.context.@this context)
    {
        try
        {
            return data.@this<@this>.From(await (await @lock.Close(secret, Bound("secret"), context)).Use(async first =>
                await (await @lock.Close(privateKey, Bound("privateKey"), context)).Use(second =>
                    Task.FromResult<data.@this>(context.Ok<@this>(new(this, Name, Written(first, context), Written(second, context)))))));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
            CryptographicOperations.ZeroMemory(privateKey);
        }
    }

    // what a lock binds a secret to: the lock's name, this key's id, its pair's kind, the SHA-256 of its public half as it
    // is kept, and which of its secrets it is. A public half swapped in the saved row opens neither secret
    private Binary Bound(string part)
    {
        var utf8 = System.Text.Encoding.UTF8;
        return new bound.@this("plang encryption.key 1", utf8.GetBytes(Lock), utf8.GetBytes(Id), utf8.GetBytes(Algorithm),
            SHA256.HashData(utf8.GetBytes(PublicKey)), utf8.GetBytes(part)).Bytes;
    }

    /// <summary><paramref name="plain"/>, signed by <paramref name="identity"/>, closed with this key by
    /// <paramref name="algorithm"/>. An algorithm this machine can't do is never replaced by another; what is too big to be
    /// opened again is never closed.</summary>
    internal async Task<data.@this<Encryption>> Encrypt(byte[] plain, Identity identity, kind.@this algorithm, actor.context.@this context)
    {
        if (!algorithm.IsSupported)
            return context.Error<Encryption>(new global::app.error.ActionError(
                $"This machine can't do {algorithm.Name}: nothing was encrypted.", "AlgorithmNotSupported", 400));
        var closed = await Closed(plain, identity, algorithm, context);
        if (await closed.Value() is not { } encryption) return closed;
        var setting = await context.Setting.Get<global::app.module.crypto.setting.@this>();
        return !encryption.IsOver(setting) ? closed : context.Error<Encryption>(new global::app.error.ActionError(
            $"Encrypted, the value is bigger than %!crypto.setting.max% ({setting.Max}), so it could never be decrypted: nothing was encrypted.",
            "EncryptionTooBig", 400));
    }

    /// <summary><paramref name="plain"/> closed with this key's secret, for the app itself. A key that is archived, or
    /// whose lock isn't the one the crypto setting names, only opens.</summary>
    private protected virtual async Task<data.@this<Encryption>> Closed(byte[] plain, Identity identity, kind.@this algorithm,
        actor.context.@this context)
    {
        var setting = await context.Setting.Get<global::app.module.crypto.setting.@this>();
        var keys = await context.App.actor.list.System.Setting.Get<global::app.module.key.setting.@this>();
        if (keys.IsArchived(this))
            return context.Error<Encryption>(new global::app.error.ActionError(
                $"The encryption key '{Name}' is archived: it decrypts what it encrypted, and encrypts nothing new.", "ArchivedKey", 400));
        var named = await setting.Lock.Letters(context);
        if (!string.Equals(Lock, named, System.StringComparison.OrdinalIgnoreCase))
            return context.Error<Encryption>(new global::app.error.ActionError(
                $"The encryption key '{Name}' is closed by the lock '{Lock}', and %!crypto.setting.lock% names '{named}': "
                + "it decrypts what it encrypted, and encrypts nothing new. Make another key.", "KeyLockNotInUse", 400));

        return data.@this<Encryption>.From(await (await Open(Secret!, "secret", context)).Use(secret =>
        {
            var salt = RandomNumberGenerator.GetBytes(encryption.Secret.SaltLength);
            var nonce = RandomNumberGenerator.GetBytes(algorithm.Nonce);
            var derived = Derived(secret.Value, salt, algorithm.Name);
            CryptographicOperations.ZeroMemory(secret.Value);
            var type = context.App.type.list[typeof(Encryption)].Kinded(algorithm.Name);
            try
            {
                return Task.FromResult<data.@this>(context.Ok<Encryption>(new Secret(type, Id, salt, nonce,
                    value => algorithm.Encrypt(derived, nonce, value.Bound, plain))));
            }
            finally { CryptographicOperations.ZeroMemory(derived); }
        }));
    }

    /// <summary>What this key's secret closed in <paramref name="value"/>, open; null when it doesn't open: the lock is
    /// not loaded or refuses, the algorithm is none this app has, or the bytes aren't what this key closed.</summary>
    internal async Task<byte[]?> Decrypt(Secret value, actor.context.@this context)
    {
        if (value.Type.kind is not kind.@this { IsSupported: true } algorithm) return null;
        if (await (await Open(Secret!, "secret", context)).Value() is not { } secret) return null;
        var derived = Derived(secret.Value, Base64Url.DecodeFromChars(value.Salt), algorithm.Name);
        CryptographicOperations.ZeroMemory(secret.Value);
        try { return algorithm.Decrypt(derived, Base64Url.DecodeFromChars(value.Nonce), value.Bound, value.Closed); }
        finally { CryptographicOperations.ZeroMemory(derived); }
    }

    /// <summary>What was closed in <paramref name="value"/> with the public half of this key's pair, open; null when it
    /// doesn't open, as above, or was closed for another pair: its check says so before a closed byte is read.</summary>
    internal async Task<byte[]?> Decrypt(XWing value, actor.context.@this context)
    {
        if (value.Type.kind is not kind.@this { IsSupported: true } algorithm) return null;
        if (await (await Open(PrivateKey!, "privateKey", context)).Value() is not { } secret) return null;
        var shared = new pair.@this([], secret.Value).Decrypt(Base64Url.DecodeFromChars(value.Ciphertext));
        CryptographicOperations.ZeroMemory(secret.Value);
        if (shared == null) return null;
        var derived = Derived(shared, algorithm.Name);
        try
        {
            return CryptographicOperations.FixedTimeEquals(Check(shared, algorithm.Name), Base64Url.DecodeFromChars(value.Check))
                ? algorithm.Decrypt(derived, Base64Url.DecodeFromChars(value.Nonce), value.Bound, value.Closed) : null;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(shared);
            CryptographicOperations.ZeroMemory(derived);
        }
    }

    // one of this key's secrets, opened by the lock that closed it
    private async Task<data.@this<Binary>> Open(Sensitive closed, string part, actor.context.@this context)
    {
        var (@lock, missing) = context.App.Code.Get<ILock>(Lock);
        if (@lock == null)
            return context.Error<Binary>(new global::app.error.ActionError(
                $"no lock named '{Lock}' is loaded, and only it opens the encryption key '{Name}'", "LockNotLoaded", 404) { list = [missing!] });
        return await @lock.Open(Base64Url.DecodeFromChars(closed.Characters), Bound(part), context);
    }

    // a key for one value alone: the secret is never used as it is, so no two algorithms or uses share one
    private byte[] Derived(byte[] secret, byte[] salt, string algorithm)
    {
        var utf8 = System.Text.Encoding.UTF8;
        var info = new bound.@this("plang encryption key 1", utf8.GetBytes(algorithm), utf8.GetBytes(encryption.Secret.Word));
        return HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, 32, salt, info.Bytes);
    }

    /// <summary>The key for the one value closed for this public half with the secret <paramref name="shared"/>, which X-Wing
    /// makes new for each, so it needs no salt.</summary>
    private protected byte[] Derived(byte[] shared, string algorithm) => Derived("plang encryption key 1", shared, algorithm, 32);

    /// <summary>What tells that <paramref name="shared"/> is the secret a value was closed with.</summary>
    private protected byte[] Check(byte[] shared, string algorithm)
        => Derived("plang encryption check 1", shared, algorithm, XWing.CheckLength);

    private byte[] Derived(string form, byte[] shared, string algorithm, int length)
    {
        var utf8 = System.Text.Encoding.UTF8;
        var info = new bound.@this(form, utf8.GetBytes(algorithm), utf8.GetBytes(XWing.Word), Hash);
        return HKDF.DeriveKey(HashAlgorithmName.SHA256, shared, length, info: info.Bytes);
    }

    // closed bytes as the key keeps them
    private Sensitive Written(Binary closed, actor.context.@this context)
        => new(Base64Url.EncodeToString(closed.Value), context.App.type.list[typeof(Sensitive)]);

    // the same key, its id, lock, halves and creation its own, born with the name
    @this global::app.module.setting.named.INamed<@this>.Rename(string name) => new(this, name, Secret, PrivateKey);

    /// <summary>Whether <paramref name="view"/> shows a key's name: where it does, a text is the name of one of the app's
    /// keys; where it doesn't, no name is written, and none is taken.</summary>
    internal bool IsNamed(global::app.View view) => view.Shows(GetType().GetProperty(nameof(Name))!, tagged: true);

    /// <summary>A key is written whole, its members as the view shows them. One held by its name alone is that name, where
    /// the view shows it; anywhere else it stops the write: it has no public half to give.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        if (PublicKey.Length > 0) return Members(writer);
        if (!IsNamed(writer.View))
            throw new global::app.error.AppException(new global::app.error.@this(
                $"The encryption key '{Name}' is held by its name alone, and a name never leaves the app: get the key first, "
                + "then its public half is what is sent.", "KeyIsAName", 400));
        writer.String(Name);
        return default;
    }

    /// <summary>Two keys are equal or not: neither comes first. Anything that is no key is incomparable.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this item,
        actor.context.@this context)
        => new(item is not @this key ? global::app.data.Comparison.Incomparable
            : Equals(key) ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual);

    /// <summary>Two keys are the same when their public halves are, exactly; one with none is the same as no other.</summary>
    public bool Equals(@this? other)
        => ReferenceEquals(this, other) || (other is not null && PublicKey.Length > 0
            && string.Equals(PublicKey, other.PublicKey, System.StringComparison.Ordinal));
    public override bool Equals(object? obj) => Equals(obj as @this);
    public override int GetHashCode() => PublicKey.GetHashCode(System.StringComparison.Ordinal);

    /// <summary>A key as <paramref name="raw"/> holds it: a key itself, a text read as the name of one of the app's, or a
    /// record, of which a program's gives the public half alone; anything else is refused.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this) return (@this)raw;
        var types = data.Context.App.type.list;
        if (raw is global::app.type.item.text.@this name) return new @this(types[typeof(@this)]) { Name = name.ToString() };
        if (raw is global::app.type.item.dict.@this record)
        {
            var key = new Public(types[typeof(@this)])
            {
                Algorithm = record.Get<global::app.type.item.text.@this>("algorithm", data.Context)?.ToString() ?? "",
                PublicKey = record.Get<global::app.type.item.text.@this>("publicKey", data.Context)?.ToString() ?? "",
            };
            if (key.Wrong is not { } wrong) return key;
            data.Fail(wrong);
            return null;
        }
        data.Fail(new global::app.error.@this(
            $"%{data.Name}% holds a {(raw as global::app.type.item.@this)?.Type.Name ?? raw?.GetType().Name}: an encryption key is named by a text, or is one a variable holds.",
            "CreateItemDeclined", 400));
        return null;
    }

    /// <summary>A key from its <paramref name="record"/>, each member <paramref name="view"/> shows: from the app's own
    /// store all of it; from anywhere else its public half, so a name or a secret in what arrived is dropped. Whether it is
    /// one is <see cref="Wrong"/>'s.</summary>
    internal static @this Read(global::app.type.item.dict.@this record, actor.context.@this context, global::app.View view)
    {
        var key = (@this)((global::app.type.item.kind.reflection.@this)context.App.type.list["item"].kind["*"]!)
            .Read(record, new @this(context.App.type.list[typeof(@this)]), context, view);
        return key.Secret == null ? new Public(key) : key;
    }

    /// <summary>Why a record's key is none, null when it is one: its public half is of a kind plang knows, written as
    /// base64url writes it, as long as its kind's.</summary>
    internal global::app.error.@this? Wrong
    {
        get
        {
            string? why = null;
            if (PublicKey.Length == 0) why = "it has no publicKey";
            else if (Algorithm != pair.@this.Algorithm) why = $"its algorithm must name a kind of key plang knows, which is {pair.@this.Algorithm}";
            else if (!Base64Url.IsValid(PublicKey, out var length)) why = "its publicKey isn't base64url";
            else if (length != pair.@this.Size) why = $"its publicKey is {length} bytes, and one of {pair.@this.Algorithm} is {pair.@this.Size}";
            else if (Base64Url.EncodeToString(Base64Url.DecodeFromChars(PublicKey)) != PublicKey) why = "its publicKey isn't written as base64url writes it";
            return why == null ? null
                : new global::app.error.@this($"This record is no encryption key: {why}.", "CreateItemDeclined", 400);
        }
    }
}
