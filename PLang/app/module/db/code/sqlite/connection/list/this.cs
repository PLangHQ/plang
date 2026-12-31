namespace app.module.db.code.sqlite.connection.list;

/// <summary>
/// The pool: a database's open connections that nobody is using. One is taken, used, and comes back when it is disposed.
/// It is where a database's connections meet, so it says whose turn it is to write, and how many there may be.
/// </summary>
public sealed class @this : IDisposable
{
    // How many connections a database has at most, whoever has them.
    private const int Most = 16;

    /// <summary>How long, in milliseconds, a statement waits for a database that is busy.</summary>
    internal const int Patience = 5000;

    private readonly Lock _gate = new();
    private readonly Stack<handle.@this> _free = new();
    // every one that is open, whoever has it
    private readonly List<handle.@this> _all = [];
    // how many are open or being opened
    private int _count;
    private readonly medium.@this _medium;
    private readonly global::app.type.list.@this _type;
    private readonly id.@this _id;
    // SQLite lets one write at a time; the others wait here
    private readonly SemaphoreSlim _turn = new(1, 1);
    // whether its one connection is another pool's, which closes it
    private readonly bool _isLent;
    private bool _disposed;

    /// <summary>The pool of the database in <paramref name="medium"/>, whose rows are of the app's
    /// <paramref name="type"/>s, and whose new rows get their ids from <paramref name="id"/>.</summary>
    internal @this(medium.@this medium, global::app.type.list.@this type, id.@this id)
    {
        _medium = medium;
        _type = type;
        _id = id;
    }

    /// <summary>A pool of the one connection <paramref name="handle"/>, which a holder of <paramref name="pool"/>'s lends to
    /// whoever takes one here, until <see cref="Back"/>.</summary>
    internal @this(@this pool, handle.@this handle) : this(pool._medium, pool._type, pool._id)
    {
        _isLent = true;
        _count = Most;
        _all.Add(handle);
        _free.Push(handle);
    }

    /// <summary>Told when a connection comes back and nobody has one any more.</summary>
    internal Action? Freed { get; set; }

    /// <summary>Whether nobody has a connection.</summary>
    internal bool IsFree
    {
        get { lock (_gate) return _free.Count == _count; }
    }

    /// <summary>Whether somebody found that the database's file was deleted, or has another in its place. Then nobody gets a
    /// connection any more; who has one ends on it.</summary>
    internal bool IsMoved => _isMoved;
    private volatile bool _isMoved;

    /// <summary>Why nothing is saved through the connections: the file they have open isn't the one at its name any more, so what
    /// is written there is lost. Null when it is. One that is lent was asked about by who lent it.</summary>
    internal fault.@this? Lost
    {
        get
        {
            if (_isLent || !_medium.IsMoved) return null;
            _isMoved = true;
            return new(_medium.Moved);
        }
    }

    /// <summary>The end of the pool of a file that isn't at its name any more: once whoever has a connection is done with it,
    /// waited for as for any, all are closed, and nothing of theirs is left beside the file that is there now.</summary>
    internal async ValueTask End(CancellationToken stop)
    {
        var began = Environment.TickCount64;
        for (var turn = 0; !Close(); turn++)
            if (!await Waited(null, began, turn, stop))
                throw new global::app.error.AppException(new Error(
                    $"The file of the database was deleted, or another put in its place, and a step is still on the old one after {Patience / 1000} seconds.", "DatabaseBusy", 503));
    }

    /// <summary>Waits until nobody has a connection and <paramref name="isLeft"/> says that nobody will take one, as long as for
    /// any. False when that took too long.</summary>
    internal async ValueTask<bool> Rest(Func<bool> isLeft, CancellationToken stop)
    {
        var began = Environment.TickCount64;
        // asked in this order: who is still there may take one
        for (var turn = 0; !(isLeft() && IsFree); turn++)
            if (!await Waited(null, began, turn, stop)) return false;
        return true;
    }

