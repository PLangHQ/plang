using System.IO.Compression;

namespace app.module.webserver.type.file.part;

/// <summary>
/// What goes back to a visitor for a file: the status and the headers that say what it is, and the bytes of it they get,
/// read from the disk as they are sent. All of the file, a part of it, or none.
/// </summary>
internal sealed class @this : System.IAsyncDisposable
{
    // how much of a file is in memory at a time, for each visitor
    private const int Chunk = 64 * 1024;

    private readonly System.IO.Stream? _file;
    private readonly long _length;
    private readonly string? _encoding;

    /// <summary>The next <paramref name="length"/> bytes of <paramref name="file"/> (null sends none), packed as
    /// <paramref name="encoding"/> names it, unless that is null.</summary>
    internal @this(int status, IReadOnlyList<KeyValuePair<string, string>> header, bool isEnd,
        System.IO.Stream? file = null, long length = 0, string? encoding = null)
        => (Status, Header, IsEnd, _file, _length, _encoding) = (status, header, isEnd, file, length, encoding);

    /// <summary>The status it goes with.</summary>
    internal int Status { get; }

    /// <summary>Its headers, but for its content's type.</summary>
    internal IReadOnlyList<KeyValuePair<string, string>> Header { get; }

    /// <summary>Whether the answer ends with it.</summary>
    internal bool IsEnd { get; }

    /// <summary>Its bytes, as many at a time as are in memory; each is gone when the next is asked for. A file that ends
    /// before them is a failure, thrown: the visitor was told how many come.</summary>
    internal async IAsyncEnumerable<System.ReadOnlyMemory<byte>> Bytes(
        [System.Runtime.CompilerServices.EnumeratorCancellation] System.Threading.CancellationToken ct)
    {
        if (_file == null) yield break;
        var buffer = System.Buffers.ArrayPool<byte>.Shared.Rent(Chunk);
        using var packed = new System.IO.MemoryStream();
        await using System.IO.Stream? pack = _encoding switch
        {
            "br" => new BrotliStream(packed, CompressionLevel.Fastest, leaveOpen: true),
            "gzip" => new GZipStream(packed, CompressionLevel.Fastest, leaveOpen: true),
            _ => null,
        };
        try
        {
            for (var left = _length; left > 0;)
            {
                var read = await _file.ReadAsync(buffer.AsMemory(0, (int)System.Math.Min(left, Chunk)), ct);
                if (read == 0)
                    throw new global::app.error.AppException(new global::app.error.@this(
                        $"the file ended {left} bytes before its length: it was written to while it was sent", "FileChanged", 500));
                left -= read;
                if (pack == null) { yield return buffer.AsMemory(0, read); continue; }
                await pack.WriteAsync(buffer.AsMemory(0, read), ct);
                if (packed.Length == 0) continue;
                yield return packed.GetBuffer().AsMemory(0, (int)packed.Length);
                packed.SetLength(0);
            }
            if (pack == null) yield break;
            // the end of what is packed is written as it closes
            await pack.DisposeAsync();
            yield return packed.GetBuffer().AsMemory(0, (int)packed.Length);
        }
        finally { System.Buffers.ArrayPool<byte>.Shared.Return(buffer); }
    }

    public System.Threading.Tasks.ValueTask DisposeAsync() => _file?.DisposeAsync() ?? default;
}
