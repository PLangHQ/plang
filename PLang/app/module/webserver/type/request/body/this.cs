using System.IO.Compression;

namespace app.module.webserver.type.request.body;

/// <summary>
/// A request's body, counted as it is read: the byte after the last one it may be is refused, thrown, and nothing further
/// is read. What it unpacks to is counted the same way, by another over it. Some of it may be read ahead (<see cref="Fill"/>):
/// whoever reads it gets that first.
/// </summary>
internal sealed class @this : System.IO.Stream
{
    private readonly System.IO.Stream _from;
    private readonly global::app.type.item.size.@this _size;
    private long _count;

    // what was read ahead and nobody has read yet; null when nothing was
    private System.IO.MemoryStream? _ahead;

    // what broke it as it was read ahead, told whoever reads that far; null when nothing did
    private System.Runtime.ExceptionServices.ExceptionDispatchInfo? _failure;

    /// <summary>The body <paramref name="from"/> gives, of at most <paramref name="size"/>.</summary>
    internal @this(System.IO.Stream from, global::app.type.item.size.@this size) => (_from, _size) = (from, size);

    /// <summary>Whether nothing more of it comes: it was read to its end, or broke as it was read ahead.</summary>
    internal bool HasEnded { get; private set; }

    /// <summary>What it says of how it is packed (<paramref name="encoding"/>), unpacked and counted again: itself when it
    /// isn't packed. A way of packing nothing here unpacks is refused, thrown.</summary>
    internal System.IO.Stream Unpacked(string? encoding)
    {
        System.IO.Stream unpacked;
        switch (encoding?.Trim().ToLowerInvariant())
        {
            case null or "" or "identity": return this;
            case "gzip" or "x-gzip": unpacked = new GZipStream(this, CompressionMode.Decompress); break;
            case "br": unpacked = new BrotliStream(this, CompressionMode.Decompress); break;
            case "deflate": unpacked = new ZLibStream(this, CompressionMode.Decompress); break;
            default:
                throw new global::app.error.AppException(new Refusal(
                    "the request's body is packed in a way that isn't unpacked here: gzip, br and deflate are", "EncodingUnsupported", 415));
        }
        return new @this(unpacked, _size);
    }

    /// <summary>Reads ahead to its end, or as far as <paramref name="most"/>: one that is over what it may be by then is
    /// refused, thrown, and so is one whose visitor has gone or whose time is up. What breaks it otherwise is thrown to
    /// whoever reads it, after what came before.</summary>
    internal async System.Threading.Tasks.Task Fill(global::app.type.item.size.@this most, System.Threading.CancellationToken ct)
    {
        // the byte that is one too many says that it is; one byte is always asked for, which says whether there is a body
        var end = System.Math.Max(1, most.Value < _size.Value ? most.Value : _size.Value + 1);
        var piece = System.Buffers.ArrayPool<byte>.Shared.Rent(16 * 1024);
        try
        {
            while (_count < end && await From(piece.AsMemory(0, (int)System.Math.Min(piece.Length, end - _count)), ct) is > 0 and var read)
                (_ahead ??= new()).Write(piece, 0, read);
        }
        catch (System.Exception ex) when (ex is not (global::app.error.AppException or IOException or System.OperationCanceledException
            or System.OutOfMemoryException or System.StackOverflowException))
        {
            _failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex);
            HasEnded = true;
        }
        finally { System.Buffers.ArrayPool<byte>.Shared.Return(piece); }
        if (_ahead != null) _ahead.Position = 0;
    }

    public override System.Threading.Tasks.ValueTask<int> ReadAsync(System.Memory<byte> buffer, System.Threading.CancellationToken ct = default)
        => _ahead?.Read(buffer.Span) is > 0 and var read ? new(read) : From(buffer, ct);

    private async System.Threading.Tasks.ValueTask<int> From(System.Memory<byte> buffer, System.Threading.CancellationToken ct)
    {
        _failure?.Throw();
        var read = await _from.ReadAsync(buffer, ct);
        if (read == 0 && buffer.Length > 0) HasEnded = true;
        if ((_count += read) <= _size.Value) return read;
        throw new global::app.error.AppException(new Refusal(
            $"the request sends more than it may here: {_size}", "RequestTooLarge", 413));
    }

    public override System.Threading.Tasks.Task<int> ReadAsync(byte[] buffer, int offset, int count, System.Threading.CancellationToken ct)
        => ReadAsync(buffer.AsMemory(offset, count), ct).AsTask();

    // what unpacks it holds room of its own until it is let go
    protected override void Dispose(bool disposing)
    {
        if (disposing) _from.Dispose();
        base.Dispose(disposing);
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new System.NotSupportedException();
    public override long Position { get => _count; set => throw new System.NotSupportedException(); }
    public override int Read(byte[] buffer, int offset, int count) => throw new System.NotSupportedException("a request's body is read as it comes");
    public override long Seek(long offset, System.IO.SeekOrigin origin) => throw new System.NotSupportedException();
    public override void SetLength(long value) => throw new System.NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new System.NotSupportedException();
    public override void Flush() { }
}
