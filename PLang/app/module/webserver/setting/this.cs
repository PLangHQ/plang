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
}
