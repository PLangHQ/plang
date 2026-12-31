using System.Reflection;
using global::app.module.db.code;
using global::app.module.db.schema.column;
using data = global::app.data.@this;
using events = global::app.module.db.@event.@this;
using source = global::app.module.db.source.@this;
using table = global::app.module.db.schema.table.@this;
using touch = global::app.module.db.touch.@this;
using static PLang.Tests.App.Modules.db.Program;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// Each database is a class that answers for itself. A small provider written in the test, beside SQLite in one app:
/// no action knows which one it has.
/// </summary>
public class ProviderTests
{
    /// <summary>A database that runs nothing, keeps what it was asked, and says of every statement what it is given to
    /// say.</summary>
    private sealed class Said(string name, touch? touch) : IDatabase, ISchema
    {
        internal List<string> Asked { get; } = [];

        /// <summary>The tables it says it has.</summary>
        internal IReadOnlyList<table> Has { get; init; } = [];

        /// <summary>What it tells an event of a step.</summary>
        internal Func<global::app.module.db.ISql, events, Task>? Tell { get; init; }

        private async Task<data> Ask(global::app.module.db.ISql action, source source, events? @event = null)
        {
            Asked.Add($"{action.GetType().Name.ToLowerInvariant()} {string.Join('/', source.Part)}");
            if (@event != null && Tell != null) await Tell(action, @event);
            return action.Context.Ok();
        }

        public string Name => name;
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }

        public Task<ISchema> Schema(global::app.goal.@this? setup,IReadOnlyList<global::app.goal.step.action.@this> action, global::app.actor.context.@this context)
            => Task.FromResult<ISchema>(this);
        public Task<IReadOnlyList<table>> Table(global::app.actor.context.@this context) => Task.FromResult(Has);
        public Task<touch> Touch(global::app.module.db.ISql action) => Task.FromResult(touch!);

