namespace app.module.db;

/// <summary>An action that hands SQL to its data source. A build hands it there too: its SQL is looked at against the tables
/// Setup makes, and what it touches is written with it.</summary>
public interface ISql : IContext, IAction, IClass
{
    /// <summary>The SQL, one statement. A value in it is written <c>@name</c>, never as a variable.</summary>
    data.@this<global::app.type.item.text.@this> Sql { get; }

    /// <summary>The value of each <c>@name</c> in the SQL.</summary>
    data.@this<dict>? Value { get; }

    /// <summary>The name of the data source the step says; left out, it is the one set nearest on the call stack, else the
    /// program's own.</summary>
    data.@this<source.name.@this>? Source { get; }

    /// <summary>Why it is refused when there is a variable in its SQL: whoever wrote the variable would write the SQL.</summary>
    Error Variable => new("The SQL holds a variable. A value is written as @ and its name (@id) in the SQL, and given in Value.", "SqlVariable", 400);

    Task<Error?> IClass.Validate() => Context.App.goal.list.Setup.source.data.Validate(this);

    Task<data.@this?> IClass.Build() => Context.App.goal.list.Setup.source.data.Build(this);
}
