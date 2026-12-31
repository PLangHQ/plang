using System.Text.RegularExpressions;
using text = app.type.item.text.@this;

namespace app.module.db.code.sqlite.schema;

/// <summary>What tables, views and indexes a database has, as SQLite says it over one <paramref name="connection"/>, asked
/// for <paramref name="context"/>. What stops a question is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
internal sealed class @this(connection.@this connection, actor.context.@this context)
{
    // a name no column of a program has, since it is another each time: what a table made to look at something has alone, and
    // what a column is called while the SQL is asked whether it misses it
    private readonly string _none = $"plang_{Guid.NewGuid():N}";

    private readonly allow.@this _plang = new allow.plang();

    /// <summary>Whether it has the <paramref name="type"/> (table, view, index) <paramref name="name"/>.</summary>
    internal async Task<bool> Has(string type, string name)
        => (await Ask("select 1 from sqlite_master where type = @type and name = @name collate nocase", ("type", type), ("name", name))).Count > 0;

    /// <summary>The names of the columns of <paramref name="table"/>.</summary>
    internal Task<List<string>> Column(string table) => Ask("select name from pragma_table_info(@name)", ("name", table));

    // The names of the views.
    private Task<List<string>> View() => Ask("select name from sqlite_master where type = 'view'");

    // Whether `view` can be read: SQLite leaves one there when a table or a column it reads goes.
    private async Task<bool> IsWhole(string view)
    {
        try { await Column(view); }
        catch (global::app.error.AppException broken) when (broken.Error.Key == "SqlInvalid") { return false; }
        return true;
    }

    /// <summary>The tables, and the views that can be read, by name, each with its columns and their types; the ones SQLite
    /// and plang keep for themselves aren't among them.</summary>
    internal async Task<List<global::app.module.db.schema.table.@this>> Table()
    {
        var all = new List<global::app.module.db.schema.table.@this>();
        var view = await View();
        foreach (var name in await Ask($"select name from sqlite_master where type in ('table', 'view') and name not like 'sqlite\\_%' escape '\\' "
                                       + $"and name <> '{mark.list.@this.Table}' order by name"))
        {
            if (view.Contains(name) && !await IsWhole(name)) continue;
            all.Add(await Table(name));
        }
        return all;
    }

    /// <summary>The table <paramref name="name"/>, with no column when there is none.</summary>
    internal async Task<global::app.module.db.schema.table.@this> Table(string name)
    {
        // a column hidden in a virtual table isn't one of its rows'
        var column = await Row("select name, type, hidden, pk from pragma_table_xinfo(@name) where hidden <> 1 order by cid", ("name", name));
        var isAlone = column.Count(each => each[3] != "0") == 1;
        // hidden is 2 for one worked out at each read, and 3 for one worked out as the row is written; the number SQLite knows the
        // row by is an integer, in that word, that is the whole key
        return new(name, [.. column.Select(each => new global::app.module.db.schema.column.@this(each[0], each[1])
        {
            IsComputed = each[2] is "2" or "3", IsStored = each[2] != "2",
            IsRowid = isAlone && each[3] != "0" && string.Equals(each[1], "integer", StringComparison.OrdinalIgnoreCase),
        })]);
    }

    /// <summary>What SQLite counts up each time the tables are changed, whoever changes them.</summary>
    internal async Task<string> Version() => (await Ask("pragma schema_version"))[0];

    /// <summary>Whether a row that names <paramref name="column"/> can be found by a value <paramref name="table"/> takes once:
    /// there is a unique index all of whose columns are among them. One on something worked out (<c>lower(email)</c>) counts,
    /// since what it is worked out from isn't said.</summary>
    internal async Task<bool> IsUnique(string table, IReadOnlyList<string> column)
    {
        foreach (var index in await Ask("select name from pragma_index_list(@name) where \"unique\" = 1", ("name", table)))
        {
            var its = await Ask("select coalesce(name, '') from pragma_index_info(@name)", ("name", index));
            if (its.TrueForAll(each => each == "" || column.Contains(each, StringComparer.OrdinalIgnoreCase))) return true;
        }
        return false;
    }

