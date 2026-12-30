namespace app.module.webserver.type.answer;

/// <summary>
/// What goes back to whoever made a request: its status, its headers, what is written, in that order, each sent as it is
/// given. The first write starts it, with a 200 and the format it is written in, which holds to its end; one nothing is
/// written to is its status alone. The code provider sends it.
/// </summary>
public abstract class @this
{
    // one write leaves at a time, and none once it has ended
    private readonly System.Threading.SemaphoreSlim _leaving = new(1, 1);
    private global::app.type.kind.@this? _kind;
    private bool _ended;

    /// <summary>Writes to it: <paramref name="encode"/> writes the bytes in the format handed to it,
    /// <paramref name="kind"/> when this is the first write, else the first one's. Bytes that can't be made start
    /// nothing.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Write(global::app.type.kind.@this kind,
        System.Func<global::app.type.kind.@this, System.IO.MemoryStream, System.Threading.Tasks.Task<global::app.data.@this>> encode,
        global::app.actor.context.@this context, System.Threading.CancellationToken ct)
    {
        await _leaving.WaitAsync(ct);
        try
        {
            if (_ended)
                return context.Error(new global::app.error.@this("the answer has ended: nothing more can be written to it", "AnswerEnded", 409));
            using var bytes = new System.IO.MemoryStream();
            var written = await encode(_kind ?? kind, bytes);
            if (!written.Success) return written;
            if (_kind == null)
            {
                _kind = kind;
                await Open(200, $"{kind.Mime[0]}; charset=utf-8", allow: null);
            }
            await Send(bytes.GetBuffer().AsMemory(0, (int)bytes.Length), ct);
            return written;
        }
        finally { _leaving.Release(); }
    }

    /// <summary>Ends it: with <paramref name="status"/> when nothing was written, <paramref name="allow"/> the methods the
    /// address takes; one already written to ends where it is. Once ended it stays so.</summary>
    internal async System.Threading.Tasks.Task End(int status, string? allow = null)
    {
        await _leaving.WaitAsync();
        try
        {
            if (_ended) return;
            _ended = true;
            if (_kind == null) await Open(status, null, allow);
            await Close();
        }
        finally { _leaving.Release(); }
    }

    /// <summary>Sends the status, what the content is (null for none) and, for a method the address doesn't take, those it
    /// does.</summary>
    protected abstract System.Threading.Tasks.Task Open(int status, string? content, string? allow);

    /// <summary>Sends <paramref name="bytes"/>, on their way when it returns.</summary>
    protected abstract System.Threading.Tasks.Task Send(System.ReadOnlyMemory<byte> bytes, System.Threading.CancellationToken ct);

    /// <summary>Nothing more comes.</summary>
    protected abstract System.Threading.Tasks.Task Close();
}
