using SQLitePCL;

namespace app.module.db.code.sqlite.medium;

/// <summary>What a database lies in, and so how SQLite opens it: memory, or a file.</summary>
internal abstract class @this
{
    /// <summary>Whether a reader keeps the rows as they were while another connection writes (SQLite's journal in WAL).
    /// Where it doesn't, a select that is half read keeps every other writer waiting.</summary>
    internal abstract bool IsJournaled { get; }

    /// <summary>Whether what is in the database is there still when no connection to it is.</summary>
    internal abstract bool IsKept { get; }

    /// <summary>Whether the database is known to be there, with nothing asked.</summary>
    internal abstract bool IsKnown { get; }

    /// <summary>A connection SQLite opens to it now, for <paramref name="context"/>, with nothing set on it yet. What stops the
    /// open is thrown, since a connection is no answer a step gets.</summary>
    internal abstract ValueTask<sqlite3> Open(actor.context.@this context);

    /// <summary>Whether there is a database.</summary>
    internal abstract ValueTask<bool> IsThere(actor.context.@this context);

    /// <summary>Whether what the connections have open isn't what is at the database's name any more. Memory has nowhere else to
    /// be.</summary>
    internal virtual bool IsMoved => false;

    /// <summary>Why nobody gets a connection then.</summary>
    internal Error Moved => new("The file of the database was deleted, or another put in its place, since it was opened.", "DatabaseMissing", 404);

    /// <summary>Every connection to it is closed, and no more are opened.</summary>
    internal virtual void Close() { }

    /// <summary>Makes the database when it isn't there. Nothing else does: opening one that isn't there is an error.</summary>
    internal abstract Task Make(actor.context.@this context);

    /// <summary>Goes on when the step of <paramref name="context"/> may delete the database; what stops that is thrown. Memory is
    /// nobody's to refuse.</summary>
    internal virtual Task May(actor.context.@this context) => Task.CompletedTask;

    /// <summary>Deletes the database, once every connection to it is closed. What is in memory is gone by then.</summary>
    internal virtual Task Remove(actor.context.@this context) => Task.CompletedTask;

    // SQLite's connection to what it knows as `name`; what it can't open is thrown.
    private protected sqlite3 Open(string name, int flags)
    {
        Batteries_V2.Init();
        var code = raw.sqlite3_open_v2(name, out var handle, flags, null);
        if (code == raw.SQLITE_OK) return handle;
        raw.sqlite3_close_v2(handle);
        throw new global::app.error.AppException(Failed(code));
    }

    /// <summary>Why SQLite, with its <paramref name="code"/>, didn't open it.</summary>
    private protected virtual Error Failed(int code) => new connection.fault.@this(code, null).Error;
}
