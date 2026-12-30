using app.Attributes;
using Encryption =global::app.module.crypto.type.encryption.@this;

namespace app.data;

/// <summary>
/// Data — how it closes itself and opens again. Signing is no part of it: plang's format signs a Data as it crosses, and a
/// Data read in holds the signature it arrived in (<see cref="Signature"/>).
/// </summary>
public partial class @this
{
    /// <summary>
    /// What this Data's value came encrypted with, read as <c>%x!encryption%</c>: set by the read that opened it, and kept
    /// when the value changes, since it says how the value is kept and not what it is. While the value it holds is this very
    /// one, the value is closed, and stands as its own layer where this Data is written whole. Null for any other Data.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    [LlmIgnore]
    public Encryption? Encryption { get => _encryption; internal set => _encryption = value; }
    private Encryption? _encryption;

    // Whether it holds the very value that closed it
    private bool IsClosed => _encryption != null && ReferenceEquals(_encryption, _item);

    /// <summary>
    /// This Data encrypted by <paramref name="key"/> with <paramref name="algorithm"/>: a new Data that holds the closed
    /// value. What is closed is this one whole (its type, value and properties) as plang's own store writes it, signed by
    /// the app; its variables are read first. This Data stays as it is, with the signature it had, which doesn't go along.
    /// </summary>
    public async System.Threading.Tasks.Task<@this> Encrypt(global::app.module.crypto.type.encryption.key.@this key,
        global::app.module.crypto.type.encryption.kind.@this algorithm)
    {
        var copy = Copy();
        copy.Signature = null;
        copy = await copy.Settle();
        if (!copy.Success) return copy;
        // content not read yet (a file) is read: what is closed is the content, not where it was
        await copy.Value();
        if (!copy.Success) return copy;
        copy.Signature = null;

        using var bytes = new System.IO.MemoryStream();
        var written = await _context.App.type.list.Plang.Encode(bytes, copy, _context, global::app.View.Store);
        if (!written.Success) return written;
        var closed = await key.Encrypt(bytes.ToArray(), algorithm, _context);
        closed._encryption = await closed.Value();
        return closed;
    }

    /// <summary>
    /// This Data with its encryption off: what was closed in the encrypted value it holds, one layer of it, or, when the
    /// value was opened where it was read, a copy that says nothing of it. This Data stays as it is. One that never was
    /// encrypted is refused.
    /// </summary>
    public async System.Threading.Tasks.Task<@this> Decrypt()
    {
        // read as the Data it names: what a value came with is on that one, never on the name
        var copy = (await Settle()).Copy();
        var value = await copy.Value();
        if (!copy.Success) return copy;
        if (value is Encryption closed) return await closed.Decrypt(_context);
        if (copy._encryption == null)
            return _context.Error(new global::app.error.@this("This value was never encrypted, so there is nothing to decrypt.",
                "NotEncrypted", 400));
        copy._encryption = null;
        return copy;
    }
}
