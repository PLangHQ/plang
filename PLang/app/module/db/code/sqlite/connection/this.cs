using SQLitePCL;
using text = global::app.type.item.text.@this;

namespace app.module.db.code.sqlite.connection;

/// <summary>
/// One open connection to a SQLite database. SQLite asks it what a statement may do, when the statement is prepared and
/// again while it runs, and it answers from the list the statement came with. Between statements the list is
/// <see cref="allow.nothing"/>, so a connection in the pool refuses everything.
/// Used by one at a time: whoever took it from the pool.
/// </summary>
public sealed class @this : IDisposable
{
    // the longest a value or a row may be, and the longest SQL, in bytes
    private const int ValueLimit = 100_000_000;
    private const int SqlLimit = 1_000_000;

    private readonly actor.context.@this _context;
    private readonly list.@this _pool;
    private readonly sqlite3 _handle;
    // SQLite calls this for as long as the connection is open, so the connection holds it: collected, the process dies.
    private readonly strdelegate_authorizer _asked;

    private readonly allow.@this _nothing = new allow.nothing();
    // What a statement may do now, and the first thing it was refused.
    private allow.@this _allow;
    private allow.act.@this? _refused;

    /// <summary>Opens the database SQLite knows as <paramref name="database"/>, for <paramref name="pool"/>.</summary>
    internal @this(string database, list.@this pool, actor.context.@this context)
    {
        _context = context;
        _pool = pool;
        _allow = _nothing;
        _asked = Asked;

        Batteries_V2.Init();
        var code = raw.sqlite3_open_v2(database, out _handle,
            raw.SQLITE_OPEN_READWRITE | raw.SQLITE_OPEN_CREATE | raw.SQLITE_OPEN_URI, null);
        // a setting SQLite doesn't take leaves the connection open to what it shuts out, so it isn't used
        var error = code == raw.SQLITE_OK ? Shut() : Failed(code);
        if (error == null) return;

        Close();
        throw new global::app.error.AppException(error);
    }

    // Shuts out what reaches past the database: no extension loaded, no write to SQLite's own tables, nothing a file
    // brings with it trusted, no other database attached; foreign keys on. The error names what SQLite didn't take.
    private Error? Shut()
    {
        raw.sqlite3_extended_result_codes(_handle, 1);
        raw.sqlite3_limit(_handle, raw.SQLITE_LIMIT_ATTACHED, 0);
        raw.sqlite3_limit(_handle, raw.SQLITE_LIMIT_LENGTH, ValueLimit);
        raw.sqlite3_limit(_handle, raw.SQLITE_LIMIT_SQL_LENGTH, SqlLimit);

        var setting = !Set(raw.SQLITE_DBCONFIG_ENABLE_LOAD_EXTENSION, 0) ? "no extensions"
            : !Set(raw.SQLITE_DBCONFIG_DEFENSIVE, 1) ? "no writes to its own tables"
            : !Set(raw.SQLITE_DBCONFIG_TRUSTED_SCHEMA, 0) ? "no trust in what the file brings"
            : !Set(raw.SQLITE_DBCONFIG_ENABLE_FKEY, 1) ? "foreign keys on"
            : raw.sqlite3_limit(_handle, raw.SQLITE_LIMIT_ATTACHED, -1) != 0 ? "no other database attached"
            : raw.sqlite3_set_authorizer(_handle, _asked, null) != raw.SQLITE_OK ? "a list of what each statement may do"
            : null;
        return setting == null ? null
            : new Error($"The database isn't opened, since SQLite didn't take one of its settings: {setting}.", "DatabaseFailed", 500);

        bool Set(int code, int value)
            => raw.sqlite3_db_config(_handle, code, value, out int now) == raw.SQLITE_OK && now == value;
    }

    // SQLite's question before each thing a statement does. It is asked from inside SQLite, so nothing may be thrown.
    private int Asked(object user, int code, string? first, string? second, string? database, string? inside)
    {
        var act = new allow.act.@this(code, first, second, database);
        if (_allow.Allows(act)) return raw.SQLITE_OK;
        _refused ??= act;
        return raw.SQLITE_DENY;
    }

