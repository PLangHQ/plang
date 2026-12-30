using number = app.type.item.number.@this;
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
public sealed class @this : IDisposable
{
    private readonly medium.@this _medium;
    private readonly allow.@this _select = new allow.select(), _insert = new allow.insert(), _create = new allow.create();
    private readonly mark.list.@this _mark = new();

    /// <summary>The database's connections: the ones nobody is using.</summary>
    public connection.list.@this connection { get; }

    /// <summary>One in memory, there as long as a connection to it is. Its rows are of the types of
    /// <paramref name="context"/>'s app.</summary>
    public @this(actor.context.@this context) : this(new medium.memory(), context) { }

    /// <summary>The one in the file at <paramref name="place"/>, where the gate said yes to writing.</summary>
    internal @this(Place place, actor.context.@this context) : this(new medium.file(place), context) { }

    private @this(medium.@this medium, actor.context.@this context)
    {
        _medium = medium;
        connection = new connection.list.@this(medium, context.App.type.list);
    }

    /// <summary>Whether it is there: one in a file is once it is made.</summary>
    internal ValueTask<bool> IsThere(actor.context.@this context) => _medium.IsThere(context);

    /// <summary>Makes the database when it isn't there: only this does, so nothing that reads one makes it.</summary>
    internal Task Make(actor.context.@this context) => _medium.Make(context);

    // ---- what an action asks

    /// <summary>The rows <paramref name="action"/> asks for: a table, or what its one row holds.</summary>
    internal async Task<data.@this> Select(select action)
    {
        var context = action.Context;
        var sql = await action.Sql.Value();
        var value = await Value(action.Value);
        var isOne = (await action.One.Value())?.Value == true;
        var connection = await Take(context);
        // left with its goal, it goes back with the rows; until then a step that stops gives it back here
        var isLeft = false;
        try
        {
            var answer = await connection.Run(sql!, value, _select, context);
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

    /// <summary>Adds the row <paramref name="action"/> says, and answers its id: the one the step gives, else
    /// <paramref name="next"/>. Empty when the SQL adds none (<c>insert or ignore</c>, and the row is there).</summary>
    internal async Task<data.@this> Insert(insert action, long next)
    {
        var context = action.Context;
        var sql = await action.Sql.Value();
        var value = await Value(action.Value);
        var id = value?.Get("id", context) is { } entry && await entry.Value() is { IsNull: false } item
            ? new data.@this("id", item, context: context) : new data.@this("id", next, context: context);
        await Make(context);
        using var connection = await Take(context);
        var run = context.call.Scope?.GetItem<Run>();
        return run?.Ends(context.call.Current?.Action) == true ? await Once(run, connection, Add, context) : await Add();

        async Task<data.@this> Add()
        {
            var answer = await connection.Run(sql!, value, id, _insert, context);
            if (!answer.Success) return answer;
            return connection.Changed > 0 ? context.Ok(id.Peek()) : context.Ok();
        }
    }

    /// <summary>Makes what <paramref name="action"/> says, as a step of Setup: only there. What is there already is left as
    /// it is, with a warning.</summary>
    internal async Task<data.@this> Create(create action)
    {
        var context = action.Context;
        if (context.call.Scope?.GetItem<Run>() is not { } run)
            return context.Error(new Error("A table, a view or an index is made in Setup, by a step of its own, and nowhere else.", "CreateOutsideSetup", 403));
        var sql = (await action.Sql.Value())!;
        var value = await Value(action.Value);
        await Make(context);
        using var connection = await Take(context);
        string? warning = null;
        var answer = run.Ends(context.call.Current?.Action) ? await Once(run, connection, Add, context) : await connection.Write(Add, context);
        // said when the place to write is free again: the channel may be a goal of the program's, and that may write too
        if (answer.Success && warning != null)
            await context.Actor!.Channel[global::app.channel.list.@this.Error].WriteText(warning + "\n");
        return answer;

        async Task<data.@this> Add()
        {
            using var memory = new @this(context);
            using var other = await memory.connection.Take(context);
            var schema = new schema.@this(connection, context);
            var empty = new schema.@this(other, context);
            var made = await schema.Made(sql, _create, empty);
            if (made is var (type, name) && await schema.Has(type, name))
            {
                warning = await Warning(type, name, schema, empty);
                return context.Ok();
            }

            var done = await connection.Run(sql, value, null, _create, context);
            if (!done.Success || made is not ("table", var table) || await schema.HasId(table)) return done;
            return context.Error(new Error(
                $"The table {table} has no id. Every table has one, a whole number that is its key: write `id integer primary key` first among its columns.",
                "TableIdMissing", 400));
        }

        // what is there already, and the columns a table there lacks of the ones the step names
        async Task<string> Warning(string type, string name, schema.@this schema, schema.@this empty)
        {
            var words = $"db.create: the {type} {name} is there already, so nothing was made.";
            if (type == "table" && await empty.Make(sql, _create))
            {
                var column = await schema.Column(name);
                var missing = (await empty.Column(name)).Where(each => !column.Contains(each, StringComparer.OrdinalIgnoreCase)).ToList();
                if (missing.Count > 0) words += $" It has no column {string.Join(", ", missing)}, which the step names.";
            }
            return words;
        }
    }

    /// <summary>The steps of Setup whose work it holds, each by its key.</summary>
    internal async Task<List<string>> Setup(actor.context.@this context)
    {
        using var connection = await Take(context);
        return await _mark.All(new schema.@this(connection, context));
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

    public void Dispose() => connection.Dispose();
}
