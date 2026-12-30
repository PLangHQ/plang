using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key.setting;

/// <summary>
/// The app's encryption keys — <c>%!key.setting%</c>, the system actor's own: only the key actions write its row, which the
/// app's identity signs.
/// </summary>
[global::app.type.item.setting.Own]
public sealed class @this : global::app.module.setting.named.@this<Key>
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>The keys in use; the first is the default.</summary>
    [Out, Store] public global::app.type.item.list.@this<Key> Key { get; set; }

    /// <summary>The keys archived: closing nothing new, still opening what they closed.</summary>
    [Out, Store] public global::app.type.item.list.@this<Key> Archived { get; set; }

    private protected override global::app.type.item.list.@this<Key> InUse { get => Key; set => Key = value; }
    private protected override global::app.type.item.list.@this<Key> NotInUse { get => Archived; set => Archived = value; }
    private protected override string Word => "encryption key";

    internal override global::app.error.@this Unusable(string name)
        => new global::app.error.ActionError($"Cannot set archived encryption key '{name}' as default", "ArchivedKey", 400);
}
