using System.Buffers.Text;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using app.error;
using app.module.key.code;
using Binary = global::app.type.item.binary.@this;
using Encryption = global::app.module.crypto.type.encryption.@this;
using Identity = global::app.module.identity.Identity;
using Sensitive = global::app.type.item.sensitive.@this;

namespace app.module.crypto.type.encryption.key;

/// <summary>
/// A password as a key: what it closes, it alone opens, in any app. It has no name, no id and no pair, and is kept nowhere:
/// it lives for the one step that says it.
/// </summary>
public sealed class Password : @this
{
    private readonly Sensitive _password;

    private Password(Sensitive password, global::app.type.@this type) : base(type) => _password = password;

    /// <summary>A key of the password a step says in <paramref name="password"/>; why, when it holds none. One the step says
    /// and that is empty is never taken for one it doesn't say.</summary>
    internal static async Task<data.@this<@this>> Create(data.@this<Sensitive> password, actor.context.@this context)
    {
        var characters = await password.Value();
        if (!password.Success) return data.@this<@this>.From(password);
        if (characters is null || characters.Characters.Length == 0)
            return context.Error<@this>(new ActionError("The password is empty: there is nothing to encrypt or decrypt with.",
                "PasswordEmpty", 400));
        return context.Ok<@this>(new Password(characters, context.App.type.list[typeof(@this)]));
    }

    /// <summary>What it closes may be handed to anyone, so it is written as what a step sends is.</summary>
    internal override global::app.View View => global::app.View.Send;

    /// <summary>That it was closed with a password, whichever it was.</summary>
    internal override string Contract => $"{Encryption.Contract} with password";

    /// <summary>That, whoever closed it.</summary>
    internal override data.@this<global::app.type.item.list.@this>? Contracts(actor.context.@this context) => Asserted(context);

    /// <summary><paramref name="plain"/> closed with a key worked out of the password and a new salt, by the numbers
    /// <paramref name="setting"/> says.</summary>
    internal override async Task<data.@this<Encryption>> Encrypt(byte[] plain, Identity identity, kind.@this algorithm,
        global::app.module.crypto.setting.@this setting, actor.context.@this context)
    {
        if (setting.Password.Wrong is { } wrong) return context.Error<Encryption>(wrong);
        var memory = setting.Password.Memory.Value / 1024;
        var passes = setting.Password.Passes.ToInt64();
        var salt = RandomNumberGenerator.GetBytes(Argon2id.SaltLength);
        return data.@this<Encryption>.From(await (await Derive(salt, memory, passes, context)).Use(secret =>
        {
            var nonce = RandomNumberGenerator.GetBytes(algorithm.Nonce);
            var derived = Derived("plang encryption key 1", secret, algorithm);
            try
            {
                return Task.FromResult<data.@this>(context.Ok<Encryption>(new Argon2id(
                    context.App.type.list[typeof(Encryption)].Kinded(algorithm.Name), memory, passes, salt,
                    Derived("plang encryption check 1", secret, algorithm), nonce,
                    value => algorithm.Encrypt(derived, nonce, value.Bound, plain))));
            }
            finally
            {
                CryptographicOperations.ZeroMemory(secret.Value);
                CryptographicOperations.ZeroMemory(derived);
            }
        }));
    }

    /// <summary>What was closed in <paramref name="value"/>, open; null when this isn't its password. One that asks for more
    /// than the app gives is refused before anything is worked out, and its check says whether the password fits before a
    /// closed byte is read.</summary>
    internal override async Task<data.@this<Binary>?> Decrypt(Argon2id value, actor.context.@this context)
    {
        if (value.Type.kind is not kind.@this { IsSupported: true } algorithm) return null;
        var setting = (await context.Setting.Get<global::app.module.crypto.setting.@this>()).Password;
        if (value.IsCostly(setting))
            return context.Error<Binary>(new ActionError(
                $"This value's password takes {value.Memory} KiB and {value.Passes} passes to try, more than four times what "
                + $"%!crypto.setting.password% says ({setting.Memory} and {setting.Passes}). Raise it to decrypt this one, if you know who wrote it.",
                "PasswordTooCostly", 400));

        var worked = await Derive(Base64Url.DecodeFromChars(value.Salt), value.Memory, value.Passes, context);
        if (await worked.Value() is not { } secret) return worked;
        var derived = Derived("plang encryption key 1", secret, algorithm);
        try
        {
            if (!CryptographicOperations.FixedTimeEquals(Derived("plang encryption check 1", secret, algorithm),
                    Base64Url.DecodeFromChars(value.Check))) return null;
            return algorithm.Decrypt(derived, Base64Url.DecodeFromChars(value.Nonce), value.Bound, value.Closed) is { } plain
                ? context.Ok<Binary>(plain) : null;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret.Value);
            CryptographicOperations.ZeroMemory(derived);
        }
    }

    // what the key provider works out of the password's bytes, which are wiped then
    private async Task<data.@this<Binary>> Derive(Binary salt, long memory, long passes, actor.context.@this context)
    {
        var (keys, missing) = context.App.Code.Get<IEncryption>();
        if (keys == null) return context.Error<Binary>(missing!);
        return data.@this<Binary>.From(await Bytes(context).Use(async password =>
        {
            try { return await keys.Derive(password, salt, memory, passes, context); }
            finally { CryptographicOperations.ZeroMemory(password.Value); }
        }));
    }

    // the password as bytes, the same however it was typed: its characters composed (NFC), as UTF-8, and nothing else done
    // to it
    private data.@this<Binary> Bytes(actor.context.@this context)
    {
        var characters = _password.Whole;
        var utf8 = new UTF8Encoding(false, throwOnInvalidBytes: true);
        try { utf8.GetByteCount(characters); }
        catch (EncoderFallbackException)
        {
            return context.Error<Binary>(new ActionError(
                "The password is no text: it holds half of a character, which every broken password would share.", "PasswordNotText", 400));
        }
        // without ICU nothing is composed, and nothing says so. What stands below U+0300 is composed as it is
        if ("a\u0301".Normalize(NormalizationForm.FormC) != "\u00e1" && characters.Any(c => c >= '\u0300'))
            return context.Error<Binary>(new ActionError(
                "This machine has no ICU, so it can't put this password's characters in the one form every machine knows, and what "
                + "it encrypted might open nowhere else. Install ICU, or use a password of plain letters.", "PasswordNotComposed", 400));

        // no text grows to more than three times its length when it is composed
        var composed = new char[characters.Length * 3];
        try
        {
            if (!characters.AsSpan().TryNormalize(composed, out var length, NormalizationForm.FormC))
                throw new System.InvalidOperationException("a composed text is longer than three times the text.");
            return context.Ok<Binary>(utf8.GetBytes(composed, 0, length));
        }
        finally { CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(composed.AsSpan())); }
    }

    // one of the 32 bytes that are made of what the password gave: the value's key, or its check
    private byte[] Derived(string form, Binary secret, kind.@this algorithm)
    {
        var utf8 = Encoding.UTF8;
        return HKDF.DeriveKey(HashAlgorithmName.SHA256, secret.Value, Argon2id.CheckLength,
            info: new bound.@this(form, utf8.GetBytes(algorithm.Name), utf8.GetBytes(Argon2id.Word)).Bytes);
    }

    /// <summary>Never written, in any view.</summary>
    protected internal override ValueTask Write(global::app.type.format.IWriter writer)
        => throw new System.InvalidOperationException("a password is never written.");
}
