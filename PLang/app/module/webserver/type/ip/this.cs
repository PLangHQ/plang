using app.Attributes;

namespace app.module.webserver.type.ip;

/// <summary>
/// The address a request came from — <c>%!user.ip%</c>: the one that connected, never one a header says. An address of
/// version 4 that came in as one of version 6 is the version 4 one it is.
/// </summary>
[PlangType("webserver.ip")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A request holds one: no step names it as a type.</summary>
    public static bool Internal => true;

    private readonly System.Net.IPAddress? _address;

    /// <summary>The address <paramref name="address"/>, held as <paramref name="type"/>; none when null.</summary>
    internal @this(System.Net.IPAddress? address, global::app.type.@this type) : base(type)
        => _address = address is { IsIPv4MappedToIPv6: true } ? address.MapToIPv4() : address;

    /// <summary>An address is one text.</summary>
    public override bool IsLeaf => true;

    /// <summary>The address, when it is of version 4; else null.</summary>
    [global::app.LlmBuilder, Out] public string? Ip4 => Of(System.Net.Sockets.AddressFamily.InterNetwork);

    /// <summary>The address, when it is of version 6; else null.</summary>
    [global::app.LlmBuilder, Out] public string? Ip6 => Of(System.Net.Sockets.AddressFamily.InterNetworkV6);

    /// <summary>The proxy the request came through. No proxy is trusted yet, so it is null.</summary>
    [global::app.LlmBuilder, Out] public string? Proxy => null;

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
