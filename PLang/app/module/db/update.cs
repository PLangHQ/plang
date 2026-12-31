namespace app.module.db;

/// <summary>Changes rows in the program's database, and answers how many; or does so for each row of a list, all of them or
/// none.</summary>
[Action("update", Cacheable = false)]
public partial class update : IRow
{
    /// <summary>The SQL, one <c>update</c>. A value in it is written <c>@name</c>, never as a variable.</summary>
    [IsNotNull, global::app.Attributes.Implied]
    public partial data.@this<global::app.type.item.text.@this> Sql { get; init; }

    /// <summary>The value of each <c>@name</c> in the SQL, the same for every row.</summary>
    public partial data.@this<dict>? Value { get; init; }

    /// <summary>The list whose rows say what changes, or the form that does.</summary>
    public partial data.@this? Row { get; init; }

    /// <summary>For each <c>@name</c> a row says, the row's field it takes its value from.</summary>
    public partial data.@this<dict>? Field { get; init; }

    /// <summary>Whether the step says it is fine that no row changes: it then answers 0, and otherwise it stops.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this> Optional { get; init; }

    /// <summary>The data source the step says (<c>in data source users/%user.id%</c>), as it writes it; left out when it says
    /// none.</summary>
    public partial data.@this<source.name.@this>? Source { get; init; }

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Do(this, static (database, action, source, @event) => database.Update(action, source, @event));
}
