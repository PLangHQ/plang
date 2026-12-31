namespace app.module.db;

/// <summary>Drops a table, a view or an index from the program's database, and no row of another table. It runs as a step of
/// Setup, and nowhere else.</summary>
[Action("drop", Cacheable = false)]
public partial class drop : ISetup
{
    /// <summary>The SQL, one <c>drop</c>; with <c>if exists</c> one that isn't there is fine.</summary>
    [IsNotNull, global::app.Attributes.Implied]
    public partial data.@this<global::app.type.item.text.@this> Sql { get; init; }

    /// <summary>The value of each <c>@name</c> in the SQL.</summary>
    public partial data.@this<dict>? Value { get; init; }

    /// <summary>The data source the step says (<c>in data source users/%user.id%</c>), as it writes it; left out when it says
    /// none.</summary>
    public partial data.@this<source.name.@this>? Source { get; init; }

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Do(this, static (database, action, source, _) => database.Drop(action, source));
}
