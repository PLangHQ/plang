namespace app.module.db.code.sqlite.hook.table;

using Schema = global::app.module.db.schema.table.@this;

/// <summary>A table that a step's statement touches and an event is on: <paramref name="schema"/>, with the columns its rows are
/// read by, and what the statement does to it.</summary>
internal sealed class @this(Schema schema, statement.column.list.@this column, touch.table.@this touch)
{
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

    // whether an event is before a delete from it, and hasn't run
    private bool _isDeleteGuarded;

    // whether an event is before an update of it, and the statement writes rows, which may take the place of others
    private bool _isUpdateGuarded;

    /// <summary>The moment an event is before, that a row which goes from it now would go past; null when it may go. One that
    /// <paramref name="isReplaced"/> by another is that row rewritten, which SQLite calls no update.</summary>
    internal string? Guard(bool isReplaced) => _isDeleteGuarded ? "delete" : _isUpdateGuarded && isReplaced ? "update" : null;

    /// <summary>Whether SQLite is to tell of its rows.</summary>
    internal bool IsTold => IsInserted || IsUpdated || IsDeleted || _isDeleteGuarded || _isUpdateGuarded;

    /// <summary>What <paramref name="event"/> has to know of its rows, once what runs before the statement has.</summary>
    internal void Look(global::app.module.db.@event.@this @event)
    {
        IsInserted = @event.IsAfter(Schema.Name, "insert");
        IsUpdated = @event.IsAfter(Schema.Name, "update");
        IsDeleted = @event.IsAfter(Schema.Name, "delete");
        _isDeleteGuarded = @event.IsBefore(Schema.Name, "delete") && !@event.IsRun(Schema.Name, "delete");
        _isUpdateGuarded = (Touch.Insert ?? Touch.Update) != null && @event.IsBefore(Schema.Name, "update");
    }
}
