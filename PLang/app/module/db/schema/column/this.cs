namespace app.module.db.schema.column;

/// <summary>A column of a table, as its database has it: its name, and its type in the database's own word, empty when it
/// has none.</summary>
public sealed record @this(string Name, string Type)
{
    /// <summary>Whether the database works its value out from the row's others.</summary>
    public bool IsComputed { get; init; }

    /// <summary>Whether the database keeps its value. One that is worked out may be so each time it is read, and then nobody
    /// is told what it was.</summary>
    public bool IsStored { get; init; } = true;
}
