using app.module.code;
using Binary = global::app.type.item.binary.@this;

namespace app.module.crypto.code;

/// <summary>
/// A lock on the app's encryption keys: it closes a key's secret when the key is saved, and opens it when the secret is
/// used. New keys are closed by the one <c>%!crypto.setting.lock%</c> names; a saved key names the one that closed it, and
/// only that one opens it.
/// </summary>
[Named]
public interface ILock : ICode
{
    /// <summary><paramref name="secret"/> closed, bound to <paramref name="bound"/> (the lock's name, the key's id, its
    /// pair's kind and public half, and which of its secrets this is, as bytes): it opens again with the same bound bytes
    /// alone. What the lock needs to open it (a salt, a cost) goes into the closed bytes. The secret's own bytes are wiped
    /// once the lock has answered. A lock that can't close it answers why, and the key is not saved.</summary>
    Task<data.@this<Binary>> Close(Binary secret, Binary bound, actor.context.@this context);

    /// <summary>What <see cref="Close"/> closed, open again; the answer is the error when <paramref name="bound"/> isn't
    /// what it was closed with, or the lock can't open it. Each answer is an array of its own, since the one who asked
    /// wipes it: a lock that keeps its own copy hands out another.</summary>
    Task<data.@this<Binary>> Open(Binary closed, Binary bound, actor.context.@this context);
}
