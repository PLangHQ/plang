namespace app.module.webserver.setting;

/// <summary>What a web server holds to — <c>%!webserver.setting%</c>. A server's are the ones its <c>on start</c> goal sets;
/// what it doesn't set is the app's that started it.</summary>
public sealed class @this : global::app.type.item.setting.module.@this
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>What one request may take — <c>%!webserver.setting.request.size%</c>, <c>.request.timeout%</c>.</summary>
    [Out, Store] public request.@this Request { get; set; } = null!;

    /// <summary>How a server stops — <c>%!webserver.setting.stop.wait%</c>.</summary>
    [Out, Store] public stop.@this Stop { get; set; } = null!;

    /// <summary>What a server holds of connections — <c>%!webserver.setting.connection.concurrent%</c>.</summary>
    [Out, Store] public connection.@this Connection { get; set; } = null!;

    /// <summary>How an https server answers plain http — <c>%!webserver.setting.http.port%</c>.</summary>
    [Out, Store] public http.@this Http { get; set; } = null!;

    /// <summary>The proxies whose word is taken for who asks, and for whether they asked over https —
    /// <c>%!webserver.setting.proxy%</c>: an address (<c>10.0.0.1</c>), a network (<c>10.0.0.0/8</c>), or a list of them.
    /// None.</summary>
    [Out, Store] public type.proxy.@this Proxy { get; set; } = null!;

    /// <summary>The other websites whose pages may post here and read what is answered —
    /// <c>%!webserver.setting.origin%</c>: each by its whole address (<c>https://app.plang.is</c>). None.</summary>
    [Out, Store] public type.origin.@this Origin { get; set; } = null!;
}
