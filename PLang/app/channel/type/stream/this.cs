using app.error;

namespace app.channel.type.stream;

/// <summary>
/// Concrete Stream-backed channel. Wraps a <see cref="System.IO.Stream"/> for I/O.
/// Extends <see cref="Session.@this"/> — Ask blocks reading from the stream until input arrives.
///
/// Arbitrary handed-in streams (HTTP response bodies, a program's pipes, memory streams in tests) use this concrete;
/// the console's standard streams are its <see cref="console.@this"/>.
/// </summary>
public class @this : global::app.channel.type.session.@this
{
    private readonly bool _ownsStream;

    // the one message leaving the stream at a time
    private readonly System.Threading.SemaphoreSlim _writing = new(1, 1);

    /// <summary>The underlying stream this channel reads/writes — a handle, never written with the channel.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public global::System.IO.Stream Stream { get; }

    /// <summary>A channel born of <paramref name="channels"/> over <paramref name="stream"/>, closed with it when it
    /// owns it.</summary>
    public @this(global::app.channel.list.@this channels, string name, global::System.IO.Stream stream,
        ChannelDirection direction = ChannelDirection.Bidirectional,
        bool ownsStream = true) : base(channels)
    {
        Name = name;
        Stream = stream;
        Direction = direction;
        _ownsStream = ownsStream;
    }

    /// <summary>In-memory bidirectional channel (testing / capture), born of <paramref name="channels"/>.</summary>
    public static @this Memory(global::app.channel.list.@this channels, string name, ChannelDirection direction = ChannelDirection.Bidirectional)
        => new(channels, name, new MemoryStream(), direction, ownsStream: true);

    /// <summary>Each text message ends with <see cref="End"/> — console and pipe ergonomics (NDJSON) — and a read takes
    /// one message. A stream that carries one value (a file, a request body) is not framed.</summary>
    [global::app.Debug] public bool Framed { get; init; }

    /// <summary>What ends each message on a framed channel: a line's LF unless set, on every OS (a line protocol — the
    /// console, a pipe, NDJSON — ends a line at its LF; a CR before it is read as part of the end). DevTools' pipe ends
    /// each with NUL — its reader sets that when it takes the channel.</summary>
    [global::app.Debug] public string End { get; set; } = "\n";

    /// <summary>What is left unended when the stream ends is a message too — a program's last line, written with no
    /// newline (<c>printf out</c>). Unset, it was never a message and is dropped (a pipe's half-written message).</summary>
    [global::app.Debug] public bool KeepsLast { get; init; }

    /// <summary>What a step writes here it sends out of the program (a request's body, a program's input): a secret it
    /// names goes whole, where a channel that shows writes ****.</summary>
    internal bool Sends { private get; init; }

    /// <summary>Whether what was sent here holds a secret the step named: whoever sends it on asks where it may go.</summary>
    internal bool HoldsSecret { get; private set; }

    public override bool CanRead => IsOpen && Direction.Value != ChannelDirection.Output && Stream.CanRead;
    public override bool CanWrite => IsOpen && Direction.Value != ChannelDirection.Input && Stream.CanWrite;

