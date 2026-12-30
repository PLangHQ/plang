using app.error;
using app.module.key.code;
using Encryption = global::app.module.crypto.type.encryption.@this;
using Password = global::app.module.crypto.type.encryption.key.Password;
using Sensitive = global::app.type.item.sensitive.@this;

namespace app.module.crypto.code;

public class Default : ICrypto
{
    public string Name => "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public async Task<data.@this<Encryption>> Encrypt(Encrypt action)
    {
        var context = action.Context;
        var setting = (await context.Setting.Get<setting.@this>()).Encryption;
        if (action.Encryption is not { IsInitialized: true }) return data.@this<Encryption>.From(await Encrypt(action.Value, setting, context));
        return data.@this<Encryption>.From(await action.Encryption.Use(step => Encrypt(action.Value, Lay(step, setting, context), context)));
    }

    public async Task<data.@this> Decrypt(Decrypt action)
    {
        if (action.Password is not { IsInitialized: true }) return await action.Value.Decrypt();
        return await (await Password.Create(action.Password, action.Context)).Use(password => action.Value.Decrypt(password));
    }

    public async Task<data.@this> Save(data.@this value, data.@this<setting.encryption.@this>? encryption, global::app.type.item.path.@this path)
    {
        var context = value.Context;
        // only a file in plang's own format holds an encrypted value, told as the file's own channel tells its format
        var isPlang = path is global::app.type.item.path.file.@this
            && path.Kind(context).kind is global::app.type.item.wire.kind.plang.@this;
        if (encryption is { IsInitialized: true })
            return await encryption.Use(async step => isPlang
                ? await Encrypt(value, Lay(step, (await context.Setting.Get<setting.@this>()).Encryption, context), context)
                : context.Error(new ActionError(
                    $"Only a .plang file can hold an encrypted value, and {path} is none: nothing was saved.", "PlangFileNeeded", 400)));
        if (!isPlang) return value;

        // what a value came with is on the Data it names, and is known once its content is read; read on a copy, since a
        // save leaves the program's variable as it is, and under the variable's name, which an error about it says
        var copy = (await value.Settle()).Copy((await value.Follow(context)).Name);
        var (signature, encrypted) = (copy.Signature, copy.Encryption);
        var held = await copy.Value();
        // one that can't be read is saved as it came, or its save says why not
        if (!copy.Success) return value;
        // content that came signed or encrypted and was read here is what is saved, never read a second time (a nonce
        // counts once), and under the app's own signature, as content nobody had read is; any other is saved as the step
        // gave it, unread json as it came
        if (!ReferenceEquals(copy.Signature, signature) || !ReferenceEquals(copy.Encryption, encrypted))
        {
            copy.Signature = signature;
            value = copy;
        }
        // one never encrypted, and one still closed, is saved as it stands
        if (copy.Encryption == null || held is Encryption) return value;
        // with the app's default key, so the file opens by itself again whatever key or password the setting names
        var again = (setting.encryption.@this)(await context.Setting.Get<setting.@this>()).Encryption.Copy();
        (again.Key, again.Password) = (null, null);
        return await Encrypt(value, again, context);
    }

    // What the step says, laid over the setting: a copy of the setting with each option the step names in place of its own.
    // Who can open the value is one choice, so a step that names a key or a password leaves neither of the setting's.
    private setting.encryption.@this Lay(setting.encryption.@this step, setting.encryption.@this setting, actor.context.@this context)
    {
        var laid = (setting.encryption.@this)setting.Copy();
        var options = step.Named(context).ToDictionary(option => laid.Property(option.Name)!.Name);
        if (options.ContainsKey(nameof(laid.Key)) || options.ContainsKey(nameof(laid.Password))) (laid.Key, laid.Password) = (null, null);
        foreach (var (name, option) in options) laid.Property(name)!.SetValue(laid, option.Peek());
        return laid;
    }

    // The value encrypted as the setting says: with its password, for the friend whose key it holds, or with the app's key
    // it names, which is the default when it names none.
    private async Task<data.@this> Encrypt(data.@this value, setting.encryption.@this setting, actor.context.@this context)
    {
        if (setting.Key != null && setting.Password != null)
            return context.Error(new ActionError(
                "A value is encrypted with a key or with a password, never both: nothing was encrypted.", "KeyAndPassword", 400));
        var algorithm = setting.Algorithm.Value;
        if (setting.Password is { } characters)
            return await (await Password.Create(context.Ok<Sensitive>(characters), context)).Use(password => value.Encrypt(password, algorithm));
        // one that holds a public half is somebody's to encrypt for, by that half alone; a name is one of the app's own
        if (setting.Key is { PublicKey.Length: > 0 } friend) return await value.Encrypt(friend.Public, algorithm);

        var (keys, missing) = context.App.Code.Get<IEncryption>();
        if (keys == null) return context.Error(missing!);
        return await (setting.Key is { } name ? await keys.Get(name, context) : await keys.Default(context))
            .Use(key => value.Encrypt(key, algorithm));
    }

