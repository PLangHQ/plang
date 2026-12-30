namespace app.module.webserver.type.route.goal;

/// <summary>A route a goal answers: the goal call its step wrote, run for each request in an app of the request's
/// own.</summary>
internal sealed class @this : route.@this
{
    private readonly global::app.goal.step.action.@this _call;
    private readonly global::app.goal.@this? _from;

    /// <summary>The route <paramref name="call"/>, a goal call, answers, written in a step of the goal
    /// <paramref name="from"/>.</summary>
    internal @this(global::app.module.route.type.address.segment.list.@this segment, string method, bool isUnsigned,
        global::app.goal.step.action.@this call, global::app.goal.@this? from) : base(segment, method, isUnsigned)
        => (_call, _from) = (call, from);

    /// <summary>Runs the goal as the request's user, the address's values its variables. The goal is found among the
    /// server's, from the goal the route was written in, as it is now; the call's own parameters are read in the
    /// request.</summary>
    internal override System.Threading.Tasks.Task Start(request.@this request, IReadOnlyList<global::app.data.@this> given)
        => request.Run(async context =>
        {
            foreach (var value in given)
                if (await context.Variable.Set(value.Name, value.Peek()) is { Success: false } refused) return refused;
            var goal = await _call.Pick(context, request.Webserver.App.goal.list, _from);
            if (!goal.Success || goal.Exits) return goal;
            return await new global::app.goal.step.action.composed.@this(new global::app.module.goal.Call(context) { Name = goal }, context)
            {
                Property = _call.Property,
                Default = _call.Default,
            }.Start(context);
        });
}
