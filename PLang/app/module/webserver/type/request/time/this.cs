namespace app.module.webserver.type.request.time;

/// <summary>
/// The time a request may take. It runs from when it is made, and what has its <see cref="Token"/> is cut when it is up, or
/// when the life it is part of ends. It can stand still (<see cref="Stand"/>), and goes on with what was left of it.
/// </summary>
internal sealed class @this : System.IDisposable
{
    private readonly System.TimeSpan _length;
    private readonly System.Diagnostics.Stopwatch _clock = new();

    /// <summary>The time <paramref name="length"/>, in the life <paramref name="life"/>.</summary>
    internal @this(System.TimeSpan length, System.Threading.CancellationToken life)
    {
        _length = length;
        Source = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(life);
        Run();
    }

    /// <summary>What cuts, as a context holds it.</summary>
    internal System.Threading.CancellationTokenSource Source { get; }

    /// <summary>Cancelled when it is up.</summary>
    internal System.Threading.CancellationToken Token => Source.Token;

    /// <summary>Stands still until what it answers is disposed.</summary>
    internal System.IDisposable Stand()
    {
        _clock.Stop();
        After(System.Threading.Timeout.InfiniteTimeSpan);
        return new Still(this);
    }

    private void Run()
    {
        _clock.Start();
        var left = _length - _clock.Elapsed;
        After(left > System.TimeSpan.Zero ? left : System.TimeSpan.Zero);
    }

    // one that is up already stays so, and may be gone by then
    private void After(System.TimeSpan left)
    {
        if (!Source.IsCancellationRequested) Source.CancelAfter(left);
    }

    public void Dispose() => Source.Dispose();

    private sealed class Still(@this time) : System.IDisposable
    {
        public void Dispose() => time.Run();
    }
}
