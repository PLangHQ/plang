using System.Reflection;
using global::app.module.db.code;
using global::app.module.db.schema.column;
using data = global::app.data.@this;
using source = global::app.module.db.source.@this;
using table = global::app.module.db.schema.table.@this;
using touch = global::app.module.db.touch.@this;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// Each database is a class that answers for itself. A small provider written in the test, beside SQLite in one app:
/// no action knows which one it has.
/// </summary>
public class ProviderTests
{
    /// <summary>A database that runs nothing, and says of every statement what it is given to say.</summary>
    private sealed class Said(string name, touch? touch) : IDatabase, ISchema
    {
        public string Name => name;
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }

        public Task<ISchema> Schema(global::app.goal.@this setup, IReadOnlyList<global::app.goal.step.action.@this> action, global::app.actor.context.@this context)
            => Task.FromResult<ISchema>(this);
        public Task<IReadOnlyList<table>> Table(global::app.actor.context.@this context) => Task.FromResult<IReadOnlyList<table>>([]);
        public Task<touch> Touch(global::app.module.db.ISql action) => Task.FromResult(touch!);

        public Task<data> Select(global::app.module.db.select action, source source) => throw new NotSupportedException();
        public Task<data> Query(global::app.module.db.query action, source source) => throw new NotSupportedException();
        public Task<data> Insert(global::app.module.db.insert action, source source) => throw new NotSupportedException();
        public Task<data> Upsert(global::app.module.db.upsert action, source source) => throw new NotSupportedException();
        public Task<data> Update(global::app.module.db.update action, source source) => throw new NotSupportedException();
        public Task<data> Delete(global::app.module.db.delete action, source source) => throw new NotSupportedException();
        public Task<data> Execute(global::app.module.db.execute action, source source) => throw new NotSupportedException();
        public Task<data> Create(global::app.module.db.create action, source source) => throw new NotSupportedException();
        public Task<data> Alter(global::app.module.db.alter action, source source) => throw new NotSupportedException();
        public Task<data> Drop(global::app.module.db.drop action, source source) => throw new NotSupportedException();
        public Task<global::app.data.@this<global::app.type.item.list.@this>> Setup(source source, global::app.actor.context.@this context) => throw new NotSupportedException();
    }

    [Test] public void TheActions_AskOnlyTheDataSourcesOwnDatabase() => Assert.Fail("Not implemented");

    [Test] public void ASqliteDataSourceInTheSameApp_StillGoesToSqlite() => Assert.Fail("Not implemented");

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
