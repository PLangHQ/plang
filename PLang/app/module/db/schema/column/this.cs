namespace app.module.db.schema.column;

/// <summary>A column of a table, as its database has it: its name, and its type in the database's own word, empty when it
/// has none.</summary>
public sealed record @this(string Name, string Type);
