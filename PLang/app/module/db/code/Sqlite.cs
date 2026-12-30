using database = app.module.db.code.sqlite.@this;
using folder = app.module.db.code.sqlite.folder.@this;
using List = app.type.item.list.@this;

namespace app.module.db.code;

/// <summary>
/// SQLite, the kind of database a program has when it says none. It holds each database it has opened, one for all who
/// come with the same file, and gives every new row it writes its id. There may be one for each user of a program, and the
/// server's memory decides how many stay open: when less than a fifth of it is free, the one that was used longest ago and that
/// nobody is using is closed for each that is opened, and opened again by the next step on it. It opens them as the app whose
/// provider it is, which every app made from that one shares.
/// </summary>
public sealed class Sqlite : IDatabase, IDisposable
{
    // How many databases in files may be open with nothing asked about memory.
    private const int Few = 64;

    private readonly actor.context.@this _context;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, database> _database = new();
    // the database of each data source, found at its first step: where it lies, and whether it is in memory, is the same for
    // as long as the data source is
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<source.@this, database> _found = new();
    // what a build knows of each database, and what the app itself does, by the goal that makes it; they go with the build,
    // and with the app
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<object,
        System.Collections.Concurrent.ConcurrentDictionary<string, database.build>> _schema = new();
    // the names of the programs' own databases that were there when they were closed, under `_gate`
    private readonly HashSet<string> _program = [];
    private readonly sqlite.id.@this _id = new();
    // where nothing is written: what a select reads where no database is made yet
    private readonly database _empty;
    private readonly Lock _gate = new();
    // the most that may be open, as `%!db.setting.open.max%` said when the last one was opened
    private volatile int _most = int.MaxValue;
    // how many more are to be closed: somebody was using them all. Changed under `_gate`
    private volatile int _over;
    // how many are being closed, and are still found among the ones that are open; under `_gate`
    private int _closing;
    private volatile bool _isDisposed;

    public Sqlite(actor.context.@this context)
    {
        _context = context;
        _empty = new(context, _id);
    }

    public string Name => "sqlite";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public Task<data.@this> Select(select action, source.@this source) => Read(action, source, static (database, action) => database.Select(action));

    public Task<data.@this> Query(query action, source.@this source) => Read(action, source, static (database, action) => database.Query(action));

    public Task<data.@this> Insert(insert action, source.@this source) => Write(action, source, static (database, action, ready) => database.Insert(action, ready));

    public Task<data.@this> Upsert(upsert action, source.@this source) => Write(action, source, static (database, action, ready) => database.Upsert(action, ready));

    public Task<data.@this> Update(update action, source.@this source) => Write(action, source, static (database, action, ready) => database.Update(action, ready));

    public Task<data.@this> Delete(delete action, source.@this source) => Write(action, source, static (database, action, ready) => database.Delete(action, ready));

    public Task<data.@this> Execute(execute action, source.@this source) => Write(action, source, static (database, action, ready) => database.Execute(action, ready));

    public Task<data.@this> Create(create action, source.@this source) => Write(action, source, static (database, action, ready) => database.Create(action, ready));

    public Task<data.@this> Alter(alter action, source.@this source) => Write(action, source, static (database, action, ready) => database.Alter(action, ready));

