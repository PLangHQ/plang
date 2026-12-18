namespace app.module.identity.setting;

/// <summary>
/// The identities an actor holds — <c>%!identity%</c>. An actor's own: a user with none reads none, never
/// the system's (it would sign as the system). The app's identities are the system actor's.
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

    /// <summary>The identity the app signs as: the first in use, null when none is. Set on a copy, it moves an identity in
    /// use to the front; one this setting doesn't hold in use is refused.</summary>
    internal global::app.module.identity.Identity? Default
    {
        get => Identity.Items().FirstOrDefault();
        set
        {
            if (value is null || !Identity.Items().Contains(value))
                throw new global::app.error.AppException(Missing(value?.Name));
            Identity = Holding([value, .. Identity.Items().Where(identity => identity != value)]);
        }
    }

    /// <summary>The identity named <paramref name="name"/>, whatever its case, in use or archived; null when there is
    /// none. Each identity this setting answers, by name or as its default, is the one its changes take.</summary>
    internal global::app.module.identity.Identity? Get(string name)
        => Identity.Items().Concat(Archived.Items())
            .FirstOrDefault(identity => string.Equals(identity.Name, name, System.StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether <paramref name="identity"/> is one of the archived.</summary>
    internal bool IsArchived(global::app.module.identity.Identity identity) => Archived.Items().Contains(identity);

    /// <summary>A new identity in use, at the front when <paramref name="first"/> (the default), else at the end; the
    /// first in an empty list is the default either way. One whose name is taken is refused.</summary>
    internal global::app.error.@this? Add(global::app.module.identity.Identity identity, bool first)
    {
        if (Get(identity.Name) != null) return Duplicate(identity.Name);
        Identity = Holding(first ? [identity, .. Identity.Items()] : [.. Identity.Items(), identity]);
        return null;
    }

    /// <summary>An identity in use, archived: no longer signing, still the app's. The default is archived only by
    /// <paramref name="force"/>.</summary>
    internal global::app.error.@this? Archive(global::app.module.identity.Identity identity, bool force)
    {
        if (!Identity.Items().Contains(identity)) return Missing(identity.Name);
        if (identity == Default && !force) return new global::app.error.ActionError(
            "Cannot archive the default identity. Set a different default first, or use force.", "CannotArchiveDefault", 400);
        Identity = Holding(Identity.Items().Where(inUse => inUse != identity));
        Archived = Holding([.. Archived.Items(), identity]);
        return null;
    }

    /// <summary>An archived identity, in use again, last.</summary>
    internal global::app.error.@this? Unarchive(global::app.module.identity.Identity identity)
    {
        if (!IsArchived(identity)) return Missing(identity.Name);
        Archived = Holding(Archived.Items().Where(archived => archived != identity));
        Identity = Holding([.. Identity.Items(), identity]);
        return null;
    }

    /// <summary>An identity, in use or archived, under <paramref name="name"/>, in its place: a renamed copy of it, so
    /// the identity the served setting holds keeps its name. A name taken is refused.</summary>
    internal global::app.error.@this? Rename(global::app.module.identity.Identity identity, string name)
    {
        if (Get(name) != null) return Duplicate(name);
        var renamed = (global::app.module.identity.Identity)identity.Clone();
        renamed.Name = name;
        if (Identity.Items().Contains(identity))
            Identity = Holding(Identity.Items().Select(inUse => inUse == identity ? renamed : inUse));
        else if (IsArchived(identity))
            Archived = Holding(Archived.Items().Select(archived => archived == identity ? renamed : archived));
        else return Missing(identity.Name);
        return null;
    }

    // a new list of identities, the type this setting's lists hold; never a change to a list a served setting shares
    private global::app.type.item.list.@this<global::app.module.identity.Identity> Holding(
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
    /// first is signed by the key it brings, so it can't ask the app's identities, which it is.</summary>
    internal override async System.Threading.Tasks.ValueTask<bool> IsOwn(global::app.type.item.signature.@this signature,
        global::app.actor.context.@this context)
    {
        var signer = global::app.module.identity.Identity.Create(signature.Identity, context.App.type.list[typeof(global::app.module.identity.Identity)])!;
        return (await Identity.Contains(signer, context)).Value || (await Archived.Contains(signer, context)).Value;
    }
}
