using database = app.module.db.code.sqlite.@this;
using Place = app.type.item.path.file.place.@this;
using List = app.type.item.list.@this;

namespace app.module.db.code;

/// <summary>
/// SQLite, the kind of database a program has when it says none. It holds each database it has opened, one for all who
/// come with the same file, and gives every new row in this process its id. It opens them as the app whose provider it
/// is, which every app made from that one shares.
/// </summary>
public sealed class Sqlite : IDatabase, IDisposable
{
    private readonly actor.context.@this _context;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, database> _database = new();
    private readonly sqlite.id.@this _id = new();
    // where nothing is written: what a select reads where no database is made yet
    private readonly database _empty;

    public Sqlite(actor.context.@this context)
    {
        _context = context;
        _empty = new(context);
    }

    public string Name => "sqlite";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public Task<data.@this> Select(select action, source.@this source)
        => Do(source, action.Context, async database => await (await database.IsThere(action.Context) ? database : _empty).Select(action));

    public Task<data.@this> Insert(insert action, source.@this source)
        => Do(source, action.Context, database => database.Insert(action, _id.Next()));

    public Task<data.@this> Create(create action, source.@this source)
        => Do(source, action.Context, database => database.Create(action));

    public async Task<data.@this<List>> Setup(source.@this source, actor.context.@this asker)
        => data.@this<List>.From(await Do(source, asker, async database => asker.Ok(
            await database.IsThere(asker) ? await database.Setup(asker) : new List<string>())));

    // What `work` answers on the database of `source`; what stops it on the way is the answer.
    private async Task<data.@this> Do(source.@this source, actor.context.@this asker, Func<database, Task<data.@this>> work)
    {
        try { return await work(await Database(source)); }
        catch (global::app.error.AppException stopped) { return asker.Error(stopped.Error); }
        catch (OperationCanceledException) { return asker.Error(global::app.error.GoalError.Cancelled()); }
    }

    // The database of `source`: the one there is for its file, else one made now. One in memory is its test's, by the name
    // the test gives it, and ends with the test.
    private async ValueTask<database> Database(source.@this source)
    {
        var file = source.File;
        if (source.IsMemory)
        {
            if (source.Test is not { } test) return _database.GetOrAdd(file.Absolute, _ => new database(_context));
            return _database[test.Database(file, name => new held(this, name))];
        }
        if (_database.TryGetValue(file.Absolute, out var there)) return there;
        var allowed = await file.Authorize(global::app.type.item.path.verb.write, source.System);
        if (!allowed.Success || allowed.Exits)
            throw new global::app.error.AppException(allowed.Error ?? new Error(
                $"The database at {file} needs a permission, and the question for it waits for its answer.", "PermissionDenied", 403));
        return _database.GetOrAdd(file.Absolute, _ => new database((Place)allowed.Peek(), _context));
    }

    // A database in memory, held for a test under a name until the test ends.
    private sealed class held : IDisposable
    {
        private readonly Sqlite _sqlite;
        private readonly string _name;

        internal held(Sqlite sqlite, string name)
        {
            _sqlite = sqlite;
            _name = name;
            sqlite._database[name] = new database(sqlite._context);
        }

        public void Dispose()
        {
            if (_sqlite._database.TryRemove(_name, out var database)) database.Dispose();
        }
    }

    public void Dispose()
    {
        foreach (var database in _database.Values) database.Dispose();
        _empty.Dispose();
    }
}
