namespace app.module.db;

/// <summary>An action that hands SQL to its data source. A build hands it there too: its SQL is looked at against the tables
/// Setup makes, and what it touches is written with it.</summary>
public interface ISql : IContext, IAction, IClass
{
    /// <summary>The SQL, one statement. A value in it is written <c>@name</c>, never as a variable.</summary>
    data.@this<global::app.type.item.text.@this> Sql { get; }

    /// <summary>The value of each <c>@name</c> in the SQL.</summary>
    data.@this<dict>? Value { get; }

    Task<Error?> IClass.Validate() => new source.@this(Context).Validate(this);

    Task<data.@this?> IClass.Build() => new source.@this(Context).Build(this);
}
