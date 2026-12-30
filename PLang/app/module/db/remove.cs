namespace app.module.db;

/// <summary>Deletes the database of a data source and everything in it, once the person who runs the program has said yes to
/// that. The data source stays, and the next write to it makes a new, empty database.</summary>
[Action("remove", Cacheable = false)]
public partial class Remove : IContext, IAction
{
    /// <summary>Its name, as the step writes it (<c>users/%user.id%</c>): a variable in it has the value it has now.</summary>
    [IsNotNull]
    public partial data.@this<source.name.@this> Name { get; init; }

    /// <summary>Why it is refused in a setup, where it says <paramref name="name"/>.</summary>
    internal Error InSetup(source.name.@this name)
        => new($"No database is deleted while a setup runs: write 'delete data source {name}' in a goal the program runs.", "RemoveInSetup", 403);

    /// <summary>Why the database of <paramref name="source"/> is never deleted; null when it may be: plang makes it
    /// again.</summary>
    internal Error? Refused(source.@this source) => source.Setup != null ? null
        : new(source.IsMade ? $"The data source {source} is the program's own database, and no step deletes it."
            : $"The data source {source} has no setup goal, so somebody else made its database and plang couldn't make it again."
                + (source.Path is { } path ? $" 'delete file {path}' deletes its file." : ""), "RemoveRefused", 403);

    public async Task<Error?> Validate() => await Context.App.goal.list.Setup.source.Build(Action) is { } build ? await build.Validate(this) : null;

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Remove(this);
}
