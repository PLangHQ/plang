namespace app.module.db.code.sqlite;

/// <summary>
/// A database in SQLite, in memory: its own, which no other reaches, and which lives as long as a connection to it.
/// It answers for itself; what asks it never knows which kind of database it is.
/// </summary>
public sealed class @this : IDisposable
{
    /// <summary>The database's connections: the ones nobody is using.</summary>
    public connection.list.@this connection { get; }

    public @this(actor.context.@this context)
        => connection = new connection.list.@this($"file:/db-{Guid.NewGuid():N}?vfs=memdb", context);

    public void Dispose() => connection.Dispose();
}