    public override async Task<global::app.data.@this> Write(global::app.data.@this data, CancellationToken ct = default)
    {
        if (!CanWrite)
            return data.Context.Error(new ServiceError(
                $"Channel '{Name}' does not support writing", "ChannelReadOnly", 400));

        try
        {
            // The channel's Mime is a format, and the format writes the data (a text value on a text channel
            // is its characters, in the channel's encoding).
            var context = Context ?? data.Context;
            var format = await Format(context);
            var view = format.View;
            if (Sends)
            {
                try { (data, view) = await view.Sent.Judge(data, context); }
                catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
                HoldsSecret |= view.HoldsSecret;
            }
            // What leaves through the stream is what the value stands for: it is read now, as the writer, at the
            // last moment — the format then decides how it looks.
            var opened = await data.Peek().Open(context);
            if (opened != null) return context.Error(opened);
            // One message leaves whole, in order: its bytes and its frame, never interleaved with another writer's
            // (tasks writing side by side). Only the leaving is held — the value was opened above.
            await _writing.WaitAsync(ct);
            try
            {
                // a format makes a value whole before any of it goes: one that stops it (a secret the step didn't name)
                // has sent nothing
                var result = await format.Encode(Stream, data, context, view, ResolveEncoding(), ct);
                // A framed channel ends each message its format writes in lines with its end — text, and plang's own
                // (one whole Data per line, for the program reading it). Bytes are not framed.
                if (result.Success && Framed && format.IsText)
                {
                    await Stream.WriteAsync(ResolveEncoding().GetBytes(End), ct);
                    await Stream.FlushAsync(ct);
                }
                return result;
            }
            finally { _writing.Release(); }
        }
        // Only the transport fails here as a write error; a program's own error raised while the value renders
        // (a %var% not set) keeps its key and travels to the action.
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or NotSupportedException)
        {
            return data.Context.Error(new ServiceError(
                $"Failed to write to channel '{Name}': {ex.Message}", "WriteError") { Exception = ex });
        }
    }

    // Line-oriented text mimes are framed one-message-per-line. Binary
    // (image/*, octet-stream) and the self-describing plang envelope are not.
    public override async Task<global::app.data.@this> Read(CancellationToken ct = default)
    {
        if (!CanRead)
            return global::app.data.@this.FromError(new ServiceError(
                $"Channel '{Name}' does not support reading", "ChannelWriteOnly", 400), Context!);

        try
        {
            // The boundary: read the source bytes and let the base stamp
            // {type, kind} from Mime into lazy Data — no bare text, no eager
            // parse (the value materializes on first touch). A framed channel reads one message.
            byte[] bytes;
            if (Framed)
            {
                if (await Message(ct) is not { } message)
                    return global::app.data.@this.FromError(new ServiceError($"Channel '{Name}' has ended", "ChannelEnded", 410), Context!);
                bytes = message;
            }
            else bytes = await Content(ct);
            return await Read(bytes, ct);
        }
        catch (Exception ex) when (ex is not (NullReferenceException or OutOfMemoryException or StackOverflowException))
        {
            return global::app.data.@this.FromError(new ServiceError(
                $"Failed to read from channel '{Name}': {ex.Message}", "ReadError") { Exception = ex }, Context!);
        }
    }

    // The answers' lines, one reader for the channel's life: a reader reads ahead (a whole buffer), so a new one per
    // question lost the lines the last one had read past — two answers piped in at once, the second never arrived.
    private StreamReader? _lines;
    private StreamReader Lines => _lines ??= new StreamReader(Stream, ResolveEncoding(),
        detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);

    public override async Task<global::app.data.@this> Ask(module.output.ask action, CancellationToken ct = default)
    {
        // Two-call pattern across the actor's split output/input pair — per
        // CLAUDE.md's "Console.* Is Banned" rule: write the prompt via the
        // "output" channel (the input channel is typically stdin and is
        // input-only). Falls back to writing via self only when self is
        // bidirectional and no output channel is registered (test fixtures).
        // the question is only shown, so it is taken as the value it is, never as a text's characters
        var question = action.Question == null ? null : await action.Question.Value<global::app.type.item.@this>();
        // The ask goes out as itself — a pending Ask with its question — and the format shows it: in text its question,
        // a line a person reads; in plang's own the whole Ask, which a program running this plang reads as an ask.
        if (question?.IsTruthy() == true)
        {
            var output = action.Context?.Actor?.Channel.Get(global::app.channel.list.@this.Output);
            global::app.data.@this ask =
                action.Context!.Ok(new module.output.Ask(action.Context.App.type.list[typeof(module.output.Ask)]) { Question = question });
            if (output != null && output.CanWrite)
            {
                var writeRes = await output.WriteAsync(ask, ct);
                if (!writeRes.Success) return writeRes;
            }
            else if (CanWrite)
            {
                var writeRes = await Write(ask, ct);
                if (!writeRes.Success) return writeRes;
            }
            // No writer at all — proceed to read; the prompt is just lost.
        }

        if (!CanRead)
            return action.Context.Error(new ServiceError(
                $"Channel '{Name}' does not support reading", "ChannelWriteOnly", 400));

        // A question waits for its answer — no limit of its own. The program's limit (a timeout on the ask) and the
        // run's cancellation arrive through ct.
        // A transport failure or a cancel goes out to AskAsync, the channel's one boundary that answers them.
        var line = await Lines.ReadLineAsync(ct);
        // Null from ReadLineAsync = stream EOF. There's no interactive
        // answerer (closed pipe, redirected stdin, non-interactive runner).
        // Fail-fast instead of letting the caller loop on "" forever.
        if (line == null)
            return action.Context.Error(new global::app.error.NoAnswer(
                $"Channel '{Name}' has no interactive answerer (stream EOF)"));
        // the answer is read as any message on this channel is, in its format: a line typed is text — the user's data
        // itself; in plang's own it is the Data the program answered
        return await Read(ResolveEncoding().GetBytes(line), ct);
    }

    // what was read past the last message's end: the start of the next one — empty until the first read (a channel
    // that only writes never holds one), then grown as a read needs room
    private byte[] _ahead = [];
    private int _held;

    /// <summary>The next message, without its end; null when the stream ends first (a part read before the end is
    /// dropped: it was never a message). Lines ended by an LF take CR LF as their end too (a Windows program's), so a
    /// channel reads both on every OS.</summary>
    private async Task<byte[]?> Message(CancellationToken ct)
    {
        var encoding = ResolveEncoding();
        var end = encoding.GetBytes(End);
        var cr = End == "\n" ? encoding.GetBytes("\r") : null;
        var searched = 0;
        while (true)
        {
            var at = _ahead.AsSpan(searched, _held - searched).IndexOf(end);
            if (at >= 0)
            {
                var index = searched + at;
                var length = cr != null && _ahead.AsSpan(0, index).EndsWith(cr) ? index - cr.Length : index;
                var message = _ahead.AsSpan(0, length).ToArray();
                var rest = index + end.Length;
                _ahead.AsSpan(rest, _held - rest).CopyTo(_ahead);
                _held -= rest;
                return message;
            }
            // what was searched holds no end (an end may straddle the next read: search again from just before it)
            searched = Math.Max(0, _held - end.Length + 1);
            if (_held == _ahead.Length) System.Array.Resize(ref _ahead, Math.Max(1 << 16, _ahead.Length * 2));
            var read = await Stream.ReadAsync(_ahead.AsMemory(_held), ct);
            if (read == 0)
            {
                if (!KeepsLast || _held == 0) return null;
                var last = _ahead.AsSpan(0, _held).ToArray();
                _held = 0;
                return last;
            }
            _held += read;
        }
    }

    // The stream's whole content, as bytes.
    private async Task<byte[]> Content(CancellationToken ct)
    {
        if (Stream is MemoryStream ms)
            return ms.ToArray();

        using var buffer = new MemoryStream();
        await Stream.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    public override void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (_ownsStream) Stream.Dispose();
    }

    public override async ValueTask DisposeAsync()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (_ownsStream) await Stream.DisposeAsync();
    }

}
