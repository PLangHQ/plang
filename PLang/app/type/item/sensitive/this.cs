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
    public @this(string characters, global::app.type.@this type) : this(characters, Mask, type) { }

    /// <summary>A text a secret was written into: its <paramref name="characters"/> whole, and what it
    /// <paramref name="shown"/> as, the secret in it masked.</summary>
    internal @this(string characters, string shown, global::app.type.@this type) : base(type)
    {
        Characters = characters;
        _shown = shown;
    }

    // what it shows: the mask, or the text around it with the mask in the secret's place
    private readonly string _shown;

    /// <summary>The characters, for code that must send them — never shown.</summary>
    internal string Characters { get; }

    /// <summary>The characters, for a write that sends them; a hidden one stops it.</summary>
    internal string Whole => IsHidden ? throw new global::app.error.AppException(Hidden) : Characters;

    /// <summary>The secret <paramref name="data"/> holds, one still unread told by its type and read; null for any other
    /// value, which is never looked into.</summary>
    internal static async System.Threading.Tasks.ValueTask<@this?> In(global::app.data.@this data)
        => data.Peek() is global::app.type.item.source unread
            ? unread.Type.ClrType == typeof(@this) ? await data.Value() as @this : null
            : data.Peek() as @this;

    /// <summary>The characters hold the mask: whoever sent this one hid it, or it was built from a value with a secret
    /// inside, and the real ones aren't here.</summary>
    internal bool IsHidden => Characters.Contains(Mask);

    public override bool IsLeaf => true;

    /// <summary>A hidden one is there too: it isn't empty.</summary>
    public override bool IsTruthy() => Characters.Length > 0;

    /// <summary>A sensitive value hands itself over; the writer says how it is written — its characters in plang's own
    /// store, what it shows elsewhere.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w) { w.Sensitive(this); return default; }

    /// <summary>What it shows.</summary>
    public override string ToString() => _shown;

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
        => throw new InsideException();

    /// <summary>Its letters are never told: to a question, whichever side of it it is on, a join, a key, a
    /// contract.</summary>
    internal override System.Threading.Tasks.ValueTask<string> Letters(actor.context.@this context)
        => throw new InsideException();

    // why a hidden one can't be used
    private static global::app.error.@this Hidden => new(
        $"the secret holds {Mask}, which is how a hidden secret looks: whoever sent it didn't send the real one, or a text was "
        + "built from a value with a secret inside. Name the secret by itself", "SecretHidden", 400);

    /// <summary>A sensitive value passes through; a text or characters become one, born holding the app's type. Anything
    /// else is refused by its type, never by what it holds: it may be the secret, written as a number.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        // held as it is, unless a schema's type asks: then born again holding that
        if (raw is @this sensitive)
            return type?.Schema == null || sensitive.Is(type) ? sensitive : new @this(sensitive.Characters, sensitive._shown, type);
        if ((raw as string ?? (raw as global::app.type.item.@this)?.RawText) is { } text)
            return new @this(text, type?.Schema == null ? data.Context.App.type.list[typeof(@this)] : type);
        var given = global::app.type.item.@this.Create(raw, data.Context).Type;
        data.Fail(new global::app.error.@this($"a key or a password is a text, and this is a {given.Name}: write it in quotes",
            "SecretNotText", 400));
        return null;
    }
}
