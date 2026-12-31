using IMark = app.goal.setup.IMark;
using Place = app.type.item.path.file.place.@this;
using pool = app.module.db.code.sqlite.connection.list.@this;
using Run= app.goal.setup.run.@this;

namespace app.module.db.code.sqlite;

using @event = global::app.module.db.@event.@this;
using table = global::app.type.table.@this;
using text = global::app.type.item.text.@this;

/// <summary>
/// A database in SQLite: in memory, its own, which no other reaches; or in a file. It answers for itself; what asks it
/// never knows which kind of database it is. A step on it begins by reading the rows still owed to its run, so a run is
/// owed the rows of one select at most, and what a step reads is what the steps before it left.
/// </summary>
public sealed partial class @this : IDisposable
{
    private readonly medium.@this _medium;
    private readonly allow.@this _select = new allow.select(), _query = new allow.query();
    private readonly change _create, _alter, _drop;
    private readonly write.@this _insert = new write.insert(), _upsert = new write.upsert();
    private readonly write.@this _delete = new write.count(new allow.delete()), _execute = new write.count(new allow.execute());
    private readonly write.@this _update = new write.update(false), _optional = new write.update(true);
    private readonly mark.list.@this _mark = new();
    private readonly id.@this _id;

    /// <summary>The database's connections: the ones nobody is using.</summary>
    public connection.list.@this connection { get; }

    /// <summary>One in memory, there as long as a connection to it is. Its rows are of the types of
    /// <paramref name="context"/>'s app, and new ones get their ids from <paramref name="id"/>.</summary>
    internal @this(actor.context.@this context, id.@this id) : this(new medium.memory(), context, id) { }

    /// <summary>The one in the file at <paramref name="place"/>, where the gate said yes to writing: to the step that comes when
    /// it <paramref name="isSaid"/> by a step, else to the app, whose own it is.</summary>
    internal @this(Place place, bool isSaid, actor.context.@this context, id.@this id) : this(new medium.file(place, isSaid), context, id) { }

    private @this(medium.@this medium, actor.context.@this context, id.@this id)
        : this(medium, new connection.list.@this(medium, context.App.type.list, id), id) => connection.Freed = () => Freed?.Invoke();

    private @this(medium.@this medium, connection.list.@this connection, id.@this id)
    {
        _medium = medium;
        _id = id;
        this.connection = connection;
        _create = new(new allow.create(), true, Create);
        _alter = new(new allow.alter(), true, Alter);
        _drop = new(new allow.drop(), false, Drop);
    }

    /// <summary>Whether it is there: it is once it is made.</summary>
    internal ValueTask<bool> IsThere(actor.context.@this context) => _medium.IsThere(context);

    /// <summary>Makes the database when it isn't there: only this does, so nothing that reads one makes it.</summary>
    internal Task Make(actor.context.@this context) => _medium.Make(context);

    // ---- who is using it

    private readonly Lock _gate = new();
    // how many steps are on it now; one that is done may have left rows to be read, and they keep it too
    private volatile int _user;
    // done when it is closed for good, or lets steps in again; null while it does
    private TaskCompletionSource? _end;
    // whether it was said that its file was opened
    private bool _isCounted;

    /// <summary>Told when the last of its connections comes back.</summary>
    internal Action? Freed { get; init; }

    /// <summary>Whether what it holds is kept when it is closed: one in memory is gone then.</summary>
    internal bool IsKept => _medium.IsKept;

    /// <summary>Whether it is known to be there, or to have been.</summary>
    internal bool IsKnown => _medium.IsKnown;

    /// <summary>Whether it is the program's own, in a file: Setup makes it, as the program starts, and nothing else does once it
    /// was there.</summary>
    internal bool IsProgram { get; init; }

    /// <summary>What it is found by among the databases that are open: where its file lies, or its test's name for it. Empty for
    /// one that is nobody's to find.</summary>
    internal string Name { get; init; } = "";

    /// <summary>Whether it is another's, whose one connection is lent to whoever comes to this one.</summary>
    internal bool IsLent { get; private init; }

