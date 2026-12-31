namespace app.module.db;

/// <summary>Runs SQL that reads the program's database and is no <c>select</c>: what a table is, how a select is read. It
/// answers a table.</summary>
[Action("query", Cacheable = false)]
public partial class query : ISql
{
    /// <summary>The SQL, one <c>pragma</c> that describes a table, or an <c>explain</c>. A value in it is written
    /// <c>@name</c>, never as a variable.</summary>
    [IsNotNull, global::app.Attributes.Implied]
    public partial data.@this<global::app.type.item.text.@this> Sql { get; init; }

    /// <summary>The value of each <c>@name</c> in the SQL.</summary>
    public partial data.@this<dict>? Value { get; init; }

    /// <summary>The data source the step says (<c>in data source users/%user.id%</c>), as it writes it; left out when it says
    /// none.</summary>
    public partial data.@this<source.name.@this>? Source { get; init; }

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Do(this, static (database, action, source, @event) => database.Query(action, source, @event));
}
