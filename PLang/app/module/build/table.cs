using Goal = app.goal.@this;

namespace app.module.build;

/// <summary>The tables a goal may use, for who writes its steps: each its name and its columns, with their types, and its data
/// source when the app has another than the program's own. Nothing when no step of the goal is to use a database.</summary>
[Action("table", Cacheable = false)]
public partial class table : IContext
{
    /// <summary>The goal whose steps are written.</summary>
    [IsNotNull]
    public partial data.@this<Goal> Goal { get; init; }

    public async Task<data.@this<global::app.type.item.list.@this>> Start()
    {
        var goal = (await Goal.Value())!;
        return data.@this<global::app.type.item.list.@this>.From(await (await Context.App.build!.Setup.Source(goal, Context.App)).Table(goal, Context));
    }
}
