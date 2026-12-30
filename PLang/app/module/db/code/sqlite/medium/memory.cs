using SQLitePCL;

namespace app.module.db.code.sqlite.medium;

/// <summary>A database in memory: its own, which no other reaches, and which lives as long as a connection to it.</summary>
internal class memory : @this
{
    private readonly string _name = $"file:/db-{Guid.NewGuid():N}?vfs=memdb";
    private volatile bool _isMade;

    internal override bool IsJournaled => false;

    internal override bool IsKept => false;

    internal override bool IsKnown => _isMade;

    internal override ValueTask<sqlite3> Open(actor.context.@this context)
        => new(Open(_name, raw.SQLITE_OPEN_READWRITE | raw.SQLITE_OPEN_CREATE | raw.SQLITE_OPEN_URI));

    /// <summary>It is there once somebody made it, as a file is.</summary>
    internal override ValueTask<bool> IsThere(actor.context.@this context) => new(_isMade);

    internal override Task Make(actor.context.@this context)
    {
        _isMade = true;
        return Task.CompletedTask;
    }
}