    /// <summary>
    /// Which of <paramref name="column"/>, columns of <paramref name="table"/>, the insert into it <paramref name="sql"/> names
    /// for its rows, under <paramref name="allow"/>; none when it names no column. SQLite says the table alone, so each is given
    /// another name in turn, and the ones the insert then says are missing are the ones it names. A view can keep SQLite from
    /// that, one that can't be read or that joins by the column, and an insert goes into none, so they are dropped, under
    /// <paramref name="drop"/>, before it. It is all undone. Null when a column can't be given another name, since the insert
    /// may name it.
    /// </summary>
    internal async Task<List<string>?> Named(text sql, allow.@this allow, allow.@this alter, allow.@this drop, string table,
        IReadOnlyList<string> column)
    {
        var named = new List<string>();
        var done = await connection.Undone(async () =>
        {
            foreach (var view in await View())
                if (await connection.Do($"drop view {Quoted(view)}", null, drop, context) is { Success: false } kept) return kept;
            foreach (var name in column)
            {
                var renamed = await Rename(name, _none);
                if (!renamed.Success) return renamed;
                connection.Look(sql, allow, out var fault);
                if (fault?.Message?.EndsWith($" has no column named {name}", StringComparison.OrdinalIgnoreCase) == true) named.Add(name);
                renamed = await Rename(_none, name);
                if (!renamed.Success) return renamed;
            }
            return context.Ok();
        }, context);
        return done.Success ? named : null;

        Task<data.@this> Rename(string name, string to)
            => connection.Do($"alter table {Quoted(table)} rename column {Quoted(name)} to {Quoted(to)}", null, alter, context);
    }