    // the data sources whose setup was found done on it, each as its app has it: two apps may have one with other steps, and
    // both come to this database. It keeps none of them alive
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<source.@this, source.@this> _ready = new();

    /// <summary>Whether all that sets up <paramref name="source"/> has run on it, as somebody found since it was opened. One
    /// that is lent is ready for whoever is handed it: a setup is what runs there.</summary>
    internal bool IsReady(source.@this source) => IsLent || _ready.TryGetValue(source.Root, out _);

    /// <summary>All that sets up <paramref name="source"/> has run on it.</summary>
    internal void Ready(source.@this source) => _ready.TryAdd(source.Root, source.Root);

    /// <summary>When a step last came to it (<see cref="Environment.TickCount64"/>); 0 for one nobody came to yet.</summary>
    internal long Used { get; private set; }

    /// <summary>Whether it can be closed until somebody comes to it again: somebody was on it, and no step is, and no rows are
    /// still read. One that was just made is waited for by who made it, and one in memory is there only as long as it is
    /// open.</summary>
    internal bool IsIdle
    {
        get { lock (_gate) return IsKept && _end == null && Used != 0 && _user == 0 && connection.IsFree; }
    }

    /// <summary>Whether its file was deleted, or has another in its place, asked now.</summary>
    internal bool IsLost => connection.Lost != null;

    /// <summary>Whether its file was deleted, or has another in its place, as a step on it found. What is at its name now is
    /// another database.</summary>
    internal bool IsMoved => connection.IsMoved;

    /// <summary>One more step is on it, until <see cref="Leave"/>; false when it lets nobody in (<see cref="End"/>), or its file
    /// isn't at its name any more.</summary>
    internal bool Enter()
    {
        lock (_gate)
        {
            if (_end != null || IsMoved) return false;
            _user++;
            Used = Environment.TickCount64;
            return true;
        }
    }

    /// <summary>A step that came is done with it. The answer is whether its file was opened since it was made, said once: to the
    /// first step that leaves it after that.</summary>
    internal bool Leave()
    {
        lock (_gate)
        {
            _user--;
            return !_isCounted && (_isCounted = IsKept && IsKnown);
        }
    }

    /// <summary>What who comes waits for when nobody is let in: that it is closed for good, or lets steps in again. Null while it
    /// does.</summary>
    internal Task? End
    {
        get { lock (_gate) return _end?.Task; }
    }

    /// <summary>Lets nobody in from here on, until <see cref="Open"/> or <see cref="Dispose"/>. False when somebody else did that
    /// already, or somebody uses it and that <paramref name="isUsed"/> isn't fine.</summary>
    internal bool Shut(bool isUsed = false)
    {
        lock (_gate)
        {
            if (_end != null || !isUsed && !IsIdle) return false;
            // who waits goes on elsewhere, not on the thread that closes it
            _end = new(TaskCreationOptions.RunContinuationsAsynchronously);
            return true;
        }
    }

    /// <summary>Lets steps in again, those that waited first of all.</summary>
    internal void Open()
    {
        TaskCompletionSource? end;
        lock (_gate) (end, _end) = (_end, null);
        end?.TrySetResult();
    }

    /// <summary>Waits until no step is on it and no rows are still read; those a run is owed are read to their end meanwhile,
    /// whoever's it is. What takes too long is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
    internal async Task Rest(actor.context.@this context)
    {
        if (!await connection.Rest(() => _user == 0, context.CancellationToken))
            throw new global::app.error.AppException(new Error(
                $"The database is busy: a step is still on it after {pool.Patience / 1000} seconds. Nothing of it was deleted.", "DatabaseBusy", 503));
    }

    /// <summary>Closes the connections of one that nobody is let in to and nobody uses.</summary>
    internal void Close() => connection.Dispose();

    /// <summary>Closes the connections of one whose file isn't at its name any more, once the steps that are on it are done; one
    /// that takes too long is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
    internal async Task Close(actor.context.@this context) => await connection.End(context.CancellationToken);

