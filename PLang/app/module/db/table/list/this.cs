namespace app.module.db.table.list;

using Source = app.module.db.source.@this;

/// <summary>
/// The tables of the program's databases, by their names: <c>%!db.table["users"]%</c>. Which there are is what the setup goals
/// of its data sources make, so a name that is none of theirs is an error that says those there are. Those of one data source
/// stand for all its tables, when it is asked whether any event is on one of them.
/// </summary>
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    public static string Shape => "object";

    /// <summary>plang keeps it for itself: no step names it as a type.</summary>
    public static bool Internal => true;

    private readonly app.@this _app;
    // each table a step touched, made once: as many as the database has
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, table.@this> _table = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Those of <paramref name="source"/>; of every data source of <paramref name="app"/> when it is null.</summary>
    internal @this(Source? source, app.@this app) : base(app.type.list[typeof(@this)])
    {
        _app = app;
        Source = source;
        IsBound = @event => @event.Item.Has(this);
    }

    /// <summary>The data source they are in; null for all.</summary>
    internal Source? Source { get; }

    /// <summary>Whether an event is on one of them, or on a column in one. Every step on a database asks it, so it is made
    /// once.</summary>
    internal Func<global::app.@event.@this, bool> IsBound { get; }

    /// <summary>The table <paramref name="name"/>, which the database says is there.</summary>
    internal table.@this this[string name] => _table.GetOrAdd(name, static (each, tables) => new(each, tables.Source, [], tables._app), this);

    /// <summary>A name in brackets is a table's.</summary>
    public override async ValueTask<data.@this> Get(data.@this parent, string key, bool isIndex)
    {
        var context = parent.Context;
        try
        {
            var sources = context.App.goal.list.Setup.source;
            // a step that is being built asks what the build knows
            var build = context.call.Step is { } step ? await sources.Build(step) : null;
            var schema = await (build ?? sources).Table(key, context);
            return new data.@this(key, new table.@this(key, Source, schema, context.App), parent: parent);
        }
        catch (global::app.error.AppException missing) { return context.Error(missing.Error); }
    }

    /// <summary>So is one after a dot: they have nothing of their own, and no moments.</summary>
    public override ValueTask<data.@this> Get(data.@this parent, string key) => Get(parent, key, true);

    public override bool IsLeaf => false;

    /// <summary>They are the data source's own, so whoever copies what holds them has the same.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    public override string ToString() => "db.table";

    /// <summary>The module <c>db</c> has them; nothing else is made into them.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, data.@this data)
    {
        if (raw is @this tables) return tables;
        if (raw is global::app.module.@this) return new(null, data.Context.App);
        data.Fail(new Error($"%{data.Name}% is not the tables of the program: those are %!db.table%.", "CreateItemDeclined", 400));
        return null;
    }
}
