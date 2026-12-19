using Verb = global::app.type.item.path.verb;
using Identity = global::app.module.identity.Identity;

namespace app.module.access.type.access;

/// <summary>
/// Access to a path, given to one app: to whom (the app's identity, its public key only), where (the path), and what (the
/// verbs), and whether it is for the run only. Who gave it and until when are the signature on the Data that carries it.
/// How its path covers a path is its kind, decided at its birth: a path holding a wildcard is a <see cref="glob"/>, any
/// other <see cref="exact"/>.
/// </summary>
[global::app.Attributes.PlangType("access"), global::app.Attributes.Kinds]
public abstract class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    public static string Shape => "object";

    /// <summary>The view each kind is written, signed and read in, wherever it is carried — plang's own store's: given
    /// here, sent to the app it is for, kept there, its signature covers the same bytes. Each kind states it
    /// (<c>IView</c> is its own class's).</summary>
    public static global::app.View View => global::app.View.Store;

    /// <summary>The app it is for, by its public key: only that app can use it.</summary>
    [Out, Store] public Identity Identity { get; }

    /// <summary>Where: how it covers a path is its kind.</summary>
    [Out, Store] public global::app.type.item.path.@this Path { get; }

    /// <summary>What it allows there.</summary>
    [Out, Store] public IReadOnlySet<Verb> Verbs { get; }

    /// <summary>For the run only, never saved.</summary>
    [Out, Store] public bool Session { get; }

    /// <summary>An access for <paramref name="identity"/>, kept by its public key alone (one handed whole, the app's own
    /// with its private key, keeps none of it), born holding <paramref name="type"/>, its kind.</summary>
    private protected @this(Identity identity, global::app.type.item.path.@this path, IReadOnlySet<Verb> verbs, bool session,
        global::app.type.@this type) : base(type)
    {
        Identity = Identity.Create(identity.PublicKey, identity.Type)!;
        Path = path;
        Verbs = verbs;
        Session = session;
    }

    /// <summary>An access of the kind its <paramref name="path"/> is: a glob when it holds a wildcard, else exact.</summary>
    internal static @this Of(Identity identity, global::app.type.item.path.@this path, IReadOnlySet<Verb> verbs, bool session,
        global::app.actor.context.@this context)
        => path.Glob is { } pattern
            ? new glob(identity, path, pattern, verbs, session, context.App.type.list["access"].Kinded("glob"))
            : new exact(identity, path, verbs, session, context.App.type.list["access"].Kinded("exact"));

    /// <summary>Whether it lets <paramref name="identity"/> <paramref name="verb"/> <paramref name="path"/>, by its own
    /// facts. Who signed it and until when are its signature's.</summary>
    internal async System.Threading.Tasks.ValueTask<bool> Allows(Identity identity, global::app.type.item.path.@this path, Verb verb,
        global::app.actor.context.@this context)
        => Verbs.Contains(verb) && await Covers(path, context)
           && await Identity.Compare(identity, context) == global::app.data.Comparison.Equal;

    /// <summary>The store's table this access is kept in: each kind keeps its own.</summary>
    internal abstract string Table { get; }

    /// <summary>The keys it is kept under, one per verb it allows: a later access to the same path for another verb is
    /// kept beside it, never over it.</summary>
    internal IEnumerable<string> Keys => Verbs.Select(verb => Key(Path, verb));

    /// <summary>The key a check asks for <paramref name="verb"/> on <paramref name="path"/>: the verb and the place, by
    /// the path's identity (<c>Absolute</c>, what its equality compares), never its typed form, which spells one place
    /// many ways. No IO reads it: it is a name in the store.</summary>
    internal static string Key(global::app.type.item.path.@this path, Verb verb) => $"{verb}!{path.Absolute}";

    // whether its path covers this one: each kind answers
    private protected abstract System.Threading.Tasks.ValueTask<bool> Covers(global::app.type.item.path.@this path,
        global::app.actor.context.@this context);

    /// <summary>An access writes its own form in every view: <c>{identity, path, verbs, session}</c>, its identity by its
    /// public key and its path by the place it names (never re-rooted in the app that reads it).</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w)
    {
        w.BeginObject();
        w.Name("identity"); w.String(Identity.PublicKey);
        w.Name("path"); w.String(Path.Absolute);
        w.Name("verbs");
        w.BeginArray(Verbs.Count);
        foreach (var verb in Verbs) w.String(verb.ToString());
        w.EndArray();
        w.Name("session"); w.Bool(Session);
        w.EndObject();
        return default;
    }

    /// <summary>An access as <paramref name="value"/> holds it: itself, or its written form (<c>{identity, path, verbs,
    /// session}</c>), its kind decided by its path; anything else is declined.</summary>
    public static @this? Create(object? value, global::app.type.@this? type, global::app.data.@this data)
    {
        if (value is @this self) return self;
        var context = data.Context!;
        if (value is not global::app.type.item.dict.@this dict)
        {
            data.Fail(new global::app.error.@this(
                $"%{data.Name}% holds a {((value as global::app.type.item.@this)?.Type.Name ?? value?.GetType().Name)}: an access is made by 'give access', or read from its own form.",
                "CreateItemDeclined", 400));
            return null;
        }
        // each field as its own type: the identity from its public key, each verb a choice of path.verb (one it doesn't
        // name refuses the access, never narrows it); a field missing refuses it
        if (Identity.Create(dict.Get("identity", context)?.Peek(), context.App.type.list[typeof(Identity)]) is not { } identity)
            return Refused("its identity", data);
        if (dict.Get("path", context)?.Peek() is not global::app.type.item.text.@this location) return Refused("its path", data);
        var verbs = new HashSet<Verb>();
        if (dict.Get("verbs", context)?.Peek() is not global::app.type.item.list.@this list) return Refused("its verbs", data);
        var choice = context.App.type.list[typeof(global::app.type.item.choice.@this<Verb>)];
        foreach (var entry in list.Items(context))
        {
            if (global::app.type.item.choice.@this<Verb>.Create(entry.Peek(), choice, data) is not { } verb) return null;
            verbs.Add(verb.Value);
        }
        var session = dict.Get("session", context)?.Peek() is global::app.type.item.@bool.@this { Value: true };
        return Of(identity, Place(location, context), verbs, session, context);
    }

    // The place an access's path names, as it wrote it (Write: the place itself, never a form re-rooted in the app that
    // reads it). A file's place has no scheme and is kept where it is; any other is its scheme's.
    private static global::app.type.item.path.@this Place(global::app.type.item.text.@this location,
        global::app.actor.context.@this context)
        => global::app.type.item.path.scheme.@this.ParseScheme(location.ToString()) is ""
            ? new global::app.type.item.path.file.@this(location.ToString(), context.App.type.list["path"].Kinded("file"))
            : global::app.type.item.path.@this.Resolve(location.ToString(), context);

    // An access read from a form missing one of its fields: none, with why.
    private static @this? Refused(string field, global::app.data.@this data)
    {
        data.Fail(new global::app.error.@this($"%{data.Name}% is no access: {field} is missing", "AccessInvalid", 400));
        return null;
    }
}
