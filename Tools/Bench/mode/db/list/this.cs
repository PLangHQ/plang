using Goal = global::app.goal.@this;

namespace Bench.mode.db.list;

/// <summary>An <c>update</c> step, and a list of <see cref="db.@this.Loop"/> rows written by one step, into a table with no
/// foreign key and into one with two, each beside SQLite alone doing the same work in one transaction.</summary>
internal sealed class @this(born.@this born)
{
    private const int Times = 100;
    private const string Columns = "name, price, sold, created";

    internal async Task Run(Action<string> say)
    {
        await using var program = new program.@this(born);
        await Write(program);
        await program.Start();
        using var alone = new alone.@this(program.Folder.At("alone.sqlite"));
        alone.Fill();
        foreach (var sql in Schema) alone.Do(sql);
        using var seeded = new alone.@this(program.Database);
        seeded.Do(db.@this.Filling);
        foreach (var one in new[] { seeded, alone }) one.Do(Pointed);

        await using var app = program.App();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("rows", Enumerable.Range(0, db.@this.Loop).Select(each => (object?)new Dictionary<string, object?>
        {
            ["name"] = "product number 1", ["price"] = 0.25m, ["sold"] = true, ["created"] = "2026-12-29 10:00:00", ["buyer"] = 1L, ["maker"] = 1L,
        }).ToList());
        await context.Variable.Set("price", 0.25m);
        await context.Variable.Set("id", 1L);

        var goal = new Dictionary<string, Goal>();
        foreach (var name in new[] { "Update", "List", "Keyed" }) goal[name] = await db.program.@this.Read(app, name);
        async Task Start(string name) => db.program.@this.Must(await goal[name].Start(context));

        var warm = System.Diagnostics.Stopwatch.StartNew();
        while (warm.ElapsedMilliseconds < 2000) await Start("Update");

        var id = 0;
        var updated = await cost.@this.Each(async () =>
        {
            await context.Variable.Set("id", (long)(++id % db.@this.Rows + 1));
            await Start("Update");
        }, Times);
        say($"update={updated}/{await cost.@this.Each(() =>
        {
            id++;
            for (var i = 0; i < Times; i++) alone.Change("update product set price = @price where id = @id", 0.25, id % db.@this.Rows + 1);
            return Task.CompletedTask;
        }, Times)}");

        foreach (var (key, name, table, keyed) in new[] { ("listed", "List", "bought", false), ("keyed", "Keyed", "sale", true) })
        {
            var plang = await cost.@this.Each(() => Start(name), 1, warm: 2, rounds: 7);
            var sqlite = await cost.@this.Each(() => { alone.List(table, keyed, db.@this.Loop); return Task.CompletedTask; }, 1, warm: 2, rounds: 7);
            say($"{key}={plang}/{sqlite}");
        }
    }

    private static readonly string[] Schema =
    [
        "create table buyer(id integer primary key, name text)",
        "create table maker(id integer primary key, name text)",
        "create table sale(id integer primary key, name text, price real, sold boolean, created datetime, "
            + "buyer integer references buyer(id), maker integer references maker(id))",
    ];

    private const string Pointed = "insert into buyer values (1, 'a'); insert into maker values (1, 'a')";

    private static async Task Write(program.@this program)
    {
        await program.Goal("Setup",
            [program.Step("create product", program.Create($"create table product {alone.@this.Table}")),
             program.Step("create bought", program.Create($"create table bought {alone.@this.Table}")),
             .. Schema.Select((sql, at) => program.Step($"create {at}", program.Create(sql)))]);
        await program.Goal("Start");
        await program.Repeated("Update", Times, program.Update("update product set price = @price where id = @id",
            ("price", "%price%"), ("id", "%id%")));
        await program.Goal("List", program.Step("insert the list", program.List(
            $"insert into bought(id, {Columns}) values (@id, @name, @price, @sold, @created)", "%rows%", Columns)));
        await program.Goal("Keyed", program.Step("insert the list into a table with two keys", program.List(
            $"insert into sale(id, {Columns}, buyer, maker) values (@id, @name, @price, @sold, @created, @buyer, @maker)", "%rows%",
            Columns + ", buyer, maker")));
    }
}
