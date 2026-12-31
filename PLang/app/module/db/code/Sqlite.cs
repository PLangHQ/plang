using database = app.module.db.code.sqlite.@this;
using databases = app.module.db.code.sqlite.list.@this;
using folder = app.module.db.code.sqlite.folder.@this;
using List = app.type.item.list.@this;

namespace app.module.db.code;

/// <summary>
/// SQLite, the kind of database a program has when it says none. It holds each database it has opened, one for all who
/// come with the same file, and gives every new row it writes its id. There may be one for each user of a program, and not all
/// stay open: one that was closed is opened again by the next step on it. It opens them as the app whose provider it is, which
/// every app made from that one shares.
/// </summary>
public sealed class Sqlite : IDatabase, IDisposable
{
    private readonly actor.context.@this _context;
    private readonly databases _database = new();
    // the database of each data source, found at its first step: where it lies, and whether it is in memory, is the same for
    // as long as the data source is
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<source.@this, database> _found = new();
    // what a build knows of each database, and what the app itself does, by the goal that makes it; they go with the build,
    // and with the app
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<object,
        System.Collections.Concurrent.ConcurrentDictionary<string, database.build>> _schema = new();
    private readonly sqlite.id.@this _id = new();
    // where nothing is written: what a select reads where no database is made yet
    private readonly database _empty;
    private volatile bool _isDisposed;

    public Sqlite(actor.context.@this context)
    {
        _context = context;
        _empty = new(context, _id);
    }

    public string Name => "sqlite";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public Task<data.@this> Select(select action, source.@this source, @event.@this? @event)
        => Read(action, source, @event, static (database, action, @event) => database.Select(action, @event));

    public Task<data.@this> Query(query action, source.@this source, @event.@this? @event)
        => Read(action, source, @event, static (database, action, @event) => database.Query(action, @event));

    public Task<data.@this> Insert(insert action, source.@this source, @event.@this? @event)
        => Write(action, source, @event, static (database, action, ready, @event) => database.Insert(action, ready, @event));

    public Task<data.@this> Upsert(upsert action, source.@this source, @event.@this? @event)
        => Write(action, source, @event, static (database, action, ready, @event) => database.Upsert(action, ready, @event));

    public Task<data.@this> Update(update action, source.@this source, @event.@this? @event)
        => Write(action, source, @event, static (database, action, ready, @event) => database.Update(action, ready, @event));

    public Task<data.@this> Delete(delete action, source.@this source, @event.@this? @event)
        => Write(action, source, @event, static (database, action, ready, @event) => database.Delete(action, ready, @event));

    public Task<data.@this> Execute(execute action, source.@this source, @event.@this? @event)
        => Write(action, source, @event, static (database, action, ready, @event) => database.Execute(action, ready, @event));

    public Task<data.@this> Create(create action, source.@this source) => Write(action, source, null, static (database, action, ready, _) => database.Create(action, ready));

    public Task<data.@this> Alter(alter action, source.@this source) => Write(action, source, null, static (database, action, ready, _) => database.Alter(action, ready));

    public Task<data.@this> Drop(drop action, source.@this source) => Write(action, source, null, static (database, action, ready, _) => database.Drop(action, ready));

    public Error? Refused(source.@this source)
    {
        try { return new folder(source).Refused; }
        catch (global::app.error.AppException stopped) { return stopped.Error; }
    }

    public async Task<data.@this> Look(source.@this source, actor.context.@this context)
    {
        var folder = new folder(source);
        // a name with a variable is a folder for each value, and each is asked about when there is one
        if (source.Name.Part.Any(part => part.IsVariable)) return context.Ok();
        await folder.Place(context);
        await folder.Look(context);
        return context.Ok();
    }

    public async Task<data.@this<List>> Setup(source.@this source, actor.context.@this context)
        => data.@this<List>.From(await On(source, context, (Sqlite: this, context), static async (database, at) =>
        {
            if (await database.IsThere(at.context)) return at.context.Ok(await database.Setup(at.context));
            // none of its steps is done, so they run from the first, which makes it
            at.Sqlite._database.Renew(database.Name);
            return at.context.Ok(new List<string>());
        }));

    public async Task<bool> IsThere(source.@this source, actor.context.@this context)
    {
        while (true)
        {
            var database = await Enter(source, context);
            // one that is open knows of the file it opened, and that one may be gone
            try { if (!database.IsLost) return await database.IsThere(context); }
            finally { _database.Leave(database); }
        }
    }

