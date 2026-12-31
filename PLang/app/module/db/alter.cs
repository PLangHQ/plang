namespace app.module.db;

/// <summary>Changes a table in the program's database: a column added, renamed or dropped, or the table renamed. It runs as a
/// step of Setup, and nowhere else.</summary>
[Action("alter", Cacheable = false)]
public partial class alter : ISetup
{
    /// <summary>The SQL, one <c>alter table</c>.</summary>
    [IsNotNull, global::app.Attributes.Implied]
    public partial data.@this<global::app.type.item.text.@this> Sql { get; init; }

    /// <summary>The value of each <c>@name</c> in the SQL.</summary>
    public partial data.@this<dict>? Value { get; init; }

    /// <summary>The data source the step says (<c>in data source users/%user.id%</c>), as it writes it; left out when it says
    /// none.</summary>
    public partial data.@this<source.name.@this>? Source { get; init; }

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Do(this, static (database, action, source, _) => database.Alter(action, source));
}
