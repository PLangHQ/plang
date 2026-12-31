using HttpMethod = global::app.module.http.HttpMethod;

namespace app.module.webserver.type.route;

/// <summary>An address a web server answers, and what answers it. It says which requests are its own, and answers
/// one.</summary>
internal abstract class @this
{
    private readonly global::app.module.route.type.address.segment.list.@this _segment;

    private protected @this(global::app.module.route.type.address.segment.list.@this segment,
        global::app.type.item.choice.@this<HttpMethod> method, global::app.type.item.@bool.@this unsigned,
        global::app.type.item.size.@this? size, global::app.type.item.duration.@this? timeout)
        => (_segment, Method, Unsigned, Size, Timeout) = (segment, method, unsigned, size, timeout);

    /// <summary>The method it is asked by.</summary>
    internal global::app.type.item.choice.@this<HttpMethod> Method { get; }

    /// <summary>Whether it takes a request nobody signed, whatever its method.</summary>
    internal global::app.type.item.@bool.@this Unsigned { get; }

    /// <summary>The most a request to it may send; null when the server's setting says.</summary>
    internal global::app.type.item.size.@this? Size { get; }

    /// <summary>How long a request to it may take; null when the server's setting says.</summary>
    internal global::app.type.item.duration.@this? Timeout { get; }

    /// <summary>Whether a request by <paramref name="method"/>, as its first line has it, is its own: a HEAD is a GET without
    /// its body.</summary>
    internal bool Takes(string method) => method == Method.ToString() || (method == "HEAD" && Method.Value == HttpMethod.GET);

    /// <summary>What <paramref name="path"/> gives its values, born in <paramref name="context"/>; null when its address
    /// doesn't cover it.</summary>
    internal IReadOnlyList<global::app.data.@this>? Given(path.@this path, global::app.actor.context.@this context) => _segment.Given(path, context);

    /// <summary>Whether its address is <paramref name="address"/>.</summary>
    internal bool IsAt(global::app.module.route.type.address.segment.list.@this address) => _segment.IsSame(address);

    /// <summary>Whether it stands where <paramref name="other"/> does: the same address and method.</summary>
    internal bool IsSame(@this other) => Method.Value == other.Method.Value && _segment.IsSame(other._segment);

    /// <summary>Below 0 when its address is more exact than <paramref name="other"/>'s.</summary>
    internal int CompareTo(@this other) => _segment.CompareTo(other._segment);

    /// <summary>Answers <paramref name="request"/>, its address's values <paramref name="given"/>.</summary>
    internal abstract System.Threading.Tasks.Task Start(request.@this request, IReadOnlyList<global::app.data.@this> given);
}
