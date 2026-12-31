using Argon2id = global::app.module.crypto.type.encryption.Argon2id;

namespace app.module.crypto.setting.argon2id;

/// <summary>What a password costs to try, worked out by Argon2id — <c>%!crypto.setting.argon2id%</c>. A value encrypted with
/// one says its own numbers, so these are for new ones, and for how much of another's is taken.</summary>
public sealed class @this : global::app.type.item.setting.@this
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>The memory a new value's password is worked out in, in whole KiB —
    /// <c>%!crypto.setting.argon2id.memory%</c>, from 19 MiB to 1 GiB. A value that asks for more than four times it isn't
    /// opened.</summary>
    [Out, Store, global::app.module.Default("64 MiB")]
    public global::app.type.item.size.@this Memory { get; set; } = null!;

    /// <summary>How many times that memory is gone over — <c>%!crypto.setting.argon2id.passes%</c>, from 2 to 10. A value that
    /// asks for more than four times it isn't opened.</summary>
    [Out, Store] public global::app.type.item.number.@this Passes { get; set; } = 3;

    /// <summary>How many passwords the app works out at once; the rest wait their turn —
    /// <c>%!crypto.setting.argon2id.parallel%</c>.</summary>
    [Out, Store] public global::app.type.item.number.@this Parallel { get; set; } = 2;

    /// <summary>Why no value is encrypted by these numbers, null when one is: too little is guessed too fast, and too much
    /// is never read again.</summary>
    internal global::app.error.@this? Wrong
        => Memory.Value % 1024 != 0 || Memory.Value / 1024 is < 19456 or > Argon2id.MemoryCeiling
            ? Refused("memory", $"{Memory}", "a whole number of KiB, from 19 MiB to 1 GiB")
            : !IsWhole(Passes) || Passes < 2 || Passes > Argon2id.PassesCeiling
                ? Refused("passes", $"{Passes}", $"a whole number, from 2 to {Argon2id.PassesCeiling}")
                : null;

    /// <summary>Why no password is worked out with <see cref="Parallel"/> as it is, null when one is.</summary>
    internal global::app.error.@this? NoPlace
        => IsWhole(Parallel) && Parallel >= 1 ? null : Refused("parallel", $"{Parallel}", "a whole number, 1 or more");

    // one that is no number, or has no end, is not whole
    private bool IsWhole(global::app.type.item.number.@this number) => number.ToDouble() % 1 == 0;

    private global::app.error.@this Refused(string name, string value, string takes) => new global::app.error.ActionError(
        $"%!crypto.setting.argon2id.{name}% is {value}, and it must be {takes}.", "PasswordSetting", 400);
}