    public Task<data.@this> Drop(drop action, source.@this source) => Write(action, source, static (database, action, ready) => database.Drop(action, ready));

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
            lock (at.Sqlite._gate) at.Sqlite._program.Remove(database.Name);
            return at.context.Ok(new List<string>());
        }));

    public async Task<bool> IsThere(source.@this source, actor.context.@this context)
    {
        while (true)
        {
            var database = await Enter(source, context);
            // one that is open knows of the file it opened, and that one may be gone
            try { if (!database.IsLost) return await database.IsThere(context); }
            finally { Leave(database); }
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
                if (isClosed) Forget(database); else database.Open();
            }
        }
    }

    public async Task<ISchema> Schema(global::app.goal.@this setup, IReadOnlyList<global::app.goal.step.action.@this> action,
        actor.context.@this context)
    {
        var all = _schema.GetValue((object?)context.App.build ?? setup.App ?? context.App, _ => new());
        var name = setup.Address!;
        // one that holds what isn't asked for (an answer that was refused, a step that is changed) can't be gone on from
        if (all.TryGetValue(name, out var schema) && !schema.Begins(action) && all.TryRemove(name, out schema)) schema.Dispose();
        schema = all.GetOrAdd(name, _ => new database.build(_context, _id));
        await schema.Make(action, context);
        return schema;
    }

    // What `work` reads for `action` on the database of `source`. Reading makes none: where there is none, what is read is what
    // its setup goal makes, on a database that is gone after.
    private Task<data.@this> Read<T>(T action, source.@this source, Func<database, T, Task<data.@this>> work) where T : ISql
        => On(source, action.Context, (Sqlite: this, action, source, work), static (database, at)
            => database.IsReady ? at.work(database, at.action) : at.Sqlite.First(database, at.action, at.source, at.work));

    // The same, on `database` before it is known to be there and set up.
    private async Task<data.@this> First<T>(database database, T action, source.@this source, Func<database, T, Task<data.@this>> work) where T : ISql
    {
        var context = action.Context;
        if (!await database.IsThere(context))
        {
            await Missing(database, source, context);
            return source.Setup == null ? await work(_empty, action) : await Passing(action, source, work);
        }
        if (!database.IsReady) await Ready(database, source, context);
        return await work(database, action);
    }

    // What `work` answers for `action`, which writes to the database of `source`. It makes the database and sets it up, when that
    // is to be done, at the moment it asks for: what it is handed for that is null when there is nothing to do.
    private Task<data.@this> Write<T>(T action, source.@this source, Func<database, T, Func<Task>?, Task<data.@this>> work) where T : ISql
        => On(source, action.Context, (Sqlite: this, action, source, work), static (database, at)
            => at.work(database, at.action, database.IsReady ? null : at.Sqlite.Made(database, at.source, at.action.Context)));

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
            finally { Leave(database); }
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
        if (!database.IsReady) await Ready(database, source, context);
    };

    // Goes on when `database`, that of `source`, which isn't there, is one plang makes now, and none is there by nearly its name.
    private async Task Missing(database database, source.@this source, actor.context.@this context)
    {
        var folder = new folder(source);
        if (source.Path != null) await folder.Look(context);
        if (!source.IsMade)
            throw new global::app.error.AppException(new Error($"There is no database at {folder.File}: the data source {source} says no setup goal, "
                + "so it is somebody else's and plang makes none.", "DatabaseMissing", 404));
        bool isGone;
        lock (_gate) isGone = _program.Contains(database.Name);
        if (isGone)
            throw new global::app.error.AppException(new Error($"The program's database, {folder.File}, was deleted while the program ran. "
                + "Setup makes its tables, and it runs when the program starts: start it again.", "DatabaseMissing", 404));
    }

    // What `work` reads for `action` where `source` has no database yet: one in memory, for this step alone, set up as the
    // first write would. It is gone when its rows are read.
    private async Task<data.@this> Passing<T>(T action, source.@this source, Func<database, T, Task<data.@this>> work) where T : ISql
    {
        using var passing = new database(_context, _id);
        await Ready(passing, source, action.Context);
        return await work(passing, action);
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
        database.IsReady = true;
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
            Forget(database);
        }
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        // it is found by the long way, which says why when its test ended
        _found.Remove(source);
    }

    // `database`, whose connections are closed, is no more among the ones that are open, and who waited for that goes on. That a
    // program's own was there is kept before it goes, so that whoever opens it next is told. Another that has its name since
    // stays.
    private void Forget(database database)
    {
        if (database is { IsProgram: true, IsKnown: true })
            lock (_gate) _program.Add(database.Name);
        _database.TryRemove(new(database.Name, database));
        database.Dispose();
    }

    private void Leave(database database)
    {
        if (database.Leave()) Trim(1);
        else if (_over > 0) Trim(0);
        // it is only a name somebody read by, with no file: it isn't one that is open, and no other goes for it
        if (database is { IsKnown: false, IsKept: true } && database.Shut()) Forget(database);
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
        if (source.Path == null && !source.IsMemory && _database.TryGetValue(name, out var database))
        {
            _found.AddOrUpdate(source, database);
            return database;
        }
        var place = source.IsMemory && source.Path == null ? null : await folder.Place(context);
        name = place?.Absolute ?? name;
        if (source is { IsMemory: true, Test: { } test }) name = test.Database(folder.File, each => new entry(this, each));
        if (!_database.TryGetValue(name, out database))
        {
            var max = (await context.Setting.Get<setting.@this>()).Open.Max;
            _most = max == null ? int.MaxValue : (int)Math.Clamp(max.ToInt64(), 1, int.MaxValue);
            database = _database.GetOrAdd(name, name => source.IsMemory || place == null ? new database(_context, _id) { Name = name }
                : new database(place, source.Path != null, _context, _id)
                    { Name = name, Freed = Freed, IsProgram = source.Setup == null && source.IsMade });
        }
        if (source.Path == null) _found.AddOrUpdate(source, database);
        return database;
    }

    // A database's last connection came back.
    private void Freed()
    {
        if (_over > 0) Trim(0);
    }

    // Closes the ones that have to go for the `opened` that were opened now: those used longest ago that nobody is using. They
    // are chosen under the lock and closed outside it, so nobody waits for that but who asks for one of them. Where too few are
    // free, the rest goes when somebody is done.
    private void Trim(int opened)
    {
        List<database> all = [];
        lock (_gate)
        {
            // one in memory can't go, so it takes no other's place
            var count = _database.Count(each => each.Value.IsKept) - _closing;
            var free = count > Few ? Free : null;
            // the memory SQLite may keep pages in, for all databases of the process: what it has, and what is free
            if (free is { } bytes) SQLitePCL.raw.sqlite3_soft_heap_limit64(Math.Max(SQLitePCL.raw.sqlite3_memory_used() + Math.Max(bytes, 0), 1));
            // before anybody is looked at, so who is done meanwhile comes here too
            var over = _over = Over(opened, count, free);
            if (over > 0)
                // one at a time, never a copy of all: what the dictionary's own Values is takes its every lock
                all = [.. _database.Select(each => each.Value).Where(database => database.IsIdle)
                    .OrderBy(database => database.Used).Take(over).Where(database => database.Shut())];
            _over = over - all.Count;
            _closing += all.Count;
        }
        foreach (var database in all)
        {
            database.Close();
            Forget(database);
            lock (_gate) _closing--;
        }
    }

    // How many of the `count` that are open are to be closed when `opened` were opened now, under `_gate`: those over the most that
    // is said, and past the first few, where nothing is `free`, one for each that was opened. While that isn't known, no more than
    // the few stay.
    private int Over(int opened, int count, long? free)
    {
        var over = Math.Max(count - _most, 0);
        if (count <= Few || free > 0) return over;
        var few = count - Few;
        return Math.Max(over, free == null ? few : Math.Min(_over + opened, few));
    }

    // How many bytes of the memory are free above a fifth of it, less than none when they are used; null while .NET can't say.
    private long? Free
    {
        get
        {
            var memory = GC.GetGCMemoryInfo();
            if (memory.MemoryLoadBytes == 0) return null;
            // .NET cleans harder from nine tenths of the server's memory in use, of the container's where there is one; a fifth
            // is free up to eight of those nine
            return memory.HighMemoryLoadThresholdBytes / 9 * 8 - memory.MemoryLoadBytes;
        }
    }

    // A test's entry among the databases: one in memory, under its name until the test ends.
    private sealed class entry : IDisposable
    {
        private readonly Sqlite _sqlite;
        private readonly string _name;

        internal entry(Sqlite sqlite, string name)
        {
            _sqlite = sqlite;
            _name = name;
            sqlite._database[name] = new database(sqlite._context, sqlite._id) { Name = name };
        }

        public void Dispose()
        {
            if (_sqlite._database.TryRemove(_name, out var database)) database.Dispose();
        }
    }

    public void Dispose()
    {
        _isDisposed = true;
        foreach (var database in _database.Values) database.Dispose();
        foreach (var (_, all) in _schema)
            foreach (var schema in all.Values) schema.Dispose();
        _empty.Dispose();
    }
}
