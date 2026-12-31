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

    /// <summary>Whether no row may go from it: an event before that is bound, and hasn't run.</summary>
    internal bool IsGuarded { get; private set; }

    /// <summary>Whether SQLite is to tell of its rows.</summary>
    internal bool IsTold => IsInserted || IsUpdated || IsDeleted || IsGuarded;

    /// <summary>What <paramref name="event"/> has to know of its rows, once what runs before the statement has.</summary>
    internal void Look(global::app.module.db.@event.@this @event)
    {
        IsInserted = @event.IsAfter(Schema.Name, "insert");
        IsUpdated = @event.IsAfter(Schema.Name, "update");
        IsDeleted = @event.IsAfter(Schema.Name, "delete");
        IsGuarded = @event.IsBefore(Schema.Name, "delete");
    }
}
