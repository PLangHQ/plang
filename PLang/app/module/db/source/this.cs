using app.module.db.code;
using File = app.type.item.path.file.@this;

namespace app.module.db.source;

/// <summary>
/// A data source of the app <paramref name="context"/> runs in: a name, and the database behind it. An action hands itself
/// to it, and it hands the action on to its database, whose kind it finds by name and never asks about.
/// </summary>
public sealed partial class @this(actor.context.@this context)
{
    /// <summary>Its name. The program's own database is <c>data</c>.</summary>
    public string Name => "data";

    /// <summary>The kind of its database.</summary>
    public string Kind => "sqlite";

    /// <summary>Where its database lies, when it lies in a file.</summary>
    public File File => (File)context.App.filesystem.store.Combine(".db").Combine(Name).Combine($"{Name}.{Kind}");

    /// <summary>Whether its database is in memory: a test's app keeps nothing on disk.</summary>
    internal bool IsMemory => context.App.Mode.Value == Mode.Test;

    /// <summary>The test its app runs in, whose apps share what they keep; null when there is none.</summary>
    internal global::app.test.node.@this? Test => ((global::app.origin.@this)context.App.actor.list.System).Test;

    /// <summary>The app it is of.</summary>
    internal app.@this App => context.App;

    /// <summary>The app it is of, as itself: what is the app's own is opened by the app.</summary>
    internal actor.context.@this System => context.App.actor.list.System.Context;

    internal Task<data.@this> Select(select action) => Do(action, database => database.Select(action, this));

    internal Task<data.@this> Query(query action) => Do(action, database => database.Query(action, this));

    internal Task<data.@this> Insert(insert action) => Do(action, database => database.Insert(action, this));

    internal Task<data.@this> Upsert(upsert action) => Do(action, database => database.Upsert(action, this));

    internal Task<data.@this> Update(update action) => Do(action, database => database.Update(action, this));

    internal Task<data.@this> Delete(delete action) => Do(action, database => database.Delete(action, this));

    internal Task<data.@this> Execute(execute action) => Do(action, database => database.Execute(action, this));

    internal Task<data.@this> Create(create action) => Do(action, database => database.Create(action, this));

    internal Task<data.@this> Alter(alter action) => Do(action, database => database.Alter(action, this));

    internal Task<data.@this> Drop(drop action) => Do(action, database => database.Drop(action, this));

    /// <summary>The steps of Setup whose work its database holds, each by its key.</summary>
    internal async Task<data.@this<global::app.type.item.list.@this>> Setup()
    {
        var (database, error) = context.App.Code.Get<IDatabase>(Kind);
        return database == null ? context.Error<global::app.type.item.list.@this>(error!) : await database.Setup(this, context);
    }

    private Error Variable => new("The SQL holds a variable. A value is written as @ and its name (@id) in the SQL, and given in Value.", "SqlVariable", 400);

    // SQL with a variable in it would be written by whoever wrote the variable, so it goes to no database.
    private Task<data.@this> Do(ISql action, Func<IDatabase, Task<data.@this>> work)
    {
        if (action.Sql.HasVariable) return Task.FromResult<data.@this>(context.Error(Variable));
        var (database, error) = context.App.Code.Get<IDatabase>(Kind);
        return database == null ? Task.FromResult<data.@this>(context.Error(error!)) : work(database);
    }
}
