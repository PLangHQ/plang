namespace app.module.db.code.sqlite.mark.list;

/// <summary>
/// The steps of Setup whose work a database holds: a mark for each, saved with the work. The table they are in is made with
/// the first of them, and no action reaches it.
/// </summary>
internal sealed class @this
{
    /// <summary>The table's name, which every action's list refuses.</summary>
    internal const string Table = "plang_setup";

    /// <summary>The marks there are, over a connection that <paramref name="schema"/> asks through.</summary>
    internal async Task<List<string>> All(schema.@this schema)
        => await schema.Has("table", Table) ? await schema.Ask($"select key from {Table}") : [];

    /// <summary>Whether <paramref name="key"/> is marked.</summary>
    internal async Task<bool> Has(schema.@this schema, string key)
        => await schema.Has("table", Table) && (await schema.Ask($"select key from {Table} where key = @key", ("key", key))).Count > 0;

    /// <summary>What the database's own list says of the table and of what is on it, in the same order each time; nothing when
    /// it isn't there.</summary>
    internal Task<List<string>> Shape(schema.@this schema)
        => schema.Ask($"select type || ' ' || name || ' ' || coalesce(sql, '') from sqlite_master "
            + $"where '{Table}' in (lower(name), lower(tbl_name)) order by type, name");

    /// <summary>Marks <paramref name="key"/>, in the transaction its work is done in.</summary>
    internal async Task Add(schema.@this schema, string key)
    {
        await schema.Ask($"create table if not exists {Table}(key text primary key, at datetime not null) without rowid");
        await schema.Ask($"insert into {Table}(key, at) values (@key, datetime('now'))", ("key", key));
    }
}
