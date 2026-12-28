using Place = global::app.type.item.path.file.place.@this;

namespace app.type.item.path.file.filesystem.@lock.list;

/// <summary>
/// The files being written, each with its lock: one is written by one step at a time. A root app's, which the apps under it
/// share, so a file two of them write is one. Two files never wait for each other.
/// </summary>
internal sealed class @this
{
    // by where the file is; only those that are held or waited for
    private readonly Dictionary<string, @lock.@this> _locks
        = new(StringComparer.FromComparison(global::app.type.item.path.@this.RootComparison));

    /// <summary>The lock of the file at <paramref name="p"/>, where the gate said it is, once whoever writes it is done; the
    /// writer disposes it. Hold one only while the bytes land, and never two.</summary>
    public async Task<IDisposable> Wait(Place p, CancellationToken ct)
    {
        @lock.@this file;
        lock (_locks)
        {
            if (!_locks.TryGetValue(p.Absolute, out file!)) _locks[p.Absolute] = file = new(this, p.Absolute);
            file.Count++;
        }
        try { await file.Wait(ct); }
        catch
        {
            Remove(file);
            throw;
        }
        return file;
    }

    /// <summary>One less holds <paramref name="file"/> or waits for it; the last takes it off the list.</summary>
    public void Remove(@lock.@this file)
    {
        lock (_locks)
            if (--file.Count == 0) _locks.Remove(file.At);
    }
}
