namespace app.module.db.touch.table;

/// <summary>What a statement does to one table: the columns it reads, inserts into, updates and deletes from. Null for what it
/// doesn't do, and none for a read that only counts the rows.</summary>
public sealed class @this(schema.table.@this table)
{
    /// <summary>The table, with every column it has.</summary>
    public schema.table.@this Table { get; } = table;

    /// <summary>The columns it reads.</summary>
    public IReadOnlyCollection<string>? Read { get; init; }

    /// <summary>The columns it gives a value in a new row.</summary>
    public IReadOnlyCollection<string>? Insert { get; init; }

    /// <summary>The columns it changes.</summary>
    public IReadOnlyCollection<string>? Update { get; init; }

    /// <summary>The columns of the rows it takes out: every one there is.</summary>
    public IReadOnlyCollection<string>? Delete { get; init; }

    /// <summary>Whether it selects from it: a select in the statement reads it. A statement that only looks for its rows
    /// (<c>where id = @id</c>) reads it and selects nothing.</summary>
    public bool IsSelected { get; init; }

    /// <summary>Whether it names <paramref name="column"/>, for anything it does.</summary>
    public bool Has(string column) => Word.Any(word => word.Column.Contains(column, StringComparer.OrdinalIgnoreCase));

    /// <summary>Whether it reads every column.</summary>
    public bool IsWhole => Read is { } read && IsEvery(read);

    /// <summary>What it does, a word and its columns, <c>*</c> for every one of them. They come in the same order whatever
    /// order the SQL has them in.</summary>
    internal IEnumerable<(string Name, IReadOnlyList<string> Column)> Written
        => Word.Select(word => (word.Name, (IReadOnlyList<string>)(IsEvery(word.Column) ? ["*"]
            : [.. Table.Column.Select(column => column.Name).Where(name => word.Column.Contains(name, StringComparer.OrdinalIgnoreCase))])));

    private IEnumerable<(string Name, IReadOnlyCollection<string> Column)> Word
    {
        get
        {
            if (Read != null) yield return ("read", Read);
            if (Insert != null) yield return ("insert", Insert);
            if (Update != null) yield return ("update", Update);
            if (Delete != null) yield return ("delete", Delete);
        }
    }

    private bool IsEvery(IReadOnlyCollection<string> column)
        => Table.Column.All(each => column.Contains(each.Name, StringComparer.OrdinalIgnoreCase));
}
