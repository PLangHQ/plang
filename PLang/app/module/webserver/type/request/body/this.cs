using System.IO.Compression;

namespace app.module.webserver.type.request.body;

/// <summary>
/// A request's body, counted as it is read: the byte after the last one it may be is refused, thrown, and nothing further
/// is read. What it unpacks to is counted the same way, by another over it.
/// </summary>
internal sealed class @this : System.IO.Stream
{
    private readonly System.IO.Stream _from;
    private readonly global::app.type.item.size.@this _size;
    private long _count;

    /// <summary>The body <paramref name="from"/> gives, of at most <paramref name="size"/>.</summary>
    internal @this(System.IO.Stream from, global::app.type.item.size.@this size) => (_from, _size) = (from, size);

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
                throw new global::app.error.AppException(new global::app.error.@this(
                    "the request's body is packed in a way that isn't unpacked here: gzip, br and deflate are", "EncodingUnsupported", 415));
        }
        return new @this(unpacked, _size);
    }

    public override async System.Threading.Tasks.ValueTask<int> ReadAsync(System.Memory<byte> buffer, System.Threading.CancellationToken ct = default)
    {
        var read = await _from.ReadAsync(buffer, ct);
        if ((_count += read) <= _size.Value) return read;
        throw new global::app.error.AppException(new global::app.error.@this(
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
