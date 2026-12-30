using System.Buffers.Text;
using System.Security.Cryptography;
using Encryption = global::app.module.crypto.type.encryption.@this;
using Identity = global::app.module.identity.Identity;
using List = global::app.type.item.list.@this;
using Text = global::app.type.item.text.@this;

namespace app.module.crypto.type.encryption.key;

/// <summary>
/// The public half of a key alone, a friend's: it closes for the one who holds the pair, and opens nothing. What it closes
/// leaves the app, so it is written as what a step sends is, and the signature inside says who it is for.
/// </summary>
public sealed class Public : @this
{
    /// <summary>A public half, born holding <paramref name="type"/> — the app's.</summary>
    internal Public(global::app.type.@this type) : base(type) { }

    /// <summary>The public half <paramref name="key"/> was read as.</summary>
    internal Public(@this key) : base(key, key.Name, null, null) { }

    /// <summary>A secret the step names goes with its characters; one inside something bigger stops the step.</summary>
    internal override global::app.View View => global::app.View.Send;

    /// <summary>That it was written for this key.</summary>
    internal override data.@this<List>? Contracts(actor.context.@this context)
    {
        var types = context.App.type.list;
        return context.Ok<List>(new List(System.Collections.Immutable.ImmutableList.Create<object?>(
            new Text(Contract, types[typeof(Text)])), types["list"]));
    }

    /// <summary><paramref name="plain"/> closed for the one who holds the pair, with a secret X-Wing makes for this one
    /// value.</summary>
    internal override Task<data.@this<Encryption>> Encrypt(byte[] plain, Identity identity, kind.@this algorithm,
        global::app.module.crypto.setting.@this setting, actor.context.@this context)
    {
        if (new pair.@this(Base64Url.DecodeFromChars(PublicKey), []).Encrypt() is not var (ciphertext, shared))
            return Task.FromResult(context.Error<Encryption>(new global::app.error.ActionError(
                "Nothing can be encrypted with this key: its publicKey is not one of a pair.", "EncryptionKeyInvalid", 400)));
        var nonce = RandomNumberGenerator.GetBytes(algorithm.Nonce);
        var derived = Derived(shared, algorithm.Name);
        try
        {
            return Task.FromResult(context.Ok<Encryption>(new XWing(context.App.type.list[typeof(Encryption)].Kinded(algorithm.Name),
                identity, ciphertext, Check(shared, algorithm.Name), nonce,
                value => algorithm.Encrypt(derived, nonce, value.Bound, plain))));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(shared);
            CryptographicOperations.ZeroMemory(derived);
        }
    }
}
