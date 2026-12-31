namespace app.module.db;

/// <summary>Adds a row to a table in the program's database, or changes the one that is there already, and answers the id it
/// has; or does so with each row of a list, all of them or none, and answers their ids.</summary>
[Action("upsert", Cacheable = false)]
public partial class upsert : IRow
{
    /// <summary>The SQL, one <c>insert … on conflict do update set … returning id</c>, which names the column <c>id</c> with
    /// <c>@id</c>. A value in it is written <c>@name</c>, never as a variable.</summary>
    [IsNotNull, global::app.Attributes.Implied]
    public partial data.@this<global::app.type.item.text.@this> Sql { get; init; }

    /// <summary>The value of each <c>@name</c> in the SQL, the same for every row. <c>id</c> is left out unless the step says
    /// it: then plang gives it.</summary>
    public partial data.@this<dict>? Value { get; init; }

    /// <summary>The list whose rows are written, or the form that is one.</summary>
    public partial data.@this? Row { get; init; }

    /// <summary>For each <c>@name</c> a row says, the row's field it takes its value from.</summary>
    public partial data.@this<dict>? Field { get; init; }

    /// <summary>The data source the step says (<c>in data source users/%user.id%</c>), as it writes it; left out when it says
    /// none.</summary>
    public partial data.@this<source.name.@this>? Source { get; init; }

    public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Do(this, static (database, action, source, @event) => database.Upsert(action, source, @event));
}
