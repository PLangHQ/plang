using Goal = app.goal.@this;

namespace app.module.build;

/// <summary>The tables of the database a goal uses, for who writes its steps: each its name and its columns, with their types.
/// Nothing when no step of the goal is to use the database.</summary>
[Action("table", Cacheable = false)]
public partial class table : IContext
{
    /// <summary>The goal whose steps are written.</summary>
    [IsNotNull]
    public partial data.@this<Goal> Goal { get; init; }

    public async Task<data.@this<global::app.type.item.list.@this>> Start()
        => data.@this<global::app.type.item.list.@this>.From(await Context.App.goal.list.Setup.source.data.Table((await Goal.Value())!, Context));
}
