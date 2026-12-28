using Place = global::app.type.item.path.file.place.@this;

namespace app.type.item.path.file.filesystem.@lock.list;

/// <summary>
/// The files being written or read whole, each with its lock: one is written by one step at a time, and never read whole
/// while it is. What is read as it streams (a copy's source, a pack, a file sent) waits for none, since a stream can stay
/// open for long. A root app's, which the apps under it share, so a file two of them write is one. Two files never wait
/// for each other.
/// </summary>
internal sealed class @this
{
    // by where the file is; only those that are held or waited for
    private readonly Dictionary<string, @lock.@this> _locks
        = new(StringComparer.FromComparison(global::app.type.item.path.@this.RootComparison));

    /// <summary>The lock of the file at <paramref name="p"/>, where the gate said it is, once whoever has it is done; the
    /// one who gets it disposes it. Hold one only while the bytes land or are read, and never two.</summary>
    public async Task<IDisposable> Wait(Place p, CancellationToken ct)
    {
        @lock.@this? @lock;
        lock (_locks)
        {
            if (!_locks.TryGetValue(p.Absolute, out @lock)) _locks[p.Absolute] = @lock = new(this, p.Absolute);
            @lock.Count++;
        }
        try { await @lock.Wait(ct); }
        catch
        {
            Remove(@lock);
            throw;
        }
        return @lock;
    }

    /// <summary>One less holds <paramref name="lock"/> or waits for it; the last takes it off the list.</summary>
    public void Remove(@lock.@this @lock)
    {
        lock (_locks)
            if (--@lock.Count == 0) _locks.Remove(@lock.At);
    }
}
