using Identity = global::app.module.identity.Identity;

namespace app.module.crypto.setting;

/// <summary>The crypto module's own settings — <c>%!crypto.setting%</c>.</summary>
public sealed class @this : global::app.type.item.setting.module.@this
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>The lock that closes a new encryption key's secrets when it is saved, by its name —
    /// <c>%!crypto.setting.lock%</c>; <c>none</c> leaves them as they are. A name no lock is loaded under is taken, and
    /// stops the step that makes a key. A saved key is opened by the lock that closed it, whatever this says, and closes
    /// nothing new while this names another.</summary>
    [Out, Store, global::app.module.Default("none")]
    public global::app.type.item.text.@this Lock { get; set; } = null!;

    /// <summary>The algorithm a value is encrypted with when its step names none — <c>%!crypto.setting.encryption%</c>. A
    /// value says its own, so one is decrypted with the algorithm it was made with, whatever this says now.</summary>
    [Out, Store, global::app.module.Default("xchacha20-poly1305")]
    public global::app.type.item.choice.@this<global::app.module.crypto.type.encryption.kind.@this> Encryption { get; set; } = null!;

    /// <summary>The biggest encrypted value that is made or opened, in the characters it is written in —
    /// <c>%!crypto.setting.max%</c>.</summary>
    [Out, Store, global::app.module.Default("100 MiB")]
    public global::app.type.item.size.@this Max { get; set; } = null!;

    /// <summary>What a password costs to try — <c>%!crypto.setting.password%</c>.</summary>
    [Out, Store] public password.@this Password { get; set; }

    /// <summary>Whose signature over an encrypted value is let through besides the app's own, by their public keys —
    /// <c>%!crypto.setting.trust%</c>; nobody's at first. A value the app encrypted, kept in a file and signed by one of
    /// them, opens by itself where it is read, for good: a file they signed has no end, however old it is.</summary>
    [Out, Store] public global::app.type.item.list.@this<Identity> Trust { get; set; }

    /// <summary>Whether <paramref name="signature"/> is by one of the app's identities, in use or archived, or by one of
    /// <see cref="Trust"/>.</summary>
    internal async System.Threading.Tasks.Task<bool> IsTrusted(global::app.type.item.signature.@this signature, actor.context.@this context)
        => await IsOwn(signature, context) || (await Trust.Contains(signature.Identity, context)).Value;
}
