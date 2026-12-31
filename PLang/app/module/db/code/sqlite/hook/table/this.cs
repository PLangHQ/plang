using System.Runtime.InteropServices;
using SQLitePCL;

namespace app.module.db.code.sqlite.hook.table;

using Schema = global::app.module.db.schema.table.@this;

/// <summary>A table that a step's statement touches and an event is on: <paramref name="schema"/>, with the columns its rows are
/// read by, what the statement does to it, and all the statement does, as SQLite asked about it (<paramref name="act"/>).</summary>
internal sealed class @this(Schema schema, statement.column.list.@this column, touch.table.@this touch, IReadOnlyList<allow.act.@this> act)
{
    // 0 for a row the statement writes itself, and more for one written further in, by a trigger or a foreign key
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_preupdate_depth(IntPtr database);

    /// <summary>The table as the database has it.</summary>
    internal Schema Schema { get; } = schema;

    /// <summary>The columns its rows are read by.</summary>
    internal statement.column.list.@this Column { get; } = column;

    /// <summary>What the statement does to it.</summary>
    internal touch.table.@this Touch { get; } = touch;

    /// <summary>Whether its new rows are kept for an event.</summary>
    internal bool IsInserted { get; private set; }

    /// <summary>Whether its changed rows are.</summary>
    internal bool IsUpdated { get; private set; }

    /// <summary>Whether the rows that go from it are.</summary>
    internal bool IsDeleted { get; private set; }

    // whether an event is before a delete from it, and hasn't run: no row may go
    private bool _isDeleteGuarded;

    // whether an event is before an update of it, and a row that goes from it makes room for another: one the statement takes out
    // itself, or one that goes further in. That one is rewritten, which SQLite calls no update
    private bool _isReplaced, _isReplacedInside;

    /// <summary>Whether SQLite is to tell of its rows.</summary>
    internal bool IsTold => IsInserted || IsUpdated || IsDeleted || _isDeleteGuarded || _isReplaced || _isReplacedInside;

    /// <summary>What <paramref name="event"/> has to know of its rows, once what runs before the statement has.</summary>
    internal void Look(global::app.module.db.@event.@this @event)
    {
        IsInserted = @event.IsAfter(Schema.Name, "insert");
        IsUpdated = @event.IsAfter(Schema.Name, "update");
        IsDeleted = @event.IsAfter(Schema.Name, "delete");
        _isDeleteGuarded = @event.IsBefore(Schema.Name, "delete") && !@event.IsRun(Schema.Name, "delete");
        _isReplaced = _isReplacedInside = false;
        // only a statement that writes rows in it puts one in the place of another
        if ((Touch.Insert ?? Touch.Update) == null || !@event.IsBefore(Schema.Name, "update")) return;
        // the statement itself takes a row out only to make room, unless it is a delete
        _isReplaced = act.First(each => !each.IsReading).Code != raw.SQLITE_DELETE;
        // further in it goes by a foreign key, which puts nothing in its place, or by a trigger of the file: SQLite doesn't say
        // what in it, so one that writes rows in the table too is taken to replace
        _isReplacedInside = act.Any(each => each.Trigger != null && each.Code is raw.SQLITE_INSERT or raw.SQLITE_UPDATE && each.Is(Schema));
    }

    /// <summary>Why the row SQLite is telling of, in <paramref name="database"/>, may not go from it: an event is before what that
    /// does, and the row would go past it. Null when it may.</summary>
    internal Error? Guard(IntPtr database)
    {
        if (_isDeleteGuarded) return Error("a delete from it", "DeleteGuarded");
        if (!_isReplaced && !_isReplacedInside) return null;
        return (sqlite3_preupdate_depth(database) == 0 ? _isReplaced : _isReplacedInside) ? Error("an update of it", "UpdateGuarded") : null;

        Error Error(string moment, string key) => new($"The SQL takes a row out of {Schema.Name} to put another in its place, and an event is before {moment}, "
            + "which SQL like this goes past. Write insert or update: insert into ... on conflict(id) do update set ...", key, 409);
    }
}
