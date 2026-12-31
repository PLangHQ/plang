namespace app.module.webserver.setting.http;

/// <summary>How an https web server answers plain http — <c>%!webserver.setting.http%</c>: it only sends whoever asks on to
/// the https address.</summary>
public sealed class @this : global::app.type.item.setting.@this
{
    private global::app.type.item.number.@this? _port;

    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>The plain port of a server with a certificate — <c>%!webserver.setting.http.port%</c>; 0 is any that is
    /// free. Not set, it is 80 when the server's own is 443, and else there is none. Read as the server starts.</summary>
    [Out, Store] public global::app.type.item.number.@this? Port
    {
        get => _port;
        set => _port = value != null && new type.port.@this(value).Refused is { } refused ? throw new global::app.error.AppException(refused) : value;
    }
}