    /// <summary>Goes on when the step of <paramref name="context"/> may delete all of it; what stops that is thrown.</summary>
    internal Task May(actor.context.@this context) => _medium.May(context);

    /// <summary>Deletes all of it, once it is closed. What of it can't be is thrown.</summary>
    internal Task Remove(actor.context.@this context) => _medium.Remove(context);

    /// <summary>
    /// Does <paramref name="work"/>, many steps, on this database as one: all of it is saved, or nothing. It is handed the
    /// database as its steps are to have it, on the one connection that has the transaction, lent to each in turn, and what a
    /// step there begins and undoes is its own part alone.
    /// </summary>
    internal async Task<data.@this> Whole(Func<@this, Task<data.@this>> work, actor.context.@this context)
    {
        using var connection = await Take(context);
        return await connection.Write(() => connection.Lend(pool => work(new(_medium, pool, _id) { IsLent = true }), context), context);
    }

    // ---- what an action does here: a run goes by these, and so does a build. Null for one that isn't of the kind, so an
    // action that is in none of them has nothing here to do.

    // What the SQL of `action` may do when it reads rows.
    private allow.@this? Reads(ISql action) => action switch { select => _select, query => _query, _ => null };

    // How `action` writes rows; with `isOptional` an update that changes none is fine.
    private write.@this? Writes(ISql action, bool isOptional = false) => action switch
    {
        insert => _insert,
        upsert => _upsert,
        update => isOptional ? _optional : _update,
        delete => _delete,
        execute => _execute,
        _ => null,
    };

    // How `action` changes what the database is made of.
    private change? Changes(ISql action) => action switch { create => _create, alter => _alter, drop => _drop, _ => null };

    // ---- rows read

    /// <summary>The rows <paramref name="action"/> asks for: a table, or what its one row holds.</summary>
    internal async Task<data.@this> Select(select action, @event? @event) => await Read(action, (await action.One.Value())?.Value == true, @event);

    /// <summary>What <paramref name="action"/> asks, a table: rows, or what a table is.</summary>
    internal Task<data.@this> Query(query action, @event? @event) => Read(action, false, @event);

    private async Task<data.@this> Read(ISql action, bool isOne, @event? @event)
    {
        var allow = Reads(action)!;
        var context = action.Context;
        var sql = await action.Sql.Value();
        for (var turn = 0; ; turn++)
        {
            hook.@this? hook = null;
            if (@event != null)
            {
                (hook, var stopped) = await Look(sql!, allow, @event, turn, context);
                if (hook == null) return stopped!;
            }
            var value = await Value(action.Value);
            var connection = await Take(context);
            // left with its goal, it goes back with the rows; until then a step that stops gives it back here
            var isLeft = false;
            try
            {
                var answer = await connection.Run(sql!, value, allow, hook, context);
                if (hook is { IsStale: true }) continue;
                if (!answer.Success) return answer;
                if (isOne) return await One((table)answer.Peek(), connection, context);
                connection.Leave(context.call.Scope);
                isLeft = true;
                return answer;
            }
            finally { if (!isLeft) connection.Dispose(); }
        }
    }

    // ---- a step that an event on a table may be for

    // How many times a statement is looked at, while the tables it is about change.
    private const int Looks = 10;

    // What `sql` does to the tables `event` has, for the statement that is then run, once the events before it have run: they
    // hold no connection, and may write here themselves. Null with the step's answer when it isn't to be run.
    private async Task<(hook.@this? Hook, data.@this? Answer)> Look(text sql, allow.@this allow, @event @event, int turn, actor.context.@this context)
    {
        if (turn == Looks)
            return (null, context.Error(new Error("The database is busy: its tables were changed each time the step was about to run. Nothing was done.", "DatabaseBusy", 503)));
        hook.@this? hook;
        using (var connection = await Take(context))
        {
            (hook, var failed) = await connection.Look(sql, allow, @event, context);
            if (hook == null) return (null, failed);
        }
        if (await @event.Before(hook.Touch) is { } answer) return (null, answer);
        hook.Look(@event);
        return (hook, null);
    }

