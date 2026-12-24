using System.Security.Cryptography;
using System.Text;
using Comparison = global::app.data.Comparison;

namespace app.type.item.sensitive;

/// <summary>
/// PLang <c>sensitive</c> value — characters nobody should see: a key, a password (<c>ask "password?" secretly</c>).
/// It writes itself as <c>****</c> in every view but plang's own store, where it is kept whole, so debug, a trace, a
/// snapshot and a channel show it masked without asking. A step that uses it gets its characters (its hash is theirs, an
/// equal one has the same) or stops: it answers whether it is empty and whether it is equal, and nothing else about them.
/// Code that must send it (a request's key) reads its <see cref="Characters"/>.
/// </summary>
[global::app.Attributes.PlangType("sensitive")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>What a sensitive value shows.</summary>
    internal const string Mask = "****";

    public static string Shape => "string";

    /// <summary>Characters nobody should see, born holding <paramref name="type"/> — the app's sensitive.</summary>
    public @this(string characters, global::app.type.@this type) : base(type) => Characters = characters;

    /// <summary>The characters, for code that must send them — never shown.</summary>
    internal string Characters { get; }

    /// <summary>The characters are the mask itself: whoever sent this one hid it, and the real ones never came.</summary>
    internal bool IsHidden => Characters == Mask;

    public override bool IsLeaf => true;

    /// <summary>A hidden one is there too: it isn't empty.</summary>
    public override bool IsTruthy() => Characters.Length > 0;

    /// <summary>A sensitive value says what it is; the writer says how it shows — whole in plang's own store, masked
    /// elsewhere.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w) { w.Sensitive(Characters); return default; }

    public override string ToString() => Mask;

    /// <summary>Its bytes are its characters' UTF-8, as the same text's are.</summary>
    public override async System.Threading.Tasks.Task<global::app.data.@this> Pour(System.IO.Stream into, actor.context.@this context)
    {
        if (IsHidden) return context.Error(Hidden);
        await into.WriteAsync(Encoding.UTF8.GetBytes(Characters));
        return context.Ok();
    }

    /// <summary>Above every value but null: a comparison with a sensitive value is always its own to answer.</summary>
    public override int Rank => 900;

    /// <summary>Equality only, with another sensitive value or a text: the characters exactly as written, capital and
    /// small apart, in a time that tells neither how many match nor how many there are. Anything else is
    /// <c>Incomparable</c>; a hidden one, on either side, can't be answered and stops.</summary>
    protected override System.Threading.Tasks.ValueTask<Comparison> Order(global::app.type.item.@this other, actor.context.@this context)
    {
        if (IsHidden || other is @this { IsHidden: true }) throw new global::app.error.AppException(Hidden);
        var characters = other is @this sensitive ? sensitive.Characters : (other as global::app.type.item.text.@this)?.RawText;
        if (characters == null) return new(Comparison.Incomparable);
        var equal = CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(Characters)), SHA256.HashData(Encoding.UTF8.GetBytes(characters)));
        return new(equal ? Comparison.Equal : Comparison.NotEqual);
    }

    /// <summary>What its characters hold is never told.</summary>
    public override System.Threading.Tasks.ValueTask<bool> Contains(global::app.data.@this needle)
        => throw new global::app.error.AppException(new global::app.error.@this(
            "a secret answers only whether it is empty and whether it is equal, never what it contains", "SecretAsked", 400));

    // why a hidden one can't be used
    private static global::app.error.@this Hidden => new(
        $"the secret is {Mask}, which is how a hidden secret looks: whoever sent it didn't send the real one", "SecretHidden", 400);

    /// <summary>A sensitive value passes through; a text or characters become one, born holding the app's type.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data) => raw switch
    {
        @this sensitive => sensitive,
        global::app.type.item.@this { RawText: { } text } => new @this(text, data.Context!.App.type.list[typeof(@this)]),
        string text => new @this(text, data.Context!.App.type.list[typeof(@this)]),
        _ => null,
    };
}
