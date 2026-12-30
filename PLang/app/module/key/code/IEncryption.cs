using app.module.code;
using Key = global::app.module.crypto.type.encryption.key.@this;

namespace app.module.key.code;

/// <summary>What keeps the app's encryption keys: the code behind the key actions.</summary>
public interface IEncryption : ICode
{
    /// <summary>The public half of the key named, or of the default when none is.</summary>
    Task<data.@this<Key>> Get(Get action);

    /// <summary>The app's key that <paramref name="key"/> names, whole, in use or archived: by its name when it holds one,
    /// else by its id.</summary>
    Task<data.@this<Key>> Get(Key key, actor.context.@this context);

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