    // The first row of `rows`, the rest of them never read; its value when it has one column, empty when there is no row.
    private async Task<data.@this> One(table rows, connection.@this connection, actor.context.@this context)
    {
        var row = rows.First(context);
        connection.Drop();
        if (row == null) return context.Ok();
        return context.Ok(rows.Column.Count > 1 ? row.Peek() : await ((dict)row.Peek()).Entries(context).First().Value());
    }

    // ---- rows written: each does `ready`, when there is one, once what the step gives it is read and before it asks for a
    // connection, so a step whose values can't be read leaves no database behind. With an `event` its tables have to be there
    // to be looked at before anything is read, since an event before the statement may set what the step gives it.

    /// <summary>Adds the rows <paramref name="action"/> says, and answers the id each has.</summary>
    internal Task<data.@this> Insert(insert action, Func<Task>? ready, @event? @event) => Write(action, ready, @event);

    /// <summary>Adds the rows <paramref name="action"/> says, or changes the ones that are there, and answers the id each
    /// has.</summary>
    internal Task<data.@this> Upsert(upsert action, Func<Task>? ready, @event? @event) => Write(action, ready, @event);

    /// <summary>Changes rows, and answers how many.</summary>
    internal async Task<data.@this> Update(update action, Func<Task>? ready, @event? @event)
        => await Write(action, ready, @event, (await action.Optional.Value())?.Value == true);

    /// <summary>Takes rows out, and answers how many.</summary>
    internal Task<data.@this> Delete(delete action, Func<Task>? ready, @event? @event) => Write(action, ready, @event);

    /// <summary>Changes rows in any way, and answers how many.</summary>
    internal Task<data.@this> Execute(execute action, Func<Task>? ready, @event? @event) => Write(action, ready, @event);

    private async Task<data.@this> Write(ISql action, Func<Task>? ready, @event? @event, bool isOptional = false)
    {
        var write = Writes(action, isOptional)!;
        var context = action.Context;
        var sql = (await action.Sql.Value())!;
        // a file or an address is read here, before anybody waits for the place to write
        var rows = @event == null ? await Rows(action) : null;
        if (ready != null) await ready();
        for (var turn = 0; ; turn++)
        {
            hook.@this? hook = null;
            if (@event != null)
            {
                (hook, var stopped) = await Look(sql, write.Allow, @event, turn, context);
                if (hook == null) return stopped!;
                rows ??= await Rows(action);
            }
            using var connection = await Take(context);
            if (context.call.Scope?.GetItem<Run>() is { } run && run.Ends(context.call.Current?.Action))
                return await Once(run, connection, Add, context);
            var answer = rows!.IsList || write.IsSeeking ? await connection.Write(Add, context) : await Add();
            if (hook == null) return answer;
            if (hook.IsStale) continue;
            if (answer.Success || hook.IsSaved) hook.Hand(@event!);
            return answer;

            Task<data.@this> Add() => connection.Run(sql, rows!, write, hook, context);
        }
    }

    // The rows `action` writes: the list or the form it is given, or the one its values say.
    private async ValueTask<row.list.@this> Rows(ISql action)
    {
        var context = action.Context;
        var value = await Value(action.Value);
        if (action is not IRow { Row: var row, Field: var field }) return new(value, context);
        var dict = await Value(field);
        if (row is not { IsInitialized: true } && dict == null) return new(value, context);
        var item = row == null ? null : await row.Value();
        if (row?.Error is { } unread) throw new global::app.error.AppException(unread);
        return item is null or { IsNull: true }
            ? throw new global::app.error.AppException(new Error("Row is empty: there is no list, and no form, to take the fields from.", "RowRefused", 400))
            : new(item, dict, value, context);
    }

    // ---- what the database is made of

    /// <summary>Makes what <paramref name="action"/> says. What is there already is left as it is, with a warning.</summary>
    internal Task<data.@this> Create(create action, Func<Task>? ready) => Change(action, ready);

