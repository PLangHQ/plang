namespace app.module.webserver.setting.stop;

/// <summary>How a web server stops — <c>%!webserver.setting.stop%</c>.</summary>
public sealed class @this : global::app.type.item.setting.@this
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>How long what runs gets to finish when the server stops, before it is cut —
    /// <c>%!webserver.setting.stop.wait%</c>. 30 seconds.</summary>
    [Out, Store] public global::app.type.item.duration.@this Wait { get; set; } = System.TimeSpan.FromSeconds(30);
}
