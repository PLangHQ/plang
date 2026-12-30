namespace app.module.db;

/// <summary>An action that hands SQL to its data source. A build hands it there too: its SQL is looked at against the tables
/// the data source is made with, and what it touches is written with it.</summary>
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

    /// <summary>Why it is refused as a step of the setup goal of <paramref name="source"/> that says <paramref name="name"/>,
    /// another data source.</summary>
    internal Error Beside(source.@this source, source.name.@this name) => new($"The setup goal of the data source {source} has a step on {name}. "
        + "Its steps are all on its own database: write this one in Setup.", "SetupOutside", 400);

    async Task<Error?> IClass.Validate() => await Context.App.goal.list.Setup.source.Build(Action) is { } build ? await build.Validate(this) : null;

    async Task<data.@this?> IClass.Build() => await Context.App.goal.list.Setup.source.Build(Action) is { } build ? await build.Build(this) : null;
}