    private Task<data.@this> Create(text sql, dict? value, connection.@this connection, schema.@this schema, List<string> warning,
        actor.context.@this context) => Empty(context, async empty =>
    {
        var made = await schema.Made(sql, _create.Allow, empty);
        if (made is var (type, name) && await schema.Has(type, name))
        {
            var words = $"db.create: the {type} {name} is there already, so nothing was made.";
            // the columns a table there lacks of the ones the step names
            if (type == "table" && await empty.Make(sql, _create.Allow))
            {
                var column = await schema.Column(name);
                var missing = (await empty.Column(name)).Where(each => !column.Contains(each, StringComparer.OrdinalIgnoreCase)).ToList();
                if (missing.Count > 0) words += $" It has no column {string.Join(", ", missing)}, which the step names.";
            }
            warning.Add(words);
            return context.Ok();
        }

        var done = await connection.Do(sql, value, _create.Allow, context);
        if (!done.Success || made is not ("table", var table) || await schema.HasId(table)) return done;
        return context.Error(new Error(
            $"The table {table} has no id. Every table has one, a whole number that is its key: write `id integer primary key` first among its columns.",
            "TableIdMissing", 400));
    });

    /// <summary>Changes a table as <paramref name="action"/> says. A column that is there already is left as it is, with a
    /// warning.</summary>
    internal Task<data.@this> Alter(alter action, Func<Task>? ready) => Change(action, ready);

    private async Task<data.@this> Alter(text sql, dict? value, connection.@this connection, schema.@this schema, List<string> warning,
        actor.context.@this context)
    {
        var done = await connection.Do(sql, value, _alter.Allow, context);
        if (done.Success) return done;
        if (await Empty(context, empty => schema.Added(sql, _alter.Allow, _create.Allow, empty)) is not var (table, column)
            || !(await schema.Column(table)).Contains(column, StringComparer.OrdinalIgnoreCase)) return done;
        warning.Add($"db.alter: the column {column} is in the table {table} already, so nothing was added.");
        return context.Ok();
    }

    /// <summary>Drops what <paramref name="action"/> says, and nothing else: the rows that point to a table's rows stay as they
    /// are, with a warning that names their tables.</summary>
    internal Task<data.@this> Drop(drop action, Func<Task>? ready) => Change(action, ready);

    private async Task<data.@this> Drop(text sql, dict? value, connection.@this connection, schema.@this schema, List<string> warning,
        actor.context.@this context)
    {
        var act = connection.Named(sql, _drop.Allow);
        var done = await connection.Do(sql, value, _drop.Allow, context);
        if (!done.Success || act is not { Kind: "table", First: { } table }) return done;
        var pointing = await schema.Pointing(table);
        if (pointing.Count > 0) warning.Add($"db.drop: the table {table} is gone, and {string.Join(", ", pointing)} still "
            + $"{(pointing.Count == 1 ? "points" : "point")} to it.");
        return done;
    }

    // Does `work` with a database in memory that has nothing in it, and is gone after.
    private async Task<T> Empty<T>(actor.context.@this context, Func<schema.@this, Task<T>> work)
    {
        using var memory = new @this(context, _id);
        using var connection = await memory.connection.Take(context);
        return await work(new schema.@this(connection, context));
    }

    // The work of a change: what the developer should hear of it is added to `warning`.
    private delegate Task<data.@this> Work(text sql, dict? value, connection.@this connection, schema.@this schema, List<string> warning,
        actor.context.@this context);

    // A change to what the database is made of: what its SQL may do, whether rows are held to their foreign keys meanwhile,
    // and its work.
    private sealed record change(allow.@this Allow, bool IsKeyed, Work Work);

    // Does the work of `change` as `done` has it done, saved or undone; it fails when the table of what Setup has run isn't as
    // it was after it.
    private Task<data.@this> Change(change change, text sql, dict? value, connection.@this connection, List<string> warning,
        Func<Func<Task<data.@this>>, Task<data.@this>> done, actor.context.@this context)
    {
        return change.IsKeyed ? done(Guarded) : connection.Unkeyed(() => done(Guarded), context);

        async Task<data.@this> Guarded()
        {
            var schema = new schema.@this(connection, context);
            var shape = await _mark.Shape(schema);
            var answer = await change.Work(sql, value, connection, schema, warning, context);
            return !answer.Success || shape.SequenceEqual(await _mark.Shape(schema)) ? answer
                : context.Error(new Error($"The SQL would change {sqlite.mark.list.@this.Table}, the table of what Setup has run, and only plang does that.",
                    "SqlRefused", 403));
        }
    }

