namespace app.module.webserver.type.connection;

/// <summary>The connections a web server has open, to all its ports together, and how many it may have
/// (<c>%!webserver.setting.connection.concurrent%</c>).</summary>
public sealed class @this
{
    private readonly int _concurrent;
    private int _open;

    /// <summary>None yet, of at most <paramref name="concurrent"/>.</summary>
    internal @this(global::app.type.item.number.@this concurrent) => _concurrent = concurrent.ToInt32();

    /// <summary>One more is open; false when there are as many as there may be: it is closed with nothing said.</summary>
    public bool Open()
    {
        if (System.Threading.Interlocked.Increment(ref _open) <= _concurrent) return true;
        Close();
        return false;
    }

    /// <summary>One that was open isn't any more.</summary>
    public void Close() => System.Threading.Interlocked.Decrement(ref _open);
}
