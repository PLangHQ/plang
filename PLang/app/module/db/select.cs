namespace app.module.db;

/// <summary>Reads rows from the program's database: a table, whose rows are read as they are asked for.</summary>
[Action("select", Cacheable = false)]
public partial class select : ISql
{
    /// <summary>The SQL, one <c>select</c>. A value in it is written <c>@name</c>, never as a variable.</summary>
    [IsNotNull, global::app.Attributes.Implied]
    public partial data.@this<global::app.type.item.text.@this> Sql { get; init; }

    /// <summary>The value of each <c>@name</c> in the SQL.</summary>
    public partial data.@this<dict>? Value { get; init; }

    /// <summary>Whether the step asks for one row (<c>return 1</c>): the answer is then the first row, the value itself when
    /// it has one column, and empty when there is none.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this> One { get; init; }

    /// <summary>The data source the step says (<c>in data source users/%user.id%</c>), as it writes it; left out when it says
    /// none.</summary>
    public partial data.@this<source.name.@this>? Source { get; init; }

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Do(this, static (database, action, source, @event) => database.Select(action, source, @event));
}
