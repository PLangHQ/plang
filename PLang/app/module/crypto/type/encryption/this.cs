using System.Buffers.Text;
using app.module.key.code;
using Binding = global::app.data.@this;

namespace app.module.crypto.type.encryption;

/// <summary>
/// An encrypted value: closed bytes, and what the one who opens them needs. Its kind is the algorithm, one the app has. It
/// says how it was closed and nothing of what is in it: no name, no type, no property. Which part of a key closed it is its
/// class, decided at its birth (<see cref="Secret"/>, <see cref="XWing"/>, <see cref="Argon2id"/>), and each has fields of its
/// own. It writes itself as its own layer of plang's format:
/// <code>
/// { "@schema":"encryption", "v":1, "type":"xchacha20-poly1305", "part":"…", …its part's fields…, "nonce":"…",
///   "value":"&lt;the closed bytes&gt;" }
/// </code>
/// Every field but the last is bound into the closed bytes, so one changed opens nothing.
/// </summary>
[global::app.Attributes.PlangType("encryption")]
public abstract class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, System.IEquatable<@this>
{
    public static string Shape => "object";

    /// <summary>The <c>@schema</c> value of its layer.</summary>
    internal const string Schema = "encryption";

    /// <summary>What a contract of plang's own begins with, in the signature inside an encrypted value: no program's
    /// does.</summary>
    internal const string Contract = "plang encryption";

    /// <summary>The version of its form: there is one.</summary>
    internal const long Version = 1;

    /// <summary>An encrypted value as its fields say, born holding <paramref name="type"/>, the app's <c>{encryption,
    /// &lt;algorithm&gt;}</c>, or <c>{encryption}</c> alone when <paramref name="algorithm"/> is none this app has: that one
    /// is only its characters. The bytes among them are base64url. <paramref name="arrived"/>: it was read as the layer it
    /// is, not made here.</summary>
    private protected @this(global::app.type.@this type, string algorithm, string nonce, string closed, bool arrived) : base(type)
    {
        Algorithm = algorithm;
        Nonce = nonce;
        Value = closed;
        Arrived = arrived;
    }

    /// <summary>Closes the value as it is born, once its other fields are set: <paramref name="close"/> is its key's math over
    /// the bound bytes.</summary>
    private protected void Close(System.Func<@this, byte[]> close) => Value = Base64Url.EncodeToString(close(this));

    /// <summary>The algorithm's name.</summary>
    [LlmBuilder] public string Algorithm { get; }

    /// <summary>Which part of a key closed it.</summary>
    public abstract string Part { get; }

    /// <summary>The algorithm's nonce.</summary>
    internal string Nonce { get; }

    // the closed bytes, still characters: they are decoded when it is opened
    private string Value { get; set; }

    /// <summary>It was read as the layer it is, so it stands as one only under the signature it came with.</summary>
    internal bool Arrived { get; }

    /// <summary>What the app's signature asserts when it sends or saves this one: that the app closed it for itself. Null for
    /// any other, one that was read among them, whoever closed it; and for one closed for somebody else, since the
    /// signature is readable and would tell who that is.</summary>
    internal virtual string? Asserted => null;

    /// <summary>The closed bytes.</summary>
    internal byte[] Closed => Base64Url.DecodeFromChars(Value);

    /// <summary>Whether it is written as an encrypted value is: its nonce as long as its algorithm's (one this app doesn't
    /// have says nothing of it), and each <paramref name="field"/> of its part base64url of that many bytes. Told without
    /// decoding one.</summary>
    private protected bool IsWritten(params (string text, int length)[] field)
        => IsBase64Url(Nonce) && IsBase64Url(Value)
           && (Type.kind is not kind.@this algorithm || Base64Url.GetMaxDecodedLength(Nonce.Length) == algorithm.Nonce)
           && field.All(each => IsBase64Url(each.text) && Base64Url.GetMaxDecodedLength(each.text.Length) == each.length);

