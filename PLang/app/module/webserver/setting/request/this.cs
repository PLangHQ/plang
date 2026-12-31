namespace app.module.webserver.setting.request;

/// <summary>What one request may take of a web server — <c>%!webserver.setting.request%</c>; a route that says its own
/// (<c>max 20 mb</c>, <c>timeout 5 min</c>) is held to that.</summary>
public sealed class @this : global::app.type.item.setting.@this
{
    private global::app.type.item.number.@this _concurrent = 16;

    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type)
        => Size = new global::app.type.item.size.si.@this(16_000, type.Types!["size"].Kinded("si"));

    /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>The most a request may send — <c>%!webserver.setting.request.size%</c>. 16 kb.</summary>
    [Out, Store] public global::app.type.item.size.@this Size { get; set; }

    /// <summary>How long a request may take, whole — <c>%!webserver.setting.request.timeout%</c>. 30 seconds.</summary>
    [Out, Store] public global::app.type.item.duration.@this Timeout { get; set; } = System.TimeSpan.FromSeconds(30);

    /// <summary>How many requests run a goal at once; the next waits until one has ended —
    /// <c>%!webserver.setting.request.concurrent%</c>. 16: on 8 cpus more at once give no more answers a second, and each takes
    /// longer (<c>Tools/Bench/record.md</c>, web). An app whose goals mostly wait for others, an llm or another server, sets
    /// it higher. Read once the goal that sets the server up has run.</summary>
    [Out, Store] public global::app.type.item.number.@this Concurrent
    {
        get => _concurrent;
        set => _concurrent = value.ToDouble() is >= 1 and <= int.MaxValue and var number && number == System.Math.Truncate(number) ? value
            : throw new global::app.error.AppException(new global::app.error.@this(
                $"{value} is no number of requests: one is a whole number from 1", "ConcurrentRefused", 400));
    }

    /// <summary>How long a request waits for the one before it to end, until it is told to come again —
    /// <c>%!webserver.setting.request.wait%</c>. 2 seconds.</summary>
    [Out, Store] public global::app.type.item.duration.@this Wait { get; set; } = System.TimeSpan.FromSeconds(2);
}
