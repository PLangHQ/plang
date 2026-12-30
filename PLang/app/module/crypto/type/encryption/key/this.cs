using System.Buffers.Text;
using System.Security.Cryptography;
using app.Attributes;
using app.module.crypto.code;
using Binary = global::app.type.item.binary.@this;
using Sensitive = global::app.type.item.sensitive.@this;

namespace app.module.crypto.type.encryption.key;

/// <summary>
/// An encryption key: one of the app's, by the name a step gives it (<c>encrypt %order% with key 'work'</c>), or a
/// friend's, which is its public half alone. One of the app's has two secrets: its own part, for what the app keeps for
/// itself, and the secret half of a pair, for what a friend closes with the public half. Both are kept as its lock closed
/// them. What finds a key is its public half.
/// </summary>
[PlangType("encryption.key")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, System.IEquatable<@this>,
    global::app.module.setting.named.INamed<@this>
{
    /// <summary>A key, born holding <paramref name="type"/> — the app's.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    // the same key under name, its secrets as given
    private @this(@this key, string name, Sensitive? secret, Sensitive? privateKey) : base(key.Type)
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

    /// <summary>What a value closed with the key's own part says it was closed with: random, and it says nothing about the
    /// key. Kept, never sent.</summary>
    [LlmBuilder, Store] public string Id { get; init; } = "";

    /// <summary>The kind of pair the public half is of: a half of one kind closes nothing for another, though they look the
    /// same.</summary>
    [Out, Store] public string Algorithm { get; init; } = "";

    /// <summary>The public half of the pair, URL-safe base64 (- and _, no =): what a friend closes with. One in the standard
    /// alphabet reads in that form.</summary>
    [LlmBuilder, Out, Store] public string PublicKey
    {
        get => _publicKey;
        init => _publicKey = value.Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
    private string _publicKey = "";

    /// <summary>The name of the lock that closed the two secrets, the only one that opens them.</summary>
    [Store] public string Lock { get; init; } = "";

    /// <summary>When the key was made (UTC).</summary>
    [LlmBuilder, Store] public global::app.type.item.datetime.@this? Created { get; init; }

    /// <summary>The key's own part, as its lock closed it. Null for a public half alone.</summary>
    [Store, Sensitive] public Sensitive? Secret { get; init; }

    /// <summary>The secret half of the pair, as its lock closed it. Null for a public half alone.</summary>
    [Store, Sensitive] public Sensitive? PrivateKey { get; init; }

    /// <summary>The public half alone: a key that closes for this app, with no name and no secret.</summary>
    internal @this Public => new(Type) { Id = Id, Algorithm = Algorithm, PublicKey = PublicKey };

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
    // is kept, and which of its secrets it is, each after its length, so no two sets of them are ever the same bytes. The
    // first is the form's version. A public half swapped in the saved row opens neither secret
    private Binary Bound(string part)
    {
        var utf8 = System.Text.Encoding.UTF8;
        using var bytes = new System.IO.MemoryStream();
        foreach (var field in (byte[][])[utf8.GetBytes("plang encryption.key 1"), utf8.GetBytes(Lock), utf8.GetBytes(Id),
            utf8.GetBytes(Algorithm), SHA256.HashData(utf8.GetBytes(PublicKey)), utf8.GetBytes(part)])
        {
            var length = new byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(length, field.Length);
            bytes.Write(length);
            bytes.Write(field);
        }
        return bytes.ToArray();
    }

    // closed bytes as the key keeps them
    private Sensitive Written(Binary closed, actor.context.@this context)
        => new(Base64Url.EncodeToString(closed.Value), context.App.type.list[typeof(Sensitive)]);

    // the same key, its id, lock, halves and creation its own, born with the name
    @this global::app.module.setting.named.INamed<@this>.Rename(string name) => new(this, name, Secret, PrivateKey);

    /// <summary>What finds a key: its public half, as text.</summary>
    internal override System.Threading.Tasks.ValueTask<global::app.type.item.@this?> Key(actor.context.@this context)
        => new(new global::app.type.item.text.@this(PublicKey, context.App.type.list[typeof(global::app.type.item.text.@this)]));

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
        if (raw is @this key) return key;
        var types = data.Context.App.type.list;
        if (raw is global::app.type.item.text.@this name) return new @this(types[typeof(@this)]) { Name = name.ToString() };
        if (raw is global::app.type.item.dict.@this record)
        {
            try { return Read(record, data.Context, global::app.View.Out); }
            catch (global::app.error.DeclinedException declined)
            {
                data.Fail(declined.Error);
                return null;
            }
        }
        data.Fail(new global::app.error.@this(
            $"%{data.Name}% holds a {(raw as global::app.type.item.@this)?.Type.Name ?? raw?.GetType().Name}: an encryption key is named by a text, or is one a variable holds.",
            "CreateItemDeclined", 400));
        return null;
    }

    /// <summary>A key from its <paramref name="record"/>, each member <paramref name="view"/> shows: from the app's own
    /// store all of it; from anywhere else its public half, so a name or a secret in what arrived is dropped. A record that
    /// holds no public half is declined, and says what is wrong: it is never a key with nothing in it.</summary>
    internal static @this Read(global::app.type.item.dict.@this record, actor.context.@this context, global::app.View view)
    {
        var key = (@this)((global::app.type.item.kind.reflection.@this)context.App.type.list["item"].kind["*"]!)
            .Read(record, new @this(context.App.type.list[typeof(@this)]), context, view);
        if (key.Wrong is not { } wrong) return key;
        throw new global::app.error.DeclinedException(new global::app.error.@this(
            $"This record is no encryption key: {wrong}.", "CreateItemDeclined", 400));
    }

    // what is wrong with the public half, null when it is one: of a kind plang knows, written as base64url writes it, as
    // long as its kind's
    private string? Wrong
    {
        get
        {
            if (PublicKey.Length == 0) return "it has no publicKey";
            if (Algorithm != pair.@this.Algorithm) return $"its algorithm must name a kind of key plang knows, which is {pair.@this.Algorithm}";
            if (!Base64Url.IsValid(PublicKey, out var length)) return "its publicKey isn't base64url";
            if (length != pair.@this.Size) return $"its publicKey is {length} bytes, and one of {pair.@this.Algorithm} is {pair.@this.Size}";
            return Base64Url.EncodeToString(Base64Url.DecodeFromChars(PublicKey)) == PublicKey ? null : "its publicKey isn't written as base64url writes it";
        }
    }
}
