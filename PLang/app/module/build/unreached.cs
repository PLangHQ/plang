namespace app.module.build;

/// <summary>
/// After a build: each private goal of the app that nothing reaches is written as a <c>GoalUnreached</c>
/// warning on the build's "builder" channel, and each call to a goal that isn't there as a <c>GoalNotFound</c> (or
/// <c>GoalNameClimbs</c>) one, each call that needs a list of the goals it may call and has none as an <c>AllowMissing</c>
/// one, a list with a variable in it as an <c>AllowNotWritten</c> one, and a parent's goal picked by a variable as a
/// <c>ParentGoalNotWritten</c> one. Only the goals under the app's own root are asked, so an app's build leaves <c>/system</c> out and a build of the os itself takes it in. A public goal is never warned
/// as unreached: any file can be run. Never a refusal: a goal may be made while the app runs. When a goal is
/// unreached, each folder the walk didn't go into is a <c>FolderSkipped</c> warning: a goal in it may be the caller.
/// </summary>
[Action("unreached", Cacheable = false)]
public partial class unreached : IContext
{
    public async Task<data.@this> Start()
    {
        var options = new global::app.type.item.dict.@this(Context.App.type.list[typeof(global::app.type.item.dict.@this)]).Set("os", false);
        var unreached = false;
        await foreach (var file in Context.App.goal.list.Walk(options, Context))
        {
            await foreach (var missed in file.Missed(Context)) await __action!.Warn(missed, Context);
            foreach (var (goal, from) in await file.Unreached(Context))
            {
                var message = from == null
                    ? $"'{goal.Name}' in {goal.Path} is not reached by any goal"
                    : $"'{goal.Name}' in {goal.Path} is reached only from '{from.Name}', which nothing reaches";
                await __action!.Warn(new global::app.error.@this(message, "GoalUnreached", 404), Context);
                unreached = true;
            }
        }
        if (!unreached) return Context.Ok();
        foreach (var folder in Context.App.goal.list.Skipped)
            await __action!.Warn(new global::app.error.@this(
                $"{folder} is not searched for calls, since it can't be read, isn't allowed, or is a link that leads back to a folder it is in: a goal reached only from there is named unreached",
                "FolderSkipped", 403), Context);
        return Context.Ok();
    }
}
