namespace app.module.identity.key.setting;

/// <summary>
/// The private keys of the app's identities, each by its identity's public key: the row the identity code keeps them in,
/// beside the identities, so an identity never writes its key. The system actor's own, signed; no step writes it.
/// </summary>
[global::app.type.item.setting.Own]
public sealed class @this : global::app.type.item.setting.@this
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>Each private key (base64), by the public key of the identity it is for.</summary>
    [Store, Sensitive] public global::app.type.item.dict.@this Key { get; set; }
}
