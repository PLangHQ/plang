namespace app.module.db;

/// <summary>Runs SQL that changes rows in the program's database and is none of the other actions', as an <c>insert</c> with
/// a <c>select</c> in it, and answers how many rows it changed.</summary>
[Action("execute", Cacheable = false)]
public partial class execute : ISql
{
    /// <summary>The SQL, one <c>insert</c>, <c>update</c> or <c>delete</c>; <c>snowflake()</c> in it is a new id. A value in it
    /// is written <c>@name</c>, never as a variable.</summary>
    [IsNotNull, global::app.Attributes.Implied]
    public partial data.@this<global::app.type.item.text.@this> Sql { get; init; }

    /// <summary>The value of each <c>@name</c> in the SQL.</summary>
    public partial data.@this<dict>? Value { get; init; }

    /// <summary>The data source the step says (<c>in data source users/%user.id%</c>), as it writes it; left out when it says
    /// none.</summary>
    public partial data.@this<source.name.@this>? Source { get; init; }

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Do(this, static (database, action, source, @event) => database.Execute(action, source, @event));
}
