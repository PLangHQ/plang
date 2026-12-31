using HttpMethod = global::app.module.http.HttpMethod;
using Segments = global::app.module.route.type.address.segment.list.@this;

namespace app.module.webserver.type.route.place;

/// <summary>Where a route of <paramref name="webserver"/> stands: at an address, by a method. What is counted there is the
/// place's, whichever route answered: one that takes another's place stands in the same.</summary>
internal sealed class @this(webserver.@this webserver, HttpMethod method, Segments segment)
{
    private readonly HttpMethod _method = method;
    private readonly Segments _segment = segment;

    // none until one was asked for
    private metric.@this? _metric;

    /// <summary>What was counted there.</summary>
    internal metric.@this Metric => _metric
        ?? System.Threading.Interlocked.CompareExchange(ref _metric, new(webserver.Clock, webserver.Types[typeof(metric.@this)]), null) ?? _metric;

    /// <summary>One of the same method, at an address that covers the same paths, is the same place.</summary>
    public override bool Equals(object? obj) => obj is @this other && _method == other._method && _segment.IsSame(other._segment);

    public override int GetHashCode() => System.HashCode.Combine(_method, _segment);
}
