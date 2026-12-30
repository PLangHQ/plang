using app.Attributes;

namespace app.module.webserver.type.webserver;

/// <summary>
/// PLang <c>webserver</c> value — a web server the app started (<c>webserver.start</c>). A step names it by the variable
/// that holds it (<c>to %server%</c>) or by its host (<c>to webserver plang.is</c>).
/// </summary>
[PlangType("webserver")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A server is a structure, navigated by its members.</summary>
    public override bool IsLeaf => false;

    /// <summary>A server is selected by its host: one that runs, never made from a value.</summary>
    public static bool IsSelected => true;

    /// <summary>A server passes through; none is made from another value.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this webserver) return webserver;
        data.Fail(new global::app.error.@this(raw is global::app.type.item.text.@this host
                ? $"no web server {host} runs in this app: one is started with `start webserver, host {host}`"
                : $"%{data.Name}% is no running web server: one is started with `start webserver`",
            "WebserverNotFound", 404));
        return null;
    }
}
