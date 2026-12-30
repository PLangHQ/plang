using Place = app.type.item.path.file.place.@this;

namespace app.module.db.code.sqlite;

/// <summary>
/// A database in SQLite: in memory, its own, which no other reaches; or in a file. It answers for itself; what asks it
/// never knows which kind of database it is.
/// </summary>
public sealed class @this : IDisposable
{
    private readonly medium.@this _medium;

    /// <summary>The database's connections: the ones nobody is using.</summary>
    public connection.list.@this connection { get; }

    /// <summary>One in memory, there as long as a connection to it is.</summary>
    public @this(actor.context.@this context) : this(new medium.memory(), context) { }

    /// <summary>The one in the file at <paramref name="place"/>, where the gate said yes to writing.</summary>
    internal @this(Place place, actor.context.@this context) : this(new medium.file(place, context), context) { }

    private @this(medium.@this medium, actor.context.@this context)
    {
        _medium = medium;
        connection = new connection.list.@this(medium, context);
    }

    /// <summary>Makes the database when it isn't there: only this does, so nothing that reads one makes it.</summary>
    internal Task Make() => _medium.Make();

    public void Dispose() => connection.Dispose();
}
