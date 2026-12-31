using System.Runtime.InteropServices;
using SQLitePCL;
using Change = app.type.table.row.change;
using Rows = app.type.table.@this;

namespace app.module.db.code.sqlite.hook;

/// <summary>
/// What SQLite tells of a step's rows as it writes them, for the events on their tables: each is kept as it will be and as it
/// was, until the step is done. It is made for one step, and a connection has it only while that step's statement is prepared
/// and run, so nobody else's is told of. SQLite calls it from inside itself, where nothing may be thrown: what goes wrong there
/// is kept, and stops the statement.
/// </summary>
internal sealed class @this
{
    // SQLite's own, which the .NET library for it has no way to: it tells of a row before it is written
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void row(IntPtr user, IntPtr database, int act, IntPtr name, IntPtr table, long before, long after);

    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr sqlite3_preupdate_hook(IntPtr database, row? told, IntPtr user);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_preupdate_count(IntPtr database);
    // 0 for a row the statement writes itself, and more for one written further in, by a trigger or a foreign key
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_preupdate_depth(IntPtr database);

    // SQLite has them for as long as they are set
    private readonly row _told;
    private readonly delegate_commit _commit;

    private readonly global::app.type.list.@this _type;
    private readonly List<table.@this> _table = [];
    // the rows kept, in the order they were written: each its table, the moment it is of, and the row as a table keeps it
    private readonly List<(table.@this Table, string Moment, object Row)> _row = [];
    // about how many bytes they take
    private long _size;
    // the table SQLite told of last, by where its name lies: that is the same for all of a statement's rows
    private IntPtr _name;
    private table.@this? _last;
    // whether SQLite asked if it may save what a statement did
    private bool _isAsked;

    /// <summary>For a step on a database whose tables are at <paramref name="version"/>.</summary>
    internal @this(string version, global::app.type.list.@this type)
    {
        Version = version;
        _type = type;
        _told = Told;
        _commit = _ =>
        {
            _isAsked = true;
            return IsStopped ? 1 : 0;
        };
    }

    /// <summary>What SQLite counts up each time the tables are changed.</summary>
    internal string Version { get; }

    /// <summary>All the statement does, as SQLite asked about it.</summary>
    internal IReadOnlyList<allow.act.@this> Act { get; set; } = [];

    /// <summary>What the statement does to each table an event is on.</summary>
    internal IReadOnlyList<touch.table.@this> Touch => [.. _table.Select(table => table.Touch)];

    /// <summary>The statement touches <paramref name="table"/>, and an event is on it.</summary>
    internal void Add(table.@this table) => _table.Add(table);

    /// <summary>What <paramref name="event"/> has to know of the rows, once what runs before the statement has.</summary>
    internal void Look(global::app.module.db.@event.@this @event)
    {
        foreach (var table in _table) table.Look(@event);
        IsTold = _table.Exists(table => table.IsTold);
    }

    /// <summary>Whether SQLite is to tell of the rows. A statement is prepared for that: one that takes every row out of a table
    /// does it all at once else, and tells of none.</summary>
    internal bool IsTold { get; private set; }

    /// <summary>Whether the tables were changed since they were looked at, so that nothing was done, and the statement is to be
    /// looked at again.</summary>
    internal bool IsStale { get; set; }

    /// <summary>Why the statement is to stop; null when it may go on.</summary>
    internal Error? Error { get; private set; }

    /// <summary>Whether the statement is to stop.</summary>
    internal bool IsStopped => Error != null || IsStale;

    /// <summary>Whether what a statement did before it failed was saved, as <c>insert or fail</c> has it.</summary>
    internal bool IsSaved { get; private set; }

    /// <summary>From now on <paramref name="handle"/> tells it of each row, when it <see cref="IsTold"/>, and asks it before a
    /// save, unless the statement <paramref name="isPart"/> of a transaction that is saved later.</summary>
    internal void Set(sqlite3 handle, bool isPart)
    {
        _isAsked = false;
        _name = IntPtr.Zero;
        if (!IsTold) return;
        sqlite3_preupdate_hook(handle.DangerousGetHandle(), _told, IntPtr.Zero);
        if (!isPart) raw.sqlite3_commit_hook(handle, _commit, null);
    }

    /// <summary><paramref name="handle"/> tells and asks no more.</summary>
    internal void Clear(sqlite3 handle)
    {
        if (!IsTold) return;
        sqlite3_preupdate_hook(handle.DangerousGetHandle(), null, IntPtr.Zero);
        raw.sqlite3_commit_hook(handle, (delegate_commit?)null, null);
    }

