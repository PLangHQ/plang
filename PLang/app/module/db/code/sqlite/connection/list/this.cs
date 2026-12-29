namespace app.module.db.code.sqlite.connection.list;

/// <summary>
/// The pool: a database's open connections that nobody is using. One is taken, used, and comes back when it is disposed.
/// </summary>
public sealed class @this : IDisposable
{
    private readonly object _gate = new();
    private readonly Stack<connection.@this> _free = new();
    private readonly string _database;
    private readonly actor.context.@this _context;
    private bool _disposed;

    /// <summary>The pool of the database SQLite opens as <paramref name="database"/>.</summary>
    internal @this(string database, actor.context.@this context)
    {
        _database = database;
        _context = context;
    }

    /// <summary>A connection that is the caller's until it disposes it: a free one, else one opened now.</summary>
    public connection.@this Take()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_free.TryPop(out var free)) return free;
        }
        return new connection.@this(_database, this, _context);
    }

    // The connection back, for the next one who takes it. A pool that is gone keeps none, so it closes.
    internal void Add(connection.@this connection)
    {
        lock (_gate)
        {
            if (!_disposed)
            {
                if (!_free.Contains(connection)) _free.Push(connection);
                return;
            }
        }
        connection.Close();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            while (_free.TryPop(out var free)) free.Close();
        }
    }
}
