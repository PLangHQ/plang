namespace app.module.db;

/// <summary>Adds a row to a table in the program's database, and answers its id.</summary>
[Action("insert", Cacheable = false)]
public partial class insert : IContext
{
    /// <summary>The SQL, one <c>insert</c>, which names the column <c>id</c> with <c>@id</c>. A value in it is written
    /// <c>@name</c>, never as a variable.</summary>
    [IsNotNull, global::app.Attributes.Implied]
    public partial data.@this<global::app.type.item.text.@this> Sql { get; init; }

    /// <summary>The value of each <c>@name</c> in the SQL. <c>id</c> is left out unless the step says it: then plang gives
    /// it.</summary>
    public partial data.@this<dict>? Value { get; init; }

    public Task<data.@this> Start() => new source.@this(Context).Insert(this);
}
