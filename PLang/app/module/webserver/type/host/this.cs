namespace app.module.webserver.type.host;

/// <summary>What the name somebody asked by is to a server.</summary>
internal enum Fit
{
    /// <summary>Its name.</summary>
    same,

    /// <summary>Its name with <c>www.</c> put before it, or taken off it.</summary>
    www,

    /// <summary>Another's.</summary>
    other,
}

/// <summary>
/// The name of a web server: the one a step gives it, or the one a visitor asks by. It is the same in any case, with a dot
/// at its end or without. A server says of a name it is asked by whether it is its own (<see cref="Of"/>): one that answers
/// this machine only takes <c>localhost</c> and the machine's own numbers, since a page anywhere can point its own name at
/// 127.0.0.1; one that is every address there is (<c>0.0.0.0</c>) has no name, so it takes any.
/// </summary>
internal sealed class @this
{
    private readonly System.Net.IPAddress? _address;

    /// <summary>The name <paramref name="name"/>, with no port: <c>plang.is</c>, <c>::1</c>. A letter outside ascii is
    /// written as it is sent (<c>é</c> in a name begins it with <c>xn--</c>).</summary>
    internal @this(string name)
    {
        System.Net.IPAddress.TryParse(name, out _address);
        Text = _address?.ToString() ?? (name.All(char.IsAscii) ? name : new System.Globalization.IdnMapping().GetAscii(name)).TrimEnd('.').ToLowerInvariant();
    }

    /// <summary>The name, as it is sent.</summary>
    internal string Text { get; }

    /// <summary>Whether it is every address there is, and so no name.</summary>
    internal bool IsAny => System.Net.IPAddress.Any.Equals(_address) || System.Net.IPAddress.IPv6Any.Equals(_address);

    /// <summary>Whether it is this machine's own, which no other machine gets to.</summary>
    internal bool IsLocal => _address != null ? System.Net.IPAddress.IsLoopback(_address) : Text == "localhost";

    /// <summary>What <paramref name="asked"/>, the name a visitor asked by, is to the server this names; null, they asked by
    /// none.</summary>
    internal Fit Of(@this? asked)
    {
        if (IsAny) return Fit.same;
        if (asked == null) return Fit.other;
        if (Text == asked.Text || IsLocal && asked.IsLocal) return Fit.same;
        return !IsLocal && _address == null && (asked.Text == "www." + Text || Text == "www." + asked.Text) ? Fit.www : Fit.other;
    }

    /// <summary>The name, as an address on the web has it: a number of version 6 stands in <c>[ ]</c>.</summary>
    public override string ToString() => _address?.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? $"[{Text}]" : Text;
}
