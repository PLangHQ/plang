using app.module.code;

namespace app.module.crypto.code;

/// <summary>What hashes and encrypts: the code behind the crypto actions.</summary>
public interface ICrypto : ICode
{
    Task<data.@this<global::app.module.crypto.type.hash.@this>> Hash(Hash action);
    Task<data.@this<global::app.type.item.@bool.@this>> Verify(Verify action);

    /// <summary>The value encrypted as the step says, and as the crypto setting says where the step doesn't; why, when it
    /// can't be, and then nothing was encrypted.</summary>
    Task<data.@this<global::app.module.crypto.type.encryption.@this>> Encrypt(Encrypt action);

    /// <summary>The value with its encryption off: by the step's password and no other, or with none by the app's own keys.</summary>
    Task<data.@this> Decrypt(Decrypt action);
}
