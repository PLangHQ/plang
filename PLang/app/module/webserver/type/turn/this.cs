namespace app.module.webserver.type.turn;

/// <summary>
/// A request's turn to run a goal, one of the few a web server gives at once (<see cref="list.@this"/>). A request takes it
/// before its app is made and gives it back when that has gone, however it ends; one that sends a file gives it back while
/// that goes out, and takes it again for what runs after.
/// </summary>
internal sealed class @this(list.@this turns) : System.IDisposable
{
    // 1 while it is held
    private int _held;

    /// <summary>Takes it, or waits for it, as long as <paramref name="wait"/> and until <paramref name="stop"/>; one that is
    /// held stays so. False when it didn't come, or the server gives no more.</summary>
    internal async System.Threading.Tasks.Task<bool> Take(System.TimeSpan wait, System.Threading.CancellationToken stop)
    {
        if (System.Threading.Volatile.Read(ref _held) == 1) return true;
        if (!await turns.Take(wait, stop)) return false;
        System.Threading.Volatile.Write(ref _held, 1);
        return true;
    }

    /// <summary>Gives it back, when it is held: the next that waits goes.</summary>
    internal void Give()
    {
        if (System.Threading.Interlocked.Exchange(ref _held, 0) == 1) turns.Give();
    }

    public void Dispose() => Give();
}
