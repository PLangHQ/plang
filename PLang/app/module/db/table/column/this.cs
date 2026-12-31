namespace app.module.db.table.column;

using Tables = app.module.db.table.list.@this;

/// <summary>
/// A column of a table: what an event on its values is bound to (<c>%!db.table["users"].column["phone"].on.update%</c>). It is
/// updated when its value changes, and selected when a step reads it.
/// </summary>
[global::app.Attributes.PlangType("db.column"), global::app.Attributes.Events("update", "select")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, global::app.module.on.IRefusing
{
    public static string Shape => "object";

    /// <summary>plang keeps it for itself: no step names it as a type.</summary>
    public static bool Internal => true;

    /// <summary>Its name, as whoever asks for it writes it.</summary>
    [Out, Store] public string Name { get; }

    /// <summary>The table it is in.</summary>
    [Out, Store] public table.@this Table { get; }

    // whether the database works its value out
    private readonly bool _isComputed;

    internal @this(string name, bool isComputed, table.@this table, global::app.type.@this type) : base(type)
    {
        Name = name;
        Table = table;
        _isComputed = isComputed;
    }

    /// <summary>An event on it runs for the column by its name in the same table. It also has the columns of that table, and the
    /// tables of a data source it may be in, so whether a step can start any event is one question.</summary>
    internal override bool Has(global::app.type.item.@this item) => item switch
    {
        @this column => Is(column.Name) && Table.Has(column.Table),
        list.@this columns => Table.Has(columns.Table),
        Tables tables => Table.Has(tables),
        _ => false,
    };

    // Whether `name` names it: capitals make no other column.
    private bool Is(string name) => string.Equals(Name, name, StringComparison.OrdinalIgnoreCase);

    /// <summary>It has the two moments its values come to; the ones every other item has too, it never comes to. What it will be
    /// isn't known before the statement has run when the database works it out, so nothing is bound before an update of one like
    /// that.</summary>
    public Error? Refused(string moment, global::app.@event.When when) => moment.ToLowerInvariant() switch
    {
        "update" when _isComputed && when == global::app.@event.When.before
            => new($"The column {Name} of {Table.Name} is worked out by the database, so nobody knows before an update whether it changes. "
                + "Bind the event after the update, or before an update of a column it is worked out from.", "EventRefused", 400),
        "update" or "select" => null,
        _ => new($"The column {Name} of {Table.Name} has no {moment}: an event is on update or select of it.", "EventRefused", 400),
    };

    public override bool Equals(object? other) => other is @this column && Is(column.Name) && Table.Equals(column.Table);

    public override int GetHashCode() => HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(Name), Table);

    public override bool IsLeaf => false;

    /// <summary>It never changes, so whoever copies what holds it has the same one.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    public override string ToString() => $"{Table}.{Name}";

    /// <summary>A column passes through, and a saved event's own is read back; anything else is none.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, data.@this data)
    {
        if (raw is @this column) return column;
        var context = data.Context;
        if (raw is dict row && row.Get("name", context)?.Peek().RawText is { } name && row.Get("table", context) is { } its
            && global::app.module.db.table.@this.Create(its.Peek(), null, data) is { } table)
            return new(name, false, table, context.App.type.list[typeof(@this)]);
        if (data.Error == null)
            data.Fail(new Error($"%{data.Name}% is no column of a table: one is reached by its name, %!db.table[\"users\"].column[\"phone\"]%.", "CreateItemDeclined", 400));
        return null;
    }
}
