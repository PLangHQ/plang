using System.Runtime.InteropServices;
using SQLitePCL;

namespace PLang.Tests.App.Modules.db;

/// <summary>One row SQLite says it is about to write: what is done to it, in which table, how deep (a trigger or a foreign key's
/// is 1 and more), and its values before and after, a column's place by its place. A side that isn't there is null, and a value SQLite
/// doesn't give is <see cref="NotGiven"/> with SQLite's code.</summary>
internal sealed record Row(int Act, string Table, int Depth, object?[]? Old, object?[]? New);

/// <summary>What SQLite answers in the place of a value.</summary>
internal sealed record NotGiven(int Code);

/// <summary>A database of the library plang ships, with <c>sqlite3_preupdate_hook</c>, which the .NET wrapper doesn't have. Opened
/// as plang opens one, where that matters here: rows are held to their foreign keys, and SQLite asks what a statement may do.</summary>
internal sealed class Told : IDisposable
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate void Hook(IntPtr user, IntPtr db, int act, IntPtr database, IntPtr table, long before, long after);

    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr sqlite3_preupdate_hook(IntPtr db, Hook? hook, IntPtr user);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_preupdate_old(IntPtr db, int at, out IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_preupdate_new(IntPtr db, int at, out IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_preupdate_count(IntPtr db);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_preupdate_depth(IntPtr db);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_value_type(IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern long sqlite3_value_int64(IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern double sqlite3_value_double(IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr sqlite3_value_text(IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr sqlite3_value_blob(IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_value_bytes(IntPtr value);

    // SQLite holds them as long as the connection is open
    private readonly Hook _keep, _empty;
    private readonly strdelegate_authorizer _asked = (_, _, _, _, _, _) => raw.SQLITE_OK;

    internal sqlite3 Handle { get; }

    /// <summary>What it was told, in the order it was told.</summary>
    internal List<Row> Row { get; } = [];

    internal Told(string file = ":memory:")
    {
        Batteries_V2.Init();
        raw.sqlite3_open_v2(file, out var handle, raw.SQLITE_OPEN_READWRITE | raw.SQLITE_OPEN_CREATE, null);
        Handle = handle;
        _keep = Keep;
        _empty = (_, _, _, _, _, _, _) => { };
        raw.sqlite3_extended_result_codes(handle, 1);
        raw.sqlite3_db_config(handle, raw.SQLITE_DBCONFIG_ENABLE_FKEY, 1, out _);
        raw.sqlite3_set_authorizer(handle, _asked, null);
        if (file != ":memory:") Do("pragma journal_mode=wal; pragma synchronous=normal");
    }

    /// <summary>From now on each row is kept, with its values.</summary>
    internal void Listen() => sqlite3_preupdate_hook(Handle.DangerousGetHandle(), _keep, IntPtr.Zero);

    /// <summary>From now on SQLite tells of each row, and nothing is done with it.</summary>
    internal void Hear() => sqlite3_preupdate_hook(Handle.DangerousGetHandle(), _empty, IntPtr.Zero);

    internal void Stop() => sqlite3_preupdate_hook(Handle.DangerousGetHandle(), null, IntPtr.Zero);

    private void Keep(IntPtr user, IntPtr db, int act, IntPtr database, IntPtr table, long before, long after)
    {
        var count = sqlite3_preupdate_count(db);
        Row.Add(new Row(act, Marshal.PtrToStringUTF8(table)!, sqlite3_preupdate_depth(db),
            act == raw.SQLITE_INSERT ? null : Values(isNew: false), act == raw.SQLITE_DELETE ? null : Values(isNew: true)));

        object?[] Values(bool isNew)
        {
            var values = new object?[count];
            for (var i = 0; i < count; i++)
            {
                var code = isNew ? sqlite3_preupdate_new(db, i, out var value) : sqlite3_preupdate_old(db, i, out value);
                values[i] = code == raw.SQLITE_OK ? Value(value) : new NotGiven(code);
            }
            return values;
        }
    }

    private static object? Value(IntPtr value)
    {
        switch (sqlite3_value_type(value))
        {
            case raw.SQLITE_INTEGER: return sqlite3_value_int64(value);
            case raw.SQLITE_FLOAT: return sqlite3_value_double(value);
            case raw.SQLITE_TEXT: return Marshal.PtrToStringUTF8(sqlite3_value_text(value), sqlite3_value_bytes(value));
            case raw.SQLITE_BLOB:
                var bytes = new byte[sqlite3_value_bytes(value)];
                if (bytes.Length > 0) Marshal.Copy(sqlite3_value_blob(value), bytes, 0, bytes.Length);
                return Convert.ToHexString(bytes);
            default: return null;
        }
    }

    // ---- its statements

    /// <summary>Runs each statement of <paramref name="sql"/>; it has to work.</summary>
    internal void Do(string sql)
    {
        var code = raw.sqlite3_exec(Handle, sql);
        if (code != raw.SQLITE_OK) throw new InvalidOperationException($"{code} {raw.sqlite3_errmsg(Handle).utf8_to_string()}: {sql}");
    }

    /// <summary><paramref name="sql"/> prepared, to be run more than once.</summary>
    internal sqlite3_stmt Prepared(string sql)
    {
        var code = raw.sqlite3_prepare_v3(Handle, sql, raw.SQLITE_PREPARE_PERSISTENT, out var statement);
        return code == raw.SQLITE_OK ? statement : throw new InvalidOperationException($"{code} {raw.sqlite3_errmsg(Handle).utf8_to_string()}: {sql}");
    }

    /// <summary>Runs <paramref name="statement"/> to its end, and answers the code it ended with.</summary>
    internal int Run(sqlite3_stmt statement)
    {
        int code;
        while ((code = raw.sqlite3_step(statement)) == raw.SQLITE_ROW) { }
        raw.sqlite3_reset(statement);
        return code;
    }

    internal int Run(string sql)
    {
        using var statement = Prepared(sql);
        return Run(statement);
    }

    /// <summary>The rows a select gives, each value as SQLite has it.</summary>
    internal List<object?[]> Select(string sql)
    {
        using var statement = Prepared(sql);
        var rows = new List<object?[]>();
        while (raw.sqlite3_step(statement) == raw.SQLITE_ROW)
            rows.Add(Enumerable.Range(0, raw.sqlite3_column_count(statement)).Select(at => raw.sqlite3_column_type(statement, at) switch
            {
                raw.SQLITE_INTEGER => raw.sqlite3_column_int64(statement, at),
                raw.SQLITE_FLOAT => raw.sqlite3_column_double(statement, at),
                raw.SQLITE_TEXT => raw.sqlite3_column_text(statement, at).utf8_to_string(),
                raw.SQLITE_BLOB => Convert.ToHexString(raw.sqlite3_column_blob(statement, at)),
                _ => (object?)null,
            }).ToArray());
        return rows;
    }

    /// <summary>A row's values as a test reads them: 5, 5.0, 'five', empty, or what SQLite answered.</summary>
    internal static string Said(object?[]? values) => values == null ? "-" : string.Join(" ", values.Select(each => each switch
    {
        null => "empty",
        double number => number.ToString("0.0###", System.Globalization.CultureInfo.InvariantCulture),
        string text => $"'{text}'",
        NotGiven not => $"<{not.Code}>",
        _ => each.ToString(),
    }));

    /// <summary>Everything told, a row each: <c>delete users: 1 'Ada' => -</c>.</summary>
    internal string All => string.Join("\n", Row.Select(row =>
        $"{row.Act switch { raw.SQLITE_INSERT => "insert", raw.SQLITE_UPDATE => "update", _ => "delete" }} {row.Table}{(row.Depth == 0 ? "" : $" ({row.Depth})")}: {Said(row.Old)} => {Said(row.New)}"));

    public void Dispose()
    {
        Stop();
        Handle.Dispose();
    }
}
