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
    /// stops the step that makes a key. A saved key is opened by the lock that closed it, whatever this says.</summary>
    [Out, Store, global::app.module.Default("none")]
    public global::app.type.item.text.@this Lock { get; set; } = null!;
}
