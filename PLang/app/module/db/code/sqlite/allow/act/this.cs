using raw = SQLitePCL.raw;

namespace app.module.db.code.sqlite.allow.act;

/// <summary>
/// One thing a statement is about to do, as SQLite says it: its code for it, the names it is done to, and the database it
/// is done in (<c>main</c>, <c>temp</c>, or none said). The names are the ones SQLite has worked out, never the SQL's text.
/// </summary>
public readonly record struct @this(int Code, string? First, string? Second, string? Database)
{
    /// <summary>Whether it is done in the program's own database: named so, or no database said and no temporary table named.</summary>
    public bool IsMain => Database == "main" || (Database == null && First?.StartsWith("sqlite_temp", StringComparison.OrdinalIgnoreCase) != true);

    /// <summary>Whether it is done to SQLite's own list of what the database holds.</summary>
    public bool IsMaster => string.Equals(First, "sqlite_master", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether it calls a function that only works a value out. The two that don't reach past the database: one
    /// loads a file as code, one gives an address.</summary>
    public bool IsPlain => Code == raw.SQLITE_FUNCTION && Second?.ToLowerInvariant() is not (null or "load_extension" or "fts3_tokenizer");

    /// <summary>Whether it is done to the table of what Setup has run (<see cref="mark.list.@this.Table"/>), whatever it is.</summary>
    public bool IsMark => IsMarks(First) || Code switch
    {
        raw.SQLITE_CREATE_INDEX or raw.SQLITE_CREATE_TEMP_INDEX or raw.SQLITE_CREATE_TRIGGER or raw.SQLITE_CREATE_TEMP_TRIGGER
            or raw.SQLITE_DROP_INDEX or raw.SQLITE_DROP_TEMP_INDEX or raw.SQLITE_DROP_TRIGGER or raw.SQLITE_DROP_TEMP_TRIGGER
            or raw.SQLITE_ALTER_TABLE or raw.SQLITE_PRAGMA => IsMarks(Second),
        _ => false,
    };

    private bool IsMarks(string? table) => string.Equals(table, mark.list.@this.Table, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether it makes a table, a view or an index.</summary>
    public bool IsMaking => Code is raw.SQLITE_CREATE_TABLE or raw.SQLITE_CREATE_VIEW or raw.SQLITE_CREATE_INDEX;

    /// <summary>Whether it reads the values of a list, given as its json.</summary>
    public bool IsListed => Code == raw.SQLITE_READ && string.Equals(First, "json_each", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// What it does, in words:<c>alter the table users</c>. SQLite asks about its own list first when something is made
    /// or dropped, before it names the thing, so a write there is said as what it is for.
    /// </summary>
    public override string ToString() => Code switch
    {
        raw.SQLITE_INSERT when IsMaster => "make a table, an index, a view or a trigger",
        raw.SQLITE_DELETE when IsMaster => "drop a table, an index, a view or a trigger",
        raw.SQLITE_UPDATE when IsMaster => "change a table, an index, a view or a trigger",
        raw.SQLITE_SELECT => "select",
        raw.SQLITE_RECURSIVE => "select recursively",
        raw.SQLITE_READ => $"read {First}",
        raw.SQLITE_INSERT => $"insert into {First}",
        raw.SQLITE_UPDATE => $"update {First}",
        raw.SQLITE_DELETE => $"delete from {First}",
        raw.SQLITE_CREATE_TABLE => $"create the table {First}",
        raw.SQLITE_CREATE_TEMP_TABLE => $"create the temporary table {First}",
        raw.SQLITE_CREATE_INDEX or raw.SQLITE_CREATE_TEMP_INDEX => $"create the index {First}",
        raw.SQLITE_CREATE_VIEW or raw.SQLITE_CREATE_TEMP_VIEW => $"create the view {First}",
        raw.SQLITE_CREATE_TRIGGER or raw.SQLITE_CREATE_TEMP_TRIGGER => $"create the trigger {First}",
        raw.SQLITE_CREATE_VTABLE => $"create the virtual table {First}",
        raw.SQLITE_DROP_TABLE or raw.SQLITE_DROP_TEMP_TABLE or raw.SQLITE_DROP_VTABLE => $"drop the table {First}",
        raw.SQLITE_DROP_INDEX or raw.SQLITE_DROP_TEMP_INDEX => $"drop the index {First}",
        raw.SQLITE_DROP_VIEW or raw.SQLITE_DROP_TEMP_VIEW => $"drop the view {First}",
        raw.SQLITE_DROP_TRIGGER or raw.SQLITE_DROP_TEMP_TRIGGER => $"drop the trigger {First}",
        raw.SQLITE_ALTER_TABLE => $"alter the table {Second}",
        raw.SQLITE_REINDEX => $"build the index {First} again",
        raw.SQLITE_ANALYZE => $"analyze {First}",
        raw.SQLITE_PRAGMA => $"use the pragma {First}",
        raw.SQLITE_FUNCTION => $"call the function {Second}",
        raw.SQLITE_TRANSACTION or raw.SQLITE_SAVEPOINT => "begin or end a transaction",
        raw.SQLITE_ATTACH => "open another database",
        raw.SQLITE_DETACH => "let go of another database",
        _ => $"do what SQLite calls {Code}",
    };
}
