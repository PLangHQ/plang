using app.Attributes;
using System.Net;

namespace app.module.webserver.type.proxy;

/// <summary>
/// The proxies whose word a web server takes (<c>%!webserver.setting.proxy%</c>): one address, each address of a network, or
/// a list of them. None to begin with.
/// </summary>
[PlangType("webserver.proxy")]
public sealed class @this : name.list.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A setting holds it: no step names it as a type.</summary>
    public static new bool Internal => true;

    // the network each is: one address is a network of one
    private readonly IReadOnlyList<IPNetwork> _network;

    /// <summary>None, held as <paramref name="type"/>.</summary>
    public @this(global::app.type.@this type) : this(null, null, type) { }

    // One that is neither an address nor a network is refused, thrown.
    private @this(object? raw, global::app.actor.context.@this? context, global::app.type.@this type) : base(raw, context, type)
        => _network = [.. Given.Select(Network)];

    /// <summary>Whether <paramref name="address"/> is one of them.</summary>
    internal bool Has(IPAddress address) => _network.Any(each => each.Contains(address));

    /// <summary>The proxies a text or a list of texts writes, each <c>10.0.0.1</c> or <c>10.0.0.0/8</c>. One that is neither
    /// is refused.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this proxy) return proxy;
        try { return new(raw ?? "", data.Context, data.Context.App.type.list[typeof(@this)]); }
        catch (global::app.error.AppException ex) { data.Fail(ex.Error); return null; }
    }

    // The network `text` writes.
    private IPNetwork Network(string text)
    {
        var part = text.Split('/', 2);
        var address = new address.@this(part[0]);
        // how much of the address the network's have in common, all of it for one; what is written of a version 4 one in
        // version 6 has the 96 before it too
        var most = address.Ip?.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128;
        var length = part.Length == 1 ? most
            : int.TryParse(part[1], System.Globalization.NumberStyles.None, null, out var number) ? number - (address.IsMapped ? 96 : 0) : -1;
        return address is { Ip: { } ip, HasPort: false } && length >= 0 && IPNetwork.TryParse($"{ip}/{length}", out var network) ? network
            : throw new global::app.error.AppException(new global::app.error.@this(
                $"'{text}' is no proxy: write its address (10.0.0.1), a network from its first address (10.0.0.0/8), or a list of them", "ProxyRefused", 400));
    }
}