        public Task<data> Select(global::app.module.db.select action, source source, events? @event) => Ask(action, source, @event);
        public Task<data> Query(global::app.module.db.query action, source source, events? @event) => Ask(action, source, @event);
        public Task<data> Insert(global::app.module.db.insert action, source source, events? @event) => Ask(action, source, @event);
        public Task<data> Upsert(global::app.module.db.upsert action, source source, events? @event) => Ask(action, source, @event);
        public Task<data> Update(global::app.module.db.update action, source source, events? @event) => Ask(action, source, @event);
        public Task<data> Delete(global::app.module.db.delete action, source source, events? @event) => Ask(action, source, @event);
        public Task<data> Execute(global::app.module.db.execute action, source source, events? @event) => Ask(action, source, @event);
        public Task<data> Create(global::app.module.db.create action, source source) => Ask(action, source);
        public Task<data> Alter(global::app.module.db.alter action, source source) => Ask(action, source);
        public Task<data> Drop(global::app.module.db.drop action, source source) => Ask(action, source);
        public global::app.error.@this? Refused(source source) => null;
        public Task<data> Look(source source, global::app.actor.context.@this context)
        {
            Asked.Add($"look {source}");
            return Task.FromResult<data>(context.Ok());
        }
        public Task<global::app.data.@this<global::app.type.item.list.@this>> Setup(source source, global::app.actor.context.@this context) => throw new NotSupportedException();
        public Task<bool> IsThere(source source, global::app.actor.context.@this context) => throw new NotSupportedException();
        public Task<data> Remove(source source, global::app.actor.context.@this context) => throw new NotSupportedException();
    }

    // a program with users/%user.id% on the database `said`, beside its own, in SQLite
    private static async Task<Program> Beside(Said said)
    {
        var program = new Program();
        await program.Goal("/UserTables.goal", Create(Orders));
        await program.Goal("/Setup.goal", Source("users/%user.id%", "UserTables", kind: "other"), Create(Log), Source("shop", "UserTables"));
        await program.Goal("/Start.goal");
        var app = await program.Made();
        app.Code.Register<IDatabase>(said);
        await (await app.Start()).IsSuccess();
        return program;
    }

    // each of them goes to it whole, with the data source and the values of its name; making tables is no step of a goal's,
    // whichever database it is on
    [Test] public async Task TheActions_AskOnlyTheDataSourcesOwnDatabase()
    {
        var said = new Said("other", null);
        await using var program = await Beside(said);

        foreach (var action in new[] { "select", "query", "insert", "upsert", "update", "delete", "execute" })
            await (await program.Run(In("users/5", Sql(action, null, "any words it knows")))).IsSuccess();
        foreach (var action in new[] { "create", "alter", "drop" })
            await Assert.That((await program.Run(In("users/5", Sql(action, null, "any words it knows")))).Error!.Key).IsEqualTo("OutsideSetup");

        await Assert.That(string.Join(",", said.Asked)).IsEqualTo("look users/%user.id%,select users/5,query users/5,insert users/5,upsert users/5,"
            + "update users/5,delete users/5,execute users/5");
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/users"))).IsFalse();
    }

    [Test] public async Task ASqliteDataSourceInTheSameApp_StillGoesToSqlite()
    {
        var said = new Said("other", null);
        await using var program = await Beside(said);
        said.Asked.Clear();

        await (await program.Run(In("shop", Order("hat")), Line("x"))).IsSuccess();

        await Assert.That(program.Ask("shop", "select product from orders")).IsEqualTo("hat");
        await Assert.That(program.Ask("select line from log")).IsEqualTo("x");
        await Assert.That(said.Asked.Count).IsEqualTo(0);
    }

    // it hands over the rows as they are and can't say how they were: whether the value changed isn't known, so each write to
    // the column starts the event
    [Test] public async Task ADatabaseWithNoOldValues_StartsTheEventAtEachWriteToTheColumn_WithNothingOld()
    {
        var people = new table("people", [new("id", "integer"), new("phone", "text")]);
        var said = new Said("other", null)
        {
            Has = [people],
            Tell = async (action, @event) =>
            {
                await @event.Before([new(people) { Update = ["phone"] }]);
                var type = action.Context.App.type.list;
                var column = new global::app.type.table.column.list.@this(
                    [new() { Name = "id", Type = type["number"] }, new() { Name = "phone", Type = type["text"] }], type["row"]);
                @event.Add("people", "update", new(column, [new object?[] { 1L, "555" }], type["table"]));
            },
        };
        await using var program = await Beside(said);
        await program.Goal("/Changed.goal", Set("phone", "%rows.phone%"), Set("old", "%rows!old%"));
        var update = In("users/5", Sql("update", null, "update people set phone = '555'"));

        await program.Does(EventSteps.After("update", "people", "Changed", column: "phone"), update);
        await Assert.That((await program.Has("phone"))?.ToString()).IsEqualTo("555");
        await Assert.That(await program.Has("old")).IsNull();
        await program.Does(Set("phone", "none"), update);

        await Assert.That((await program.Has("phone"))?.ToString()).IsEqualTo("555");
        await Assert.That(program.Error).IsEqualTo("");
    }

    // it can't say which columns a statement touches: the build says so, and the .pr has nothing made up
    [Test]
    public async Task ADatabaseThatCantNameColumns_TheBuildSaysSo()
    {
        await using var built = await Asking(new touch { Table = null });

        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(built.Warning).Contains("ColumnsUnknown");
        await Assert.That(built.Touches("/Start.goal")).IsNull();
    }

    // it can't say what a statement does: the step is refused
    [Test]
    public async Task ADatabaseThatCantSayWhatAStatementDoes_TheStepIsRefused()
    {
        await using var built = await Asking(new touch { IsKnown = false });

        await Assert.That(built.Why("/Start.goal")).Contains("can't say what this SQL does");
    }

    // an app of one db step, on a database that says `touch` of it: in SQLite's place, since that is the kind every app has
    private static Task<Built> Asking(touch touch)
        => new Built
        {
            With = app =>
            {
                app.Code.Register<IDatabase>(new Said("other", touch));
                app.Code.SetDefault<IDatabase>("other");
                app.Code.Remove<IDatabase>("sqlite");
                app.Code.Register<IDatabase>(new Said("sqlite", touch));
            },
        }.Goal("/Setup.goal", "write out 1 => output.write(Data=1)")
            .Goal("/Start.goal", "select name from users => " + Built.Db("select", "select name from users")).Build();
}
