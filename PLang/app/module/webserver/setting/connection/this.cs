namespace app.module.webserver.setting.connection;

/// <summary>What a web server holds of connections — <c>%!webserver.setting.connection%</c>.</summary>
public sealed class @this : global::app.type.item.setting.@this
{
    private global::app.type.item.number.@this _concurrent = 10_000;

    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>The most connections it has open at once, to both its ports together —
    /// <c>%!webserver.setting.connection.concurrent%</c>. 10,000; one more is closed. Read as the server starts.</summary>
    [Out, Store] public global::app.type.item.number.@this Concurrent
    {
        get => _concurrent;
        set => _concurrent = value.ToDouble() is >= 1 and <= int.MaxValue and var number && number == System.Math.Truncate(number) ? value
            : throw new global::app.error.AppException(new global::app.error.@this(
                $"{value} is no number of connections: one is a whole number from 1", "ConcurrentRefused", 400));
    }
}
