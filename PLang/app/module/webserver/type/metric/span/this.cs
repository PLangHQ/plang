using app.Attributes;
using Number = global::app.type.item.number.@this;

namespace app.module.webserver.type.metric.span;

/// <summary>
/// What was counted over a span of time — <c>%server.metric.hour%</c>, as it stood when it was asked for. The times are in
/// milliseconds: <c>p95</c> is the one that 95 of 100 requests took no longer than, right within a quarter, and <c>max</c>
/// the longest there was. None of them is there when nothing was asked.
/// </summary>
[PlangType("webserver.metric.span")]
public sealed class @this : global::app.type.item.@this
{
    /// <summary>A web server's numbers make one: no step names it as a type.</summary>
    public static bool Internal => true;

    /// <summary>What <paramref name="stretch"/> counted, held as <paramref name="type"/>.</summary>
    internal @this(stretch.@this stretch, global::app.type.@this type) : base(type)
    {
        (Count, Error) = (stretch.Count, stretch.Error);
        if (stretch.Count == 0) return;
        (P50, P90, P95, P99) = (Time(0.5), Time(0.9), Time(0.95), Time(0.99));
        Max = stretch.Max;

        // no more digits than it has a use for, and never more than the longest
        Number? Time(double share) => stretch.Within(share) is { } time ? System.Math.Min(System.Math.Round(time, 2), stretch.Max) : null;
    }

    /// <summary>It is a structure, navigated by its members.</summary>
    public override bool IsLeaf => false;

    /// <summary>How many requests.</summary>
    [global::app.LlmBuilder, Out] public Number Count { get; }

    /// <summary>How many of them were answered 500 or over.</summary>
    [global::app.LlmBuilder, Out] public Number Error { get; }

    /// <summary>Half of them took no longer.</summary>
    [global::app.LlmBuilder, Out] public Number? P50 { get; }

    /// <summary>90 of 100 took no longer.</summary>
    [global::app.LlmBuilder, Out] public Number? P90 { get; }

    /// <summary>95 of 100 took no longer.</summary>
    [global::app.LlmBuilder, Out] public Number? P95 { get; }

    /// <summary>99 of 100 took no longer.</summary>
    [global::app.LlmBuilder, Out] public Number? P99 { get; }

    /// <summary>The longest one.</summary>
    [global::app.LlmBuilder, Out] public Number? Max { get; }

    public override string ToString() => $"{Count} requests, {Error} of them wrong";
}
