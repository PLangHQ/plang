using app.module.code;

namespace app.module.db.code;

/// <summary>A kind of database, found by its name. An action comes to it whole, with the data source it is for, and the
/// kind alone knows how its database is reached and what it can do. A step that an event on a table may be for brings its
/// events: the kind has them run what is before the statement (<see cref="@event.@this.Before"/>), and hands them the rows that
/// were saved (<see cref="@event.@this.Add"/>), with what they were when it can say that. With none, null, it does nothing more
/// than the step asks.</summary>
public interface IDatabase : ICode
{
    /// <summary>The rows the action asks for.</summary>
    Task<data.@this> Select(select action, source.@this source, @event.@this? @event);

    /// <summary>What the action asks that isn't a select's, as a table: what a table is, how a select is read.</summary>
    Task<data.@this> Query(query action, source.@this source, @event.@this? @event);

    /// <summary>The id of the row the action adds; of each, in their order, when it is given a list.</summary>
    Task<data.@this> Insert(insert action, source.@this source, @event.@this? @event);

    /// <summary>The id of the row the action adds, or changes when it is there already; of each when it is given a
    /// list.</summary>
    Task<data.@this> Upsert(upsert action, source.@this source, @event.@this? @event);

    /// <summary>How many rows the action changes.</summary>
    Task<data.@this> Update(update action, source.@this source, @event.@this? @event);

    /// <summary>How many rows the action takes out.</summary>
    Task<data.@this> Delete(delete action, source.@this source, @event.@this? @event);

    /// <summary>How many rows the action adds, changes or takes out.</summary>
    Task<data.@this> Execute(execute action, source.@this source, @event.@this? @event);

    /// <summary>Makes the table, the view or the index the action says, and warns when it is there already.</summary>
    Task<data.@this> Create(create action, source.@this source);

    /// <summary>Changes the table the action says, and warns when a column it adds is there already.</summary>
    Task<data.@this> Alter(alter action, source.@this source);

    /// <summary>Drops the table, the view or the index the action says, and no row of another table; it warns when one still
    /// points to it.</summary>
    Task<data.@this> Drop(drop action, source.@this source);

    /// <summary>The database as the steps of <paramref name="setup"/> make it, a setup goal: what <paramref name="action"/>, of
    /// them, make of an empty one, in their order. It is in memory, and never the app's own. With no <paramref name="setup"/>
    /// it is somebody else's, whose tables aren't known: one it hasn't got is no mistake there.</summary>
    Task<ISchema> Schema(global::app.goal.@this? setup,IReadOnlyList<global::app.goal.step.action.@this> action, actor.context.@this context);

    /// <summary>Why no database of <paramref name="source"/> can be where it says, whoever asks and whatever they are allowed;
    /// null when one can. A build asks it too, so no database is opened for it.</summary>
    Error? Refused(source.@this source);

    /// <summary>Whether the database of <paramref name="source"/> may be where it says, asked for <paramref name="context"/>
    /// as Setup makes the data source: a success, or why not. Nothing is made.</summary>
    Task<data.@this> Look(source.@this source, actor.context.@this context);

    /// <summary>The steps of a setup whose work the database holds, each by its key: a list, empty when there is no
    /// database.</summary>
    Task<data.@this<global::app.type.item.list.@this>> Setup(source.@this source, actor.context.@this context);

    /// <summary>Whether there is a database of <paramref name="source"/> now, asked for <paramref name="context"/>. What stops
    /// that from being known is thrown, as an <see cref="global::app.error.AppException"/>.</summary>
    Task<bool> IsThere(source.@this source, actor.context.@this context);

    /// <summary>Deletes the database of <paramref name="source"/> and everything in it, for <paramref name="context"/>, whose
    /// actor said yes to that: once nobody is on it, and nobody comes to it meanwhile. The next write to it makes a new
    /// one.</summary>
    Task<data.@this> Remove(source.@this source, actor.context.@this context);
}
