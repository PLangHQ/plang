using SQLitePCL;

namespace app.module.db.code.sqlite.connection.fault;

/// <summary>
/// What stopped a statement: plang's own error, and SQLite's words for it, which may hold a row's values and so are for
/// debug alone.
/// </summary>
internal sealed class @this
{
    internal Error Error { get; }

    /// <summary>What SQLite said; null when it wasn't SQLite that stopped.</summary>
    internal string? Message { get; }

    /// <summary>Somebody else is writing: nothing was done, and the same may go through in a moment.</summary>
    internal bool IsBusy { get; }

    internal @this(Error error, string? message = null)
    {
        Error = error;
        Message = message;
    }

    /// <summary>What SQLite's <paramref name="code"/> means.</summary>
    internal @this(int code, string? message) : this(code switch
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
            // the time a step may take is over, or its run was cancelled
            raw.SQLITE_INTERRUPT => global::app.error.GoalError.Cancelled(),
            _ => new Error($"The database stopped, with its code {code}.", "DatabaseFailed", 500),
        },
    }, message) => IsBusy = (code & 0xff) is raw.SQLITE_BUSY or raw.SQLITE_LOCKED;
}
