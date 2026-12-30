using System.Buffers.Text;
using Binding = global::app.data.@this;

namespace app.module.crypto.type.encryption;

/// <summary>
/// A value closed with a key's secret, for what the app keeps for itself. It names its key by id:
/// <code>
/// { "@schema":"encryption", "v":1, "type":"xchacha20-poly1305", "part":"secret", "key":"…", "salt":"…", "nonce":"…",
///   "value":"&lt;the closed bytes&gt;" }
/// </code>
/// </summary>
public sealed class Secret : @this
{
    /// <summary>The part's word in the layer.</summary>
    internal const string Word = "secret";

    /// <summary>How many bytes its salt is.</summary>
    internal const int SaltLength = 32;

    /// <summary>One as its layer's <paramref name="field"/>s say; null when they aren't its set, each as long as it
    /// is.</summary>
    internal static Secret? Read(global::app.type.@this type, string algorithm, System.Collections.Generic.Dictionary<string, object> field)
    {
        if (field.Count != 5 || field.GetValueOrDefault("part") is not Word
            || field.GetValueOrDefault("key") is not string key || field.GetValueOrDefault("salt") is not string salt
            || field.GetValueOrDefault("nonce") is not string nonce || field.GetValueOrDefault("value") is not string closed) return null;
        var value = new Secret(type, algorithm, key, salt, nonce, closed);
        return value.IsWritten((key, encryption.key.@this.IdLength), (salt, SaltLength)) ? value : null;
    }

    // one that arrived
    private Secret(global::app.type.@this type, string algorithm, string key, string salt, string nonce, string closed)
        : base(type, algorithm, nonce, closed, arrived: true)
    {
        Key = key;
        Salt = salt;
    }

    /// <summary>One closed now: <paramref name="close"/> is the key's math over the bound bytes of the fields it is born
    /// with.</summary>
    internal Secret(global::app.type.@this type, string key, byte[] salt, byte[] nonce, System.Func<@this, byte[]> close)
        : base(type, type.kind.Name, Base64Url.EncodeToString(nonce), "", arrived: false)
    {
        Key = key;
        Salt = Base64Url.EncodeToString(salt);
        Close(close);
    }

    public override string Part => Word;

    /// <summary>The id of the app's key that closed it.</summary>
    [LlmBuilder] public new string Key { get; }

    /// <summary>What its key was derived with, random for each value.</summary>
    internal string Salt { get; }

    private protected override byte[][] Bytes => [System.Text.Encoding.UTF8.GetBytes(Key), Base64Url.DecodeFromChars(Salt)];

    private protected override void Layer(global::app.type.format.IWriter writer)
    {
        writer.Name("key"); writer.String(Key);
        writer.Name("salt"); writer.String(Salt);
    }

    /// <summary>Never one that was sent, and only under the signature of the app or of one it trusts.</summary>
    internal override async System.Threading.Tasks.Task<bool> Opens(global::app.type.item.signature.@this signature, bool sent,
        actor.context.@this context)
        => !sent && await (await context.Setting.Get<global::app.module.crypto.setting.@this>()).IsTrusted(signature, context);

    /// <summary>By the key it names, asked before any lock is. The signature inside must be the app's own or one it
    /// trusts.</summary>
    internal override async System.Threading.Tasks.Task<Binding?> Open(key.@this key, actor.context.@this context)
    {
        if (!string.Equals(key.Id, Key, System.StringComparison.Ordinal)) return null;
        if (await key.Decrypt(this, context) is not { } bytes) return null;
        var read = new global::app.data.Wire(global::app.View.Store, context).ReadBuffered(bytes);
        if (read is not { Success: true, Signature: { } signature } || await signature.Check(read) != null) return null;
        var setting = await context.Setting.Get<global::app.module.crypto.setting.@this>();
        return await setting.IsTrusted(signature, context) ? read : null;
    }
}