    // Does `action`, a change to what the database is made of, as a step of Setup: only there. It is all saved or none of it.
    private async Task<data.@this> Change(ISetup action, Func<Task>? ready)
    {
        var context = action.Context;
        var run = context.call.Scope?.GetItem<Run>();
        var sql = (await action.Sql.Value())!;
        var value = await Value(action.Value);
        if (ready != null) await ready();
        using var connection = await Take(context);
        List<string> warning = [];
        var answer = await Change(Changes(action)!, sql, value, connection, warning, work => run?.Ends(context.call.Current?.Action) == true
            ? Once(run, connection, work, context) : connection.Write(work, context), context);
        if (!answer.Success) return answer;
        // said when the place to write is free again: the channel may be a goal of the program's, and that may write too
        foreach (var words in warning)
        {
            var written = await context.Actor!.Channel[global::app.channel.list.@this.Error].WriteText(words + "\n");
            if (!written.Success) return written;
        }
        return answer;
    }

    // ---- Setup

    /// <summary>The steps of a setup whose work it holds, each by its key.</summary>
    internal async Task<List<string>> Setup(actor.context.@this context)
    {
        using var connection = await Take(context);
        // by these it is told what still has to run, so they are never those of a file that is gone
        if (connection.Lost is { } lost) throw new global::app.error.AppException(lost.Error);
        return await _mark.All(new schema.@this(connection, context));
    }

    /// <summary>The marks it holds now, for a setup whose every step it keeps.</summary>
    internal async Task<IMark> Mark(actor.context.@this context) => new keeper(this, [.. await Setup(context)], context);

    // The marks of a run on `database`: `done` those it had as the run began, and one more for each step whose work isn't in the
    // database, a select's.
    private sealed class keeper(@this database, HashSet<string> done, actor.context.@this context) : IMark
    {
        public Task<data.@this> Has(Step step, string key) => Task.FromResult<data.@this>(context.Ok(done.Contains(key)));

        public async Task<data.@this> Add(Step step, string key, bool isMarked)
        {
            if (isMarked) return context.Ok();
            using var connection = await database.Take(context);
            return await connection.Write(async () =>
            {
                await database._mark.Add(new schema.@this(connection, context), key);
                return context.Ok();
            }, context);
        }
    }

    // Does the `work` of the step `run` is at, and marks it, both saved or neither. Another process may have done it since
    // this one looked: then there is nothing to do.
    private async Task<data.@this> Once(Run run, connection.@this connection, Func<Task<data.@this>> work, actor.context.@this context)
    {
        var schema = new schema.@this(connection, context);
        var answer = await connection.Write(async () =>
        {
            if (await _mark.Has(schema, run.Key)) return context.Ok();
            var done = await work();
            if (done.Success) await _mark.Add(schema, run.Key);
            return done;
        }, context);
        if (answer.Success) run.Mark();
        return answer;
    }

    // ---- how

    // A connection for a step, once the rows its run is still owed are read: they lie with the goals it is in, outward.
    private async ValueTask<connection.@this> Take(actor.context.@this context)
    {
        for (var frame = context.call.Current; frame != null; frame = frame.Caller) frame.GetItem<connection.@this>()?.Dispose();
        return await connection.Take(context);
    }

    private async ValueTask<dict?> Value(data.@this<dict>? property)
    {
        if (property is not { IsInitialized: true }) return null;
        var value = await property.Value();
        return property.Error is { } error ? throw new global::app.error.AppException(error) : value;
    }

    /// <summary>Its end: it is closed for good, and who waited for that goes on.</summary>
    public void Dispose()
    {
        TaskCompletionSource end;
        lock (_gate) end = _end ??= new(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Dispose();
        end.TrySetResult();
    }
}
