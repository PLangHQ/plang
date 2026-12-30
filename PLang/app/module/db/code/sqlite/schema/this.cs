using act = app.module.db.code.sqlite.allow.act.@this;
using raw = SQLitePCL.raw;
using text = app.type.item.text.@this;

namespace app.module.db.code.sqlite.schema;

/// <summary>What tables, views and indexes a database has, as SQLite says it over one <paramref name="connection"/>, asked
/// for <paramref name="context"/>. What stops a question is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
internal sealed class @this(connection.@this connection, actor.context.@this context)
{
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

    /// <summary>
    /// What <paramref name="sql"/> makes, by its type and its name, whether it is there already or not; null when it makes
    /// nothing. SQLite names a table and a view before it looks whether one is there. An index it doesn't, so there the SQL
    /// is run on <paramref name="empty"/>, a database with nothing in it, once it has the same tables.
    /// </summary>
    internal async Task<(string Type, string Name)?> Made(text sql, allow.@this allow, @this empty)
    {
        if (connection.Made(sql, allow) is { } act)
            return (act.Code switch { raw.SQLITE_CREATE_TABLE => "table", raw.SQLITE_CREATE_VIEW => "view", _ => "index" }, act.First!);

        foreach (var table in await Ask($"select sql from sqlite_master where type = 'table' and sql is not null and name <> '{mark.list.@this.Table}'"))
            await empty.Make(table, allow);
        return await empty.Make(sql, allow)
               && await empty.Ask("select name from sqlite_master where type = 'index' and sql is not null") is [var index] ? ("index", index) : null;
    }

    /// <summary>Makes what <paramref name="sql"/> says; false when it can't.</summary>
    internal async Task<bool> Make(text sql, allow.@this allow) => (await connection.Run(sql, null, null, allow, context)).Success;

    /// <summary>What <paramref name="sql"/>, plang's own, answers: the first column of each row, as text.</summary>
    internal async Task<List<string>> Ask(string sql, params (string Name, object Value)[] value)
    {
        var values = value.Aggregate(new dict(context.App.type.list["dict"]), (all, each) => all.Set(each.Name, each.Value));
        var answer = await connection.Run(sql, values, null, _plang, context);
        if (answer.Error is { } stopped) throw new global::app.error.AppException(stopped);
        var text = new List<string>();
        if (answer.Peek() is not global::app.type.table.@this table) return text;
        foreach (var row in table.Items(context))
            text.Add(await ((dict)row.Peek()).Entries(context).First().Peek().Letters(context));
        return text;
    }
}
