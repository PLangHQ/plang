namespace app.module.identity.setting;

/// <summary>
/// The identities an actor holds — <c>%!identity%</c>. An actor's own: a user with none reads none, never
/// the system's (it would sign as the system). The app's identities are the system actor's. The setting answers for its
/// identities: which is the default, one by name, and each change a copy of it makes on itself. An identity is found
/// by its own equality (its key), and a change always places the identity this setting holds, whatever instance named it.
/// These members read the lists without a context, so they answer on a setting the settings served (its rows read);
/// while its row is being read, only <see cref="IsOwn"/> is asked, and it reads through the context.
/// </summary>
[global::app.type.item.setting.Own]
public sealed class @this : global::app.type.item.setting.module.@this
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>The identities in use; the first is the one the app signs as.</summary>
    [Out, Store] public global::app.type.item.list.@this<global::app.module.identity.Identity> Identity { get; set; }

    /// <summary>The identities archived: no longer signing, still the app's.</summary>
    [Out, Store] public global::app.type.item.list.@this<global::app.module.identity.Identity> Archived { get; set; }

    /// <summary>The identities as one list, the archived ones inside it.</summary>
    internal global::app.module.identity.type.list List(global::app.actor.context.@this context)
        => new(Identity.Items(context), Archived, context.App.type.list[typeof(global::app.module.identity.type.list)]);

    /// <summary>The identity the app signs as: the first in use, null when none is. Set on a copy, the identity in use
    /// equal to the value moves to the front; one not in use (archived, foreign, or none) is refused.</summary>
    internal global::app.module.identity.Identity? Default
    {
        get => Identity.Items().FirstOrDefault();
        set
        {
            if (Match(Identity, value) is not { } match) throw new global::app.error.AppException(Missing(value?.Name));
            if (ReferenceEquals(match, Default)) return;
            Identity = Of([match, .. Identity.Items().Where(identity => !ReferenceEquals(identity, match))]);
        }
    }

    /// <summary>The identity named <paramref name="name"/>, whatever its case, in use or archived; null when there is
    /// none.</summary>
    internal global::app.module.identity.Identity? Get(string name)
        => Identity.Items().Concat(Archived.Items())
            .FirstOrDefault(identity => string.Equals(identity.Name, name, System.StringComparison.OrdinalIgnoreCase));

    /// <summary>The identity this setting holds that is <paramref name="identity"/> (its key), in use or archived; null
    /// when it holds none.</summary>
    internal global::app.module.identity.Identity? Get(global::app.module.identity.Identity identity)
        => Match(Identity, identity) ?? Match(Archived, identity);

    /// <summary>Whether <paramref name="identity"/> is one in use.</summary>
    internal bool IsInUse(global::app.module.identity.Identity identity) => Match(Identity, identity) != null;

    /// <summary>Whether <paramref name="identity"/> is one of the archived.</summary>
    internal bool IsArchived(global::app.module.identity.Identity identity) => Match(Archived, identity) != null;

    /// <summary>Why <paramref name="identity"/> can't be archived, null when it can: one not in use isn't there, and the
    /// default is archived only by <paramref name="force"/>.</summary>
    internal global::app.error.@this? Objection(global::app.module.identity.Identity identity, bool force)
    {
        if (!IsInUse(identity)) return Missing(identity.Name);
        if (force || identity != Default) return null;
        return new global::app.error.ActionError(
            "Cannot archive the default identity. Set a different default first, or use force.", "CannotArchiveDefault", 400);
    }

    /// <summary>A new identity in use, at the front when <paramref name="first"/> (the default), else at the end; the
    /// first in an empty list is the default either way. One whose name is taken, or that this setting holds already,
    /// is refused.</summary>
    internal global::app.error.@this? Add(global::app.module.identity.Identity identity, bool first)
    {
        if (Get(identity.Name) != null || IsInUse(identity) || IsArchived(identity)) return Duplicate(identity.Name);
        Identity = Of(first ? [identity, .. Identity.Items()] : [.. Identity.Items(), identity]);
        return null;
    }

    /// <summary>An identity in use, archived: no longer signing, still the app's.</summary>
    internal global::app.error.@this? Archive(global::app.module.identity.Identity identity, bool force)
    {
        if (Objection(identity, force) is { } objection) return objection;
        var match = Match(Identity, identity)!;
        Identity = Of(Identity.Items().Where(inUse => !ReferenceEquals(inUse, match)));
        Archived = Of([.. Archived.Items(), match]);
        return null;
    }

    /// <summary>An archived identity, in use again, last.</summary>
    internal global::app.error.@this? Unarchive(global::app.module.identity.Identity identity)
    {
        if (Match(Archived, identity) is not { } match) return Missing(identity.Name);
        Archived = Of(Archived.Items().Where(archived => !ReferenceEquals(archived, match)));
        Identity = Of([.. Identity.Items(), match]);
        return null;
    }

    /// <summary>An identity, in use or archived, under <paramref name="name"/>, in its place: a renamed copy of it, so
    /// the identity the served setting holds keeps its name. A name taken is refused.</summary>
    internal global::app.error.@this? Rename(global::app.module.identity.Identity identity, string name)
    {
        if (Get(name) != null) return Duplicate(name);
        var inUse = Match(Identity, identity);
        if ((inUse ?? Match(Archived, identity)) is not { } match) return Missing(identity.Name);
        var copy = new global::app.module.identity.Identity(match, name);
        if (inUse != null) Identity = Of(Identity.Items().Select(each => ReferenceEquals(each, match) ? copy : each));
        else Archived = Of(Archived.Items().Select(each => ReferenceEquals(each, match) ? copy : each));
        return null;
    }

    // the identity this list holds that is the one asked, by the identity's own equality; null when none is
    private global::app.module.identity.Identity? Match(global::app.type.item.list.@this<global::app.module.identity.Identity> list,
        global::app.module.identity.Identity? identity)
        => list.Items().FirstOrDefault(each => each == identity);

    // a new list of identities, the type this setting's lists hold; never a change to a list a served setting shares
    private global::app.type.item.list.@this<global::app.module.identity.Identity> Of(
        System.Collections.Generic.IEnumerable<global::app.module.identity.Identity> identities)
        => new(identities, Identity.Type);

    /// <summary>The answer for a name this setting holds no identity under.</summary>
    internal global::app.error.@this Missing(string? name)
        => new global::app.error.ActionError($"Identity '{name}' not found", "NotFound", 404);

    /// <summary>The answer for a name an identity this setting holds already has.</summary>
    internal global::app.error.@this Duplicate(string name)
        => new global::app.error.ActionError($"Identity '{name}' already exists", "DuplicateName", 409);

    /// <summary>The identities' row is signed by its own first identity, as this copy holds it: a first run's holds its
    /// key from its make, so nothing asks for an identity the store doesn't hold yet. With none in use, the app's.</summary>
    internal override global::app.module.identity.Identity? Signer(global::app.actor.context.@this context) => Default;

    /// <summary>The identities' row is the app's when one of the identities it holds signed it, in use or archived — the
    /// first is signed by the key it brings, so it can't ask the app's identities, which it is. Asked while the row is
    /// read, its lists not yet read: each is read through the context.</summary>
    internal override async System.Threading.Tasks.ValueTask<bool> IsOwn(global::app.type.item.signature.@this signature,
        global::app.actor.context.@this context)
    {
        var signer = global::app.module.identity.Identity.Create(signature.Identity, context.App.type.list[typeof(global::app.module.identity.Identity)])!;
        return (await Identity.Contains(signer, context)).Value || (await Archived.Contains(signer, context)).Value;
    }
}
