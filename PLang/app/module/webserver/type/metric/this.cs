using app.Attributes;

namespace app.module.webserver.type.metric;

/// <summary>
/// What a web server, or one of its routes, has counted of the requests it answered — <c>%server.metric.hour.count%</c>,
/// <c>%server.route["/order"].metric.day.p95%</c>: how many, how many went wrong, and how long they took, over the last
/// hour and the last day. No request is kept: each is a count in one slot of the minute it ended in, and the minutes of an
/// hour gone by are one. What is older than a day is let go.
/// </summary>
[PlangType("webserver.metric")]
public sealed class @this : global::app.type.item.@this
{
    /// <summary>A web server makes one: no step names it as a type.</summary>
    public static bool Internal => true;

    private const int Hours = 24, Minutes = 60;

    private readonly object _gate = new();
    private readonly System.TimeProvider _clock;

    // the last hour's minutes and the hours before it, each in the order they came
    private readonly List<stretch.@this> _minute = [];
    private readonly List<stretch.@this> _hour = [];

    /// <summary>Nothing yet, by <paramref name="clock"/>, held as <paramref name="type"/>.</summary>
    internal @this(System.TimeProvider clock, global::app.type.@this type) : base(type) => _clock = clock;

    /// <summary>It is a structure, navigated by its members.</summary>
    public override bool IsLeaf => false;

    /// <summary>It is live: a copy of it is it.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    /// <summary>The last hour, as it stands.</summary>
    [global::app.LlmBuilder, Out] public span.@this Hour => Span(isDay: false);

    /// <summary>The last 24 hours, as they stand.</summary>
    [global::app.LlmBuilder, Out] public span.@this Day => Span(isDay: true);

    public override string ToString() => $"{Hour.Count} in the last hour";

    /// <summary>Counts one request that took <paramref name="time"/>; <paramref name="isError"/> says it went wrong, and it
    /// was the app's.</summary>
    internal void Count(System.TimeSpan time, bool isError)
    {
        lock (_gate)
        {
            var now = Now();
            if (_minute.Count == 0 || _minute[^1].At != now) _minute.Add(new(now));
            _minute[^1].Add(time.TotalMilliseconds, isError);
        }
    }

    private span.@this Span(bool isDay)
    {
        lock (_gate)
        {
            Now();
            var all = new stretch.@this(0);
            foreach (var each in isDay ? _hour.Concat(_minute) : _minute) all.Add(each);
            return new(all, Type.Types![typeof(span.@this)]);
        }
    }

    // The minute it is, once the minutes over an hour old are in their hours, and the hours over a day old are gone.
    private long Now()
    {
        var now = (long)_clock.GetElapsedTime(0).TotalMinutes;
        var old = 0;
        for (; old < _minute.Count && _minute[old].At <= now - Minutes; old++)
        {
            var hour = _minute[old].At / Minutes;
            if (_hour.Count == 0 || _hour[^1].At != hour) _hour.Add(new(hour));
            _hour[^1].Add(_minute[old]);
        }
        _minute.RemoveRange(0, old);
        var gone = 0;
        while (gone < _hour.Count && _hour[gone].At < now / Minutes - Hours) gone++;
        _hour.RemoveRange(0, gone);
        return now;
    }
}
