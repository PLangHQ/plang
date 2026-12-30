using app.Attributes;

namespace app.module.crypto.type.encryption.key;

/// <summary>
/// An encryption key, as a step names one: one of the app's by its name (<c>encrypt %order% with key 'work'</c>), or one a
/// variable holds. plang can't encrypt, so it holds no key material: only the name the step gave.
/// </summary>
[PlangType("encryption.key")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A key, born holding <paramref name="type"/> — the app's.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A structure, not a single-token leaf.</summary>
    public override bool IsLeaf => false;

    /// <summary>What the app calls the key. It never leaves the app: kept, never sent.</summary>
    [LlmBuilder, Store]
    public string Name { get; init; } = "";

    /// <summary>A key as <paramref name="raw"/> holds it: a key itself, or a text read as the name of one of the app's;
    /// anything else is refused.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this key) return key;
        if (raw is global::app.type.item.text.@this name)
            return new @this(data.Context.App.type.list[typeof(@this)]) { Name = name.ToString() };
        data.Fail(new global::app.error.@this(
            $"%{data.Name}% holds a {(raw as global::app.type.item.@this)?.Type.Name ?? raw?.GetType().Name}: an encryption key is named by a text, or is one a variable holds.",
            "CreateItemDeclined", 400));
        return null;
    }
}
