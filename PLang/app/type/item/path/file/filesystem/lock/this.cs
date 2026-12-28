namespace app.type.item.path.file.filesystem.@lock;

/// <summary>
/// The lock of one file that is being written or read whole: held by the one who does, given back when it is disposed.
/// Others wait for it, and it is off its list once nobody does.
/// </summary>
internal sealed class @this(list.@this locks, string at) : IDisposable
{
    private readonly SemaphoreSlim _free = new(1, 1);

    /// <summary>Where the file is.</summary>
    public string At => at;

    /// <summary>How many hold it or wait for it: the list's to count, inside its own lock.</summary>
    public int Count { get; set; }

    /// <summary>Waits until it is free, or until <paramref name="ct"/> ends the wait; one that is free is had whatever the
    /// token says.</summary>
    public Task Wait(CancellationToken ct) => _free.Wait(0) ? Task.CompletedTask : _free.WaitAsync(ct);

    public void Dispose()
    {
        _free.Release();
        locks.Remove(this);
    }
}
