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

    /// <summary>The app's selected identity: born holding nothing, it loads itself once, on its first use through one of
    /// its async doors (<see cref="Key"/>, a compare, a write, a member read by name), from the identity code's default as
    /// the asker's app has it; from then on it is fixed. Handing it over loads nothing. <paramref name="selected"/> false
    /// is an identity holding what it is from its birth.</summary>
    internal Identity(global::app.type.@this type, bool selected) : base(type) => _selected = selected;

    // the app's selected identity, which loads what it is; any other holds it from its birth
    private readonly bool _selected;

    // the selected identity's one load, null until its first use (and again after a load that failed)
    private System.Threading.Tasks.Task<global::app.error.@this?>? _load;

    /// <summary>Loads the app's selected identity once, in <paramref name="context"/>'s app: the identity code's default,
    /// asked as the System. Null when loaded; else why it could not be. Any other identity is loaded already.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.error.@this?> Load(global::app.actor.context.@this context)
    {
        if (!_selected) return null;
        var load = _load;
        if (load == null)
        {
            // one load: of two first asks at once, the one that sets it starts it and the other awaits it, so a load that
            // started later never replaces the one a first run's Take marked loaded
            var start = new System.Threading.Tasks.Task<System.Threading.Tasks.Task<global::app.error.@this?>>(() => From(context));
            var started = start.Unwrap();
            load = System.Threading.Interlocked.CompareExchange(ref _load, started, null) ?? started;
            if (ReferenceEquals(load, started)) start.RunSynchronously();
        }
        var error = await load;
        if (error != null) _load = null;
        return error;
    }

    // what the app's selected identity is: the identity code's default, taken; its key loads on its first ask from the
    // asker's app's key row when the default doesn't hold it
    private async System.Threading.Tasks.Task<global::app.error.@this?> From(global::app.actor.context.@this context)
    {
        var (code, missing) = context.App.Code.Get<global::app.module.identity.code.IIdentity>();
        if (code == null) return missing;
        var answer = await code.Default(context.App.actor.list.System.Context);
        if (answer.Peek() is not Identity identity)
            return answer.Error ?? new global::app.error.@this("the app's identity could not be loaded", "IdentityUnloaded", 500);
        Take(identity);
        return null;
    }

    /// <summary>This identity becomes <paramref name="made"/>: its facts and its key, and it is loaded from here. A first
    /// run's identity is taken before its row is signed and saved, so the signing finds its key held.</summary>
    internal void Take(Identity made)
    {
        _name = made._name;
        _publicKey = made._publicKey;
        _created = made._created;
        _key = made._key;
        _load = System.Threading.Tasks.Task.FromResult<global::app.error.@this?>(null);
    }

    // a fact of this identity: an unloaded selected identity read by a member that cannot load it is plang broken
    private T Fact<T>(T value) => !_selected || _load is { IsCompletedSuccessfully: true, Result: null }
        ? value
        : throw new System.InvalidOperationException("the app's identity was read before it loaded: it loads through its async doors");

    /// <summary>Identity name (e.g., "default", "work").</summary>
    [LlmBuilder, Out, Store] public string Name
    {
        get => Fact(_name);
        set => _name = value;
    }
    private string _name = "Identity";

    /// <summary>The Ed25519 public key, URL-safe base64 (- and _, no =) — what the identity is, used as it is as a path
    /// segment, a URL part or a file name. A key in the standard alphabet reads in that form.</summary>
    [LlmBuilder, Out, Store] public string PublicKey
    {
        get => Fact(_publicKey);
        set => _publicKey = value.Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
    private string _publicKey = "";

    /// <summary>When this identity was created (UTC).</summary>
    [LlmBuilder, Store] public DateTimeOffset Created
    {
        get => Fact(_created);
        set => _created = value;
    }
    private DateTimeOffset _created;

    // the private key, in memory only: base64, Ed25519
    private global::app.type.item.text.@this? _key;

    /// <summary>The private key, loaded on its first ask from the row the identity code keeps it in. An identity with no
    /// key row (one stored before keys had their own, or another app's) answers an error naming it.</summary>
    internal async System.Threading.Tasks.ValueTask<data.@this<global::app.type.item.text.@this>> Key(global::app.actor.context.@this context)
    {
        if (await Load(context) is { } unloaded) return context.Error<global::app.type.item.text.@this>(unloaded);
        if (_key is { } key) return context.Ok(key);
        var (code, missing) = context.App.Code.Get<global::app.module.identity.code.IIdentity>();
        if (code == null) return context.Error<global::app.type.item.text.@this>(missing!);
        var answer = await code.Key(this, context);
        if (answer.Peek() is global::app.type.item.text.@this loaded) _key = loaded;
        return answer;
    }

    /// <summary>A member read by name (<c>%MyIdentity.publicKey%</c>) loads the app's selected identity first.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
        => await Load(parent.Context) is { } unloaded ? parent.Context.Error(unloaded) : await base.Get(parent, key);

    /// <summary>A write loads the app's selected identity first, then writes its tagged members.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        if (await Load(writer.Context) is { } unloaded) throw new global::app.error.AppException(unloaded);
        await base.Write(writer);
    }

    /// <summary>String context returns the public key — %MyIdentity% in a string gives the public key.</summary>
    public override string ToString() => PublicKey;

    /// <summary>Just above text (as tag is), so with a text on either side of <c>is</c> the identity drives: the text is
    /// read as a public key.</summary>
    public override int Rank => 120;

    /// <summary>An identity is its public key: two are the same when their keys are, exactly (a key's case is part of it).
    /// A text is read as a key (<see cref="Create(object?, global::app.type.@this)"/>); anything else is incomparable.</summary>
    protected override async System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this item,
        global::app.actor.context.@this context)
    {
        if (Create(item, Type) is not { } identity) return global::app.data.Comparison.Incomparable;
        if ((await Load(context) ?? await identity.Load(context)) is { } unloaded)
            throw new global::app.error.AppException(unloaded);
        var c = string.CompareOrdinal(PublicKey, identity.PublicKey);
        return c < 0 ? global::app.data.Comparison.Less
            : c > 0 ? global::app.data.Comparison.Greater
            : global::app.data.Comparison.Equal;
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
