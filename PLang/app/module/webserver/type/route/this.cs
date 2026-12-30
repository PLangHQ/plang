namespace app.module.webserver.type.route;

/// <summary>An address a web server answers, and what answers it. It says which requests are its own, and answers
/// one.</summary>
internal abstract class @this
{
    private readonly global::app.module.route.type.address.segment.list.@this _segment;

    private protected @this(global::app.module.route.type.address.segment.list.@this segment, string method, bool isUnsigned)
        => (_segment, Method, IsUnsigned) = (segment, method, isUnsigned);

    /// <summary>The method it is asked by.</summary>
    internal string Method { get; }

    /// <summary>Whether it takes a request nobody signed, whatever its method.</summary>
    internal bool IsUnsigned { get; }

    /// <summary>Whether a request by <paramref name="method"/> is its own: a HEAD is a GET without its body.</summary>
    internal bool Takes(string method) => method == Method || (method == "HEAD" && Method == "GET");

    /// <summary>What <paramref name="path"/> gives its values, born in <paramref name="context"/>; null when its address
    /// doesn't cover it.</summary>
    internal IReadOnlyList<global::app.data.@this>? Given(path.@this path, global::app.actor.context.@this context) => _segment.Given(path, context);

    /// <summary>Whether its address is <paramref name="address"/>.</summary>
    internal bool IsAt(global::app.module.route.type.address.segment.list.@this address) => _segment.IsSame(address);

    /// <summary>Whether it stands where <paramref name="other"/> does: the same address and method.</summary>
    internal bool IsSame(@this other) => Method == other.Method && _segment.IsSame(other._segment);

    /// <summary>Below 0 when its address is more exact than <paramref name="other"/>'s.</summary>
    internal int CompareTo(@this other) => _segment.CompareTo(other._segment);

    /// <summary>Answers <paramref name="request"/>, its address's values <paramref name="given"/>.</summary>
    internal abstract System.Threading.Tasks.Task Start(request.@this request, IReadOnlyList<global::app.data.@this> given);
}
