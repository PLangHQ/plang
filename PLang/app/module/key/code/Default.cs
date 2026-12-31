using System.Buffers.Text;
using System.Security.Cryptography;
using app.error;
using app.module.crypto.code;
using NSec.Cryptography;
using Binary = global::app.type.item.binary.@this;
using Encryption = global::app.module.crypto.type.encryption.@this;
using Key = global::app.module.crypto.type.encryption.key.@this;
using Number = global::app.type.item.number.@this;
using Pair = global::app.module.crypto.type.encryption.key.pair.@this;

namespace app.module.key.code;

/// <summary>
/// The app's encryption keys, held in the system actor's key setting (one row, signed by the app's identity): those in
/// use, the first the default, and the archived ones, each with its secrets as its lock closed them.
/// </summary>
public sealed class Default : global::app.module.setting.named.code.@this<Key, setting.@this>, IEncryption
{
    public string Name => "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public async Task<data.@this<Key>> Get(Get action)
    {
        var found = await Get(action.Name, action.Context);
        if (await found.Value() is not { } key) return found;
        return action.Context.Ok<Key>(key.Public);
    }

    public async Task<data.@this<Key>> Get(Key key, actor.context.@this context)
    {
        var (setting, error) = await Setting(context);
        if (error != null) return context.Error<Key>(error);
        if (setting!.Get(key.Name) is { } found) return context.Ok<Key>(found);
        return context.Error<Key>(setting.Missing(key.Name));
    }

    public async Task<data.@this> Decrypt(Encryption value, actor.context.@this context)
    {
        // the keys are loaded by the ask: a message may be the first of a run that needs one
        var (setting, error) = await Setting(context);
        if (error != null) return context.Error(error);
        foreach (var key in setting!.Key.Items().Concat(setting.Archived.Items()))
            if (await value.Open(key, context) is { } opened) return opened;
        return context.Error(new ActionError("none of the app's encryption keys opens this value", "DecryptFailed", 400));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> IsFor(global::app.type.item.signature.@this signature, actor.context.@this context,
        string? id = null)
    {
        var (setting, error) = await Setting(context);
        if (error != null) return context.Error<global::app.type.item.@bool.@this>(error);
        return context.Ok<global::app.type.item.@bool.@this>(
            setting!.Key.Items().Concat(setting.Archived.Items()).Any(key => (id == null || key.Id == id) && key.IsFor(signature)));
    }

    // how many passwords are being worked out now, for the app and its sub apps, and what says that one is done
    private int _working;
    private TaskCompletionSource _left = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly object _gate = new();

    // Waits until fewer are at work than parallel, the asker's own number, and is one of them then. Two askers may say
    // two numbers, so it is the count that is shared, and not places. A wait that is cancelled was never one of them
    private async Task Enter(Number parallel, CancellationToken cancellation)
    {
        while (true)
        {
            Task left;
            lock (_gate)
            {
                if (_working < parallel) { _working++; return; }
                left = _left.Task;
            }
            await left.WaitAsync(cancellation);
        }
    }

    // One less at work: all who wait look again, each by its own number
    private void Leave()
    {
        lock (_gate)
        {
            _working--;
            _left.SetResult();
            _left = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    public async Task<data.@this<Binary>> Derive(Binary password, Binary salt, Number memory, Number passes, actor.context.@this context)
    {
        var setting = (await context.Setting.Get<global::app.module.crypto.setting.@this>()).Argon2id;
        if (setting.NoPlace is { } wrong) return context.Error<Binary>(wrong);
        var argon = PasswordBasedKeyDerivationAlgorithm.Argon2id(new Argon2Parameters
        {
            DegreeOfParallelism = 1, MemorySize = memory.ToInt64(), NumberOfPasses = passes.ToInt64(),
        });

        await Enter(setting.Parallel, context.CancellationToken);
        try { return context.Ok<Binary>(await Task.Run(() => argon.DeriveBytes(password.Value, salt.Value, 32))); }
        catch (CryptographicException)
        {
            return context.Error<Binary>(new ActionError(
                $"This machine couldn't give the {memory} KiB of memory this password takes to work out.", "PasswordNoMemory", 500));
        }
        finally { Leave(); }
    }

    public async Task<data.@this<Key>> Create(Create action)
    {
        var context = action.Context;
        // the name and whether it is the default are read whole: one that doesn't read fails the create with its own error
        return data.@this<Key>.From(await action.Name.Use(text => action.Default.Use(async first =>
        {
            if (text.Clr<string>() is not { } name || string.IsNullOrWhiteSpace(name))
                return context.Error<Key>(new ActionError("Encryption key name cannot be empty", "ValidationError", 400));
            return await Create(context, name, first.Value, () => Make(context, name));
        })));
    }

    public Task<data.@this<Key>> Archive(Archive action) => Archive(action.Name, action.Force, action.Context);

    public Task<data.@this<Key>> Unarchive(Unarchive action) => Unarchive(action.Name, action.Context);

    public Task<data.@this<Key>> SetDefault(SetDefault action) => SetDefault(action.Name, action.Context);

    public Task<data.@this<Key>> Rename(Rename action) => Rename(action.Name, action.NewName, action.Context);

    public async Task<data.@this<global::app.type.item.list.@this<Key>>> List(actor.context.@this context)
    {
        var (setting, error) = await Setting(context);
        if (error != null) return context.Error<global::app.type.item.list.@this<Key>>(error);
        return context.Ok<global::app.type.item.list.@this<Key>>(setting!.Key);
    }

    private protected override Task<data.@this<Key>> First(actor.context.@this asker) => Make(asker, "default");

    // A new key named name, its id, its secret and its pair from the machine's randomness, closed by the lock the
    // asker's crypto setting names. A lock that isn't loaded stops it: nothing is closed by another in its place.
    private async Task<data.@this<Key>> Make(actor.context.@this context, string name)
    {
        var named = await (await context.Setting.Get<global::app.module.crypto.setting.@this>()).Lock.Letters(context);
        var (@lock, missing) = context.App.Code.Get<ILock>(named);
        if (@lock == null)
            return context.Error<Key>(new ActionError(
                $"no lock named '{named}' is loaded, so no encryption key was made: load it, or set %!crypto.setting.lock% to one that is",
                "LockNotLoaded", 404) { list = [missing!] });

        var types = context.App.type.list;
        var pair = new Pair();
        return await new Key(types[typeof(Key)])
        {
            Name = name,
            Id = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(Key.IdLength)),
            Lock = @lock.Name,
            Algorithm = Pair.Algorithm,
            PublicKey = Base64Url.EncodeToString(pair.PublicKey),
            Created = new(DateTimeOffset.UtcNow, types[typeof(global::app.type.item.datetime.@this)]),
        }.Close(@lock, RandomNumberGenerator.GetBytes(32), pair.Secret, context);
    }
}
