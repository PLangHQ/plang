namespace app.module.webserver.type.message;

/// <summary>
/// What a visitor sent, as the code provider has it: its first line, its headers, who sent it and its body. It is the
/// provider's own until the answer ends, and nobody's after: the connection's next request may use it again.
/// </summary>
public abstract class @this
{
    /// <summary>The method, as the first line has it.</summary>
    public abstract string Method { get; }

    /// <summary>What it asks for, as the first line has it.</summary>
    public abstract string Target { get; }

    /// <summary>Its headers, each name with its value; one sent twice is here twice.</summary>
    public abstract header.list.@this Header { get; }

    /// <summary>How many bytes it says its body is; null when it doesn't say.</summary>
    public abstract long? Length { get; }

    /// <summary>The address it came from; null when the provider has none.</summary>
    public abstract System.Net.IPAddress? Ip { get; }

    /// <summary>Whether the connection it came on is https.</summary>
    public abstract bool IsSecure { get; }

    /// <summary>Its body, read as it comes.</summary>
    public abstract System.IO.Stream Body { get; }

    /// <summary>What it asks for the server by, a name and maybe a port, as it is written: its <c>Host</c>, or what its first
    /// line has, which stands before that. Null when it says no <c>Host</c>, or two.</summary>
    internal string? Authority
        => Target.IndexOf("://", System.StringComparison.Ordinal) is var at and > 0 && !Target.StartsWith('/')
            ? Target[(at + 3)..].Split('/', '?', '#')[0]
            : Header["Host"].ToList() is [var host] ? host : null;

    /// <summary>The name in its <see cref="Authority"/>. Null when there is none, or it is no name with a port after it or
    /// not.</summary>
    internal host.@this? Host
    {
        get
        {
            if (Authority is not { } name) return null;
            // a : inside the [ ] of an address of version 6 is the address's
            var port = name.LastIndexOf(':') is var colon and >= 0 && name.IndexOf(']', colon) < 0 ? name[colon..] : "";
            if (!port.Skip(1).All(char.IsAsciiDigit)) return null;
            name = name[..^port.Length];
            var kind = System.Uri.CheckHostName(name.StartsWith('[') && name.EndsWith(']') ? name = name[1..^1] : name);
            return kind == System.UriHostNameType.Unknown || !name.All(char.IsAscii) ? null : new(name);
        }
    }
}
