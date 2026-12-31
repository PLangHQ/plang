namespace app.module.db.schema.table;

/// <summary>A table a database has, or a view: its name and its columns, in their order.</summary>
public sealed record @this(string Name, IReadOnlyList<column.@this> Column)
{
    /// <summary>What it is, in words an error says: <c>users has id, name</c>.</summary>
    public string Sentence => $"{Name} has {string.Join(", ", Column.Select(column => column.Name))}";
}
