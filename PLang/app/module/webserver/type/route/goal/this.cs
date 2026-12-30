using HttpMethod = global::app.module.http.HttpMethod;

namespace app.module.webserver.type.route.goal;

/// <summary>A route a goal answers: the goal call its step wrote, run for each request in an app of the request's
/// own.</summary>
internal sealed class @this : route.@this
{
    private readonly global::app.goal.step.action.@this _call;

    // the goal whose step wrote the route
    private readonly global::app.goal.@this? _goal;

    /// <summary>The route <paramref name="call"/>, a goal call, answers, written in a step of
    /// <paramref name="goal"/>.</summary>
    internal @this(global::app.module.route.type.address.segment.list.@this segment,
        global::app.type.item.choice.@this<HttpMethod> method, global::app.type.item.@bool.@this unsigned,
        global::app.goal.step.action.@this call, global::app.goal.@this? goal) : base(segment, method, unsigned)
        => (_call, _goal) = (call, goal);

    /// <summary>Runs the goal as the request's user, the address's values its variables. The goal is found among the
    /// server's, from the goal the route was written in, as it is now; the call's own parameters are read in the
    /// request.</summary>
    internal override System.Threading.Tasks.Task Start(request.@this request, IReadOnlyList<global::app.data.@this> given)
        => request.Run(async context =>
        {
            foreach (var value in given)
                if (await context.Variable.Set(value.Name, value.Peek()) is { Success: false } refused) return refused;
            return await _call.Start(await _call.Pick(context, request.Webserver.App.goal.list, _goal), context, context);
        });
}
