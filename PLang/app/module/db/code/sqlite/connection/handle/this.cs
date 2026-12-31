using SQLitePCL;

namespace app.module.db.code.sqlite.connection.handle;

/// <summary>
/// SQLite's own open connection, which holds go on while the pool hands it from one to the next. It has one holder at a
/// time, and does what that one asks and nobody else. SQLite asks it what a statement may do, when the statement is
/// prepared and again while it runs, and it answers from the list the statement came with. Between statements the list is
/// <see cref="allow.nothing"/>, so a connection in the pool refuses everything. One thing at a time is done on it, and one
/// answer at most is being read from it: whatever comes next reads that one to its end first.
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

    // How long, in milliseconds, rows nobody has asked for are read.
    private const int Patience = 5000;

    /// <summary>How many megabytes of rows are kept: ones nobody has asked for, and ones an event is to be handed.</summary>
    internal const int Room = 256;

    private readonly Lock _gate = new();
    private readonly sqlite3 _handle;
    private readonly global::app.type.list.@this _type;
    // SQLite calls these for as long as the connection is open, so the connection holds them: collected, the process dies.
    private readonly strdelegate_authorizer _authorizer;
    private readonly delegate_progress _progress;

    private readonly delegate_function_scalar _snowflake;
    // SQLite's word for a function that only SQL said to it directly may call: none in a view, a trigger or a default
    private const int DirectOnly = 0x80000;

    private readonly allow.@this _nothing = new allow.nothing(), _plang = new allow.plang();
    // What a statement may do now; the first thing it was refused, the first it does beside reading, and what it makes or
    // drops; and how many times it reads a list's values.
    private allow.@this _allow;
    private allow.act.@this? _refused, _first, _named;
    private int _listed;
    // Whether it changes rows of the table it adds rows to; and everything it does, while somebody asks for that.
    private bool _isChanging;
    private List<allow.act.@this>? _act;
    // What is told of the rows of the statement that runs, and that one's own, while it runs for a step an event may be for.
    private hook.@this? _hook;
    private sqlite3_stmt? _running;
    // Told of each row that is added or changed, while a statement that may do either runs; and whether one was changed.
    private readonly strdelegate_update _written;
    private bool _isFound;
    // What stops the statement that runs: its run, or the time (Environment.TickCount64) it may take.
    private CancellationToken _stop;
    private long _until = long.MaxValue;
    // Whether SQLite was last told to wait for the disk at each save, and whether to hold rows to their foreign keys.
    private bool _isFull, _isKeyed = true;

    // The one it does things for; null while nobody has it.
    private connection.@this? _holder;

    private readonly statement.list.@this _statement = new();
    // The one whose rows aren't read to their end; null when there is none.
    private statement.@this? _open;

    /// <summary>Where the ids of the database's new rows come from.</summary>
    internal id.@this id { get; }

    /// <summary>Over <paramref name="handle"/>, just opened, whose database is to keep its journal in WAL when
    /// <paramref name="isJournaled"/>. Its rows are of the app's <paramref name="type"/>s, and SQL that asks for
    /// <c>snowflake()</c> gets the next of <paramref name="id"/>.</summary>
    internal @this(sqlite3 handle, bool isJournaled, global::app.type.list.@this type, id.@this id)
    {
        this.id = id;
        _handle = handle;
        _type = type;
        _allow = _nothing;
        _snowflake = (answer, _, _) => raw.sqlite3_result_int64(answer, id.Next());
        _authorizer = Asked;
        _written = Written;
        _progress = _ => _stop.IsCancellationRequested || Environment.TickCount64 >= _until || _hook is { IsStopped: true } ? 1 : 0;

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
        // some of what follows reads the database, where another may be writing just now
        raw.sqlite3_busy_timeout(_handle, Opening);

        var setting = !Set(raw.SQLITE_DBCONFIG_ENABLE_LOAD_EXTENSION, 0) ? "no extensions"
            : !Set(raw.SQLITE_DBCONFIG_DEFENSIVE, 1) ? "no writes to its own tables"
            : !Set(raw.SQLITE_DBCONFIG_TRUSTED_SCHEMA, 0) ? "no trust in what the file brings"
            // else a name in double quotes that nothing has is read as a text
            : !Set(raw.SQLITE_DBCONFIG_DQS_DML, 0) || !Set(raw.SQLITE_DBCONFIG_DQS_DDL, 0) ? "no text in double quotes"
            : !Key(true) ? "foreign keys on"
            : raw.sqlite3_limit(_handle, raw.SQLITE_LIMIT_ATTACHED, -1) != 0 ? "no other database attached"
            : isJournaled && !Journal() ? "its journal in WAL"
            : raw.sqlite3_exec(_handle, "pragma synchronous=normal") != raw.SQLITE_OK ? "how it saves"
            // SQLite makes the table a list is read through at its first use, and asks for more than reading then
            : raw.sqlite3_exec(_handle, "select value from json_each('[]')") != raw.SQLITE_OK ? "how a list is read"
            : raw.sqlite3_create_function(_handle, "snowflake", 0, raw.SQLITE_UTF8 | DirectOnly, null, _snowflake) != raw.SQLITE_OK ? "the ids of new rows"
            : raw.sqlite3_set_authorizer(_handle, _authorizer, null) != raw.SQLITE_OK ? "a list of what each statement may do"
            : null;
        if (setting != null)
            return new Error($"The database isn't opened, since SQLite didn't take one of its settings: {setting}.", "DatabaseFailed", 500);

        // from here on who waits holds no thread
        raw.sqlite3_busy_timeout(_handle, 0);
        raw.sqlite3_progress_handler(_handle, Between, _progress, null);
        return null;
    }

    // Whether SQLite took `value` for its setting `code`.
    private bool Set(int code, int value) => raw.sqlite3_db_config(_handle, code, value, out int now) == raw.SQLITE_OK && now == value;

    // Whether SQLite now holds rows to their foreign keys as `isKeyed` says.
    private bool Key(bool isKeyed)
    {
        if (!Set(raw.SQLITE_DBCONFIG_ENABLE_FKEY, isKeyed ? 1 : 0)) return false;
        _isKeyed = isKeyed;
        return true;
    }

    // The database's journal in WAL, so that who reads and who writes don't wait for each other. The file keeps it, so
    // it is set once in its life. Of many who open a new file at once SQLite lets one set it and has the others wait for
    // nothing, so they ask again here.
    private bool Journal()
    {
        var code = raw.SQLITE_OK;
        for (var until = Environment.TickCount64 + Opening; ; Thread.Sleep(1))
        {
            if (Mode("pragma journal_mode") || Mode("pragma journal_mode=wal")) return true;
            if ((code & 0xff) is not (raw.SQLITE_BUSY or raw.SQLITE_LOCKED) || Environment.TickCount64 >= until) return false;
        }

        bool Mode(string sql)
        {
            code = raw.sqlite3_prepare_v2(_handle, sql, out var statement);
            if (code == raw.SQLITE_OK) code = raw.sqlite3_step(statement);
            var isWal = code == raw.SQLITE_ROW && raw.sqlite3_column_text(statement, 0).utf8_to_string() == "wal";
            raw.sqlite3_finalize(statement);
            return isWal;
        }
    }

    // SQLite's question before each thing a statement does. It is asked from inside SQLite, so nothing may be thrown.
    private int Asked(object user, int code, string? first, string? second, string? database, string? inside)
    {
        var act = new allow.act.@this(code, first, second, database, inside);
        // it prepares the statement again before it runs, since the tables were changed: that may do now what no event was asked of
        if (_hook != null && raw.sqlite3_stmt_busy(_running!) == 0 && !_hook.Act.Contains(act))
        {
            _hook.IsStale = true;
            return raw.SQLITE_DENY;
        }
        if (!act.IsReading) _first ??= act;
        if (act.IsNaming) _named ??= act;
        if (act.IsListed) _listed++;
        if (act.IsChanging(_first)) _isChanging = true;
        _act?.Add(act);
        if (_allow.Allows(act, _first)) return raw.SQLITE_OK;
        _refused ??= act;
        return raw.SQLITE_DENY;
    }

    // ---- who has it

    /// <summary>The one it does things for; null while nobody has it.</summary>
    internal connection.@this? Holder => _holder;

    /// <summary>From now on it is <paramref name="holder"/>'s, and nobody else's: rows somebody had left to read are dropped.
    /// How many transactions it is in, each in the one before.</summary>
    internal int Hold(connection.@this holder)
    {
        lock (_gate)
        {
            if (_open is { } statement) Drop(statement, Late);
            _holder = holder;
            return _level;
        }
    }

    /// <summary>Nobody's any more, once its open answer is read to its end, a transaction <paramref name="holder"/> began and
    /// didn't end is undone, and rows are held to their foreign keys again; false when <paramref name="holder"/> doesn't have
    /// it.</summary>
    internal bool Release(connection.@this holder)
    {
        lock (_gate)
        {
            if (_holder != holder) return false;
            Finish();
            Undo(holder.Level);
            if (!_isKeyed) Key(true);
            _holder = null;
            return true;
        }
    }

    /// <summary>Whether it may be used again: one that doesn't hold rows to their foreign keys may not.</summary>
    internal bool IsWhole
    {
        get { lock (_gate) return _isKeyed; }
    }

    /// <summary>Holds no row to its foreign keys until <paramref name="holder"/> gives it back. What stopped it, or
    /// null.</summary>
    internal fault.@this? Unkey(connection.@this holder)
    {
        lock (_gate)
        {
            Held(holder);
            Finish();
            return Key(false) ? null : new(new Error("The database didn't turn its foreign keys off.", "DatabaseFailed", 500));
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

    /// <summary>What is in the journal is saved in the file the journal is of, wherever that is now, and the journal is
    /// emptied, when nobody else is on it. The pool's to call, when nobody has this one.</summary>
    internal void Checkpoint()
    {
        lock (_gate) raw.sqlite3_wal_checkpoint_v2(_handle, null, raw.SQLITE_CHECKPOINT_TRUNCATE, out _, out _);
    }

    // ---- its statements

    /// <summary><paramref name="sql"/>, one statement, prepared under <paramref name="allow"/>, for
    /// <paramref name="holder"/>: the one kept, else one prepared now. With a <paramref name="hook"/> it is one that says all it
    /// does, by the tables there are now, and of whose rows SQLite tells when the hook is to be told. Null with what stopped
    /// it.</summary>
    internal statement.@this? Take(connection.@this holder, string sql, allow.@this allow, hook.@this? hook, out fault.@this? fault)
    {
        lock (_gate)
        {
            Held(holder);
            Finish();
            if ((fault = Undone) != null) return null;
            if (_statement[sql, allow, hook?.IsTold == true] is { } kept && (hook == null || kept.Version == hook.Version)) return kept;
            var statement = hook == null ? Prepared(sql, allow, out fault) : Prepared(sql, allow, hook, out fault);
            if (statement != null) _statement.Add(statement);
            return statement;
        }
    }

    // `sql` prepared under `allow` for `hook`: with all it does, and to tell of its rows when that is to be told.
    private statement.@this? Prepared(string sql, allow.@this allow, hook.@this hook, out fault.@this? fault)
    {
        _act = [];
        hook.Set(_handle, isPart: true);
        try { return Prepared(sql, allow, out fault, hook); }
        finally
        {
            hook.Clear(_handle);
            _act = null;
        }
    }

    /// <summary>What <paramref name="sql"/> would make or drop, under <paramref name="allow"/>, by the name SQLite asks about;
    /// for one it would make it asks even when a thing by that name is there already. Null when SQLite names none.</summary>
    internal allow.act.@this? Named(connection.@this holder, string sql, allow.@this allow)
    {
        lock (_gate)
        {
            Held(holder);
            Finish();
            Prepared(sql, allow, out _)?.Close();
            return _named;
        }
    }

    /// <summary><paramref name="sql"/> prepared under <paramref name="allow"/> to be looked at, and closed again: it can't be
    /// run. It says everything it would do. Null with what stopped it.</summary>
    internal statement.@this? Look(connection.@this holder, string sql, allow.@this allow, out fault.@this? fault)
    {
        lock (_gate)
        {
            Held(holder);
            Finish();
            _act = [];
            var statement = Prepared(sql, allow, out fault);
            _act = null;
            statement?.Close();
            return statement;
        }
    }

    // `sql` prepared under `allow`, for `hook` when there is one; null with what stopped it.
    private statement.@this? Prepared(string sql, allow.@this allow, out fault.@this? fault, hook.@this? hook = null)
    {
        fault = null;
        _refused = _first = _named = null;
        _listed = 0;
        _isChanging = false;
        _allow = allow;
        int code = raw.sqlite3_prepare_v3(_handle, sql, raw.SQLITE_PREPARE_PERSISTENT, out var handle, out string rest);
        _allow = _nothing;
        if (code != raw.SQLITE_OK) { fault = Stopped(code, allow); return null; }
        if (IsEmpty(handle)) { fault = new(new Error("There is no statement in the SQL.", "SqlEmpty", 400)); return null; }
        try
        {
            // one that only explains does nothing of what it was asked about
            var isExplaining = raw.sqlite3_stmt_isexplain(handle) != 0;
            var first = isExplaining ? null : _first;
            var listed = _listed;
            IReadOnlyList<allow.act.@this>? act = _act == null ? null : [.. _act];
            if (!IsBlank(rest))
                fault = new(new Error("The SQL holds more than one statement. A step runs one: write each in a step of its own.", "SqlManyStatements", 400));
            else if (!allow.Takes(first))
                fault = new(new Error($"The SQL changes nothing, and {allow.Name} is for SQL that does. Rows are read with select, and what a table is with query.", "SqlRefused", 403));
            else return new(handle, sql, allow, first, listed, _type)
                { IsChanging = _isChanging, IsExplaining = isExplaining, IsTold = hook?.IsTold == true, Act = act, Version = hook?.Version };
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

    /// <summary><paramref name="statement"/> back, its run done; it keeps what it was given when it is run again.</summary>
    internal void Give(statement.@this statement)
    {
        lock (_gate) statement.Give();
    }

    /// <summary>Runs <paramref name="statement"/> for <paramref name="context"/>: one that reads, to its first row, and
    /// <paramref name="answer"/> is where the rest is; any other to its end, waiting for the disk when it saves if
    /// <paramref name="isFull"/>. <paramref name="hook"/>, when there is one, is told of the rows it writes meanwhile. What stopped
    /// it, or null. Busy, it is as it was, and may be run again.</summary>
    internal fault.@this? Start(connection.@this holder, statement.@this statement, bool isFull, hook.@this? hook, actor.context.@this context,
        out statement.answer.@this? answer)
    {
        lock (_gate)
        {
            Held(holder);
            answer = null;
            if (context.CancellationToken.IsCancellationRequested) return new(raw.SQLITE_INTERRUPT, null);
            if (Undone is { } undone) return undone;
            if (!statement.IsReading && Tell(isFull) is { } untold) return untold;
            return hook == null ? Start(holder, statement, context, out answer) : Start(holder, statement, hook, context, out answer);
        }
    }

    // Starts `statement` with `hook` told of its rows. One that isn't what the events were asked of isn't run.
    private fault.@this? Start(connection.@this holder, statement.@this statement, hook.@this hook, actor.context.@this context,
        out statement.answer.@this? answer)
    {
        answer = null;
        if (!statement.Act!.SequenceEqual(hook.Act))
        {
            hook.IsStale = true;
            return Stale;
        }
        var kept = hook.Kept;
        (_hook, _running) = (hook, statement.Handle);
        hook.Set(_handle, holder.IsWriting);
        try
        {
            var fault = Start(holder, statement, context, out answer);
            // one it stopped too late is undone by whoever has the transaction
            if (hook.IsStopped) fault = hook.Error is { } error ? new(error) : Stale;
            if (fault != null) hook.Fail(raw.sqlite3_errcode(_handle), kept);
            return fault;
        }
        finally
        {
            hook.Clear(_handle);
            (_hook, _running) = (null, null);
        }
    }

    // Why a statement wasn't run when the tables were changed after it was looked at.
    private fault.@this Stale => new(new Error("The tables of the database are being changed, so the step didn't run.", "DatabaseBusy", 503));

    private fault.@this? Start(connection.@this holder, statement.@this statement, actor.context.@this context, out statement.answer.@this? answer)
    {
        answer = null;
        fault.@this? fault;
        // no rows, so nobody is handed any
        if (statement.Column.Count == 0)
        {
            while (Step(statement, context.CancellationToken, long.MaxValue, out fault)) { }
            if (fault != null) raw.sqlite3_reset(statement.Handle);
            return fault;
        }

        var rows = new statement.answer.@this(holder, this, statement, context);
        // all it writes is written before its first row is there
        _isFound = false;
        if (statement.IsChanging) raw.sqlite3_update_hook(_handle, _written, null);
        fault = rows.Start();
        if (statement.IsChanging) raw.sqlite3_update_hook(_handle, (strdelegate_update?)null, null);
        if (fault != null)
        {
            raw.sqlite3_reset(statement.Handle);
            return fault;
        }
        answer = rows;
        // what is changed is changed now, however many of its rows are asked for
        while (!statement.IsReading && rows.Fill(long.MaxValue)) { }
        return rows.Failed is { } stopped ? new(stopped) : null;
    }

    /// <summary>How many rows the last change <paramref name="holder"/> ran changed, as SQLite counts them.</summary>
    internal int Changed(connection.@this holder)
    {
        lock (_gate)
        {
            Held(holder);
            return raw.sqlite3_changes(_handle);
        }
    }

    /// <summary>Whether the last statement <paramref name="holder"/> ran, one that changes the row that is there when it can't
    /// add its own, did that: no trigger may change one along with it. False in a table whose rows have no number (<c>without
    /// rowid</c>), of which SQLite tells nothing.</summary>
    internal bool IsFound(connection.@this holder)
    {
        lock (_gate)
        {
            Held(holder);
            return _isFound;
        }
    }

    // SQLite's word that it added or changed (`code`) the row `number` of `table`.
    private void Written(object user, int code, string database, string table, long number) => _isFound |= code == raw.SQLITE_UPDATE;

    // ---- its transaction

    // How many transactions it is in: one begun in another is SQLite's savepoint, named by its place.
    private int _level;

    /// <summary>Begins a transaction that has the database's place to write from its start, and waits for the disk when it
    /// is saved if <paramref name="isFull"/>. In one that was begun before, it is a part of that one, which is saved or undone
    /// on its own and is there when the whole is. What stopped it, or null; busy, it may be begun again.</summary>
    internal fault.@this? Begin(connection.@this holder, bool isFull)
    {
        lock (_gate)
        {
            Held(holder);
            Finish();
            var fault = Undone ?? Tell(isFull) ?? Do(_level == 0 ? "begin immediate" : $"savepoint plang_{_level}");
            if (fault == null) _level++;
            return fault;
        }
    }

    /// <summary>Saves the transaction <paramref name="holder"/> began. What stopped it, or null.</summary>
    internal fault.@this? Save(connection.@this holder)
    {
        lock (_gate)
        {
            Held(holder);
            Finish();
            var fault = Undone ?? Do(_level == 1 ? "commit" : $"release plang_{_level - 1}");
            if (fault == null) _level--;
            return fault;
        }
    }

    /// <summary>Undoes the transaction <paramref name="holder"/> began, when it isn't saved.</summary>
    internal void Undo(connection.@this holder)
    {
        lock (_gate)
        {
            if (_holder == holder) Undo(holder.Level);
        }
    }

    // The transactions that aren't ended are undone, with all that was done in them, but for the first `level`.
    private void Undo(int level)
    {
        if (level == 0 && IsInTransaction) Do("rollback");
        if (_level <= level) return;
        if (level > 0 && IsInTransaction && Do($"rollback to plang_{level}") == null) Do($"release plang_{level}");
        _level = level;
    }

    private bool IsInTransaction => raw.sqlite3_get_autocommit(_handle) == 0;

    // Why nothing more is done in a transaction that SQLite undid itself, all of it (a rule of the program's own tables may say
    // so, and so does a full disk): what came after would be saved on its own. Null when it is as it was begun.
    private fault.@this? Undone => _level == 0 || IsInTransaction ? null
        : new(new Error("The database undid everything these steps did, so nothing more is done in them.", "DatabaseUndone", 409));

    // SQLite told how a save is written, when it was last told otherwise. In a transaction it takes no word of it, and the
    // one that began the transaction has told it.
    private fault.@this? Tell(bool isFull)
    {
        if (isFull == _isFull || IsInTransaction) return null;
        if (Do(isFull ? "pragma synchronous=full" : "pragma synchronous=normal") is { } fault) return fault;
        _isFull = isFull;
        return null;
    }

    // One of plang's own statements, which answers nothing.
    private fault.@this? Do(string sql)
    {
        _refused = null;
        _allow = _plang;
        var code = raw.sqlite3_exec(_handle, sql);
        _allow = _nothing;
        return code == raw.SQLITE_OK ? null : Stopped(code, _plang);
    }

    // ---- its open answer

    /// <summary>Whether there are rows left to read.</summary>
    internal bool IsOpen
    {
        get { lock (_gate) return _open != null; }
    }

    /// <summary>The next row of <paramref name="answer"/>; null when there are no more.</summary>
    internal object?[]? Next(statement.answer.@this answer)
    {
        lock (_gate) return answer.Next();
    }

    /// <summary>The first row of <paramref name="statement"/>'s <paramref name="answer"/> is read, and there may be more.</summary>
    internal void Open(statement.@this statement, statement.answer.@this answer)
    {
        statement.Answer = answer;
        _open = statement;
    }

    /// <summary>The answer of <paramref name="statement"/> is at its end, so the statement is free.</summary>
    internal void End(statement.@this statement)
    {
        _open = null;
        statement.Give();
    }

    /// <summary>Drops the rows left of <paramref name="holder"/>'s open answer, as if there were no more.</summary>
    internal void Drop(connection.@this holder)
    {
        lock (_gate)
        {
            if (_holder == holder && _open is { } statement) Drop(statement, null);
        }
    }

    // Drops the rows left of the open answer, `statement`'s; whoever asks for more gets `error`, or none when it is null.
    private void Drop(statement.@this statement, Error? error)
    {
        if (statement.Answer is { } answer) answer.End(error);
        else End(statement);
    }

    /// <summary>Reads what is open to its end for somebody else, who waits until <paramref name="until"/> or
    /// <paramref name="stop"/>; false when there was nothing to read, or it is busy just now.</summary>
    internal bool Read(long until, CancellationToken stop)
    {
        if (!_gate.TryEnter()) return false;
        try
        {
            if (_open == null) return false;
            Fill(until, stop);
            return true;
        }
        finally { _gate.Exit(); }
    }

    // Reads on in the open answer; whether it came to its end. One nobody has any more is ended.
    private bool Fill(long until, CancellationToken stop)
    {
        while (_open is { } statement)
        {
            if (Environment.TickCount64 >= until || stop.IsCancellationRequested) return false;
            if (statement.Answer is not { } answer) End(statement);
            else if (answer.Size >= Room * 1024L * 1024) return false;
            else answer.Fill(until);
        }
        return true;
    }

    // The open answer at its end: read there, unless its run is stopped or it takes too long, or too much memory; then the rows
    // left are dropped.
    private void Finish()
    {
        if (_open is not { } statement) return;
        var isStopped = statement.Answer is { Stop.IsCancellationRequested: true };
        if (!isStopped && Fill(Environment.TickCount64 + Patience, CancellationToken.None)) return;
        Drop(statement, isStopped ? global::app.error.GoalError.Cancelled() : Late);
    }

    // Why rows nobody had asked for in time aren't there.
    private Error Late => new($"The rest of the rows weren't read: the step after them ran, or their goal ended, and "
        + $"reading them took more than {Patience / 1000} seconds, or {Room} MB. Select fewer, or use them before that.", "RowsUnread", 408);

    // ---- a statement's step

    /// <summary>One step of <paramref name="statement"/> under its own list, until <paramref name="stop"/> or
    /// <paramref name="until"/>: whether it stands on a row. Asked inside the lock.</summary>
    internal bool Step(statement.@this statement, CancellationToken stop, long until, out fault.@this? fault)
    {
        fault = null;
        _refused = _first = null;
        _allow = statement.Allow;
        _stop = stop;
        _until = until;
        var code = raw.sqlite3_step(statement.Handle);
        _allow = _nothing;
        _stop = default;
        _until = long.MaxValue;
        if (code == raw.SQLITE_ROW) return true;
        if (code != raw.SQLITE_DONE)
            fault = (code & 0xff) == raw.SQLITE_INTERRUPT && !stop.IsCancellationRequested ? new(Late) : Stopped(code, statement.Allow);
        return false;
    }

    // What stopped a statement: something its list doesn't name, else what SQLite's code for it means.
    private fault.@this Stopped(int code, allow.@this allow)
    {
        var message = raw.sqlite3_errmsg(_handle).utf8_to_string();
        return _refused is { } act ? new(new Error(act.Refusal(allow), "SqlRefused", 403), message)
            : new(code, message);
    }
}