    /// <summary>
    /// Runs <paramref name="sql"/>, one statement, which may do what <paramref name="allow"/> names and nothing else.
    /// The statement is prepared under that list, run under it and let go, so none is ever used under another's.
    /// </summary>
    public async Task<data.@this> Run(text sql, allow.@this allow)
    {
        string? words = null;
        var error = Run(sql.RawText!, allow, ref words);
        if (words != null)
            await (_context.App.debug?.Write($"db: SQLite says: {words}", _context) ?? Task.CompletedTask);
        return error == null ? _context.Ok() : _context.Error(error);
    }

    // The statement's whole life; the error that stopped it, with SQLite's own words for it.
    private Error? Run(string sql, allow.@this allow, ref string? words)
    {
        sqlite3_stmt? statement = null;
        _refused = null;
        try
        {
            _allow = allow;
            int code = raw.sqlite3_prepare_v2(_handle, sql, out statement, out string rest);
            if (code != raw.SQLITE_OK) return Stopped(code, allow, ref words);
            _allow = _nothing;

            if (IsEmpty(statement))
                return new Error("There is no statement in the SQL.", "SqlEmpty", 400);
            if (!IsBlank(rest))
                return new Error("The SQL holds more than one statement. A step runs one: write each in a step of its own.", "SqlManyStatements", 400);

            _refused = null;
            _allow = allow;
            do code = raw.sqlite3_step(statement);
            while (code == raw.SQLITE_ROW);
            return code == raw.SQLITE_DONE ? null : Stopped(code, allow, ref words);
        }
        finally
        {
            _allow = _nothing;
            if (statement != null) raw.sqlite3_finalize(statement);
        }
    }

    // Whether there is no statement in what follows the first: spaces and comments only. SQLite itself reads it, with
    // nothing allowed.
    private bool IsBlank(string rest)
    {
        while (rest.Length > 0)
        {
            int code = raw.sqlite3_prepare_v2(_handle, rest, out var statement, out string next);
            bool empty = code == raw.SQLITE_OK && IsEmpty(statement);
            if (statement != null) raw.sqlite3_finalize(statement);
            if (!empty || next.Length >= rest.Length) return false;
            rest = next;
        }
        return true;
    }

    private static bool IsEmpty(sqlite3_stmt? statement) => statement == null || statement.IsInvalid;

    // What stopped a statement: something its list doesn't name, else what SQLite's code for it means.
    private Error Stopped(int code, allow.@this allow, ref string? words)
    {
        words = raw.sqlite3_errmsg(_handle).utf8_to_string();
        if (_refused is { } act)
            return new Error($"The SQL would {act}, and {allow.Name} may not do that.", "SqlRefused", 403);
        return Failed(code);
    }

    // SQLite's code for what went wrong, as plang's error. SQLite's own words may hold a row's values, so they aren't in it.
    private static Error Failed(int code) => code switch
    {
        raw.SQLITE_CONSTRAINT_UNIQUE or raw.SQLITE_CONSTRAINT_PRIMARYKEY or raw.SQLITE_CONSTRAINT_ROWID
            => new Error("A row with that value is there already, and the column takes each value once.", "ValueExists", 409),
        raw.SQLITE_CONSTRAINT_NOTNULL => new Error("A column that has to have a value got none.", "ValueMissing", 400),
        raw.SQLITE_CONSTRAINT_FOREIGNKEY => new Error("The row points to a row in another table that isn't there, or another row points to it.", "RowMissing", 409),
        raw.SQLITE_CONSTRAINT_CHECK => new Error("A value isn't one its column takes.", "ValueRefused", 400),
        _ => (code & 0xff) switch
        {
            raw.SQLITE_ERROR => new Error("The database can't run this SQL: it isn't written right, or names something that isn't there.", "SqlInvalid", 400),
            raw.SQLITE_TOOBIG => new Error("The SQL or a value in it is longer than the database takes.", "SqlTooLong", 413),
            raw.SQLITE_BUSY or raw.SQLITE_LOCKED => new Error("The database is busy: something else is writing in it.", "DatabaseBusy", 503),
            raw.SQLITE_CONSTRAINT => new Error("The database's own rules refuse the row.", "ValueRefused", 400),
            _ => new Error($"The database stopped, with its code {code}.", "DatabaseFailed", 500),
        },
    };

    /// <summary>Back to the pool.</summary>
    public void Dispose() => _pool.Add(this);

    // Closes the database's connection for good; the pool's to call.
    internal void Close() => raw.sqlite3_close_v2(_handle);
}
