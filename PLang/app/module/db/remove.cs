namespace app.module.db;

/// <summary>Deletes the database of a data source and everything in it, once the person who runs the program has said yes to
/// that. The data source stays, and the next write to it makes a new, empty database.</summary>
[Action("remove", Cacheable = false)]
public partial class Remove : IContext, IAction
{
    /// <summary>Its name, as the step writes it (<c>users/%user.id%</c>): a variable in it has the value it has now.</summary>
    [IsNotNull]
    public partial data.@this<source.name.@this> Name { get; init; }

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Remove(this);
}
