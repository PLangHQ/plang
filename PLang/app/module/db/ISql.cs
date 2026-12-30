namespace app.module.db;

/// <summary>An action that hands SQL to its data source.</summary>
public interface ISql : IContext
{
    /// <summary>The SQL, one statement. A value in it is written <c>@name</c>, never as a variable.</summary>
    data.@this<global::app.type.item.text.@this> Sql { get; }

    /// <summary>The value of each <c>@name</c> in the SQL.</summary>
    data.@this<dict>? Value { get; }
}
