using HttpMethod = global::app.module.http.HttpMethod;

namespace app.module.webserver.type.route.goal;

/// <summary>A route a goal answers: the goal call its step wrote, run for each request in an app of the request's
/// own.</summary>
internal sealed class @this : route.@this
{
    /// <summary>A step adds one with <c>add route</c>: none names it as a type.</summary>
    public static new bool Internal => true;

    private readonly global::app.goal.step.action.@this _call;

    // the goal whose step wrote the route
    private readonly global::app.goal.@this? _goal;

    /// <summary>The route of <paramref name="webserver"/> that <paramref name="call"/>, a goal call, answers, written in a
    /// step of <paramref name="goal"/>.</summary>
    internal @this(webserver.@this webserver, global::app.module.route.type.address.segment.list.@this segment,
        global::app.type.item.choice.@this<HttpMethod> method, global::app.type.item.@bool.@this unsigned,
        global::app.type.item.size.@this? size, global::app.type.item.duration.@this? timeout,
        global::app.goal.step.action.@this call, global::app.goal.@this? goal) : base(webserver, segment, method, unsigned, size, timeout)
        => (_call, _goal) = (call, goal);

    /// <summary>Runs the goal as the request's user, the address's values its variables. The goal is found among the
    /// server's, from the goal the route was written in, as it is now; the call's own parameters are read in the
    /// request.</summary>
    internal override System.Threading.Tasks.Task Start(request.@this request, IReadOnlyList<global::app.data.@this> given)
        => request.Run(given, async context
            => await _call.Start(await _call.Pick(context, request.Setup.App.goal.list, _goal), context, context));

    /// <summary>The server's numbers are its goals': the files beside a page would hide how long that took.</summary>
    internal override void Count(System.TimeSpan time, bool isError)
    {
        base.Count(time, isError);
        Webserver.Metric.Count(time, isError);
    }
}
