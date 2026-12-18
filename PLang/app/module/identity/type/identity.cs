using app;
using app.Attributes;

namespace app.module.identity;

/// <summary>
/// Represents a PLang identity: a name and an Ed25519 public key, and for the app's own its private key, saved with it in
/// the identity row. What finds an identity is its public key.
/// </summary>
[PlangType("identity")]
public sealed class Identity : global::app.type.item.@this, global::app.type.item.ICreate<Identity>,
    System.IEquatable<Identity>
{
    /// <summary>An identity, born holding <paramref name="type"/> — the app's identity.</summary>
    public Identity(global::app.type.@this type) : base(type) { }
    public Identity(string name, global::app.type.@this type) : base(type) { Name = name; }

    /// <summary>A new identity, holding its private key from its birth.</summary>
    internal Identity(string name, global::app.type.item.text.@this? secret, global::app.type.@this type) : base(type)
    {
        Name = name;
        Secret = secret;
    }

    /// <summary><paramref name="identity"/> under <paramref name="name"/>: the same identity, its key, secret and creation
    /// its own, born with the name.</summary>
    internal Identity(Identity identity, string name) : this(name, identity.Secret, identity.Type)
    {
        PublicKey = identity.PublicKey;
        Created = identity.Created;
    }

    /// <summary>Identity name (e.g., "default", "work"). Set at birth only.</summary>
    [LlmBuilder, Out, Store] public string Name { get; init; } = "Identity";

    /// <summary>The Ed25519 public key, URL-safe base64 (- and _, no =) — what the identity is, used as it is as a path
    /// segment, a URL part or a file name. A key in the standard alphabet reads in that form. Set at birth only: it is
    /// what the identity is.</summary>
    [LlmBuilder, Out, Store] public string PublicKey
    {
        get => _publicKey;
        init => _publicKey = value.Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
    private string _publicKey = "";

    /// <summary>When this identity was created (UTC).</summary>
    [LlmBuilder, Store] public global::app.type.item.datetime.@this? Created { get; init; }

    /// <summary>The Ed25519 private key, base64: saved with the identity in its row, never written where a secret isn't
    /// kept. Null for an identity that isn't the app's (one read from a signature, a text).</summary>
    [Store, Sensitive] public global::app.type.item.text.@this? Secret { get; init; }

    /// <summary>What finds an identity: its public key, as text.</summary>
    internal override System.Threading.Tasks.ValueTask<global::app.type.item.@this?> Key(global::app.actor.context.@this context)
        => new(new global::app.type.item.text.@this(PublicKey, context.App.type.list[typeof(global::app.type.item.text.@this)]));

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
