namespace app.module.db;

/// <summary>Sets the data source the rest of the goal uses, and every goal it calls, unless a step says another. When the goal
/// ends, whoever called it is on the one it had.</summary>
[Action("set", Cacheable = false)]
public partial class Set : IContext, IAction
{
    /// <summary>Its name, as the step writes it (<c>users/%user.id%</c>): a variable in it has the value it has now.</summary>
    [IsNotNull]
    public partial data.@this<source.name.@this> Name { get; init; }

    /// <summary>Why it is refused in a setup goal, where it says <paramref name="name"/>.</summary>
    internal Error InSetup(source.name.@this name)
        => new($"No data source is set in a setup goal. Say it in the step that needs it: in data source {name}.", "SetInSetup", 400);

    public async Task<Error?> Validate() => await Context.App.goal.list.Setup.source.Build(Action) is { } build ? await build.Validate(this) : null;

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Set(this);
}
