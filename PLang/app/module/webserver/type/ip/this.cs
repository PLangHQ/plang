using app.Attributes;

namespace app.module.webserver.type.ip;

/// <summary>
/// The address a request came from — <c>%!user.ip%</c>: the one that connected, or, when that is a proxy the app named
/// (<c>%!webserver.setting.proxy%</c>), the one the proxy says asked it. An address of version 4 that came in as one of
/// version 6 is the version 4 one it is.
/// </summary>
[PlangType("webserver.ip")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A request holds one: no step names it as a type.</summary>
    public static bool Internal => true;

    private readonly System.Net.IPAddress? _address;

    /// <summary>The address <paramref name="address"/>, held as <paramref name="type"/>; none when null.</summary>
    internal @this(System.Net.IPAddress? address, global::app.type.@this type) : base(type) => _address = Plain(address);

    /// <summary>The address <paramref name="message"/> came from, held as <paramref name="type"/>: who connected, unless that
    /// is a <paramref name="proxy"/> the app named. Each proxy writes who asked it last in <c>X-Forwarded-For</c>, so from the end
    /// of it the first that is no proxy is who asked, and what stands before is only what they said themselves. Where one
    /// doesn't read, it is the proxy.</summary>
    internal @this(message.@this message, proxy.@this proxy, global::app.type.@this type) : this(message.Ip, type)
    {
        if (_address == null || !proxy.Has(_address)) return;
        Proxy = _address.ToString();
        foreach (var each in message.Header["X-Forwarded-For"].SelectMany(each => each.Split(',')).Select(each => each.Trim()).Reverse())
        {
            if (each.Length == 0) continue;
            // .NET reads `10` as an address too, 0.0.0.10
            if (each.Count(c => c == '.') != 3 && !each.Contains(':') || !System.Net.IPEndPoint.TryParse(each, out var at)) return;
            if (proxy.Has(Plain(at.Address)!)) continue;
            _address = Plain(at.Address);
            return;
        }
    }

    private System.Net.IPAddress? Plain(System.Net.IPAddress? address) => address is { IsIPv4MappedToIPv6: true } ? address.MapToIPv4() : address;

    /// <summary>An address is one text.</summary>
    public override bool IsLeaf => true;

    /// <summary>The address, when it is of version 4; else null.</summary>
    [global::app.LlmBuilder, Out] public string? Ip4 => Of(System.Net.Sockets.AddressFamily.InterNetwork);

    /// <summary>The address, when it is of version 6; else null.</summary>
    [global::app.LlmBuilder, Out] public string? Ip6 => Of(System.Net.Sockets.AddressFamily.InterNetworkV6);

    /// <summary>The proxy that connected, when the app named it; else null.</summary>
    [global::app.LlmBuilder, Out] public string? Proxy { get; }

    private string? Of(System.Net.Sockets.AddressFamily family) => _address?.AddressFamily == family ? _address.ToString() : null;

    public override string ToString() => _address?.ToString() ?? "";

    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w) { w.String(ToString()); return default; }

    public override int Rank => 130;

    /// <summary>Equality only: an address equals another, or a text that writes it (<c>if %!user.ip% is "10.0.0.1"</c>).
    /// A text that is no address equals none.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(
        global::app.type.item.@this other, global::app.actor.context.@this context)
        => other is not global::app.type.item.text.@this text ? base.Order(other, context)
            : new(System.Net.IPAddress.TryParse(text.ToString(), out var address) && Equals(new @this(address, Type))
                ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual);

    public override bool Equals(object? obj) => obj is @this other && Equals(_address, other._address);

    public override int GetHashCode() => _address?.GetHashCode() ?? 0;

    /// <summary>An address passes through; none is made from another value: it is where a request came from.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this ip) return ip;
        data.Fail(new global::app.error.@this($"%{data.Name}% is no address a request came from", "CreateItemDeclined", 400));
        return null;
    }
}
