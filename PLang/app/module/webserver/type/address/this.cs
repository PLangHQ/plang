namespace app.module.webserver.type.address;

/// <summary>
/// The address of a machine, as somebody writes it: <c>10.0.0.1</c> or <c>2001:db8::1</c>, with a port after it or without
/// (<c>10.0.0.1:80</c>, <c>[2001:db8::1]:80</c>). One of version 4 written as one of version 6 is the version 4 one it is.
/// </summary>
internal readonly record struct @this
{
    /// <summary>The address <paramref name="ip"/>; none when null.</summary>
    internal @this(System.Net.IPAddress? ip)
    {
        IsMapped = ip is { IsIPv4MappedToIPv6: true };
        Ip = IsMapped ? ip!.MapToIPv4() : ip;
    }

    /// <summary>The address <paramref name="text"/> writes; none when it writes none.</summary>
    internal @this(string text)
    {
        // what follows a ], or the only : there is, is a port
        var end = text.StartsWith('[') ? text.IndexOf(']') + 1 : text.Count(c => c == ':') == 1 ? text.IndexOf(':') : text.Length;
        var port = text[end..];
        var address = text.StartsWith('[') && end > 0 ? text[1..(end - 1)] : text[..end];
        if (port.Length > 0 && (port[0] != ':' || !ushort.TryParse(port[1..], System.Globalization.NumberStyles.None, null, out _))) return;
        // .NET reads `10` as an address too, 0.0.0.10
        if (!address.Contains(':') && (text.StartsWith('[') || address.Count(c => c == '.') != 3)) return;
        if (!System.Net.IPAddress.TryParse(address, out var ip)) return;
        this = new(ip) { HasPort = port.Length > 0 };
    }

    /// <summary>The address; null when there is none.</summary>
    internal System.Net.IPAddress? Ip { get; }

    /// <summary>Whether it was written as one of version 6, and is one of version 4.</summary>
    internal bool IsMapped { get; }

    /// <summary>Whether a port was written after it.</summary>
    internal bool HasPort { get; private init; }
}
