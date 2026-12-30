using SQLitePCL;

namespace app.module.db.code.sqlite.connection.handle;

/// <summary>
/// SQLite's own open connection, which holds go on while the pool hands it from one to the next. It has one holder at a
/// time, and does what that one asks and nobody else. SQLite asks it what a statement may do, when the statement is
/// prepared and again while it runs, and it answers from the list the statement came with. Between statements the list is
/// <see cref="allow.nothing"/>, so a connection in the pool refuses everything. One thing at a time is done on it.
/// </summary>
internal sealed class @this
{
    // the longest a value or a row may be, and the longest SQL, in bytes
    private const int ValueLimit = 100_000_000;
    private const int SqlLimit = 1_000_000;

    // How many of its own steps SQLite takes between two looks at whether the statement is to stop: under a tenth of a
    // millisecond of them.
    private const int Between = 1000;

    // How long, in milliseconds, opening waits for another program that is opening the same file.
    private const int Opening = 1000;

    private readonly Lock _gate = new();
    private readonly sqlite3 _handle;
    private readonly global::app.type.list.@this _type;
    // SQLite calls these for as long as the connection is open, so the connection holds them: collected, the process dies.
    private readonly strdelegate_authorizer _authorizer;
    private readonly delegate_progress _progress;

    private readonly allow.@this _nothing = new allow.nothing();
    // What a statement may do now, the first thing it was refused, and what stops it.
    private allow.@this _allow;
    private allow.act.@this? _refused;
    private CancellationToken _stop;

    // The one it does things for; null while nobody has it.
    private connection.@this? _holder;

    private readonly statement.list.@this _statement = new();
    // The ones whose answers aren't read to their end.
    private readonly List<statement.@this> _open = [];

    /// <summary>Over <paramref name="handle"/>, just opened, whose database is to keep its journal in WAL when
    /// <paramref name="isJournaled"/>. Its rows are of the app's <paramref name="type"/>s.</summary>
    internal @this(sqlite3 handle, bool isJournaled, global::app.type.list.@this type)
    {
        _handle = handle;
        _type = type;
        _allow = _nothing;
        _authorizer = Asked;
        _progress = _ => _stop.IsCancellationRequested ? 1 : 0;

        // a setting SQLite doesn't take leaves the connection open to what it shuts out, so it isn't used
        if (Shut(isJournaled) is not { } error) return;

        Close();
        throw new global::app.error.AppException(error);
    }

    // Shuts out what reaches past the database: no extension loaded, no write to SQLite's own tables, nothing a file
    // brings with it trusted, no other database attached; foreign keys on. The error names what SQLite didn't take.
    private Error? Shut(bool isJournaled)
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
            : isJournaled && !Journal() ? "its journal in WAL"
            : raw.sqlite3_set_authorizer(_handle, _authorizer, null) != raw.SQLITE_OK ? "a list of what each statement may do"
            : null;
        if (setting != null)
            return new Error($"The database isn't opened, since SQLite didn't take one of its settings: {setting}.", "DatabaseFailed", 500);

        raw.sqlite3_progress_handler(_handle, Between, _progress, null);
        return null;

