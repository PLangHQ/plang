namespace app.module.webserver.type.answer;

/// <summary>
/// What goes back to whoever made a request: its status, its headers, what is written, in that order, each sent as it is
/// given. Until the first write its head (the status and the headers) may be said; the first write sends the head, with the
/// format it is written in, which holds to its end. One nothing is written to is its head alone. The code provider sends it.
/// </summary>
public abstract class @this
{
    // one thing leaves at a time, and none once it has ended
    private readonly System.Threading.SemaphoreSlim _leaving = new(1, 1);
    private readonly header.list.@this _header = new([]);
    private int _status = 200;
    private global::app.type.kind.@this? _kind;
    private volatile bool _ended;

    /// <summary>The status it goes with.</summary>
    internal int Status => _status;

    /// <summary>What its head says whatever it answers, an error's too, unless the program said that header itself: to begin
    /// with, what keeps a browser careful. It takes no file for another type than it is sent as, and shows no page inside
    /// another website's.</summary>
    internal header.list.@this Header { get; } = new([new("X-Content-Type-Options", "nosniff"), new("X-Frame-Options", "SAMEORIGIN")]);

    /// <summary>Says its status (null leaves it as it is) and more of its headers: one said again takes the place of the one
    /// before, but for cookies, which stand beside each other. Refused once the first write has sent them, and nothing of a
    /// head that can't be sent whole is kept.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Head(int? status, IReadOnlyList<KeyValuePair<string, string>> header,
        global::app.actor.context.@this context)
    {
        await _leaving.WaitAsync(context.CancellationToken);
        try { return Said(status, header) is { } refused ? context.Error(refused) : context.Ok(); }
        finally { _leaving.Release(); }
    }

    /// <summary>Ends it by sending the visitor to <paramref name="location"/>, with <paramref name="status"/>: its head alone,
    /// with what was said of it before. Refused as <see cref="Head"/> is; nothing can be written to it from here on.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Redirect(int status, string location, global::app.actor.context.@this context)
    {
        await _leaving.WaitAsync(context.CancellationToken);
        try
        {
            if (Said(status, [new("Location", location)]) is { } refused) return context.Error(refused);
            await Ended();
            return context.Ok();
        }
        finally { _leaving.Release(); }
    }

    /// <summary>Whether it has ended.</summary>
    internal bool HasEnded => _ended;

    // Takes more of the head, held by one that says it; why it can't, when it can't.
    private global::app.error.@this? Said(int? status, IReadOnlyList<KeyValuePair<string, string>> header)
    {
        if (_ended || _kind != null)
            return new("the answer's status, headers and cookies went with the first thing written out: say them before it", "AnswerStarted", 409);
        if (status is < 200 or > 599)
            return new($"{status} is no status of an answer: one is from 200 to 599", "StatusRefused", 400);
        foreach (var (name, value) in header)
            if (Refused(name, value) is { } refused) return refused;

        _status = status ?? _status;
        foreach (var (name, value) in header)
        {
            if (!string.Equals(name, "Set-Cookie", System.StringComparison.OrdinalIgnoreCase)) _header.Remove(name);
            _header.Add(name, value);
        }
        return null;
    }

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
            if (Shut is { } shut) return context.Error(shut);
            using var bytes = new System.IO.MemoryStream();
            var written = await encode(_kind ?? kind, bytes);
            if (!written.Success) return written;
            if (_kind == null)
            {
                _kind = kind;
                Add("Content-Type", new content.@this(kind).ToString());
                await Open();
            }
            await Send(bytes.GetBuffer().AsMemory(0, (int)bytes.Length), ct);
            return written;
        }
        finally { _leaving.Release(); }
    }

    /// <summary>Sends <paramref name="file"/>, read from the disk as it leaves: what of it goes, and what the head says of
    /// it, is the file's to say, and it may be the answer's end. One that stops in the middle cuts the answer off, so the
    /// visitor sees it isn't whole.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Send(file.@this file, global::app.actor.context.@this context,
        System.Threading.CancellationToken ct)
    {
        await _leaving.WaitAsync(ct);
        try
        {
            if (Shut is { } shut) return context.Error(shut);
            var (part, refused) = await file.Part(_status, _kind != null, _header);
            if (part == null) return refused!;
            await using var _ = part;
            if (_kind == null)
            {
                (_kind, _status) = (file.Kind ?? context.App.type.list["binary"].kind, part.Status);
                foreach (var (name, value) in part.Header) Add(name, value);
                if (_status is not (304 or 416)) Add("Content-Type", new content.@this(file.Kind).ToString());
                await Open();
            }
            try
            {
                await foreach (var bytes in part.Bytes(ct))
                {
                    if (IsGone) break;
                    await Send(bytes, ct);
                }
            }
            catch
            {
                _ended = true;
                Cut();
                throw;
            }
            // who left was told of more than they were sent: there is no end to send them
            if (part.IsEnd && IsGone) _ended = true;
            else if (part.IsEnd) await Ended();
            return context.Ok();
        }
        finally { _leaving.Release(); }
    }

    // Why nothing can be written to it; null when it can.
    private global::app.error.@this? Shut
        => _ended ? new("the answer has ended: nothing more can be written to it", "AnswerEnded", 409)
            : _status is 204 or 205 or 304 ? new($"an answer with the status {_status} has nothing written in it", "AnswerHasNoBody", 409)
            : null;

    // Sends the head, the one place any is sent.
    private System.Threading.Tasks.Task Open()
    {
        foreach (var (name, value) in Header) Add(name, value);
        return Open(_status, _header);
    }

    // Says a header nobody has said, for what is sent. What an answer varies by is said beside what was said of it.
    private void Add(string name, string value)
    {
        if (name == "Vary" || !_header[name].Any()) _header.Add(name, value);
    }

    /// <summary>Ends it as it was said: where the writing is, or its head alone when nothing was written.</summary>
    internal async System.Threading.Tasks.Task End()
    {
        await _leaving.WaitAsync();
        try { await Ended(); }
        finally { _leaving.Release(); }
    }

    /// <summary>Ends it with an error's <paramref name="status"/> in place of what was said, <paramref name="text"/> what the
    /// visitor is told and <paramref name="allow"/> the methods the address takes; one already written to ends where it
    /// is.</summary>
    internal async System.Threading.Tasks.Task End(int status, string? text = null, string? allow = null)
    {
        await _leaving.WaitAsync();
        try
        {
            if (_ended) return;
            if (_kind == null)
            {
                // a header or a cookie said for the page that failed is not the error's
                _status = status;
                _header.Clear();
                if (allow != null) _header.Add("Allow", allow);
                if (text != null) _header.Add("Content-Type", "text/plain; charset=utf-8");
            }
            await Ended(_kind == null ? text : null);
        }
        finally { _leaving.Release(); }
    }

    /// <summary>Ends it now, its time up: as <see cref="End(int, string?, string?)"/> ends one nothing was written to, and one
    /// already written to is cut off, so the visitor sees it isn't whole. One that has ended stays as it is.</summary>
    internal async System.Threading.Tasks.Task Cut(int status, string text)
    {
        // a write that stands still holds what leaves, the last one too: cutting it off lets it go
        if (!await _leaving.WaitAsync(0))
        {
            if (_kind != null || _ended) Cut();
            await _leaving.WaitAsync();
        }
        try
        {
            if (_ended) return;
            if (_kind != null) { _ended = true; Cut(); return; }
        }
        finally { _leaving.Release(); }
        await End(status, text);
    }

    // The end, held by one that ends it: the head first when nothing was written.
    private async System.Threading.Tasks.Task Ended(string? text = null)
    {
        if (_ended) return;
        _ended = true;
        if (_kind == null) await Open();
        if (text != null) await Send(System.Text.Encoding.UTF8.GetBytes(text), default);
        await Close();
    }

    // Why no header is sent with this name and value, null when it is: a name or a value that ends its own line would be a
    // header of whoever wrote it, and how the answer is sent is the server's to say. The value is never told: it may be a
    // secret's.
    private global::app.error.@this? Refused(string name, string value)
    {
        if (!new name.@this(name).IsAllowed)
            return new("a header's name is letters, digits and dashes, with no space and no line break in it", "HeaderRefused", 400);
        if (value.Any(c => c != '\t' && c is < ' ' or > '~'))
            return new($"the header {name} holds a line break or a character no header can: letters, digits and signs of plain ascii are what one takes", "HeaderRefused", 400);
        if (name.ToLowerInvariant() is "content-length" or "transfer-encoding" or "connection" or "keep-alive" or "upgrade" or "trailer")
            return new($"the header {name} is the web server's own to say", "HeaderRefused", 400);
        return null;
    }

    /// <summary>Sends the head: the status and the headers, in their order.</summary>
    protected abstract System.Threading.Tasks.Task Open(int status, IReadOnlyList<KeyValuePair<string, string>> header);

    /// <summary>Sends <paramref name="bytes"/>, on their way when it returns.</summary>
    protected abstract System.Threading.Tasks.Task Send(System.ReadOnlyMemory<byte> bytes, System.Threading.CancellationToken ct);

    /// <summary>Whether whoever asked has left: what is sent goes nowhere.</summary>
    protected internal abstract bool IsGone { get; }

    /// <summary>Nothing more comes.</summary>
    protected abstract System.Threading.Tasks.Task Close();

    /// <summary>The connection is cut off, what was sent on it not whole.</summary>
    protected abstract void Cut();
}