    public async Task<data.@this<global::app.module.crypto.type.hash.@this>> Hash(Hash action)
    {
        var data = action.Data;
        // A value left out (or null) has nothing to hash. Presence, not truthiness — 0, false and "" are values with
        // digests.
        if (data.Error == null && !data.HasValue)
            return action.Context.Error<global::app.module.crypto.type.hash.@this>(new ActionError(
                "Hash requires a value to hash", "ValueRequired", 400));
        // The value, read through its door (a %variable% hashes what it holds). A signature's digest is the Data's
        // wire bytes instead (data.Digest), never this.
        var value = await data.Value();
        if (!data.Success)
            return action.Context.Error<global::app.module.crypto.type.hash.@this>(data.Error!);

        // the kind of hash chosen; a name that is no kind of hash is the choice's own refusal, naming the kinds
        if (await action.Algorithm.Value() is not { } chosen)
            return global::app.data.@this<global::app.module.crypto.type.hash.@this>.From(action.Algorithm);
        // The value pours its own bytes into the kind's digest — a text its UTF-8, binary its bytes, a file its contents
        // as they stream (gated as a read), anything else its json text in its own key order — so a digest matches any
        // other tool's. The value IS then a hash (a digest that knows its algorithm), stamped {name: hash, kind:
        // <algorithm>}, so the builder annotates the write-to as `%x% (hash)` and verify reads the algorithm off it.
        using var digest = chosen.Value.Digest();
        data.@this poured;
        try { poured = await value!.Pour(digest, action.Context); }
        // a secret inside: the field, by the name the step gave what holds it
        catch (global::app.type.item.sensitive.InsideException secret)
        {
            return action.Context.Error<global::app.module.crypto.type.hash.@this>(secret.Of((await data.Follow(action.Context)).Name).Error);
        }
        if (!poured.Success) return global::app.data.@this<global::app.module.crypto.type.hash.@this>.From(poured);
        var hash = digest.Hash;
        return action.Context.Ok<global::app.module.crypto.type.hash.@this>(hash,
            action.Context.App.type.list["hash"].Kinded(hash.Algorithm?.Name));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> Verify(Verify action)
    {
        // The expected hash and its algorithm. The digest's own kind is
        // authoritative — a sha256 hash can only be verified by recomputing
        // sha256. When `%hash%` binds an actual hash value, or a text that names
        // it (sha256:<hex>), the algorithm rides on it (no separate parameter);
        // when it's a bare hex or base64 text, the kind on the Type (if any) or
        // the Algorithm parameter supplies it.
        // The value under verification must exist before we bother parsing the
        // expected-hash string — a payload left out (or null) is a missing input, not a bad hash.
        if (!action.Data.HasValue)
            return action.Context.Error<global::app.type.item.@bool.@this>(new ActionError(
                "Verify requires a value to verify", "ValueRequired", 400));

        // The hash type reads its own text, in each form a digest is written in
        var written = await action.Hash.Value();
        if (action.Hash.Error is { } unread) return action.Context.Error<global::app.type.item.@bool.@this>(unread);
        // holds the name the step gave the hash, for the error that says what it isn't
        var read = new data.@this((await action.Hash.Follow(action.Context)).Name, context: action.Context);
        if (written is not global::app.module.crypto.type.hash.@this)
        {
            try { written = (global::app.type.item.text.@this)(written == null ? "" : await written.Letters(action.Context)); }
            catch (global::app.type.item.sensitive.InsideException secret)
            {
                return action.Context.Error<global::app.type.item.@bool.@this>(secret.Of(read.Name).Error);
            }
        }
        if (global::app.module.crypto.type.hash.@this.Create(written, null, read) is not { } expected)
            return action.Context.Error<global::app.type.item.@bool.@this>(new ActionError(
                "Hash is no digest: one is written as hex or base64, or <algorithm>:<digest> (sha256:<hex>)", "InvalidHash", 400)
                { list = [read.Error!] });

        // the kind of hash to check with: the digest's own, else the kind its type declares, else Algorithm
        if (expected.Algorithm is not { } algorithm)
        {
            if (await action.Algorithm.Value() is not { } chosen)
                return global::app.data.@this<global::app.type.item.@bool.@this>.From(action.Algorithm);
            algorithm = action.Hash.Type is { Name: "hash", kind: { IsEmpty: false } k }
                && action.Context.App.type.list["hash"].kind[k.Name] is global::app.module.crypto.type.hash.kind.@this declared
                ? declared : chosen.Value;
            expected = new(expected.Bytes, algorithm);
        }
        if (expected.IsMask)
            return action.Context.Error<global::app.type.item.@bool.@this>(new ActionError(
                "this hash was made from a hidden secret, not from the password; set the password again", "HashOfMask", 400));

        // The value's digest is crypto.hash's to take, by the same algorithm.
        var hashResult = await Hash(new Hash(action.Context)
        {
            Data = action.Data,
            Algorithm = (global::app.type.item.choice.@this<global::app.module.crypto.type.hash.kind.@this>)algorithm,
        });
        if (!hashResult.Success) return action.Context.Error<global::app.type.item.@bool.@this>(hashResult.Error!);

        return action.Context.Ok<global::app.type.item.@bool.@this>(((global::app.module.crypto.type.hash.@this)(await hashResult.Value())!).DigestEquals(expected));
    }
}
