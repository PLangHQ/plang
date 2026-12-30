using SQLitePCL;

namespace app.module.db.code.sqlite.medium;

/// <summary>A database in memory: its own, which no other reaches, and which lives as long as a connection to it.</summary>
internal sealed class memory : @this
{
    private readonly string _name = $"file:/db-{Guid.NewGuid():N}?vfs=memdb";

    internal override bool IsJournaled => false;

    internal override ValueTask<sqlite3> Open(actor.context.@this context)
        => new(Open(_name, raw.SQLITE_OPEN_READWRITE | raw.SQLITE_OPEN_CREATE | raw.SQLITE_OPEN_URI));

    /// <summary>It is there for whoever opens a connection.</summary>
    internal override ValueTask<bool> IsThere(actor.context.@this context) => new(true);

    internal override Task Make(actor.context.@this context) => Task.CompletedTask;
}