        bool Set(int code, int value)
            => raw.sqlite3_db_config(_handle, code, value, out int now) == raw.SQLITE_OK && now == value;
    }

    // The database's journal in WAL, so that who reads and who writes don't wait for each other. The file keeps it, so
    // it is set once in its life.
    private bool Journal()
    {
        raw.sqlite3_busy_timeout(_handle, Opening);
        var isWal = Mode("pragma journal_mode") || Mode("pragma journal_mode=wal");
        // from here on who waits holds no thread
        raw.sqlite3_busy_timeout(_handle, 0);
        return isWal;

        bool Mode(string sql)
        {
            var isAnswered = raw.sqlite3_prepare_v2(_handle, sql, out var statement) == raw.SQLITE_OK
                && raw.sqlite3_step(statement) == raw.SQLITE_ROW && raw.sqlite3_column_text(statement, 0).utf8_to_string() == "wal";
            raw.sqlite3_finalize(statement);
            return isAnswered;
        }
    }

    // SQLite's question before each thing a statement does. It is asked from inside SQLite, so nothing may be thrown.
    private int Asked(object user, int code, string? first, string? second, string? database, string? inside)
    {
        var act = new allow.act.@this(code, first, second, database);
        if (_allow.Allows(act)) return raw.SQLITE_OK;
        _refused ??= act;
        return raw.SQLITE_DENY;
    }

    // ---- who has it

    /// <summary>From now on it is <paramref name="holder"/>'s, and nobody else's.</summary>
    internal void Hold(connection.@this holder)
    {
        lock (_gate) _holder = holder;
    }

    /// <summary>Nobody's any more, once every open answer is read to its end; false when <paramref name="holder"/>
    /// doesn't have it.</summary>
    internal bool Release(connection.@this holder)
    {
        lock (_gate)
        {
            if (_holder != holder) return false;
            Read(CancellationToken.None);
            _holder = null;
            return true;
        }
    }

    // Goes on when `holder` has it.
    private void Held(connection.@this holder) => ObjectDisposedException.ThrowIf(_holder != holder, holder);

    /// <summary>Closed for good; the pool's to call, when nobody has it.</summary>
    internal void Close()
    {
        lock (_gate)
        {
            _statement.Clear();
            raw.sqlite3_close_v2(_handle);
        }
    }

    // ---- its statements

    /// <summary><paramref name="sql"/>, one statement, prepared under <paramref name="allow"/>, for
    /// <paramref name="holder"/>'s run alone until it is given back: the one kept, else one prepared now. Null with what
    /// stopped it.</summary>
    internal statement.@this? Take(connection.@this holder, string sql, allow.@this allow, out fault.@this? fault)
    {
        lock (_gate)
        {
            Held(holder);
            fault = null;
            var statement = _statement[sql, allow];
            // one more row is often the end of it (a select of one row), and then it is free
            if (statement != null && _open.Contains(statement)) Fill(statement);
            if (statement is null or { IsTaken: true })
            {
                // each that nobody reads any more is let go before there is one more
                for (var i = _open.Count - 1; i >= 0; i--)
                    if (_open[i].Answer == null) End(_open[i]);
                statement = Prepared(sql, allow, out fault);
                if (statement == null) return null;
                _statement.Add(statement);
            }
            statement.IsTaken = true;
            return statement;
        }
    }

    // `sql` prepared under `allow`; null with what stopped it.
    private statement.@this? Prepared(string sql, allow.@this allow, out fault.@this? fault)
    {
        fault = null;
        _refused = null;
        _allow = allow;
        int code = raw.sqlite3_prepare_v3(_handle, sql, raw.SQLITE_PREPARE_PERSISTENT, out var handle, out string rest);
        _allow = _nothing;
        if (code != raw.SQLITE_OK) { fault = Stopped(code, allow); return null; }
        if (IsEmpty(handle)) { fault = new(new Error("There is no statement in the SQL.", "SqlEmpty", 400)); return null; }
        try
        {
            if (IsBlank(rest)) return new(handle, sql, allow, _type);
            fault = new(new Error("The SQL holds more than one statement. A step runs one: write each in a step of its own.", "SqlManyStatements", 400));
        }
        catch (global::app.error.AppException refused) { fault = new(refused.Error); }
        raw.sqlite3_finalize(handle);
        return null;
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

    /// <summary><paramref name="statement"/> back, its run done.</summary>
    internal void Give(statement.@this statement)
    {
        lock (_gate) statement.Give();
    }

    /// <summary>Runs <paramref name="statement"/> for <paramref name="context"/>: one that reads, to its first row, and
    /// <paramref name="answer"/> is where the rest is; any other to its end, after every open answer is read to its own,
    /// since it may change what they read. What stopped it, or null. Busy, it is as it was, and may be run again.</summary>
    internal fault.@this? Start(connection.@this holder, statement.@this statement, actor.context.@this context,
        out statement.answer.@this? answer)
    {
        lock (_gate)
        {
            Held(holder);
            answer = null;
            var stop = context.CancellationToken;
            if (!statement.IsReading && !Read(stop)) return new(raw.SQLITE_INTERRUPT, null);
            fault.@this? fault;
            // no rows, so nobody is handed any
            if (statement.Column.Count == 0)
            {
                while (Step(statement, stop, out fault)) { }
                if (fault != null) raw.sqlite3_reset(statement.Handle);
                return fault;
            }

            var rows = new statement.answer.@this(this, statement, context);
            if ((fault = rows.Start()) != null)
            {
                raw.sqlite3_reset(statement.Handle);
                return fault;
            }
            answer = rows;
            if (statement.IsReading) return null;
            // what is changed is changed now, however many of its rows are asked for
            while (rows.Fill()) { }
            return rows.Failed is { } stopped ? new(stopped) : null;
        }
    }

    // ---- its open answers

    /// <summary>The next row of <paramref name="answer"/>; null when there are no more.</summary>
    internal object?[]? Next(statement.answer.@this answer)
    {
        lock (_gate) return answer.Next();
    }

    /// <summary>The first row of <paramref name="statement"/>'s <paramref name="answer"/> is read, and there may be more.</summary>
    internal void Begin(statement.@this statement, statement.answer.@this answer)
    {
        statement.Answer = answer;
        _open.Add(statement);
    }

    /// <summary>The answer of <paramref name="statement"/> is read to its end, so the statement is free.</summary>
    internal void End(statement.@this statement)
    {
        _open.Remove(statement);
        statement.Give();
    }

    // One more row of an open answer read ahead; one nobody has any more is ended instead.
    private void Fill(statement.@this statement)
    {
        if (statement.Answer is { } answer) answer.Fill();
        else End(statement);
    }

    /// <summary>Reads what is open to its end, so that another connection can write; false when there was nothing, or
    /// it is busy just now.</summary>
    internal bool Read()
    {
        if (!_gate.TryEnter()) return false;
        try { return _open.Count > 0 && Read(CancellationToken.None); }
        finally { _gate.Exit(); }
    }

    // Every open answer read to its end; false when `stop` came first.
    private bool Read(CancellationToken stop)
    {
        while (_open.Count > 0)
            if (stop.IsCancellationRequested) return false;
            else Fill(_open[^1]);
        return true;
    }

    // ---- a statement's step

    /// <summary>One step of <paramref name="statement"/> under its own list, until <paramref name="stop"/>: whether it
    /// stands on a row. Asked inside the lock.</summary>
    internal bool Step(statement.@this statement, CancellationToken stop, out fault.@this? fault)
    {
        fault = null;
        if (stop.IsCancellationRequested) { fault = new(raw.SQLITE_INTERRUPT, null); return false; }
        _refused = null;
        _allow = statement.Allow;
        _stop = stop;
        var code = raw.sqlite3_step(statement.Handle);
        _allow = _nothing;
        _stop = default;
        if (code == raw.SQLITE_ROW) return true;
        if (code != raw.SQLITE_DONE) fault = Stopped(code, statement.Allow);
        return false;
    }

    // What stopped a statement: something its list doesn't name, else what SQLite's code for it means.
    private fault.@this Stopped(int code, allow.@this allow)
    {
        var message = raw.sqlite3_errmsg(_handle).utf8_to_string();
        return _refused is { } act ? new(new Error($"The SQL would {act}, and {allow.Name} may not do that.", "SqlRefused", 403), message)
            : new(code, message);
    }
}
