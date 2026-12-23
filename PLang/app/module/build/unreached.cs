namespace app.module.build;

/// <summary>
/// After a build: each private goal of the app that nothing reaches is written as a <c>GoalUnreached</c>
/// warning on the build's "builder" channel, and each call to a goal that isn't there as a <c>GoalNotFound</c> (or
/// <c>GoalNameClimbs</c>) one. Only the goals under the app's own root are asked, so an app's
/// build leaves <c>/system</c> out and a build of the os itself takes it in. A public goal is never warned
/// as unreached: any file can be run. Never a refusal: a goal may be made while the app runs.
/// </summary>
[Action("unreached", Cacheable = false)]
public partial class unreached : IContext
{
    public async Task<data.@this> Start()
    {
        var options = new global::app.type.item.dict.@this(Context.App.type.list[typeof(global::app.type.item.dict.@this)]).Set("os", false);
        await foreach (var file in Context.App.goal.list.Walk(options, Context))
        {
            await foreach (var missed in file.Missed(Context)) await __action!.Warn(missed, Context);
            foreach (var (goal, from) in await file.Unreached(Context))
            {
                var message = from == null
                    ? $"'{goal.Name}' in {goal.Path} is not reached by any goal"
                    : $"'{goal.Name}' in {goal.Path} is reached only from '{from.Name}', which nothing reaches";
                await __action!.Warn(new global::app.error.@this(message, "GoalUnreached", 404), Context);
            }
        }
        return Context.Ok();
    }
}