    // Closes all when nobody has one; else they stay, and the answer is false.
    private bool Close()
    {
        lock (_gate)
        {
            if (!_disposed && _free.Count != _count) return false;
            Dispose();
            return true;
        }
    }

    // Closes `handle`. SQLite leaves the journal of a file that isn't at its name any more, and would read it into the one that is
    // there now, so nothing is left in it.
    private void Close(handle.@this handle)
    {
        if (_medium.IsMoved) handle.Checkpoint();
        handle.Close();
        _all.Remove(handle);
        _count--;
        Release();
    }

    // Lets go of what the connections are to, once the pool is gone and the last of them is closed.
    private void Release()
    {
        if (_disposed && !_isLent && _count == 0) _medium.Close();
    }

    /// <summary>The end of a pool that lends: it lends no more, once whoever has the connection is done with it, waited for as
    /// for any. False when that took too long: somebody has it still.</summary>
    internal async ValueTask<bool> Back(actor.context.@this context)
    {
        var isBack = true;
        try { await Take(context); }
        catch (Exception waited) when (waited is global::app.error.AppException or OperationCanceledException) { isBack = false; }
        lock (_gate)
        {
            _disposed = true;
            _free.Clear();
            _all.Clear();
        }
        return isBack;
    }

    /// <summary>A connection that is the caller's until it disposes it: a free one, else one opened now for
    /// <paramref name="context"/>, else the first to come back, waited for a while and until its run stops. A database that
    /// can't be opened is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
    public async ValueTask<connection.@this> Take(actor.context.@this context)
    {
        var stop = context.CancellationToken;
        var began = Environment.TickCount64;
        for (var turn = 0; ; turn++)
        {
            lock (_gate)
            {
                if (_disposed && _isLent)
                    throw new global::app.error.AppException(new Error("The setup this step ran beside has ended: it came too late to be part of it.", "DatabaseBusy", 503));
                if (_isMoved) throw new global::app.error.AppException(_medium.Moved);
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_free.TryPop(out var free)) return new(this, free);
                if (_count < Most)
                {
                    _count++;
                    break;
                }
            }
            if (!await Waited(null, began, turn, stop))
                throw new global::app.error.AppException(new Error(
                    $"The database is busy: {(_isLent ? "a step of its setup is" : $"{Most} statements are")} running on it, and none ended in {Patience / 1000} seconds.", "DatabaseBusy", 503));
        }

