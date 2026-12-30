using SQLitePCL;

namespace Bench.mode.db.alone;

/// <summary>The same work done by SQLite with nothing of plang's around it, on a file with the settings plang opens one
/// with (journal in WAL, <c>synchronous=normal</c>, foreign keys on): each statement prepared once on a connection that is
/// kept, its values bound, each column read as the C# value it is. A row is an array of its values.</summary>
internal sealed class @this : IDisposable
{
    /// <summary>The columns of the two tables, as plang's program makes them.</summary>
    internal const string Table = "(id integer primary key, name text, price real, sold boolean, created datetime)";

    private readonly sqlite3 _handle;
    private readonly Dictionary<string, sqlite3_stmt> _statement = new();
    private int _id;

    internal @this(string file)
    {
        Batteries_V2.Init();
        Must(raw.sqlite3_open_v2(file, out _handle, raw.SQLITE_OPEN_READWRITE | raw.SQLITE_OPEN_CREATE, null));
        raw.sqlite3_busy_timeout(_handle, 5000);
        Do("pragma journal_mode=wal; pragma synchronous=normal; pragma foreign_keys=on");
    }

    /// <summary>The two tables, with <see cref="db.@this.Rows"/> rows in <c>product</c>.</summary>
    internal void Fill() => Do($"create table product{Table}; create table bought{Table}; " + db.@this.Filling);

    internal void Do(string sql) => Must(raw.sqlite3_exec(_handle, sql));

    /// <summary>One row put in, saved on its own.</summary>
    internal void Insert()
    {
        var statement = Prepared("insert into bought(id, name, price, sold, created) values (@id, @name, @price, @sold, @created)");
        raw.sqlite3_bind_int64(statement, 1, ++_id);
        raw.sqlite3_bind_text(statement, 2, "product number 1");
        raw.sqlite3_bind_double(statement, 3, 0.25);
        raw.sqlite3_bind_int64(statement, 4, 1);
        raw.sqlite3_bind_text(statement, 5, "2026-12-29 10:00:00");
        var code = raw.sqlite3_step(statement);
        raw.sqlite3_reset(statement);
        if (code != raw.SQLITE_DONE) Must(code);
    }

    /// <summary>One row's price changed, saved on its own.</summary>
    internal void Change(string sql, double price, int id)
    {
        var statement = Prepared(sql);
        raw.sqlite3_bind_double(statement, 1, price);
        raw.sqlite3_bind_int64(statement, 2, id);
        Done(statement);
    }

    /// <summary><paramref name="rows"/> rows put in <paramref name="table"/> in one transaction, with its two keys when it is
    /// <paramref name="keyed"/>.</summary>
    internal void List(string table, bool keyed, int rows)
    {
        var statement = Prepared($"insert into {table}(id, name, price, sold, created{(keyed ? ", buyer, maker" : "")}) "
            + $"values (@id, @name, @price, @sold, @created{(keyed ? ", 1, 1" : "")})");
        Do("begin immediate");
        for (var i = 0; i < rows; i++)
        {
            raw.sqlite3_bind_int64(statement, 1, ++_id);
            raw.sqlite3_bind_text(statement, 2, "product number 1");
            raw.sqlite3_bind_double(statement, 3, 0.25);
            raw.sqlite3_bind_int64(statement, 4, 1);
            raw.sqlite3_bind_text(statement, 5, "2026-12-29 10:00:00");
            Done(statement);
        }
        Do("commit");
    }

    private void Done(sqlite3_stmt statement)
    {
        var code = raw.sqlite3_step(statement);
        raw.sqlite3_reset(statement);
        if (code != raw.SQLITE_DONE) Must(code);
    }

    /// <summary>One row read by its id.</summary>
    internal void One(int id)
    {
        var statement = Prepared("select * from product where id = @id");
        raw.sqlite3_bind_int64(statement, 1, id);
        First(statement);
    }

    /// <summary>The first of every row; the rest are never read.</summary>
    internal void First() => First(Prepared("select * from product"));

    /// <summary>Every row, kept.</summary>
    internal List<object?[]> All()
    {
        var statement = Prepared("select * from product");
        var rows = new List<object?[]>();
        while (raw.sqlite3_step(statement) == raw.SQLITE_ROW) rows.Add(Row(statement));
        raw.sqlite3_reset(statement);
        return rows;
    }

    /// <summary>One step of an app's setup: its statement and its mark, saved together.</summary>
    internal void Once(string sql, string key)
    {
        Do("begin immediate");
        Do(sql);
        Do("create table if not exists plang_setup(key text primary key, at datetime not null) without rowid; "
            + $"insert into plang_setup values ('{key}', datetime('now'))");
        Do("commit");
    }

    /// <summary>The marks there are, as a start that has nothing to do reads them.</summary>
    internal int Marks()
    {
        var statement = Prepared("select key from plang_setup");
        var count = 0;
        while (raw.sqlite3_step(statement) == raw.SQLITE_ROW)
        {
            _ = raw.sqlite3_column_text(statement, 0).utf8_to_string();
            count++;
        }
        raw.sqlite3_reset(statement);
        return count;
    }

    private void First(sqlite3_stmt statement)
    {
        if (raw.sqlite3_step(statement) != raw.SQLITE_ROW) throw new InvalidOperationException("no such row");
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
        if (_statement.TryGetValue(sql, out var kept)) return kept;
        Must(raw.sqlite3_prepare_v2(_handle, sql, out var statement));
        return _statement[sql] = statement;
    }

    private void Must(int code)
    {
        if (code != raw.SQLITE_OK) throw new InvalidOperationException(raw.sqlite3_errmsg(_handle).utf8_to_string());
    }

    public void Dispose()
    {
        foreach (var statement in _statement.Values) raw.sqlite3_finalize(statement);
        raw.sqlite3_close_v2(_handle);
    }
}
