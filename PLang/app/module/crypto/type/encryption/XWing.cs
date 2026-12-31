using System.Buffers.Text;
using Binding = global::app.data.@this;
using Identity = global::app.module.identity.Identity;

namespace app.module.crypto.type.encryption;

/// <summary>
/// A value closed with the public half of a key's X-Wing pair: only the one who holds the pair opens it. It says who wrote
/// it, and names no key:
/// <code>
/// { "@schema":"encryption", "v":1, "type":"xchacha20-poly1305", "part":"xwing-11", "identity":"&lt;the writer's public key&gt;",
///   "ciphertext":"&lt;X-Wing's&gt;", "check":"…", "nonce":"…", "value":"&lt;the closed bytes&gt;" }
/// </code>
/// </summary>
public sealed class XWing : @this
{
    /// <summary>The part's word in the layer: the pair's own kind.</summary>
    internal const string Word = key.pair.@this.Algorithm;

    /// <summary>How many bytes its check is.</summary>
    internal const int CheckLength = 16;

    /// <summary>How many characters a writer's public key has at most: a signer may be another's code, whose keys are of a
    /// length of their own.</summary>
    internal const int IdentityLength = 4096;

    /// <summary>One as its layer's <paramref name="field"/>s say; null when they aren't its set, each as long as it
    /// is.</summary>
    internal static XWing? Read(global::app.type.@this type, string algorithm, System.Collections.Generic.Dictionary<string, object> field)
    {
        if (field.Count != 6 || field.GetValueOrDefault("part") is not Word
            || field.GetValueOrDefault("identity") is not string { Length: <= IdentityLength } identity
            || field.GetValueOrDefault("ciphertext") is not string ciphertext || field.GetValueOrDefault("check") is not string check
            || field.GetValueOrDefault("nonce") is not string nonce || field.GetValueOrDefault("value") is not string closed) return null;
        var value = new XWing(type, algorithm, Identity.Create(identity, type.Types![typeof(Identity)])!, ciphertext, check, nonce, closed);
        return value.IsBase64Url(identity) && value.IsWritten((ciphertext, key.pair.@this.CiphertextLength), (check, CheckLength))
            ? value : null;
    }

    // one that arrived
    private XWing(global::app.type.@this type, string algorithm, Identity identity, string ciphertext, string check, string nonce,
        string closed) : base(type, algorithm, nonce, closed, arrived: true)
    {
        Identity = identity;
        Ciphertext = ciphertext;
        Check = check;
    }

    /// <summary>One closed now, written by <paramref name="identity"/>: <paramref name="close"/> is the key's math over the
    /// bound bytes of the fields it is born with.</summary>
    internal XWing(global::app.type.@this type, Identity identity, byte[] ciphertext, byte[] check, byte[] nonce,
        System.Func<@this, byte[]> close) : base(type, type.kind.Name, Base64Url.EncodeToString(nonce), "", arrived: false)
    {
        Identity = identity;
        Ciphertext = Base64Url.EncodeToString(ciphertext);
        Check = Base64Url.EncodeToString(check);
        Close(close);
    }

    public override string Part => Word;

    /// <summary>Who wrote what is in it: their public key alone. Opened, it is the one who signed what is inside; before
    /// that it is only what the layer says.</summary>
    [LlmBuilder] public Identity Identity { get; }

    /// <summary>What X-Wing gave with the secret the value's key is made from: the pair makes the same secret from it.</summary>
    internal string Ciphertext { get; }

    /// <summary>Tells the pair that fits from the others, without the closed bytes.</summary>
    internal string Check { get; }

    private protected override byte[][] Bytes =>
        [System.Text.Encoding.UTF8.GetBytes(Identity.PublicKey), Base64Url.DecodeFromChars(Ciphertext), Base64Url.DecodeFromChars(Check)];

    private protected override void Layer(global::app.type.format.IWriter writer)
    {
        writer.Name("identity"); writer.String(Identity.PublicKey);
        writer.Name("ciphertext"); writer.String(Ciphertext);
        writer.Name("check"); writer.String(Check);
    }

    /// <summary>Only what is sent, whoever sends it. Neither the one who sent it nor the one who wrote it is the app itself,
    /// by an identity in use or archived: one taken out of the app's own files and sent in stays closed.</summary>
    internal override async System.Threading.Tasks.Task<bool> Opens(Binding data, bool sent)
    {
        if (!sent || data.Sender is not { } sender) return false;
        var context = data.Context;
        var (identities, missing) = context.App.Code.Get<global::app.module.identity.code.IIdentity>();
        if (identities == null) throw new global::app.error.AppException(missing!);
        var listed = await identities.List(context);
        if (await listed.Value() is not { } list) throw new global::app.error.AppException(listed.Error!);
        foreach (var identity in new[] { sender.Identity, Identity })
            if ((await list.Contains(identity, context)).Value || (await list.Archived.Contains(identity, context)).Value) return false;
        return true;
    }

    /// <summary>The key's by its pair. What is inside is from outside, so it is read as what crosses is, and never as the
    /// app's own. It must be signed by the one the layer names, for this very key.</summary>
    internal override async System.Threading.Tasks.Task<Binding?> Open(key.@this key, actor.context.@this context)
    {
        if (await key.Decrypt(this, context) is not { } bytes) return null;
        var read = new global::app.data.Wire(global::app.View.Out, context)
            { Arrival = new global::app.type.item.signature.@this.Arrival(global::app.View.Out) }.ReadBuffered(bytes);
        if (read is not { Success: true, Signature: { Sender: { } signature } signatures } || signatures.Holds(read) != null
            || !Identity.Equals(signature.Identity)) return null;
        return key.IsFor(signature) ? read : null;
    }
}