        handle.@this handle;
        try { handle = new(await _medium.Open(context), _medium.IsJournaled, _type, _id); }
        catch
        {
            if (_medium.IsMoved) _isMoved = true;
            lock (_gate)
            {
                _count--;
                Release();
            }
            throw;
        }
        lock (_gate) _all.Add(handle);
        return new(this, handle);
    }

    // The connection back, for the next one who takes it. A pool that is gone keeps none, and nor does any keep one that may
    // not be used again, so it closes.
    internal void Add(handle.@this handle)
    {
        bool isFree;
        lock (_gate)
        {
            // one that is lent is looked at by the pool it is of, when it is back there
            if (_isLent || !_disposed && handle.IsWhole) _free.Push(handle);
            else Close(handle);
            isFree = _free.Count == _count;
        }
        if (isFree) Freed?.Invoke();
    }

    /// <summary>The statement <paramref name="sql"/> is under <paramref name="allow"/>, on <paramref name="handle"/>, which
    /// <paramref name="holder"/> has, for <paramref name="hook"/> when a step an event may be for has one. SQLite reads what
    /// tables there are to prepare one, so it may have to wait too.</summary>
    internal async ValueTask<(fault.@this? Fault, statement.@this? Statement)> Prepare(connection.@this holder, handle.@this handle,
        string sql, allow.@this allow, hook.@this? hook, CancellationToken stop)
    {
        var began = Environment.TickCount64;
        for (var turn = 0; ; turn++)
        {
            var statement = handle.Take(holder, sql, allow, hook, out var fault);
            if (fault is not { IsBusy: true } || !await Waited(handle, began, turn, stop)) return (fault, statement);
        }
    }

    /// <summary>Starts <paramref name="statement"/> on <paramref name="handle"/>, which <paramref name="holder"/> has, when
    /// it is its turn: one that may write waits for the one that does, and any waits a while for a database that is busy.
    /// Who waits holds no thread, and stops waiting when <paramref name="context"/>'s run stops. <paramref name="hook"/>, when there
    /// is one, is told of the rows it writes.</summary>
    internal async ValueTask<(fault.@this? Fault, statement.answer.@this? Answer)> Start(connection.@this holder, handle.@this handle,
        statement.@this statement, hook.@this? hook, actor.context.@this context)
    {
        var stop = context.CancellationToken;
        // in a transaction it is its turn already
        var isTurning = !statement.IsReading && !holder.IsWriting;
        var isFull = isTurning && await IsFull(context);
        if (isTurning) await Turn(stop);
        try
        {
            if (isTurning && Lost is { } lost) return (lost, null);
            var began = Environment.TickCount64;
            for (var turn = 0; ; turn++)
            {
                var fault = handle.Start(holder, statement, isFull, hook, context, out var answer);
                if (fault is not { IsBusy: true } || !await Waited(handle, began, turn, stop)) return (fault, answer);
            }
        }
        finally { if (isTurning) Turned(); }
    }

    /// <summary>Begins a transaction on <paramref name="handle"/>, which <paramref name="holder"/> has, and whose turn it is.
    /// What stopped it, or null.</summary>
    internal async ValueTask<fault.@this?> Begin(connection.@this holder, handle.@this handle, actor.context.@this context)
    {
        var isFull = await IsFull(context);
        if (Lost is { } lost) return lost;
        var began = Environment.TickCount64;
        for (var turn = 0; ; turn++)
        {
            var fault = handle.Begin(holder, isFull);
            if (fault is not { IsBusy: true } || !await Waited(handle, began, turn, context.CancellationToken)) return fault;
        }
    }

    // Whether a save waits for the disk, as `%!db.setting.synchronous%` says it now.
    private async ValueTask<bool> IsFull(actor.context.@this context)
        => (await context.Setting.Get<global::app.module.db.setting.@this>()).Synchronous.Value == global::app.module.db.setting.Synchronous.full;

    /// <summary>Waits for the turn to write, which <see cref="Turned"/> gives to the next, for as long as anything is waited
    /// for here. One that doesn't come is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
    internal async ValueTask Turn(CancellationToken stop)
    {
        if (!await _turn.WaitAsync(Patience, stop))
            throw new global::app.error.AppException(new Error(
                $"The database is busy: another step is writing to it, and wasn't done in {Patience / 1000} seconds.", "DatabaseBusy", 503));
    }

    /// <summary>The turn to write is the next one's.</summary>
    internal void Turned() => _turn.Release();

    // Waits a little longer each `turn`, until `handle` may try again, or, when it is null, until there may be a connection
    // to take; false when it has waited long enough since it `began`.
    private async ValueTask<bool> Waited(handle.@this? handle, long began, int turn, CancellationToken stop)
    {
        if (Environment.TickCount64 - began > Patience) return false;
        if (!Read(handle, began + Patience, stop)) await Task.Delay(Math.Min(1 << Math.Min(turn, 6), 50), stop);
        return true;
    }

    // Reads others' open answers to their end, for `handle`, when they are in its way: where a reader has no view of its
    // own, one that is half read keeps whoever writes waiting. With no handle it is a connection that is waited for, and
    // the first that comes back is enough. False when there was none.
    private bool Read(handle.@this? handle, long until, CancellationToken stop)
    {
        if (handle != null && _medium.IsJournaled) return false;
        handle.@this[] others;
        lock (_gate) others = [.. _all.Where(other => other != handle)];
        var isRead = false;
        foreach (var other in others)
        {
            if (!other.Read(until, stop)) continue;
            isRead = true;
            other.Holder?.Return();
            if (handle == null) break;
        }
        return isRead;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            while (_free.TryPop(out var free)) Close(free);
            Release();
        }
    }
}
