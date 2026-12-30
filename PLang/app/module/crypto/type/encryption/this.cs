using System.Buffers.Text;
using app.module.key.code;
using Binding = global::app.data.@this;

namespace app.module.crypto.type.encryption;

/// <summary>
/// An encrypted value: closed bytes, and what the one who opens them needs. Its kind is the algorithm, one the app has. It
/// says how it was closed and nothing of what is in it: no name, no type, no property. It writes itself as its own layer of plang's
/// format:
/// <code>
/// { "@schema":"encryption", "v":1, "type":"xchacha20-poly1305", "part":"own", "key":"…", "salt":"…", "nonce":"…",
///   "value":"&lt;the closed bytes&gt;" }
/// </code>
/// Every field but the last is bound into the closed bytes, so one changed opens nothing.
/// </summary>
[global::app.Attributes.PlangType("encryption")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, System.IEquatable<@this>
{
    public static string Shape => "object";

    /// <summary>The <c>@schema</c> value of its layer.</summary>
    internal const string Schema = "encryption";

    /// <summary>The version of its form: there is one.</summary>
    internal const long Version = 1;

    /// <summary>The part of a key that closes what the app keeps for itself.</summary>
    internal const string Own = "own";

    /// <summary>How many bytes its salt is.</summary>
    internal const int SaltLength = 32;

    /// <summary>An encrypted value as its fields say, born holding <paramref name="type"/>, the app's <c>{encryption,
    /// &lt;algorithm&gt;}</c>, or <c>{encryption}</c> alone when <paramref name="algorithm"/> is none this app has: that one
    /// is only its characters. The bytes among them are base64url. <paramref name="arrived"/>: it was read as the layer it
    /// is, not made here.</summary>
    internal @this(global::app.type.@this type, string algorithm, string part, string key, string salt, string nonce,
        string closed, bool arrived) : base(type)
    {
        Algorithm = algorithm;
        Part = part;
        Key = key;
        Salt = salt;
        Nonce = nonce;
        Value = closed;
        Arrived = arrived;
    }

    /// <summary>One closed now by a key's own part: <paramref name="close"/> is that key's math over the bound bytes of the
    /// fields it is born with.</summary>
    internal @this(global::app.type.@this type, string key, byte[] salt, byte[] nonce, System.Func<@this, byte[]> close)
        : this(type, type.kind.Name, Own, key, Base64Url.EncodeToString(salt), Base64Url.EncodeToString(nonce), "", arrived: false)
    {
        Value = Base64Url.EncodeToString(close(this));
    }

    /// <summary>The algorithm's name.</summary>
    public string Algorithm { get; }

    /// <summary>Which part of a key closed it.</summary>
    public string Part { get; }

    /// <summary>The id of the app's key that closed it.</summary>
    public new string Key { get; }

    /// <summary>What its key was derived with, random for each value.</summary>
    internal string Salt { get; }

    /// <summary>The algorithm's nonce.</summary>
    internal string Nonce { get; }

    // the closed bytes, still characters: they are decoded when it is opened
    private string Value { get; }

    /// <summary>It was read as the layer it is, so it stands as one only under the signature it came with.</summary>
    internal bool Arrived { get; }

    /// <summary>The closed bytes.</summary>
    internal byte[] Closed => Base64Url.DecodeFromChars(Value);

    /// <summary>Everything outside the closed bytes, as they are bound to it.</summary>
    internal byte[] Bound => new bound.@this($"plang encryption {Version}", System.Text.Encoding.UTF8.GetBytes(Algorithm),
        System.Text.Encoding.UTF8.GetBytes(Part), System.Text.Encoding.UTF8.GetBytes(Key),
        Base64Url.DecodeFromChars(Salt), Base64Url.DecodeFromChars(Nonce)).Bytes;

    /// <summary>What <paramref name="setting"/> says is too big to open, told by its characters, before one of them is
    /// decoded.</summary>
    internal bool IsOver(global::app.module.crypto.setting.@this setting) => Value.Length > setting.Max.Value;

    /// <summary>What was closed, open: its layer taken off, one and no more, and the signature inside checked, which must be
    /// the app's own or one it trusts. That signature covers the form plang's store writes, so the answer holds none, and
    /// nothing of the answer is kept here. Whatever stops it, the answer is the same error.</summary>
    internal async System.Threading.Tasks.Task<Binding> Decrypt(actor.context.@this context)
    {
        var failed = context.Error(new global::app.error.@this(
            "This value can't be decrypted here: it isn't one of the app's own, its key isn't there, or it was changed.",
            "DecryptFailed", 400));
        try
        {
            var setting = await context.Setting.Get<global::app.module.crypto.setting.@this>();
            if (IsOver(setting)) return failed;
            var (keys, _) = context.App.Code.Get<IEncryption>();
            if (keys == null) return failed;
            var named = new key.@this(context.App.type.list[typeof(key.@this)]) { Id = Key };
            if (await (await keys.Get(named, context)).Value() is not { } key) return failed;
            if (await key.Decrypt(this, context) is not { } bytes) return failed;

            var read = new global::app.data.Wire(global::app.View.Store, context).ReadBuffered(bytes);
            if (read?.Signature is not { } signature || await signature.Check(read) != null
                || !await setting.IsTrusted(signature, context)) return failed;
            read.Signature = null;
            return read;
        }
        catch (global::app.error.AppException) { return failed; }
        catch (System.Text.Json.JsonException) { return failed; }
    }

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
        writer.Name("key"); writer.String(Key);
        writer.Name("salt"); writer.String(Salt);
        writer.Name("nonce"); writer.String(Nonce);
        writer.Name("value"); writer.String(Value);
        writer.EndObject();
        return default;
    }

    /// <summary>Two are equal when they are the same closed bytes with the same fields: the same value closed twice is two
    /// that differ. They have no order.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this item,
        actor.context.@this context)
        => new(item is not @this value ? global::app.data.Comparison.Incomparable
            : Equals(value) ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual);

    public bool Equals(@this? other)
        => ReferenceEquals(this, other) || (other is not null && Algorithm == other.Algorithm
            && Part == other.Part && Key == other.Key && Salt == other.Salt && Nonce == other.Nonce && Value == other.Value);
    public override bool Equals(object? obj) => Equals(obj as @this);
    public override int GetHashCode() => System.HashCode.Combine(Key,Salt, Nonce);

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
