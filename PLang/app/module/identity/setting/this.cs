namespace app.module.identity.setting;

/// <summary>
/// The identities an actor holds — <c>%!identity%</c>. An actor's own: a user with none reads none, never
/// the system's (it would sign as the system). The app's identities are the system actor's. An identity is found by its
/// own equality, its key. While its row is being read, only <see cref="IsOwn"/> is asked, and it reads through the
/// context.
/// </summary>
[global::app.type.item.setting.Own]
public sealed class @this : global::app.module.setting.named.@this<global::app.module.identity.Identity>
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>The identities in use; the first is the one the app signs as.</summary>
    [Out, Store] public global::app.type.item.list.@this<global::app.module.identity.Identity> Identity { get; set; }

    /// <summary>The identities archived: no longer signing, still the app's.</summary>
    [Out, Store] public global::app.type.item.list.@this<global::app.module.identity.Identity> Archived { get; set; }

    private protected override global::app.type.item.list.@this<global::app.module.identity.Identity> InUse { get => Identity; set => Identity = value; }
    private protected override global::app.type.item.list.@this<global::app.module.identity.Identity> NotInUse { get => Archived; set => Archived = value; }
    private protected override string Word => "identity";

    internal override global::app.error.@this Unusable(string name)
        => new global::app.error.ActionError($"Cannot set archived identity '{name}' as default", "ArchivedIdentity", 400);

    /// <summary>The identities as one list, the archived ones inside it.</summary>
    internal global::app.module.identity.type.list List(global::app.actor.context.@this context)
        => new(Identity.Items(context), Archived, context.App.type.list[typeof(global::app.module.identity.type.list)]);

    /// <summary>The identities' row is signed by its own first identity, as this copy holds it: a first run's holds its
    /// key from its make, so nothing asks for an identity the store doesn't hold yet. With none in use, the app's.</summary>
    internal override global::app.module.identity.Identity? Signer(global::app.actor.context.@this context) => Default;

    /// <summary>The identities' row is the app's when one of the identities it holds signed it, in use or archived — the
    /// first is signed by the key it brings, so it can't ask the app's identities, which it is. Asked while the row is
    /// read, its lists not yet read: each is read through the context.</summary>
    internal override async System.Threading.Tasks.ValueTask<bool> IsOwn(global::app.type.item.signature.@this signature,
        global::app.actor.context.@this context)
        => (await Identity.Contains(signature.Identity, context)).Value || (await Archived.Contains(signature.Identity, context)).Value;
}
