using allow = global::app.module.db.code.sqlite.allow;
using connection = global::app.module.db.code.sqlite.connection.@this;
using context = global::app.actor.context.@this;
using database = global::app.module.db.code.sqlite.@this;
using dict = global::app.type.item.dict.@this;
using Place = global::app.type.item.path.file.place.@this;
using table = global::app.type.table.@this;

namespace PLang.Tests.App.Modules.db;

/// <summary>An app of a test's own with a database in it, in memory or in a file of the app's.</summary>
internal sealed class Opened : IAsyncDisposable
{
    // a list for what a test sets up: whatever it says is done
    internal sealed record everything : allow.@this
    {
        public override string Name => "everything";
        protected override bool Names(allow.act.@this act, allow.act.@this? first) => true;
    }

    // a select's list that counts the selects it's asked about: once each time a statement of one is prepared
    internal sealed record counting(List<int> Asked) : allow.select
    {
        protected override bool Names(allow.act.@this act, allow.act.@this? first)
        {
            if (act.Code == SQLitePCL.raw.SQLITE_SELECT) Asked.Add(act.Code);
            return base.Names(act, first);
        }
    }

    internal global::app.@this App { get; } = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-db-" + System.Guid.NewGuid().ToString("N")[..8]));

    internal database Database { get; private set; } = null!;

    internal context User => App.actor.list.User.Context;

    internal static Task<Opened> Memory()
    {
        var opened = new Opened();
        opened.Database = new database(opened.User, new global::app.module.db.code.sqlite.id.@this());
        return Task.FromResult(opened);
    }

    internal static async Task<Opened> File()
    {
        var opened = new Opened();
        opened.Database = new database(await opened.Asked("sub/shop.sqlite"), false, opened.User, new global::app.module.db.code.sqlite.id.@this());
        await opened.Database.Make(opened.User);
        return opened;
    }

    internal static Task<Opened> In(string medium) => medium == "file" ? File() : Memory();

    internal string At(string file) => System.IO.Path.Combine(App.filesystem.root.Absolute, file);

    // the place the gate says yes to writing
    internal async Task<Place> Asked(string file)
        => (Place)(await global::app.type.item.path.@this.Resolve(At(file), User).Authorize(global::app.type.item.path.verb.write, User)).Peek();

    internal dict Values(params (string Name, object? Value)[] values)
        => new(values.ToDictionary(value => value.Name, value => value.Value, StringComparer.OrdinalIgnoreCase), App.type.list["dict"]);

    internal Task<global::app.data.@this> Run(connection connection, string sql, params (string, object?)[] values)
        => connection.Run(sql, Values(values), new everything(), User);

    // the rows of a select that has to work
    internal async Task<table> Rows(connection connection, string sql, params (string, object?)[] values)
        => await Table(await Run(connection, sql, values));

    internal static async Task<table> Table(global::app.data.@this answer)
    {
        await answer.IsSuccess();
        return (table)answer.Peek();
    }

    // what one column of one row is, as C# has it
    internal async Task<object?> Cell(connection connection, string sql, params (string, object?)[] values)
        => ((dict)(await Rows(connection, sql, values)).First(User)!.Peek()).Entries(User).First().Peek().Clr<object>();

    // whatever the object keeps by that name
    internal static object? Field(object holder, string name)
        => holder.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(holder);

    // the databases that are open, by their names
    internal static System.Collections.Concurrent.ConcurrentDictionary<string, global::app.module.db.code.sqlite.@this> Databases(object sqlite)
        => (System.Collections.Concurrent.ConcurrentDictionary<string, global::app.module.db.code.sqlite.@this>)Field(Field(sqlite, "_database")!, "_database")!;

    // what a list keeps its rows in
    internal static object Rows(global::app.type.item.list.@this list)
        => typeof(global::app.type.item.list.@this).GetField("_held", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(list)!;

    internal static object Handle(connection connection) => Field(connection, "_handle")!;

    internal const string Numbers = "with recursive n(x) as (select 1 union all select x + 1 from n)";

    public async ValueTask DisposeAsync()
    {
        Database.Dispose();
        await App.DisposeAsync();
    }
}