    /// <summary>Whether <paramref name="text"/> is written as base64url writes it: its own characters alone, and in the last
    /// group none that stands for bits no byte has.</summary>
    private protected bool IsBase64Url(string text)
    {
        if (text.Length == 0) return false;
        foreach (var c in text)
            if (!char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_')) return false;
        return (text.Length % 4) switch
        {
            0 => true,
            // two characters are one byte and four bits more, three are two bytes and two bits more: those are zero
            2 => text[^1] is 'A' or 'Q' or 'g' or 'w',
            3 => "AEIMQUYcgkosw048".Contains(text[^1]),
            _ => false,
        };
    }

    /// <summary>The fields of its part, as they are bound.</summary>
    private protected abstract byte[][] Bytes { get; }

    /// <summary>Everything outside the closed bytes, as they are bound to it.</summary>
    internal byte[] Bound => new bound.@this($"plang encryption {Version}", [System.Text.Encoding.UTF8.GetBytes(Algorithm),
        System.Text.Encoding.UTF8.GetBytes(Part), .. Bytes, Base64Url.DecodeFromChars(Nonce)]).Bytes;

    /// <summary>What <paramref name="setting"/> says is too big to open, told by its characters, before one of them is
    /// decoded.</summary>
    internal bool IsOver(global::app.module.crypto.setting.@this setting) => Value.Length > setting.Max.Value;

    /// <summary>Whether it opens by itself where it is read: <paramref name="data"/> is the one that holds it closed, with who
    /// sent and signed it so, which hold, and <paramref name="sent"/> is whether it came to the app (a message, a url) and was
    /// not read from where things are kept (a file, plang's own store). No secret is used to tell.</summary>
    internal abstract System.Threading.Tasks.Task<bool> Opens(Binding data, bool sent);

    /// <summary>What was closed, open: its layer taken off, one and no more, by <paramref name="key"/> and no other, or with
    /// none by the one of the app's keys that opens it. The answer holds who signed the data; the signature encrypting made
    /// over them has been checked and goes, and stays as the writer's only where nobody else signed. No hash covers a name,
    /// so one written in there is dropped. Nothing of the answer is kept here. Whatever it is that doesn't fit, the answer
    /// is the same error; one the step can mend is its own.</summary>
    internal async System.Threading.Tasks.Task<Binding> Decrypt(actor.context.@this context, key.@this? key = null)
    {
        var failed = context.Error(new global::app.error.@this(
            $"This value can't be decrypted here: {(key == null ? "none of the app's keys opens it" : "what it was to be opened with doesn't fit")}, or it was changed.",
            "DecryptFailed", 400));
        try
        {
            if (IsOver(await context.Setting.Get<global::app.module.crypto.setting.@this>())) return failed;
            if ((key == null ? await Open(context) : await Open(key, context)) is not { } opened) return failed;
            if (!opened.Success) return opened;
            if (opened.Signature!.Top.Under is { } under) opened.Signature = new global::app.type.item.signature.list.@this(under);
            opened.Name = "";
            // it came out of this encryption, so what it came with before this closed it goes; one still closed is that value
            if (!ReferenceEquals(opened.Encryption, opened.Peek())) opened.Encryption = null;
            return opened;
        }
        catch (global::app.error.AppException) { return failed; }
        catch (System.Text.Json.JsonException) { return failed; }
    }

    /// <summary>As by one key, by the first of the app's keys that opens it.</summary>
    private protected virtual async System.Threading.Tasks.Task<Binding?> Open(actor.context.@this context)
    {
        var (keys, _) = context.App.Code.Get<IEncryption>();
        if (keys == null) return null;
        var opened = await keys.Decrypt(this, context);
        return opened.Success ? opened : null;
    }

    /// <summary>What was closed, open by <paramref name="key"/>, holding the signature inside, which was checked; a failed one
    /// when the step is to be told why it stopped; null when this key doesn't open it. A failure somebody closed inside is
    /// null too, since encrypting never closes one: nobody's words are read as the app's own.</summary>
    internal abstract System.Threading.Tasks.Task<Binding?> Open(key.@this key, actor.context.@this context);

    /// <summary>A structure, not a single-token leaf.</summary>
    public override bool IsLeaf => false;

    /// <summary>An encrypted value is there: whether what is in it is true, nobody can say.</summary>
    public override bool IsTruthy() => true;

    // it never changes, so a clone of it is it
    protected internal override global::app.type.item.@this Clone() => this;

    /// <summary>Its layer, the same in every view: nothing in it is a secret.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.BeginObject();
        writer.Name(Binding.WireSchema); writer.String(Schema);
        writer.Name("v"); writer.Long(Version);
        writer.Name("type"); writer.String(Algorithm);
        writer.Name("part"); writer.String(Part);
        Layer(writer);
        writer.Name("nonce"); writer.String(Nonce);
        writer.Name("value"); writer.String(Value);
        writer.EndObject();
        return default;
    }

    /// <summary>The fields of its part, written into its layer.</summary>
    private protected abstract void Layer(global::app.type.format.IWriter writer);

    /// <summary>Two are equal when they are the same closed bytes with the same fields: the same value closed twice is two
    /// that differ. They have no order.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this item,
        actor.context.@this context)
        => new(item is not @this value ? global::app.data.Comparison.Incomparable
            : Equals(value) ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual);

    public bool Equals(@this? other)
        => ReferenceEquals(this, other) || (other is not null && Value == other.Value && Bound.AsSpan().SequenceEqual(other.Bound));
    public override bool Equals(object? obj) => Equals(obj as @this);
    public override int GetHashCode() => System.HashCode.Combine(Nonce, Value);

    /// <summary>An encrypted value is one already, or is read from the layer it was written as: none is made from anything
    /// else.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, Binding data)
    {
        if (raw is @this) return (@this)raw;
        data.Fail(new global::app.error.@this(
            $"%{data.Name}% holds a {(raw as global::app.type.item.@this)?.Type.Name ?? raw?.GetType().Name}: only encrypting a value makes an encrypted one (`encrypt %{data.Name}%`).",
            "CreateItemDeclined", 400));
        return null;
    }
}
