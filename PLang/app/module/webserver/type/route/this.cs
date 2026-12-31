using app.Attributes;
using HttpMethod = global::app.module.http.HttpMethod;
using Segments = global::app.module.route.type.address.segment.list.@this;

namespace app.module.webserver.type.route;

/// <summary>An address a web server answers, and what answers it — <c>%server.route["/order"]%</c>. It says which requests
/// are its own, answers one, and counts what it answered.</summary>
[PlangType("webserver.route")]
public abstract class @this : global::app.type.item.@this
{
    /// <summary>A step adds one with <c>add route</c>: none names it as a type.</summary>
    public static bool Internal => true;

    private readonly Segments _segment;

    // its numbers, none until one was asked for, and the route that took its place, whose numbers they are from then on;
    // both held by _segment, which is its alone
    private metric.@this? _metric;
    private @this? _next;

    private protected @this(webserver.@this webserver, Segments segment,
        global::app.type.item.choice.@this<HttpMethod> method, global::app.type.item.@bool.@this unsigned,
        global::app.type.item.size.@this? size, global::app.type.item.duration.@this? timeout) : base(webserver.Types[typeof(@this)])
        => (Webserver, _segment, Method, Unsigned, Size, Timeout) = (webserver, segment, method, unsigned, size, timeout);

    /// <summary>The server it is of.</summary>
    internal webserver.@this Webserver { get; }

    /// <summary>A route is a structure, navigated by its members.</summary>
    public override bool IsLeaf => false;

    /// <summary>A route is live: a copy of it is it.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    /// <summary>What it has counted of the requests it answered.</summary>
    [global::app.LlmBuilder] public metric.@this Metric
    {
        get
        {
            lock (_segment)
                return _next != null ? _next.Metric : _metric ??= new(Webserver.Clock, Webserver.Types[typeof(metric.@this)]);
        }
    }

    /// <summary>The method it is asked by.</summary>
    internal global::app.type.item.choice.@this<HttpMethod> Method { get; }

    /// <summary>Whether it takes a request nobody signed, whatever its method.</summary>
    internal global::app.type.item.@bool.@this Unsigned { get; }

    /// <summary>The most a request to it may send; null when the server's setting says.</summary>
    internal global::app.type.item.size.@this? Size { get; }

    /// <summary>How long a request to it may take; null when the server's setting says.</summary>
    internal global::app.type.item.duration.@this? Timeout { get; }

    public override string ToString() => $"{Method} {_segment}";

    /// <summary>Whether a request by <paramref name="method"/>, as its first line has it, is its own: a HEAD is a GET without
    /// its body.</summary>
    internal bool Takes(string method) => method == Method.ToString() || (method == "HEAD" && Method.Value == HttpMethod.GET);

    /// <summary>What <paramref name="path"/> gives its values, born in <paramref name="context"/>; null when its address
    /// doesn't cover it.</summary>
    internal IReadOnlyList<global::app.data.@this>? Given(path.@this path, global::app.actor.context.@this context) => _segment.Given(path, context);

    /// <summary>Whether its address is <paramref name="address"/>.</summary>
    internal bool IsAt(Segments address) => _segment.IsSame(address);

    /// <summary>Where it stands: two of one address and method stand in one place.</summary>
    internal (HttpMethod Method, Segments Segment) Place => (Method.Value, _segment);

    /// <summary>Below 0 when its address is more exact than <paramref name="other"/>'s.</summary>
    internal int CompareTo(@this other) => _segment.CompareTo(other._segment);

    /// <summary>It takes the place of <paramref name="before"/>, and goes on with its numbers; one that is still being
    /// answered there is counted here.</summary>
    internal void Follow(@this before)
    {
        lock (before._segment)
        {
            lock (_segment) _metric = before._next != null ? before._next.Metric : before._metric;
            before._next = this;
        }
    }

    /// <summary>Counts a request it let in, that took <paramref name="time"/>; <paramref name="isError"/> says it was answered
    /// 500 or over.</summary>
    internal virtual void Count(System.TimeSpan time, bool isError) => Metric.Count(time, isError);

    /// <summary>Answers <paramref name="request"/>, its address's values <paramref name="given"/>.</summary>
    internal abstract System.Threading.Tasks.Task Start(request.@this request, IReadOnlyList<global::app.data.@this> given);
}
