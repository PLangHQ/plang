using SQLitePCL;

namespace Bench.mode.db.alone;

/// <summary>The same work done by SQLite with nothing of plang's around it: a database in memory, each statement prepared
/// once, its values bound, and each column read as the C# value it is. A row is an array of its values.</summary>
internal sealed class @this : IDisposable
{
    private readonly sqlite3 _handle;
    private readonly sqlite3_stmt _insert, _one, _all;
    private int _id;

    /// <summary>A database with the same rows, its tables' columns as <paramref name="table"/> says.</summary>
    internal @this(string table)
    {
        Batteries_V2.Init();
        Must(raw.sqlite3_open_v2($"file:/alone-{Guid.NewGuid():N}?vfs=memdb", out _handle,
            raw.SQLITE_OPEN_READWRITE | raw.SQLITE_OPEN_CREATE | raw.SQLITE_OPEN_URI, null));
        Must(raw.sqlite3_exec(_handle, $"create table product {table}; create table sale {table};"
            + $"with recursive n(x) as (select 1 union all select x + 1 from n where x < {db.@this.Rows}) "
            + "insert into product select x, 'product number ' || x, x * 0.25, x % 2, '2026-12-29 10:00:00' from n"));
        _insert = Prepared("insert into sale values (@id, @name, @price, @sold, @created)");
        _one = Prepared("select * from product where id = @id");
        _all = Prepared("select * from product");
    }

    /// <summary>One row put in.</summary>
    internal void Insert()
    {
        var id = ++_id;
        raw.sqlite3_bind_int64(_insert, 1, id);
        raw.sqlite3_bind_text(_insert, 2, $"product number {id}");
        raw.sqlite3_bind_double(_insert, 3, id * 0.25);
        raw.sqlite3_bind_int64(_insert, 4, id % 2);
        raw.sqlite3_bind_text(_insert, 5, "2026-12-29 10:00:00");
        raw.sqlite3_step(_insert);
        raw.sqlite3_reset(_insert);
    }

    /// <summary>One row read by its id.</summary>
    internal void One()
    {
        raw.sqlite3_bind_int64(_one, 1, _id++ % db.@this.Rows + 1);
        First(_one);
    }

    /// <summary>The first of every row.</summary>
    internal void First() => First(_all);

    /// <summary>Every row, kept.</summary>
    internal List<object?[]> All()
    {
        var rows = new List<object?[]>();
        while (raw.sqlite3_step(_all) == raw.SQLITE_ROW) rows.Add(Row(_all));
        raw.sqlite3_reset(_all);
        return rows;
    }

    private static void First(sqlite3_stmt statement)
    {
        raw.sqlite3_step(statement);
        Row(statement);
        raw.sqlite3_reset(statement);
    }

    private static object?[] Row(sqlite3_stmt statement)
    {
        var row = new object?[raw.sqlite3_column_count(statement)];
        for (var i = 0; i < row.Length; i++)
            row[i] = raw.sqlite3_column_type(statement, i) switch
            {
                raw.SQLITE_INTEGER => raw.sqlite3_column_int64(statement, i),
                raw.SQLITE_FLOAT => raw.sqlite3_column_double(statement, i),
                raw.SQLITE_TEXT => raw.sqlite3_column_text(statement, i).utf8_to_string(),
                _ => null,
            };
        return row;
    }

    private sqlite3_stmt Prepared(string sql)
    {
        Must(raw.sqlite3_prepare_v2(_handle, sql, out var statement));
        return statement;
    }

    private void Must(int code)
    {
        if (code != raw.SQLITE_OK) throw new InvalidOperationException(raw.sqlite3_errmsg(_handle).utf8_to_string());
    }

    public void Dispose()
    {
        foreach (var statement in new[] { _insert, _one, _all }) raw.sqlite3_finalize(statement);
        raw.sqlite3_close_v2(_handle);
    }
}
