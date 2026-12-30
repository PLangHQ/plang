using app.module.code;

namespace app.module.webserver.code;

/// <summary>
/// Webserver provider: listens on a port, and speaks http with whoever comes. What a request means and what answers it is
/// the server's. Swappable via app.Code.
/// </summary>
public interface IWebserver : ICode
{
    /// <summary>The listener for <paramref name="webserver"/> on <paramref name="port"/> (0 is any free one), not yet open:
    /// on this machine's own address when <paramref name="host"/> is null; on the one it is, when it is an address; on all
    /// of the machine's when it is a name.</summary>
    type.listener.@this Listen(type.webserver.@this webserver, string? host, int port);
}
