using app.module.code;
using Binary = global::app.type.item.binary.@this;
using Encryption = global::app.module.crypto.type.encryption.@this;
using Key = global::app.module.crypto.type.encryption.key.@this;
using Number = global::app.type.item.number.@this;

namespace app.module.key.code;

/// <summary>What keeps the app's encryption keys: the code behind the key actions.</summary>
public interface IEncryption : ICode
{
    /// <summary>The public half of the key named, or of the default when none is.</summary>
    Task<data.@this<Key>> Get(Get action);

    /// <summary>The app's key that <paramref name="key"/> names, whole, in use or archived.</summary>
    Task<data.@this<Key>> Get(Key key, actor.context.@this context);

    /// <summary>What was closed in <paramref name="value"/>, open by the first of the app's keys that the value says opens it,
    /// those in use before the archived, holding the signature inside; the error when none does. No key is made for
    /// it.</summary>
    Task<data.@this> Decrypt(Encryption value, actor.context.@this context);

    /// <summary>Whether <paramref name="signature"/> was made for what one of the app's keys closes, in use or archived: the
    /// one with <paramref name="id"/>, when it is given.</summary>
    Task<data.@this<global::app.type.item.@bool.@this>> IsFor(global::app.type.item.signature.@this signature, actor.context.@this context,
        string? id = null);

    /// <summary>The 32 bytes Argon2id (version 1.3, one lane) works out of <paramref name="password"/>'s bytes and
    /// <paramref name="salt"/>, in <paramref name="memory"/> KiB and <paramref name="passes"/>. No more are worked out at once
    /// than <c>%!crypto.setting.argon2id.parallel%</c> says: the rest wait. Memory that can't be had is an error.</summary>
    Task<data.@this<Binary>> Derive(Binary password, Binary salt, Number memory, Number passes, actor.context.@this context);

    /// <summary>A new key, its secrets closed by the lock the crypto setting names.</summary>
    Task<data.@this<Key>> Create(Create action);

    /// <summary>A key closed for new use, still opening what it closed. The default is archived only by force.</summary>
    Task<data.@this<Key>> Archive(Archive action);

    /// <summary>An archived key, in use again.</summary>
    Task<data.@this<Key>> Unarchive(Unarchive action);

    /// <summary>Another key as the default. An archived one is refused.</summary>
    Task<data.@this<Key>> SetDefault(SetDefault action);

    /// <summary>A key under a new name.</summary>
    Task<data.@this<Key>> Rename(Rename action);

    /// <summary>The keys in use, the first the default.</summary>
    Task<data.@this<global::app.type.item.list.@this<Key>>> List(actor.context.@this context);

    /// <summary>The app's default key, whole: the first in use, made at the first ask. Kept in the system actor's
    /// settings, whoever asks.</summary>
    Task<data.@this<Key>> Default(actor.context.@this asker);
}
