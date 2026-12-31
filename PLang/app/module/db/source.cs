namespace app.module.db;

/// <summary>Says what a data source of the program is, another database beside its own: its name, and the goal that makes its
/// tables. It runs as a step of Setup, and nowhere else, and makes no database: the first step that writes to it does.</summary>
[Action("source", Cacheable = false)]
public partial class Source : IContext, IAction
{
    /// <summary>Its name, parts with a slash between them, as the step writes it. A variable is a part of its own, and there is
    /// a database for each value it has: <c>users/%user.id%</c>.</summary>
    [IsNotNull]
    public partial data.@this<source.name.@this> Name { get; init; }

    /// <summary>The file the database is in, when the step says it, written out. Left out, plang keeps it by its name, as it
    /// always does where the name has a variable.</summary>
    public partial data.@this<global::app.type.item.path.@this>? Path { get; init; }

    /// <summary>The kind of database.</summary>
    [Default("sqlite")]
    public partial data.@this<global::app.type.item.text.@this> Kind { get; init; }

    /// <summary>The goal whose steps make its tables. Left out when somebody else made the database.</summary>
    public partial data.@this<global::app.goal.@this>? Setup { get; init; }

    /// <summary>Why it is refused anywhere but in Setup.</summary>
    internal Error Outside => new("A data source is made in Setup, by a step of its own, and nowhere else.", "OutsideSetup", 403);

    public async Task<Error?> Validate() => await Context.App.goal.list.Setup.source.Build(Action) is { } build ? await build.Validate(this) : null;

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Add(this);
}