    /// <summary>How many rows it has kept, and about how many bytes they take.</summary>
    internal (int Count, long Size) Kept => (_row.Count, _size);

    /// <summary>The statement failed with SQLite's <paramref name="code"/>. Of what it wrote is only kept what SQLite saved all the
    /// same; else it is as it was when it had <paramref name="kept"/>.</summary>
    internal void Fail(int code, (int Count, long Size) kept)
    {
        IsSaved = _isAsked && !IsStopped && (code & 0xff) == raw.SQLITE_CONSTRAINT;
        if (IsSaved) return;
        _row.RemoveRange(kept.Count, _row.Count - kept.Count);
        _size = kept.Size;
    }

    /// <summary>Hands the rows, which are saved, to <paramref name="event"/>: those of one table and one moment together.</summary>
    internal void Hand(global::app.module.db.@event.@this @event)
    {
        foreach (var rows in _row.GroupBy(row => (row.Table, row.Moment)))
            @event.Add(rows.Key.Table.Schema.Name, rows.Key.Moment,
                new Rows(rows.Key.Table.Column.Property, [.. rows.Select(row => (object?)row.Row)], _type["table"]));
    }

    // SQLite's word that it is about to do `act` to a row of `table`. Nothing may be thrown.
    private void Told(IntPtr user, IntPtr database, int act, IntPtr name, IntPtr table, long before, long after)
    {
        if (IsStopped) return;
        try
        {
            if (Find(table) is { IsTold: true } its) Keep(its, act, database);
        }
        catch (Exception unread) { Error = Error.FromException(unread); }
    }

    // The table whose name lies at `name`; null when no event is on it.
    private table.@this? Find(IntPtr name)
    {
        if (name == _name) return _last;
        var text = Marshal.PtrToStringUTF8(name);
        _name = name;
        return _last = _table.Find(table => string.Equals(table.Schema.Name, text, StringComparison.OrdinalIgnoreCase));
    }

    private void Keep(table.@this table, int act, IntPtr database)
    {
        // it has other columns than it had when it was looked at
        if (sqlite3_preupdate_count(database) != table.Schema.Column.Count)
        {
            IsStale = true;
            return;
        }
        switch (act)
        {
            case raw.SQLITE_INSERT when table.IsInserted:
                var cell = Row(true);
                Add(table, "insert", cell, cell);
                break;
            case raw.SQLITE_UPDATE when table.IsUpdated:
                var change = new Change(Row(true), Row(false));
                if (change.IsChanged) Add(table, "update", change, change.Cell, change.Old);
                break;
            case raw.SQLITE_DELETE when table.Guard(IsReplaced(table, database)) is { } moment:
                Error = new Error($"The SQL takes a row out of {table.Schema.Name} to put another in its place, and an event is before "
                    + $"{(moment == "delete" ? "a delete from it" : "an update of it")}, which SQL like this goes past. "
                    + "Write insert or update: insert into ... on conflict(id) do update set ...", moment == "delete" ? "DeleteGuarded" : "UpdateGuarded", 409);
                break;
            case raw.SQLITE_DELETE when table.IsDeleted:
                var row = Row(false);
                Add(table, "delete", new Change(row, row), row);
                break;
        }

        object?[] Row(bool isNew) => table.Column.Row(new cell(database, isNew));
    }

    // Whether the row SQLite is telling of, which goes from `table`, makes room for another. The statement itself takes a row out
    // only for that, unless it is a delete. What goes further in goes by a foreign key, which puts nothing in its place, or by a
    // trigger of the file: SQLite doesn't say what in it, so one that writes rows in the table too is taken to replace.
    private bool IsReplaced(table.@this table, IntPtr database)
        => sqlite3_preupdate_depth(database) == 0
            ? Act.First(act => !act.IsReading).Code != raw.SQLITE_DELETE
            : Act.Any(act => act.Trigger != null && act.Code is raw.SQLITE_INSERT or raw.SQLITE_UPDATE && act.Is(table.Schema));

    // Keeps `row`, whose values are `cell`, when there is room.
    private void Add(table.@this table, string moment, object row, params ReadOnlySpan<object?[]> cell)
    {
        foreach (var each in cell) _size += table.Column.Bytes(each);
        if (_size > connection.handle.@this.Room * 1024L * 1024)
            Error = new Error($"The rows this step writes in {table.Schema.Name} take more than {connection.handle.@this.Room} MB, and an event is handed all of them at once. "
                + "Nothing was saved. Write fewer in one step.", "RowsTooMany", 413);
        else _row.Add((table, moment, row));
    }
}
