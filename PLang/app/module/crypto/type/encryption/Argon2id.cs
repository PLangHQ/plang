using System.Buffers.Text;
using Binding = global::app.data.@this;

namespace app.module.crypto.type.encryption;

/// <summary>
/// A value closed with a password, worked out by Argon2id (version 1.3, one lane, 32 bytes): nothing but the password opens
/// it. It says what the password costs to try, and nothing of who wrote it:
/// <code>
/// { "@schema":"encryption", "v":1, "type":"xchacha20-poly1305", "part":"argon2id", "memory":65536, "passes":3,
///   "salt":"…", "check":"…", "nonce":"…", "value":"&lt;the closed bytes&gt;" }
/// </code>
/// </summary>
public sealed class Argon2id : @this
{
    /// <summary>The part's word in the layer.</summary>
    internal const string Word = "argon2id";

    /// <summary>How many bytes its salt is.</summary>
    internal const int SaltLength = 16;

    /// <summary>How many bytes its check is: longer than a friend's, since passwords are guessed, and nobody may make one
    /// value that two of them open.</summary>
    internal const int CheckLength = 32;

    /// <summary>The most memory one asks for, in KiB.</summary>
    internal const long MemoryCeiling = 1048576;

    /// <summary>The most passes one asks for.</summary>
    internal const long PassesCeiling = 10;

    /// <summary>One as its layer's <paramref name="field"/>s say; null when they aren't its set, each as long as it is, and
    /// each number one Argon2id takes and no more than one asks for.</summary>
    internal static Argon2id? Read(global::app.type.@this type, string algorithm, System.Collections.Generic.Dictionary<string, object> field)
    {
        if (field.Count != 7 || field.GetValueOrDefault("part") is not Word
            || field.GetValueOrDefault("memory") is not long memory || memory is < 8 or > MemoryCeiling
            || field.GetValueOrDefault("passes") is not long passes || passes is < 1 or > PassesCeiling
            || field.GetValueOrDefault("salt") is not string salt || field.GetValueOrDefault("check") is not string check
            || field.GetValueOrDefault("nonce") is not string nonce || field.GetValueOrDefault("value") is not string closed) return null;
        var value = new Argon2id(type, algorithm, memory, passes, salt, check, nonce, closed);
        return value.IsWritten((salt, SaltLength), (check, CheckLength)) ? value : null;
    }

    // one that arrived
    private Argon2id(global::app.type.@this type, string algorithm, long memory, long passes, string salt, string check,
        string nonce, string closed) : base(type, algorithm, nonce, closed, arrived: true)
    {
        Memory = memory;
        Passes = passes;
        Salt = salt;
        Check = check;
    }

    /// <summary>One closed now: <paramref name="close"/> is the key's math over the bound bytes of the fields it is born
    /// with.</summary>
    internal Argon2id(global::app.type.@this type, long memory, long passes, byte[] salt, byte[] check, byte[] nonce,
        System.Func<@this, byte[]> close) : base(type, type.kind.Name, Base64Url.EncodeToString(nonce), "", arrived: false)
    {
        Memory = memory;
        Passes = passes;
        Salt = Base64Url.EncodeToString(salt);
        Check = Base64Url.EncodeToString(check);
        Close(close);
    }

    public override string Part => Word;

    /// <summary>The memory its password is worked out in, in KiB.</summary>
    internal long Memory { get; }

    /// <summary>How many times that memory is gone over.</summary>
    internal long Passes { get; }

    /// <summary>What its password was worked out with, random for each value.</summary>
    internal string Salt { get; }

    /// <summary>Tells the password that fits from the others, without the closed bytes.</summary>
    internal string Check { get; }

    /// <summary>Whether it asks for more than four times what <paramref name="setting"/> gives a new one: the numbers are the
    /// writer's, and a stranger could ask for a gigabyte.</summary>
    internal bool IsCostly(global::app.module.crypto.setting.argon2id.@this setting)
        // a KiB is four times 256; and a setting that is no number gives nothing
        => Memory * 256 > setting.Memory.Value || !(Passes <= setting.Passes.ToDouble() * 4);

    private protected override byte[][] Bytes =>
        [Number(Memory), Number(Passes), Base64Url.DecodeFromChars(Salt), Base64Url.DecodeFromChars(Check)];

    // four bytes, the biggest first
    private byte[] Number(long number)
    {
        var bytes = new byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(bytes, (int)number);
        return bytes;
    }

    private protected override void Layer(global::app.type.format.IWriter writer)
    {
        writer.Name("memory"); writer.Long(Memory);
        writer.Name("passes"); writer.Long(Passes);
        writer.Name("salt"); writer.String(Salt);
        writer.Name("check"); writer.String(Check);
    }

    /// <summary>Never: nobody but a step says the password.</summary>
    internal override System.Threading.Tasks.Task<bool> Opens(Binding data, bool sent)
        => System.Threading.Tasks.Task.FromResult(false);

    /// <summary>None of the app's keys does: the step is told that a password is needed, which the layer says to
    /// anyone.</summary>
    private protected override System.Threading.Tasks.Task<Binding?> Open(actor.context.@this context)
        => System.Threading.Tasks.Task.FromResult<Binding?>(context.Error(new global::app.error.ActionError(
            "This value was encrypted with a password, and only the password decrypts it (`decrypt %x% with password %pw%`).",
            "PasswordNeeded", 400)));

    /// <summary>The password's. What is inside is from outside, so it is read as what crosses is. Its signature must say that
    /// it was closed with a password: whoever knows the password could else hand on what somebody signed elsewhere.</summary>
    internal override async System.Threading.Tasks.Task<Binding?> Open(key.@this key, actor.context.@this context)
    {
        if (await key.Decrypt(this, context) is not { } plain) return null;
        if (await plain.Value() is not { } bytes) return plain;
        var read = new global::app.data.Wire(global::app.View.Out, context)
            { Arrival = new global::app.type.item.signature.@this.Arrival(global::app.View.Out) }.ReadBuffered(bytes.Value);
        if (read is not { Success: true, Signature: { Sender: { } signature } signatures } || signatures.Holds(read) != null) return null;
        return key.IsFor(signature) ? read : null;
    }
}
