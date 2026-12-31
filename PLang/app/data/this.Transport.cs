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
    /// value. What is closed is this one whole (its type and value, and its properties for the app's own key) as the key says it is written, signed by
    /// the app over whoever signed it; its variables are read first. This Data stays as it is.
    /// An algorithm this machine can't do is never replaced by another, and what is too big to be opened again is refused.
    /// </summary>
    public async System.Threading.Tasks.Task<@this> Encrypt(global::app.module.crypto.type.encryption.key.@this key,
        global::app.module.crypto.type.encryption.kind.@this algorithm)
    {
        if (!algorithm.IsSupported)
            return _context.Error(new global::app.error.ActionError(
                $"This machine can't do {algorithm.Name}: nothing was encrypted.", "AlgorithmNotSupported", 400));
        try
        {
            // judged as the step wrote it, before its variables are read: what it names is told by them
            var (data, view) = await key.View.Judge(this, _context);
            var copy = await data.Copy().Settle();
            if (!copy.Success) return copy;
            // content not read yet (a file) is read: what is closed is the content, not where it was
            await copy.Value();
            if (!copy.Success) return copy;

            // signed as the data crosses: the signature may go on with the data once it is open. For others that is as it is
            // written here; for the app's own key it is written with what is about it, and signed without
            var signed = await (await _context.App.actor.list.System.Identity(_context))
                .Use(identity => identity.Sign(copy, view.Keeps ? view.Signed : view, null, key.Asserted(_context), _context, over: signatures => signatures));
            if (signed.Signature is not { } signature) return signed;
            // for the app's own key every part in the value is read before it is written: signed by somebody who
            // wrote it another way (a field no reader reads, a space), it wouldn't be what they signed when it is decrypted
            if (view.Keeps && !ReferenceEquals(signature.First, signature.Top)
                && await signature.First.Covers(signed, view.Signed, _context) != null)
                return _context.Error(new global::app.error.ActionError(
                    $"What {signature.First.Identity.PublicKey} signed isn't written the way plang writes it. Encrypted, it would no longer be what they signed, so it could never be decrypted: nothing was encrypted.",
                    "SignedFormNotKept", 400));
            // written under that signature here, since plang's format never sends one from inside an encryption out
            using var bytes = new System.IO.MemoryStream();
            await using (var utf8 = new System.Text.Json.Utf8JsonWriter(bytes,
                new System.Text.Json.JsonWriterOptions { MaxDepth = signature.Top.Depth }))
            {
                var writer = new global::app.type.item.wire.kind.plang.Writer(utf8, view, _context);
                if (view.Keeps) await signature.Top.Over(signed).Output(writer);
                else await signature.Top.Layer(writer);
            }
            var setting = await _context.Setting.Get<global::app.module.crypto.setting.@this>();
            var closed = await key.Encrypt(bytes.ToArray(), signature.Top.Identity, algorithm, setting, _context);
            if (await closed.Value() is not { } encryption) return closed;
            if (encryption.IsOver(setting))
                return _context.Error(new global::app.error.ActionError(
                    $"Encrypted, the value is bigger than %!crypto.setting.max% ({setting.Max}), so it could never be decrypted: nothing was encrypted.",
                    "EncryptionTooBig", 400));
            closed._encryption = encryption;
            return closed;
        }
        catch (global::app.error.AppException ex) { return _context.Error(ex.Error); }
    }

    /// <summary>
    /// This Data with its encryption off: what was closed in the encrypted value it holds, one layer of it, by
    /// <paramref name="key"/> and no other, or with none by the app's own; or, when the value was opened where it was read, a
    /// copy that says nothing of it, for which no key can be shown to fit. This Data stays as it is. One that never was
    /// encrypted is refused.
    /// </summary>
    public async System.Threading.Tasks.Task<@this> Decrypt(global::app.module.crypto.type.encryption.key.@this? key = null)
    {
        // read as the Data it names: what a value came with is on that one, never on the name
        var copy = (await Settle()).Copy();
        var value = await copy.Value();
        if (!copy.Success) return copy;
        if (value is Encryption closed)
        {
            var opened = await closed.Decrypt(_context, key);
            // who signed is inside; who sent it is who sent it closed
            if (opened.Success)
                opened.Signature = new global::app.type.item.signature.list.@this(opened.Signature!.Top, copy.Sender);
            return opened;
        }
        if (copy._encryption == null)
            return _context.Error(new global::app.error.@this("This value was never encrypted, so there is nothing to decrypt.",
                "NotEncrypted", 400));
        if (key != null)
            return _context.Error(new global::app.error.@this(
                "This value was opened by the app's own keys where it was read, so nothing says that this would open it.",
                "DecryptFailed", 400));
        copy._encryption = null;
        return copy;
    }
}
