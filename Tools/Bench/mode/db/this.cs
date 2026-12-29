using allow = global::app.module.db.code.sqlite.allow;
using connection = global::app.module.db.code.sqlite.connection.@this;
using database = global::app.module.db.code.sqlite.@this;

namespace Bench.mode.db;

/// <summary>What a database costs, each number beside the same work done by SQLite alone in this process
/// (<see cref="alone"/>): an insert and a select of one row by its id (a connection taken and given back each time), 10,000
/// inserts in a loop on one connection, and 100,000 rows of five columns, the first of them and all; time and bytes, the
/// median of 9 rounds after 5 warm ones, and what all the rows weigh once read. Then what SQLite has no part in: a csv of
/// 20,000 rows, and a <c>where</c> on it.</summary>
internal sealed class @this(setting.@this setting) : mode.@this(setting)
{
    /// <summary>The rows there are to read, and the inserts in a loop.</summary>
    internal const int Rows = 100_000, Loop = 10_000;

    private const int Many = 2000, Warm = 5, Rounds = 9;

    private const string Table = "(id integer primary key, name text, price real, sold boolean, created datetime)";

    // a statement may do anything here: what each action may do is not what is measured
    private sealed class everything : allow.@this
    {
        public override string Name => "everything";
        public override bool Allows(allow.act.@this act) => true;
    }

    private readonly everything _all = new();
    private int _id;

    internal override async Task<int> Run()
    {
        await using var app = Born.Request();
        using var database = new database(app.actor.list.User.Context);
        using var alone = new alone.@this(Table);

        using var connection = database.connection.Take();
        await Do(connection, $"create table product {Table}");
        await Do(connection, $"create table sale {Table}");
        await Do(connection, $"with recursive n(x) as (select 1 union all select x + 1 from n where x < {Rows}) "
            + "insert into product select x, 'product number ' || x, x * 0.25, x % 2, '2026-12-29 10:00:00' from n");

        Said("insert", await Each(Many, async () => { using var taken = database.connection.Take(); await Insert(taken); }),
            await Each(Many, () => { alone.Insert(); return Task.CompletedTask; }));
        Said("one", await Each(Many, async () => { using var taken = database.connection.Take(); await One(taken); }),
            await Each(Many, () => { alone.One(); return Task.CompletedTask; }));
        Said("loop", await Each(1, async () => { for (var i = 0; i < Loop; i++) await Insert(connection); }),
            await Each(1, () => { for (var i = 0; i < Loop; i++) alone.Insert(); return Task.CompletedTask; }));
        var all = await Each(1, () => Do(connection, "select * from product"));
        Said("first", all, await Each(Many, () => { alone.First(); return Task.CompletedTask; }));
        Said("all", all, await Each(1, () => { alone.All(); return Task.CompletedTask; }));
        Say($"weigh=-/{await Weighed(() => Task.FromResult<object>(alone.All())):F1}_MB");

        // a csv read, and those of its rows a field holds in: a ninth of them
        const string price = "7.25";
        var context = app.actor.list.User.Context;
        var text = "id,name,price\n" + string.Concat(Enumerable.Range(0, 20_000).Select(i => $"{i},product number {i},{i % 9}.25\n"));
        var table = (global::app.type.table.@this)global::app.type.table.serializer.csv.Read(text, "csv", context)!;
        Said("csv", await Each(1, () => Task.FromResult(global::app.type.table.serializer.csv.Read(text, "csv", context))));
        Said("where", await Each(1, async () =>
        {
            var kept = await table.Where("price", new("=="), new("", price, context: context), context);
            if (!kept.Success) throw new InvalidOperationException(kept.Error!.Message);
        }));
        return 0;
    }

    private Task Insert(connection connection)
    {
        var id = ++_id;
        return Do(connection, FormattableString.Invariant(
            $"insert into sale values ({id}, 'product number {id}', {id * 0.25}, {id % 2}, '2026-12-29 10:00:00')"));
    }

    private Task One(connection connection) => Do(connection, $"select * from product where id = {_id++ % Rows + 1}");

    private async Task Do(connection connection, string sql)
    {
        var answer = await connection.Run(sql, _all);
        if (!answer.Success) throw new InvalidOperationException(answer.Error!.Message);
    }

    // `name=<plang's>/<SQLite's>`, each its time and its bytes
    private static void Said(string name, (double Us, double Bytes) plang, (double Us, double Bytes) alone)
        => Console.WriteLine($"{name}={Cost(plang)}/{Cost(alone)}");

    // what SQLite has no part in
    private static void Said(string name, (double Us, double Bytes) plang) => Console.WriteLine($"{name}={Cost(plang)}");

    private static string Cost((double Us, double Bytes) cost)
        => FormattableString.Invariant($"{(cost.Us < 1000 ? $"{cost.Us:F1}_us" : $"{cost.Us / 1000:F1}_ms")},_")
            + FormattableString.Invariant($"{(cost.Bytes < 1024 ? $"{cost.Bytes:F0}_B" : cost.Bytes < 1024 * 1024 ? $"{cost.Bytes / 1024:F1}_KB" : $"{cost.Bytes / 1024 / 1024:F1}_MB")}");

    // `work` `count` times a round: the median round's time and its bytes, for one
    private static async Task<(double Us, double Bytes)> Each(int count, Func<Task> work)
    {
        var rounds = new List<(double Us, double Bytes)>();
        for (var round = 0; round < Warm + Rounds; round++)
        {
            var meter = new meter.@this();
            for (var i = 0; i < count; i++) await work();
            var us = meter.Elapsed.TotalMicroseconds;
            if (round >= Warm) rounds.Add((us / count, meter.All / (double)count));
        }
        return rounds.OrderBy(round => round.Us).ElementAt(Rounds / 2);
    }

    // what is held of what `read` answers, in MB
    private static async Task<double> Weighed(Func<Task<object>> read)
    {
        var before = heap.@this.Held();
        var rows = await read();
        var held = heap.@this.Held() - before;
        GC.KeepAlive(rows);
        return held;
    }
}
