namespace app.module.webserver.setting.request;

/// <summary>What one request may take of a web server — <c>%!webserver.setting.request%</c>; a route that says its own
/// (<c>max 20 mb</c>, <c>timeout 5 min</c>) is held to that.</summary>
public sealed class @this : global::app.type.item.setting.@this
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type)
        => Size = new global::app.type.item.size.si.@this(16_000, type.Types!["size"].Kinded("si"));

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>The most a request may send — <c>%!webserver.setting.request.size%</c>. 16 kb.</summary>
    [Out, Store] public global::app.type.item.size.@this Size { get; set; }

    /// <summary>How long a request may take, whole — <c>%!webserver.setting.request.timeout%</c>. 30 seconds.</summary>
    [Out, Store] public global::app.type.item.duration.@this Timeout { get; set; } = System.TimeSpan.FromSeconds(30);
}
