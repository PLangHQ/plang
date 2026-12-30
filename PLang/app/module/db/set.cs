namespace app.module.db;

/// <summary>Sets the data source the rest of the goal uses, and every goal it calls, unless a step says another. When the goal
/// ends, whoever called it is on the one it had.</summary>
[Action("set", Cacheable = false)]
public partial class Set : IContext, IAction
{
    /// <summary>Its name, as the step writes it (<c>users/%user.id%</c>): a variable in it has the value it has now.</summary>
    [IsNotNull]
    public partial data.@this<source.name.@this> Name { get; init; }

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Set(this);
}
