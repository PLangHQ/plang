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

    /// <summary>What is saved at <paramref name="path"/> for <paramref name="value"/>: encrypted as the step's
    /// <paramref name="encryption"/> says, encrypted again when the value came encrypted, or the value as it is; why, when
    /// it can't be, and then nothing is to be saved.</summary>
    Task<data.@this> Save(data.@this value, data.@this<setting.encryption.@this>? encryption, global::app.type.item.path.@this path);
}
