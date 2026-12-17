using app;
using app.Attributes;

namespace app.module.identity;

/// <summary>
/// Represents a PLang identity: a name and an Ed25519 public key. The private key is no member it writes: the identity
/// holds it in memory, loaded on its first <see cref="Key"/> ask from the row the identity code keeps it in, so an
/// identity writes the same in every view and a step holding one never reaches its key.
/// </summary>
[PlangType("identity")]
public sealed class Identity : global::app.type.item.@this, global::app.type.item.ICreate<Identity>
{
    /// <summary>An identity, born holding <paramref name="type"/> — the app's identity.</summary>
    public Identity(global::app.type.@this type) : base(type) { }
    public Identity(string name, global::app.type.@this type) : base(type) { _name = name; }

    /// <summary>A new identity, holding its private key from its birth.</summary>
    internal Identity(string name, global::app.type.item.text.@this key, global::app.type.@this type) : base(type)
    {
        _name = name;
        _key = key;
    }

    /// <summary>The app's selected identity, <paramref name="actor"/>'s (the System's): born holding nothing, it loads
    /// itself in its actor on its first use — the identity code's default — and again when the app selects another
    /// (<see cref="Load"/>). Handing it over loads nothing.</summary>
    internal Identity(global::app.type.@this type, global::app.actor.@this actor) : base(type) => _actor = actor;

    // the actor whose selected identity this is, which it loads itself in; null for any other identity, which is what
    // it holds
    private readonly global::app.actor.@this? _actor;

    // the identity the app's selected one loaded, null until its first use
    private Identity? _stored;

    // what this identity is: itself, or for the app's selected identity, the one it loaded
    private Identity Stored => _actor == null ? this : _stored ??= Loaded();

    // the identity code's default, loaded on first use. Sync over async: an identity's members answer synchronously.
    private Identity Loaded()
    {
        var (code, missing) = _actor!.App.Code.Get<global::app.module.identity.code.IIdentity>();
        if (code == null) throw new global::app.error.AppException(missing!);
        var answer = code.Default(_actor.Context).GetAwaiter().GetResult();
        // another app's selected identity (a sub app's maker's) is what it loaded
        return (answer.Peek() as Identity)?.Stored ?? throw new global::app.error.AppException(answer.Error
            ?? new global::app.error.@this("the app's identity could not be loaded", "IdentityUnloaded", 500));
    }

    /// <summary>The app's selected identity takes <paramref name="stored"/> as what it is; null loads it again on its next
    /// use. Any other identity is what it holds, and takes nothing.</summary>
    internal void Load(Identity? stored)
    {
        if (_actor != null) _stored = stored?.Stored;
    }

    /// <summary>Identity name (e.g., "default", "work").</summary>
    [LlmBuilder, Out, Store] public string Name
    {
        get => Stored._name;
        set => Stored._name = value;
    }
    private string _name = "Identity";

    /// <summary>The Ed25519 public key, URL-safe base64 (- and _, no =) — what the identity is, used as it is as a path
    /// segment, a URL part or a file name. A key in the standard alphabet reads in that form.</summary>
    [LlmBuilder, Out, Store] public string PublicKey
    {
        get => Stored._publicKey;
        set => Stored._publicKey = value.Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
    private string _publicKey = "";

    /// <summary>When this identity was created (UTC).</summary>
    [LlmBuilder, Store] public DateTimeOffset Created
    {
        get => Stored._created;
        set => Stored._created = value;
    }
    private DateTimeOffset _created;

    // the private key, in memory only: base64, Ed25519
    private global::app.type.item.text.@this? _key;

    /// <summary>The private key, loaded on its first ask from the row the identity code keeps it in. An identity with no
    /// key row (one stored before keys had their own, or another app's) answers an error naming it.</summary>
    internal async System.Threading.Tasks.ValueTask<data.@this<global::app.type.item.text.@this>> Key(global::app.actor.context.@this context)
    {
        var stored = Stored;
        if (stored._key is { } key) return context.Ok(key);
        var (code, missing) = context.App.Code.Get<global::app.module.identity.code.IIdentity>();
        if (code == null) return context.Error<global::app.type.item.text.@this>(missing!);
        var answer = await code.Key(stored, context);
        if (answer.Peek() is global::app.type.item.text.@this loaded) stored._key = loaded;
        return answer;
    }

    /// <summary>String context returns the public key — %MyIdentity% in a string gives the public key.</summary>
    public override string ToString() => PublicKey;

    /// <summary>Just above text (as tag is), so with a text on either side of <c>is</c> the identity drives: the text is
    /// read as a public key.</summary>
    public override int Rank => 120;

    /// <summary>An identity is its public key: two are the same when their keys are, exactly (a key's case is part of it).
    /// A text is read as a key (<see cref="Create(object?, global::app.type.@this)"/>); anything else is incomparable.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this item,
        global::app.actor.context.@this context)
    {
        if (Create(item, Type) is not { } identity) return new(global::app.data.Comparison.Incomparable);
        var c = string.CompareOrdinal(PublicKey, identity.PublicKey);
        return new(c < 0 ? global::app.data.Comparison.Less
            : c > 0 ? global::app.data.Comparison.Greater
            : global::app.data.Comparison.Equal);
    }

    /// <summary>An identity as <paramref name="raw"/> holds it: an identity itself, or a text read as its public key;
    /// null for anything else.</summary>
    public static Identity? Create(object? raw, global::app.type.@this type) => raw switch
    {
        Identity identity => identity,
        global::app.type.item.text.@this text => new Identity(type) { PublicKey = text.ToString() },
        string key => new Identity(type) { PublicKey = key },
        _ => null,
    };
}
