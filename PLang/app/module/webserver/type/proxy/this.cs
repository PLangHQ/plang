using app.Attributes;
using System.Net;

namespace app.module.webserver.type.proxy;

/// <summary>
/// The proxies whose word a web server takes (<c>%!webserver.setting.proxy%</c>): one address, each address of a network, or
/// a list of them. None to begin with.
/// </summary>
[PlangType("webserver.proxy")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A setting holds it: no step names it as a type.</summary>
    public static bool Internal => true;

    // each as it was written, with the network it is: one address is a network of one
    private readonly IReadOnlyList<(string Text, IPNetwork Network)> _network;

    /// <summary>None, held as <paramref name="type"/>.</summary>
    public @this(global::app.type.@this type) : this([], type) { }

    private @this(IReadOnlyList<(string Text, IPNetwork Network)> network, global::app.type.@this type) : base(type) => _network = network;

    /// <summary>It is one text, or a list of them.</summary>
    public override bool IsLeaf => true;

    /// <summary>None is named.</summary>
    public override System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context) => new(_network.Count == 0);

    /// <summary>Whether <paramref name="address"/> is one of them.</summary>
    internal bool Has(IPAddress address) => _network.Any(each => each.Network.Contains(address));

    public override string ToString() => string.Join(", ", _network.Select(each => each.Text));

    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w)
    {
        if (_network is [var one]) { w.String(one.Text); return default; }
        w.BeginArray(_network.Count);
        foreach (var each in _network) w.String(each.Text);
        w.EndArray();
        return default;
    }

    /// <summary>The proxies a text or a list of texts writes, each <c>10.0.0.1</c> or <c>10.0.0.0/8</c>. One that is neither
    /// is refused.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this proxy) return proxy;
        var network = new List<(string, IPNetwork)>();
        foreach (var each in raw is global::app.type.item.list.@this list ? list.Items(data.Context).Select(row => (object?)row.Peek()) : [raw])
        {
            var text = each?.ToString()?.Trim() ?? "";
            // .NET reads `10` as an address too, 0.0.0.10
            if ((text.Contains(':') || text.Count(c => c == '.') == 3)
                && IPNetwork.TryParse(text.Contains('/') ? text : text + (text.Contains(':') ? "/128" : "/32"), out var one))
            {
                network.Add((text, one));
                continue;
            }
            data.Fail(new global::app.error.@this(
                $"'{text}' is no proxy: write its address (10.0.0.1), a network from its first address (10.0.0.0/8), or a list of them", "ProxyRefused", 400));
            return null;
        }
        return new(network, data.Context.App.type.list[typeof(@this)]);
    }
}
