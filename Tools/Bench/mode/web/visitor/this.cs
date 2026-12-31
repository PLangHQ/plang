using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace Bench.mode.web.visitor;

/// <summary>One visitor with one connection that stays open, who asks the same again and again. It reads no more of an answer
/// than its end takes, so most of the machine is the server's.</summary>
internal sealed class @this : IDisposable
{
    private readonly byte[] _buffer = new byte[64 * 1024];
    private readonly Socket _socket;
    private readonly Stream _stream;

    private @this(Socket socket, Stream stream) => (_socket, _stream) = (socket, stream);

    /// <summary>A connection to <paramref name="port"/> of this machine, over https when <paramref name="isSecure"/>.</summary>
    internal static async Task<@this> Open(int port, bool isSecure)
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        await socket.ConnectAsync(IPAddress.Loopback, port);
        Stream stream = new NetworkStream(socket, ownsSocket: true);
        if (!isSecure) return new(socket, stream);
        var secure = new SslStream(stream, false, (_, _, _, _) => true);
        await secure.AuthenticateAsClientAsync("localhost");
        return new(socket, secure);
    }

    /// <summary>Whether the server still has the connection: one that says nothing is closed by nobody else.</summary>
    internal bool IsOpen => !(_socket.Poll(0, SelectMode.SelectRead) && _socket.Available == 0);

    /// <summary>Asks <paramref name="request"/>, whole as it goes out, and reads the answer to its end: its status.</summary>
    internal async Task<int> Ask(ReadOnlyMemory<byte> request)
    {
        await _stream.WriteAsync(request);
        var length = 0;
        var end = -1;
        while (true)
        {
            var read = await _stream.ReadAsync(_buffer.AsMemory(length));
            if (read == 0) throw new IOException("the server closed the connection");
            length += read;
            var so = _buffer.AsMemory(0, length);
            if (end < 0) end = End(so.Span);
            if (end > 0 ? length >= end : end == 0 && so.Span.EndsWith("\r\n0\r\n\r\n"u8)) return (_buffer[9] - '0') * 100 + (_buffer[10] - '0') * 10 + _buffer[11] - '0';
        }
    }

    // Where the answer ends, once its head is here: 0 when it is sent in chunks, which end where they say; -1 before that.
    private static int End(ReadOnlySpan<byte> so)
    {
        var at = so.IndexOf("\r\n\r\n"u8);
        if (at < 0) return -1;
        foreach (var line in Encoding.Latin1.GetString(so[..at]).Split("\r\n"))
            if (line.StartsWith("Content-Length: ", StringComparison.OrdinalIgnoreCase)) return at + 4 + int.Parse(line[16..]);
        return 0;
    }

    public void Dispose() => _stream.Dispose();
}
