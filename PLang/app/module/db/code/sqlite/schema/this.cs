using text = app.type.item.text.@this;

namespace app.module.db.code.sqlite.schema;

/// <summary>What tables, views and indexes a database has, as SQLite says it over one <paramref name="connection"/>, asked
/// for <paramref name="context"/>. What stops a question is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
internal sealed class @this(connection.@this connection, actor.context.@this context)
{
    // the one column of a table made only to see what is added to it
    private const string None = "plang_none";

    private readonly allow.@this _plang = new allow.plang();

    /// <summary>Whether it has the <paramref name="type"/> (table, view, index) <paramref name="name"/>.</summary>
    internal async Task<bool> Has(string type, string name)
        => (await Ask("select 1 from sqlite_master where type = @type and name = @name collate nocase", ("type", type), ("name", name))).Count > 0;

    /// <summary>The names of the columns of <paramref name="table"/>.</summary>
    internal Task<List<string>> Column(string table) => Ask("select name from pragma_table_info(@name)", ("name", table));

    /// <summary>Whether <paramref name="table"/> has the id every table has: a whole number, alone its primary key.</summary>
    internal async Task<bool> HasId(string table)
        => await Ask("select lower(name) from pragma_table_info(@name) where pk > 0 and type like '%int%'", ("name", table)) is ["id"]
           && (await Ask("select name from pragma_table_info(@name) where pk > 0", ("name", table))).Count == 1;

    /// <summary>The tables with a foreign key to <paramref name="table"/>, other than itself.</summary>
    internal Task<List<string>> Pointing(string table)
        => Ask("select distinct m.name from sqlite_master m, pragma_foreign_key_list(m.name) k where m.type = 'table' "
            + "and k.\"table\" = @name collate nocase and m.name <> @name collate nocase order by m.name", ("name", table));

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
            await empty.Make($"create table \"{table.Replace("\"", "\"\"")}\"({None})", create);
        if (!await empty.Make(sql, allow)) return null;
        return await empty.Ask($"select m.name from sqlite_master m, pragma_table_info(m.name) c where c.name <> '{None}'") is [var changed]
               && (await empty.Column(changed)).Find(name => name != None) is { } column ? (changed, column) : null;
    }

    /// <summary>Makes what <paramref name="sql"/> says; false when it can't.</summary>
    internal async Task<bool> Make(text sql, allow.@this allow) => (await connection.Do(sql, null, allow, context)).Success;

    /// <summary>What <paramref name="sql"/>, plang's own, answers: the first column of each row, as text.</summary>
    internal async Task<List<string>> Ask(string sql, params (string Name, object Value)[] value)
    {
        var values = value.Aggregate(new dict(context.App.type.list["dict"]), (all, each) => all.Set(each.Name, each.Value));
        var answer = await connection.Do(sql, values, _plang, context);
        if (answer.Error is { } stopped) throw new global::app.error.AppException(stopped);
        var text = new List<string>();
        if (answer.Peek() is not global::app.type.table.@this table) return text;
        foreach (var row in table.Items(context))
            text.Add(await ((dict)row.Peek()).Entries(context).First().Peek().Letters(context));
        return text;
    }
}
