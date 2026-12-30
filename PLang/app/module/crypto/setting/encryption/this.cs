using Kind = global::app.module.crypto.type.encryption.kind.@this;

namespace app.module.crypto.setting.encryption;

/// <summary>How a value is encrypted — <c>%!crypto.setting.encryption%</c>: with which algorithm, and with a key or a
/// password. A step's own (<c>encrypt</c>'s and <c>save</c>'s <c>Encryption</c>) is laid over the run's for that step alone.
/// </summary>
public sealed class @this : global::app.type.item.setting.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>What a step says of its encryption (<c>{"key": "work"}</c>): born as a setting is, from its record, as this
    /// class — remembering which options it was named with. An option there is none of, and one that holds nothing, is
    /// refused: a value is never encrypted another way than its step says without a word.</summary>
    static @this? global::app.type.item.ICreate<@this>.Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        var types = data.Context.App.type.list;
        if (raw is global::app.type.item.dict.@this record
            && record.Entries(data.Context).Select(entry => new @this(types[typeof(@this)]).Wrong(entry, data.Context))
                .FirstOrDefault(error => error != null) is { } wrong)
        {
            data.Fail(wrong);
            return null;
        }
        var asked = new global::app.data.@this(data.Name, context: data.Context);
        if (global::app.type.item.setting.@this.Create(raw, types[typeof(@this)], asked) is @this setting) return setting;
        // what a step says was never saved: why its option can't be taken is the answer, not that a saved row can't be read
        if (asked.Error is { } error) data.Fail(raw is global::app.type.item.dict.@this && error.list is [{ } cause, ..] ? cause : error);
        return null;
    }

    // Why option is none a step can say, null when it is one
    private global::app.error.@this? Wrong(global::app.data.@this option, global::app.actor.context.@this context)
        => Property(option.Name) is not { } property ? Unknown(option.Name, context)
            : !option.Peek().IsNull ? null
            : new global::app.error.ActionError($"The encryption's {property.Name.ToLowerInvariant()} holds nothing: nothing was encrypted.",
                property.Name == nameof(Password) ? "PasswordEmpty" : "ValueRequired", 400);

    /// <summary>A settings class is a type a step never names as a type — kept out of the type names and pages; a slot
    /// that holds it (a file save's <c>Encryption</c>) still describes it.</summary>
    public static bool Internal => true;

    /// <summary>The algorithm a value is encrypted with — <c>%!crypto.setting.encryption.algorithm%</c>. A value says its
    /// own, so one is decrypted with the algorithm it was made with, whatever this says now.</summary>
    [Out, Store, global::app.module.Default("xchacha20-poly1305")]
    public global::app.type.item.choice.@this<Kind> Algorithm { get; set; } = null!;

    /// <summary>The key to encrypt with: one of the app's by name, or a friend's. None: the app's default.</summary>
    [Store] public global::app.module.crypto.type.encryption.key.@this? Key { get; set; }

    /// <summary>The password to encrypt with, in place of a key. Never saved, and never shown.</summary>
    [Sensitive] public global::app.type.item.sensitive.@this? Password { get; set; }
}