    public async Task<data.@this> Remove(source.@this source, actor.context.@this context)
    {
        while (true)
        {
            var database = await Database(source, context);
            await database.May(context);
            if (!database.Shut(isUsed: true))
            {
                await Ended(database, source, context);
                continue;
            }
            var isClosed = false;
            try
            {
                await database.Rest(context);
                // asked when nobody is on it any more, so what it says holds: another file at its name is another database
                var isLost = database.IsLost;
                if (!isLost && !await database.IsThere(context)) return context.Error(new Error($"There is no database {source.Said} to delete.", "DatabaseMissing", 404));
                isClosed = true;
                database.Close();
                if (isLost) continue;
                await database.Remove(context);
                return context.Ok();
            }
            finally
            {
                if (isClosed) _database.Forget(database); else database.Open();
            }
        }
    }

    public async Task<ISchema> Schema(global::app.goal.@this? setup, IReadOnlyList<global::app.goal.step.action.@this> action,
        actor.context.@this context)
    {
        var all = _schema.GetValue((object?)context.App.build ?? setup?.App ?? context.App, _ => new());
        var name = setup?.Address ?? "";
        // one that holds what isn't asked for (an answer that was refused, a step that is changed) can't be gone on from
        if (all.TryGetValue(name, out var schema) && !schema.Begins(action) && all.TryRemove(name, out schema)) schema.Dispose();
        schema = all.GetOrAdd(name, _ => new database.build(_context, _id, setup?.Name));
        await schema.Make(action, context);
        return schema;
    }

    // What `work` reads for `action` on the database of `source`. Reading makes none: where there is none, what is read is what
    // its setup goal makes, on a database that is gone after.
    private Task<data.@this> Read<T>(T action, source.@this source, @event.@this? @event, Func<database, T, @event.@this?, Task<data.@this>> work) where T : ISql
        => On(source, action.Context, (Sqlite: this, action, source, @event, work), static (database, at)
            => database.IsReady(at.source) ? at.work(database, at.action, at.@event) : at.Sqlite.First(database, at.action, at.source, at.@event, at.work));

    // The same, on `database` before it is known to be there and set up.
    private async Task<data.@this> First<T>(database database, T action, source.@this source, @event.@this? @event,
        Func<database, T, @event.@this?, Task<data.@this>> work) where T : ISql
    {
        var context = action.Context;
        if (!await database.IsThere(context))
        {
            await Missing(database, source, context);
            return source.Setup == null ? await work(_empty, action, @event) : await Passing(action, source, @event, work);
        }
        if (!database.IsReady(source)) await Ready(database, source, context);
        return await work(database, action, @event);
    }

    // What `work` answers for `action`, which writes to the database of `source`. It makes the database and sets it up, when that
    // is to be done, at the moment it asks for: what it is handed for that is null when there is nothing to do.
    private Task<data.@this> Write<T>(T action, source.@this source, @event.@this? @event,
        Func<database, T, Func<Task>?, @event.@this?, Task<data.@this>> work) where T : ISql
        => On(source, action.Context, (Sqlite: this, action, source, @event, work), static (database, at)
            => at.work(database, at.action, database.IsReady(at.source) ? null : at.Sqlite.Made(database, at.source, at.action.Context), at.@event));

    // What `work`, handed `at`, answers on the database of `source`. Where it didn't work out, and the file of that database turned
    // out not to be at its name any more, nothing of it was saved, and it is done on the one that is there now.
    private async Task<data.@this> On<T>(source.@this source, actor.context.@this context, T at, Func<database, T, Task<data.@this>> work)
    {
        while (true)
        {
            var database = await Enter(source, context);
            try
            {
                var answer = await work(database, at);
                if (answer.Success || !database.IsMoved) return answer;
            }
            catch (global::app.error.AppException) when (database.IsMoved) { }
            finally { _database.Leave(database); }
        }
    }

    // What makes `database`, that of `source`, when it isn't there, and sets it up.
    private Func<Task> Made(database database, source.@this source, actor.context.@this context) => async () =>
    {
        if (!await database.IsThere(context))
        {
            await Missing(database, source, context);
            await database.Make(context);
        }
        if (!database.IsReady(source)) await Ready(database, source, context);
    };

    // Goes on when `database`, that of `source`, which isn't there, is one plang makes now, and none is there by nearly its name.
    private async Task Missing(database database, source.@this source, actor.context.@this context)
    {
        var folder = new folder(source);
        if (source.Path != null) await folder.Look(context);
        if (!source.IsMade)
            throw new global::app.error.AppException(new Error($"There is no database at {folder.File}: the data source {source} says no setup goal, "
                + "so it is somebody else's and plang makes none.", "DatabaseMissing", 404));
        if (_database.Had(database.Name))
            throw new global::app.error.AppException(new Error($"The program's database, {folder.File}, was deleted while the program ran. "
                + "Setup makes its tables, and it runs when the program starts: start it again.", "DatabaseMissing", 404));
    }