    // `name` as SQL writes one, whatever is in it
    private string Quoted(string name) => $"\"{name.Replace("\"", "\"\"")}\"";

    /// <summary>Whether <paramref name="table"/> has the id every table has: a whole number, alone its primary key.</summary>
    internal async Task<bool> HasId(string table)
        => await Ask("select lower(name) from pragma_table_info(@name) where pk > 0 and type like '%int%'", ("name", table)) is ["id"]
           && (await Ask("select name from pragma_table_info(@name) where pk > 0", ("name", table))).Count == 1;

    /// <summary>The tables with a foreign key to <paramref name="table"/>, which needn't be there.</summary>
    internal Task<List<string>> Pointing(string table)
        => Ask("select distinct m.name from sqlite_master m, pragma_foreign_key_list(m.name) k where m.type = 'table' "
            + "and k.\"table\" = @name collate nocase order by m.name", ("name", table));

    /// <summary>
    /// What <paramref name="sql"/> makes, by its type and its name, whether it is there already or not; null when it makes
    /// nothing. SQLite names a table and a view before it looks whether one is there. An index it doesn't, so there the SQL
    /// is run on <paramref name="empty"/>, a database with nothing in it, once it has the same tables.
    /// </summary>
    internal async Task<(string Type, string Name)?> Made(text sql, allow.@this allow, @this empty)
    {
        if (connection.Named(sql, allow) is { } act) return (act.Kind, act.First!);

        foreach (var table in await Ask($"select sql from sqlite_master where type = 'table' and sql is not null and name <> '{mark.list.@this.Table}'"))
            await empty.Make(table, allow);
        return await empty.Make(sql, allow)
               && await empty.Ask("select name from sqlite_master where type = 'index' and sql is not null") is [var index] ? ("index", index) : null;
    }

    /// <summary>
    /// The column <paramref name="sql"/> adds and the table it adds it to, whether it is there already or not; null when it
    /// adds none. SQLite says neither for one that is there, so the SQL is run, under <paramref name="allow"/>, on
    /// <paramref name="empty"/>, a database with nothing in it, once it has tables by the same names, made under
    /// <paramref name="create"/>, that have no column a program has.
    /// </summary>
    internal async Task<(string Table, string Column)?> Added(text sql, allow.@this allow, allow.@this create, @this empty)
    {
        foreach (var table in await Ask($"select name from sqlite_master where type = 'table' and sql is not null "
                                        + $"and name not in ('{mark.list.@this.Table}', 'sqlite_sequence')"))
            await empty.Make($"create table {Quoted(table)}({_none})", create);
        if (!await empty.Make(sql, allow)) return null;
        return await empty.Ask($"select m.name from sqlite_master m, pragma_table_info(m.name) c where c.name <> '{_none}'") is [var changed]
               && (await empty.Column(changed)).Find(name => name != _none) is { } column ? (changed, column) : null;
    }

    /// <summary>
    /// Looks at <paramref name="sql"/> on a database whose tables nobody here knows: each table and column SQLite says isn't
    /// there is made, under <paramref name="create"/> and <paramref name="alter"/>, until it finds no more, and all of them are
    /// undone. What is left is wrong with the SQL whichever tables there are, but for what hangs on how a table is made: that is
    /// no fault, and there is no statement then either.
    /// </summary>
    internal async Task<(statement.@this? Statement, connection.fault.@this? Fault)> Look(text sql, allow.@this allow, allow.@this create, allow.@this alter)
    {
        statement.@this? statement = null;
        connection.fault.@this? fault = null;
        var done = await connection.Undone(async () =>
        {
            do statement = connection.Look(sql, allow, out fault);
            while (statement == null && fault!.Message is { } message && await Fill(message, create, alter));
            return context.Ok();
        }, context);
        if (done.Error is { } stopped) throw new global::app.error.AppException(stopped);
        return (statement, fault?.Message is { } left && Regex.IsMatch(left, @"^(ambiguous column name: |ON CONFLICT clause does not match |table .+ has \d+ columns? but )")
            ? null : fault);
    }

    // Makes the table or the column SQLite says, in `message`, isn't there. False when it says neither, or it can't be made: a
    // column nobody says the table of goes to the first that hasn't got it.
    private async Task<bool> Fill(string message, allow.@this create, allow.@this alter)
    {
        if (Regex.Match(message, "^no such table: (?:main\\.)?(?<table>.+)$") is { Success: true } none)
            return !await Has("table", none.Groups["table"].Value) && await Make($"create table {Quoted(none.Groups["table"].Value)}({_none})", create);
        var missing = Regex.Match(message, "^(?:table (?<table>.+) has no column named (?<column>.+)|no such column: (?:(?<table>[^.\"]+)\\.)?\"?(?<column>[^\"]+?)\"?(?: - should this be .*)?)$");
        if (!missing.Success) return false;
        var (table, column) = (missing.Groups["table"].Value, missing.Groups["column"].Value);
        var all = await Ask("select name from sqlite_master where type = 'table'");
        foreach (var each in all.OrderBy(name => string.Equals(name, table, StringComparison.OrdinalIgnoreCase) ? 0 : 1))
            if (!(await Column(each)).Contains(column, StringComparer.OrdinalIgnoreCase))
                return await Make($"alter table {Quoted(each)} add column {Quoted(column)}", alter);
        return false;
    }

    /// <summary>Makes what <paramref name="sql"/> says; false when it can't.</summary>
    internal async Task<bool> Make(text sql, allow.@this allow) => (await connection.Do(sql, null, allow, context)).Success;

    /// <summary>What <paramref name="sql"/>, plang's own, answers: the first column of each row, as text.</summary>
    internal async Task<List<string>> Ask(string sql, params (string Name, object Value)[] value)
        => [.. (await Row(sql, value)).Select(row => row[0])];

    // What `sql`, plang's own, answers: each row its columns, as text.
    private async Task<List<List<string>>> Row(string sql, params (string Name, object Value)[] value)
    {
        var values = value.Aggregate(new dict(context.App.type.list["dict"]), (all, each) => all.Set(each.Name, each.Value));
        var answer = await connection.Do(sql, values, _plang, context);
        if (answer.Error is { } stopped) throw new global::app.error.AppException(stopped);
        var all = new List<List<string>>();
        if (answer.Peek() is not global::app.type.table.@this table) return all;
        foreach (var row in table.Items(context))
        {
            var text = new List<string>();
            foreach (var column in ((dict)row.Peek()).Entries(context)) text.Add(await column.Peek().Letters(context));
            all.Add(text);
        }
        return all;
    }
}
