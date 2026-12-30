using app.error;
using Name = global::app.data.@this<global::app.type.item.text.@this>;
using Flag = global::app.data.@this<global::app.type.item.@bool.@this>;

namespace app.module.setting.named.code;

/// <summary>
/// The code that changes the app's setting of named things <typeparamref name="TSetting"/>, held by the system actor: each
/// change is made on a copy of it, which changes itself, and is one save of its row. One change at a time; the default is
/// made at the first ask.
/// </summary>
public abstract class @this<T, TSetting>
    where T : global::app.type.item.@this, global::app.type.item.ICreate<T>, INamed<T>
    where TSetting : named.@this<T>
{
    /// <summary>The first one, made when <paramref name="asker"/> asks for the app's default and it holds none.</summary>
    private protected abstract Task<data.@this<T>> First(actor.context.@this asker);

    /// <summary>The one named, in use or archived; the default when no name was given. A name given is read whole: one that
    /// doesn't read fails with its own error, never answering the default in its place.</summary>
    private protected async Task<data.@this<T>> Get(Name? name, actor.context.@this context)
    {
        if (name is not { IsInitialized: true }) return await Default(context);
        return data.@this<T>.From(await name.Use(async text => await Named(context, text.Clr<string>()!)));
    }

    // the one in use or archived under name
    private async Task<data.@this<T>> Named(actor.context.@this context, string name)
    {
        var (setting, error) = await Setting(context);
        if (error != null) return context.Error<T>(error);
        if (setting!.Get(name) is not { } item) return context.Error<T>(setting.Missing(name));
        return context.Ok<T>(item);
    }

    /// <summary>A new one named <paramref name="name"/>, as <paramref name="make"/> makes it, first when
    /// <paramref name="first"/>. A name taken is refused before it is made.</summary>
    private protected async Task<data.@this<T>> Create(actor.context.@this context, string name, bool first, Func<Task<data.@this<T>>> make)
        => await Change(context, async next =>
        {
            if (next.Get(name) != null) return context.Error<T>(next.Duplicate(name));
            var made = await make();
            if (await made.Value() is not { } item) return made;
            // a new default goes first, in the same write: the store never holds a moment with another first
            if (next.Add(item, first) is { } error) return context.Error<T>(error);
            return context.Ok<T>(item);
        });

    /// <summary>The one named, archived. The name and the force are read whole: one that doesn't read fails with its own
    /// error. One archived already is as asked; the default is archived only by force.</summary>
    private protected async Task<data.@this<T>> Archive(Name name, Flag force, actor.context.@this context)
        => data.@this<T>.From(await name.Use(text => force.Use(async forced => (data.@this)await Change(context, text.Clr<string>()!,
            (next, item) => next.IsArchived(item) ? null : next.Archive(item, forced.Value)))));

    /// <summary>The one named, in use again. The name is read whole: one that doesn't read fails with its own error. One in
    /// use already is as asked.</summary>
    private protected async Task<data.@this<T>> Unarchive(Name name, actor.context.@this context)
        => data.@this<T>.From(await name.Use(async text => (data.@this)await Change(context, text.Clr<string>()!,
            (next, item) => next.IsInUse(item) ? null : next.Unarchive(item))));

    /// <summary>The one named, first in use. The name is read whole: one that doesn't read fails with its own error, never
    /// "not found". The first moves in one write: the store never holds a moment with another first; the default already is
    /// as asked.</summary>
    private protected async Task<data.@this<T>> SetDefault(Name name, actor.context.@this context)
        => data.@this<T>.From(await name.Use(async text => (data.@this)await Change(context, text.Clr<string>()!, (next, item) =>
        {
            if (next.IsArchived(item)) return next.Unusable(text.Clr<string>()!);
            next.Default = item;
            return null;
        })));

    /// <summary>The one named, under a new name. Both are read whole: one that doesn't read fails with its own error. One
    /// row holds them all, so the rename is one write, of them as they are now: a change made meanwhile is kept.</summary>
    private protected async Task<data.@this<T>> Rename(Name name, Name renamed, actor.context.@this context)
        => data.@this<T>.From(await renamed.Use(to => name.Use(async text =>
        {
            if (to.Clr<string>() is not { } newName || string.IsNullOrWhiteSpace(newName))
                return context.Error<T>(new ActionError("New name cannot be empty", "ValidationError", 400));
            return await Change(context, text.Clr<string>()!, (next, item) => next.Rename(item, newName));
        })));

    /// <summary>The default: the setting's; with none, one made now and saved. The store is read and written as the app's
    /// System, whoever asks; the answer is the asker's.</summary>
    public async Task<data.@this<T>> Default(actor.context.@this asker)
    {
        var context = asker.App.actor.list.System.Context;
        // what is there answers at once, nothing made; rows that can't be read are answered inside, by the make's read
        var (setting, _) = await Setting(context);
        if (setting?.Default is { } item) return asker.Ok<T>(item);

        // the default is made once: of two first asks at once, the second waits, finds what the first made, and
        // answers it — never a second one, which would leave what the first was used for with nothing to answer to
        return await Change(asker, async next =>
        {
            if (next.Default is { } item) return asker.Ok<T>(item);
            var made = await First(asker);
            if (await made.Value() is not { } first) return asker.Error<T>(made.Error!);
            // nothing is in memory before the store holds it: not saved, the save's error is the answer, whole
            if (next.Add(first, true) is { } error) return asker.Error<T>(error);
            return asker.Ok<T>(first);
        });
    }

    // The app's own are the system actor's: its setting, whichever actor asks. Its rows are read first — a read before
    // them would see none and a save would overwrite them; rows that could not be read are the error, never an empty list
    // (a default made then would replace them).
    private protected async Task<(TSetting? Setting, global::app.error.@this? Error)> Setting(actor.context.@this context)
    {
        var system = context.App.actor.list.System.Setting;
        var loaded = await system.Load();
        if (!loaded.Success) return (null, loaded.Error);
        var setting = await system.Get<TSetting>();
        var read = await setting.Load(context);
        if (!read.Success) return (null, read.Error);
        return (setting, null);
    }

    // They change one change at a time: each reads the lists inside, so none writes over another's.
    private readonly SemaphoreSlim _make = new(1, 1);

    // Whether this flow is inside a change already: a change's save signs its row, and that signing may ask for the
    // app's identity (and make it) — inside the same flow it goes on at once, never waiting on the change it is part of.
    private readonly AsyncLocal<bool> _inside = new();

    // A change of the one the app holds under the name: the change answers why it can't, or nothing; the answer is that
    // one as the copy holds it after (a renamed one under its new name).
    private Task<data.@this<T>> Change(actor.context.@this context, string name, Func<TSetting, T, global::app.error.@this?> change)
        => Change(context, next =>
        {
            if (next.Get(name) is not { } item) return Task.FromResult(context.Error<T>(next.Missing(name)));
            if (change(next, item) is { } error) return Task.FromResult(context.Error<T>(error));
            return Task.FromResult(context.Ok<T>(next.Get(item)!));
        });

    // One change, as the step says (a step is the app's own code; what may run is the access gate's): the setting as it
    // is now, a copy of it the change makes on itself, and the copy saved; its answer, in context, is the change's. A
    // change that fails answers at once, and one that leaves the copy as it was is as asked already: it saves nothing. A
    // failed save answers its error whole.
    // One at a time: a change waits its turn, unless this flow already holds it; nothing in it waits on a person. What
    // runs inside a change in the same flow goes through the gate unheld — so a provider called from inside a change must
    // not start changes in parallel there: they would all be inside, none waiting on another.
    private async Task<data.@this<T>> Change(actor.context.@this context, Func<TSetting, Task<data.@this<T>>> change)
    {
        var gate = !_inside.Value;
        if (gate)
        {
            await _make.WaitAsync();
            _inside.Value = true;
        }
        try
        {
            var (now, error) = await Setting(context);
            if (error != null) return context.Error<T>(error);
            var next = (TSetting)now!.Copy();
            var answer = await change(next);
            if (!answer.Success) return answer;
            if (next.IsUnchanged(now)) return answer;
            var saved = await context.App.actor.list.System.Setting.Save(next);
            if (!saved.Success) return context.Error<T>(saved.Error!);
            return answer;
        }
        finally
        {
            if (gate)
            {
                _inside.Value = false;
                _make.Release();
            }
        }
    }
}
