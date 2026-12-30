namespace app.module.db.code.sqlite.connection.list;

/// <summary>
/// The pool: a database's open connections that nobody is using. One is taken, used, and comes back when it is disposed.
/// It is where a database's connections meet, so it says whose turn it is to write.
/// </summary>
public sealed class @this : IDisposable
{
    // How long, in milliseconds, a statement waits for a database that is busy.
    private const int Patience = 5000;

    private readonly Lock _gate = new();
    private readonly Stack<handle.@this> _free = new();
    // every one that is open, whoever has it
    private readonly List<handle.@this> _all = [];
    private readonly medium.@this _medium;
    private readonly actor.context.@this _context;
    // SQLite lets one write at a time; the others wait here
    private readonly SemaphoreSlim _turn = new(1, 1);
    private bool _disposed;

    /// <summary>The pool of the database in <paramref name="medium"/>.</summary>
    internal @this(medium.@this medium, actor.context.@this context)
    {
        _medium = medium;
        _context = context;
    }

    /// <summary>A connection that is the caller's until it disposes it: a free one, else one opened now. A database that
    /// can't be opened is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
    public async ValueTask<connection.@this> Take()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_free.TryPop(out var free)) return new(this, free);
        }
        var handle = new handle.@this(await _medium.Open(), _medium.IsJournaled, _context.App.type.list);
        lock (_gate) _all.Add(handle);
        return new(this, handle);
    }

    // The connection back, for the next one who takes it. A pool that is gone keeps none, so it closes.
    internal void Add(handle.@this handle)
    {
        lock (_gate)
        {
            if (!_disposed)
            {
                _free.Push(handle);
                return;
            }
            _all.Remove(handle);
        }
        handle.Close();
    }

    /// <summary>The statement <paramref name="sql"/> is under <paramref name="allow"/>, on <paramref name="handle"/>, which
    /// <paramref name="holder"/> has. SQLite reads what tables there are to prepare one, so it may have to wait too.</summary>
    internal async ValueTask<(fault.@this? Fault, statement.@this? Statement)> Prepare(connection.@this holder, handle.@this handle,
        string sql, allow.@this allow, CancellationToken stop)
    {
        var began = Environment.TickCount64;
        for (var turn = 0; ; turn++)
        {
            var statement = handle.Take(holder, sql, allow, out var fault);
            if (fault is not { IsBusy: true } || !await Waited(handle, began, turn, stop)) return (fault, statement);
        }
    }

    /// <summary>Starts <paramref name="statement"/> on <paramref name="handle"/>, which <paramref name="holder"/> has, when
    /// it is its turn: one that may write waits for the one that does, and any waits a while for a database that is busy.
    /// Who waits holds no thread, and stops waiting when <paramref name="context"/>'s run stops.</summary>
    internal async ValueTask<(fault.@this? Fault, statement.answer.@this? Answer)> Start(connection.@this holder, handle.@this handle,
        statement.@this statement, actor.context.@this context)
    {
        var stop = context.CancellationToken;
        if (!statement.IsReading) await _turn.WaitAsync(stop);
        try
        {
            var began = Environment.TickCount64;
            for (var turn = 0; ; turn++)
            {
                var fault = handle.Start(holder, statement, context, out var answer);
                if (fault is not { IsBusy: true } || !await Waited(handle, began, turn, stop)) return (fault, answer);
            }
        }
        finally { if (!statement.IsReading) _turn.Release(); }
    }

    // Waits for a database that is busy, a little longer each `turn`, until `handle` may try again; false when it has
    // waited long enough since it `began`.
    private async ValueTask<bool> Waited(handle.@this handle, long began, int turn, CancellationToken stop)
    {
        if (Environment.TickCount64 - began > Patience) return false;
        if (!Read(handle)) await Task.Delay(Math.Min(1 << Math.Min(turn, 6), 50), stop);
        return true;
    }

    // Where a reader has no view of its own, an answer that is half read keeps whoever writes waiting: the others' are
    // read to their end. False when there was none.
    private bool Read(handle.@this handle)
    {
        if (_medium.IsJournaled) return false;
        handle.@this[] others;
        lock (_gate) others = [.. _all.Where(other => other != handle)];
        var isRead = false;
        foreach (var other in others) isRead |= other.Read();
        return isRead;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            while (_free.TryPop(out var free))
            {
                _all.Remove(free);
                free.Close();
            }
        }
    }
}
