using database = app.module.db.code.sqlite.@this;
using File = app.type.item.path.file.@this;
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
    // the name of each app's database here, found at its first step: where it lies, and whether it is in memory, is the same
    // for as long as the app lives
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<app.@this, string> _name = new();
    // each build's databases, by where the Setup that makes each is written; they go with the build
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<global::app.module.build.@this,
        System.Collections.Concurrent.ConcurrentDictionary<string, database.build>> _build = new();
    private readonly sqlite.id.@this _id = new();
    // where nothing is written: what a select reads where no database is made yet
    private readonly database _empty;

    public Sqlite(actor.context.@this context)
    {
        _context = context;
        _empty = new(context, _id);
    }

    public string Name => "sqlite";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public Task<data.@this> Select(select action, source.@this source)
        => Do(source, action.Context, async database => await (await database.IsThere(action.Context) ? database : _empty).Select(action));

    public Task<data.@this> Query(query action, source.@this source)
        => Do(source, action.Context, async database => await (await database.IsThere(action.Context) ? database : _empty).Query(action));

    public Task<data.@this> Insert(insert action, source.@this source)
        => Do(source, action.Context, database => database.Insert(action));

    public Task<data.@this> Upsert(upsert action, source.@this source)
        => Do(source, action.Context, database => database.Upsert(action));

    public Task<data.@this> Update(update action, source.@this source)
        => Do(source, action.Context, database => database.Update(action));

    public Task<data.@this> Delete(delete action, source.@this source)
        => Do(source, action.Context, database => database.Delete(action));

    public Task<data.@this> Execute(execute action, source.@this source)
        => Do(source, action.Context, database => database.Execute(action));

    public Task<data.@this> Create(create action, source.@this source)
        => Do(source, action.Context, database => database.Create(action));

    public Task<data.@this> Alter(alter action, source.@this source)
        => Do(source, action.Context, database => database.Alter(action));

    public Task<data.@this> Drop(drop action, source.@this source)
        => Do(source, action.Context, database => database.Drop(action));

    public async Task<data.@this<List>> Setup(source.@this source, actor.context.@this context)
        => data.@this<List>.From(await Do(source, context, async database => context.Ok(
            await database.IsThere(context) ? await database.Setup(context) : new List<string>())));

    public async Task<ISchema> Schema(global::app.goal.@this setup, IReadOnlyList<global::app.goal.step.action.@this> action,
        actor.context.@this context)
    {
        var all = _build.GetValue(context.App.build!, _ => new());
        var name = setup.Path!.Absolute;
        // one that holds what isn't asked for (an answer that was refused, a step that is changed) can't be gone on from
        if (all.TryGetValue(name, out var schema) && !schema.Begins(action) && all.TryRemove(name, out schema)) schema.Dispose();
        schema = all.GetOrAdd(name, _ => new database.build(_context, _id));
        await schema.Make(action, context);
        return schema;
    }

    // What `work` answers on the database of `source`; what stops it on the way is the answer.
    private async Task<data.@this> Do(source.@this source, actor.context.@this context, Func<database, Task<data.@this>> work)
    {
        try { return await work(await Database(source)); }
        catch (global::app.error.AppException stopped) { return context.Error(stopped.Error); }
        catch (OperationCanceledException) { return context.Error(global::app.error.GoalError.Cancelled()); }
    }

    // The database of `source`: the one there is for its file, else one made now. One in memory is its test's, by the name
    // the test gives it, and ends with the test.
    private async ValueTask<database> Database(source.@this source)
    {
        // one that is gone (its test ended) is asked for again by the long way, which says why
        if (_name.TryGetValue(source.App, out var name) && _database.TryGetValue(name, out var database)) return database;
        var file = source.File;
        name = !source.IsMemory || source.Test is not { } test ? file.Absolute : test.Database(file, each => new entry(this, each));
        database = await Database(source, file, name);
        _name.AddOrUpdate(source.App, name);
        return database;
    }

    private async ValueTask<database> Database(source.@this source, File file, string name)
    {
        if (_database.TryGetValue(name, out var database)) return database;
        if (source.IsMemory) return _database.GetOrAdd(name, _ => new database(_context, _id));
        var allowed = await file.Authorize(global::app.type.item.path.verb.write, source.System);
        if (!allowed.Success || allowed.Exits)
            throw new global::app.error.AppException(allowed.Error ?? new Error(
                $"The database at {file} needs a permission, and the question for it waits for its answer.", "PermissionDenied", 403));
        return _database.GetOrAdd(name, _ => new database((Place)allowed.Peek(), _context, _id));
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
            sqlite._database[name] = new database(sqlite._context, sqlite._id);
        }

        public void Dispose()
        {
            if (_sqlite._database.TryRemove(_name, out var database)) database.Dispose();
        }
    }

    public void Dispose()
    {
        foreach (var database in _database.Values) database.Dispose();
        foreach (var (_, all) in _build)
            foreach (var schema in all.Values) schema.Dispose();
        _empty.Dispose();
    }
}