    // What `work` reads for `action` where `source` has no database yet: one in memory, for this step alone, set up as the
    // first write would. It is gone when its rows are read.
    private async Task<data.@this> Passing<T>(T action, source.@this source, @event.@this? @event,
        Func<database, T, @event.@this?, Task<data.@this>> work) where T : ISql
    {
        using var passing = new database(_context, _id);
        await Ready(passing, source, action.Context);
        return await work(passing, action, @event);
    }

    // Goes on when `database`, that of `source`, is set up: what of its setup goal hasn't run there runs now, all of it saved or
    // none. What stops that is thrown, so that it isn't taken for something the step's own SQL did.
    private async Task Ready(database database, source.@this source, actor.context.@this context)
    {
        if (source.Setup != null && !await source.IsDone(await database.Mark(context), context))
        {
            var answer = await database.Whole(async lent =>
            {
                // whoever comes with this one gets the connection that has the transaction, and after it, one as any
                var setup = source.Copy();
                _found.AddOrUpdate(setup, lent);
                try
                {
                    var done = await setup.Start(await lent.Mark(context), context);
                    return done.Success && done.Exits
                        ? context.Error(new Error($"The setup goal of the data source {source} waits for an answer, and the step that came to it can't.", "SetupWaits", 400)) : done;
                }
                finally { _found.AddOrUpdate(setup, database); }
            }, context);
            if (!answer.Success) throw new global::app.error.AppException(answer.Error!);
        }
        database.Ready(source);
    }

    // The database of `source`, which isn't closed until `Leave` says this one is done with it.
    private async ValueTask<database> Enter(source.@this source, actor.context.@this context)
    {
        while (true)
        {
            var database = await Database(source, context);
            if (database.Enter()) return database;
            await Ended(database, source, context);
        }
    }

    // Goes on when `database`, that of `source`, which lets nobody in, is to be asked for again.
    private async Task Ended(database database, source.@this source, actor.context.@this context)
    {
        // somebody is closing it, or deleting it, or did: SQLite opens it again when that is done
        if (database.End is { } end) await end.WaitAsync(context.CancellationToken);
        // the file at its name is opened when nobody is on the old one any more
        else if (database.IsMoved)
        {
            await database.Close(context);
            _database.Forget(database);
        }
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        // it is found by the long way, which says why when its test ended
        _found.Remove(source);
    }

    // The database of `source`: the one there is for its file, else one made now. One in memory is its test's, by the name
    // the test gives it, and ends with the test. A file a step said is asked about each time, so a permission that is taken
    // back holds at once.
    private ValueTask<database> Database(source.@this source, actor.context.@this context)
        => _found.TryGetValue(source, out var database) && (source.Path == null || database.IsLent) ? new(database) : Find(source, context);

    private async ValueTask<database> Find(source.@this source, actor.context.@this context)
    {
        var folder = new folder(source);
        var name = folder.File.Absolute;
        // the app's own that is open lies where its name says, which was asked when it was opened
        if (source.Path == null && !source.IsMemory && _database[name] is { } database)
        {
            _found.AddOrUpdate(source, database);
            return database;
        }
        var place = source.IsMemory && source.Path == null ? null : await folder.Place(context);
        name = place?.Absolute ?? name;
        if (source is { IsMemory: true, Test: { } test })
            name = test.Database(folder.File, each => new databases.entry(_database, new database(_context, _id) { Name = each }));
        if (_database[name] is { } open) database = open;
        else
        {
            var max = (await context.Setting.Get<setting.@this>()).Open.Max;
            _database.Most = max == null ? int.MaxValue : (int)Math.Clamp(max.ToInt64(), 1, int.MaxValue);
            database = _database.Add(source.IsMemory || place == null ? new database(_context, _id) { Name = name }
                : new database(place, source.Path != null, _context, _id)
                    { Name = name, Freed = _database.Freed, IsProgram = source.Setup == null && source.IsMade });
        }
        if (source.Path == null) _found.AddOrUpdate(source, database);
        return database;
    }

    public void Dispose()
    {
        _isDisposed = true;
        _database.Dispose();
        foreach (var (_, all) in _schema)
            foreach (var schema in all.Values) schema.Dispose();
        _empty.Dispose();
    }
}
