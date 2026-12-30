using app.module.code;

namespace app.module.db.code;

/// <summary>A kind of database, found by its name. An action comes to it whole, with the data source it is for, and the
/// kind alone knows how its database is reached and what it can do.</summary>
public interface IDatabase : ICode
{
    /// <summary>The rows the action asks for.</summary>
    Task<data.@this> Select(select action, source.@this source);

    /// <summary>The id of the row the action adds.</summary>
    Task<data.@this> Insert(insert action, source.@this source);

    /// <summary>Makes the table, the view or the index the action says, and warns when it is there already.</summary>
    Task<data.@this> Create(create action, source.@this source);

    /// <summary>The steps of Setup whose work the database holds, each by its key: a list, empty when there is no
    /// database.</summary>
    Task<data.@this<global::app.type.item.list.@this>> Setup(source.@this source, actor.context.@this context);
}
