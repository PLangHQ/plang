using Place = app.type.item.path.file.place.@this;
using Run = app.goal.setup.run.@this;
using table = app.type.table.@this;
using text = app.type.item.text.@this;

namespace app.module.db.code.sqlite;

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

    /// <summary>The one in the file at <paramref name="place"/>, where the gate said yes to writing.</summary>
    internal @this(Place place, actor.context.@this context, id.@this id) : this(new medium.file(place), context, id) { }

    private @this(medium.@this medium, actor.context.@this context, id.@this id)
    {
        _medium = medium;
        _id = id;
        connection = new connection.list.@this(medium, context.App.type.list, id);
        _create = new(new allow.create(), true, Create);
        _alter = new(new allow.alter(), true, Alter);
        _drop = new(new allow.drop(), false, Drop);
    }

    /// <summary>Whether it is there: one in a file is once it is made.</summary>
    internal ValueTask<bool> IsThere(actor.context.@this context) => _medium.IsThere(context);

    /// <summary>Makes the database when it isn't there: only this does, so nothing that reads one makes it.</summary>
    internal Task Make(actor.context.@this context) => _medium.Make(context);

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
    internal async Task<data.@this> Select(select action) => await Read(action, (await action.One.Value())?.Value == true);

    /// <summary>What <paramref name="action"/> asks, a table: rows, or what a table is.</summary>
    internal Task<data.@this> Query(query action) => Read(action, false);

    private async Task<data.@this> Read(ISql action, bool isOne)
    {
        var allow = Reads(action)!;
        var context = action.Context;
        var sql = await action.Sql.Value();
        var value = await Value(action.Value);
        var connection = await Take(context);
        // left with its goal, it goes back with the rows; until then a step that stops gives it back here
        var isLeft = false;
        try
        {
            var answer = await connection.Run(sql!, value, allow, context);
            if (!answer.Success) return answer;
            if (isOne) return await One((table)answer.Peek(), connection, context);
            connection.Leave(context.call.Scope);
            isLeft = true;
            return answer;
        }
        finally { if (!isLeft) connection.Dispose(); }
    }

    // The first row of `rows`, the rest of them never read; its value when it has one column, empty when there is no row.
    private async Task<data.@this> One(table rows, connection.@this connection, actor.context.@this context)
    {
        var row = rows.First(context);
        connection.Drop();
        if (row == null) return context.Ok();
        return context.Ok(rows.Column.Count > 1 ? row.Peek() : await ((dict)row.Peek()).Entries(context).First().Value());
    }

    // ---- rows written

    /// <summary>Adds the rows <paramref name="action"/> says, and answers the id each has.</summary>
    internal Task<data.@this> Insert(insert action) => Write(action);

    /// <summary>Adds the rows <paramref name="action"/> says, or changes the ones that are there, and answers the id each
    /// has.</summary>
    internal Task<data.@this> Upsert(upsert action) => Write(action);

    /// <summary>Changes rows, and answers how many.</summary>
    internal async Task<data.@this> Update(update action) => await Write(action, (await action.Optional.Value())?.Value == true);

    /// <summary>Takes rows out, and answers how many.</summary>
    internal Task<data.@this> Delete(delete action) => Write(action);

    /// <summary>Changes rows in any way, and answers how many.</summary>
    internal Task<data.@this> Execute(execute action) => Write(action);

    private async Task<data.@this> Write(ISql action, bool isOptional = false)
    {
        var write = Writes(action, isOptional)!;
        var context = action.Context;
        var sql = (await action.Sql.Value())!;
        // a file or an address is read here, before anybody waits for the place to write
        var rows = await Rows(action);
        await Make(context);
        using var connection = await Take(context);
        if (context.call.Scope?.GetItem<Run>() is { } run && run.Ends(context.call.Current?.Action))
            return await Once(run, connection, Add, context);
        return rows.IsList ? await connection.Write(Add, context) : await Add();

        Task<data.@this> Add() => connection.Run(sql, rows, write, context);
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
    internal Task<data.@this> Create(create action) => Change(action);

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
    internal Task<data.@this> Alter(alter action) => Change(action);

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
    internal Task<data.@this> Drop(drop action) => Change(action);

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
    private async Task<data.@this> Change(ISetup action)
    {
        var context = action.Context;
        if (context.call.Scope?.GetItem<Run>() is not { } run) return context.Error(action.Outside);
        var sql = (await action.Sql.Value())!;
        var value = await Value(action.Value);
        await Make(context);
        using var connection = await Take(context);
        List<string> warning = [];
        var answer = await Change(Changes(action)!, sql, value, connection, warning, work => run.Ends(context.call.Current?.Action)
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

    /// <summary>The steps of Setup whose work it holds, each by its key.</summary>
    internal async Task<List<string>> Setup(actor.context.@this context)
    {
        using var connection = await Take(context);
        return await _mark.All(new schema.@this(connection, context));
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

    public void Dispose() => connection.Dispose();
}
