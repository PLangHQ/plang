namespace app.module.db.table;

using Schema = app.module.db.schema.table.@this;
using Source = app.module.db.source.name.@this;

/// <summary>
/// A table of a database, by its name: what an event on its rows is bound to (<c>%!db.table["users"].on.insert%</c>). With no
/// data source it is the table by that name of every one that has it. One that a step touches says the data source, as Setup
/// writes it and never with the values in its name: an actor keeps a list for each thing it is asked about, and each user would
/// have one.
/// </summary>
[global::app.Attributes.PlangType("db.table"), global::app.Attributes.Events("insert", "update", "delete", "select")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, global::app.module.on.IRefusing
{
    public static string Shape => "object";

    /// <summary>plang keeps it for itself: no step names it as a type.</summary>
    public static bool Internal => true;

    /// <summary>Its name, as whoever asks for it writes it.</summary>
    [Out, Store] public string Name { get; }

    /// <summary>The data source it is in, by the name Setup writes; null for every one that has it. A saved event keeps it, so it
    /// is on that one's table when it is read back.</summary>
    [Store] public Source? Source { get; }

    // the app whose data source that is
    private readonly app.@this _app;

    /// <summary>The table <paramref name="name"/> of the data source <paramref name="source"/> of <paramref name="app"/>, or of every
    /// one it has. <paramref name="schema"/> is what is known of it: one for each data source that has it, and none where that
    /// isn't known.</summary>
    internal @this(string name, Source? source, IReadOnlyList<Schema> schema, app.@this app) : base(app.type.list[typeof(@this)])
    {
        Name = name;
        Source = source;
        _app = app;
        column = new(this, schema, app);
    }

    /// <summary>Its columns: <c>%!db.table["users"].column["phone"]%</c>.</summary>
    [global::app.LlmBuilder]
    public column.list.@this column { get; }

    /// <summary>An event on it runs for the table by its name, in the data source it says or in any. It also has the tables of a
    /// data source it may be in, so whether a step can start any event is one question.</summary>
    internal override bool Has(global::app.type.item.@this item) => item switch
    {
        @this table => Is(table.Name) && (Source == null || IsIn(table.Source, table._app)),
        list.@this tables => Source == null || IsIn(tables.Source?.Name, tables.App),
        _ => false,
    };

    /// <summary>It has the four moments its rows come to; the ones every other item has too, it never comes to.</summary>
    public Error? Refused(string moment, global::app.@event.When when) => moment.ToLowerInvariant() is "insert" or "update" or "delete" or "select" ? null
        : new($"The table {Name} has no {moment}: an event is on insert, update, delete or select of it.", "EventRefused", 400);

    // Whether `name` names it: capitals make no other table.
    private bool Is(string name) => string.Equals(Name, name, StringComparison.OrdinalIgnoreCase);

    // Whether `source` of `app` is the one it says; with none said, whether none is.
    private bool IsIn(Source? source, app.@this app) => Source == null ? source == null : ReferenceEquals(_app, app) && Source.Key == source?.Key;

    public override bool Equals(object? other) => other is @this table && Is(table.Name) && IsIn(table.Source, table._app);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Name);

    public override bool IsLeaf => false;

    /// <summary>It never changes, so whoever copies what holds it has the same one.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    public override string ToString() => Name;

    /// <summary>A table passes through, and a saved event's own is read back; anything else is none.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, data.@this data)
    {
        if (raw is @this table) return table;
        var context = data.Context;
        if (raw is dict row && row.Get("name", context)?.Peek().RawText is { } name)
        {
            if (row.Get("source", context)?.Peek() is not { IsNull: false } source) return new(name, null, [], context.App);
            // one that is no name is refused: the table of every data source is another
            return Source.Create(source, null, data) is { } its ? new(name, its, [], context.App) : null;
        }
        data.Fail(new Error($"%{data.Name}% is no table of a database: one is reached by its name, %!db.table[\"users\"]%.", "CreateItemDeclined", 400));
        return null;
    }
}
