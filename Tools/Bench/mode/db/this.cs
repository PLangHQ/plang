using allow = global::app.module.db.code.sqlite.allow;
using connection = global::app.module.db.code.sqlite.connection.@this;
using database = global::app.module.db.code.sqlite.@this;

namespace Bench.mode.db;

/// <summary>What a database costs, each number beside the same work done by SQLite alone in this process
/// (<see cref="alone"/>): an insert and a select of one row by its id (a connection taken and given back each time), 10,000
/// inserts in a loop on one connection, and 100,000 rows of five columns, the first of them and all; time and bytes, the
/// median of 9 rounds after 5 warm ones and half a second, and what all the rows weigh once read. Then the insert,
/// the select and the 10,000 once more, said in a goal's steps (<see cref="step"/>), and what SQLite has no part in: a walk over
/// those rows, a csv of 20,000 rows, a <c>where</c> on it, and a sort of it.</summary>
internal sealed class @this(setting.@this setting) : mode.@this(setting)
{
    /// <summary>The rows there are to read, and the inserts in a loop.</summary>
    internal const int Rows = 100_000, Loop = 10_000;

    private const int Many = 2000, Warm = 5, WarmMs = 500, Rounds = 9;

    private const string Table = "(id integer primary key, name text, price real, sold boolean, created datetime)";

    // a statement may do anything here: what each action may do is not what is measured
    private sealed record everything : allow.@this
    {
        public override string Name => "everything";
        protected override bool Names(allow.act.@this act) => true;
    }

    private readonly everything _all = new();
    private int _id;
    private global::app.actor.context.@this _context = null!;
    // make the values a statement is given, as cheaply as a dict is made: how an action comes by its values isn't measured
    private global::app.type.table.column.list.@this _sale = null!, _product = null!;

    internal override async Task<int> Run()
    {
        await using var app = Born.Request();
        _context = app.actor.list.User.Context;
        _sale = Column("id", "name", "price", "sold", "created");
        _product = Column("id");
        using var database = new database(_context);
        using var alone = new alone.@this(Table);

        using var connection = await database.connection.Take(_context);
        await Do(connection, $"create table product {Table}");
        await Do(connection, $"create table sale {Table}");
        await Do(connection, $"with recursive n(x) as (select 1 union all select x + 1 from n where x < {Rows}) "
            + "insert into product select x, 'product number ' || x, x * 0.25, x % 2, '2026-12-29 10:00:00' from n");

        Said("insert", await Each(Many, async () => { using var taken = await database.connection.Take(_context); await Insert(taken); }),
            await Each(Many, () => { alone.Insert(); return Task.CompletedTask; }));
        Said("one", await Each(Many, async () => { using var taken = await database.connection.Take(_context); await One(taken); }),
            await Each(Many, () => { alone.One(); return Task.CompletedTask; }));
        Said("loop", await Each(1, async () => { for (var i = 0; i < Loop; i++) await Insert(connection); }),
            await Each(1, () => { for (var i = 0; i < Loop; i++) alone.Insert(); return Task.CompletedTask; }));
        // of two rows: what a select has left is read to its end before the next one on the connection, and isn't measured here
        Said("first", await Each(Many, async () => ((global::app.type.table.@this)(await Do(connection, "select * from product limit 2")).Peek()).First(_context)),
            await Each(Many, () => { alone.First(); return Task.CompletedTask; }));
        Said("all", await Each(1, async () => _ = (await Select(connection)).CountRaw),
            await Each(1, () => { alone.All(); return Task.CompletedTask; }));
        var weight = await Weighed(async () => { var rows = await Select(connection); _ = rows.CountRaw; return rows; });
        Say($"weigh={weight:F1}_MB/{await Weighed(() => Task.FromResult<object>(alone.All())):F1}_MB");

        // every row asked for and one of its columns read, as each foreach over them does
        var read = await Select(connection);
        _ = read.CountRaw;
        Said("each", await Each(1, async () => { foreach (var row in read.Items(_context)) await (await row.Get("name")).Value(); }));

        // the same three said in steps
        var step = await db.step.@this.Made(app, Table);
        Said("step", await Each(Many / db.step.@this.Times, step.Insert, db.step.@this.Times));
        Said("stepone", await Each(Many / db.step.@this.Times, step.One, db.step.@this.Times));
        Said("steploop", await Each(1, step.Loop));

        // a csv read, and those of its rows a field holds in: a ninth of them
        const string price = "7.25";
        var context = _context;
        var text = "id,name,price\n" + string.Concat(Enumerable.Range(0, 20_000).Select(i => $"{i},product number {i},{i % 9}.25\n"));
        var table = (global::app.type.table.@this)global::app.type.table.serializer.csv.Read(text, "csv", context)!;
        Said("csv", await Each(1, () => Task.FromResult(global::app.type.table.serializer.csv.Read(text, "csv", context))));
        Said("where", await Each(1, async () =>
        {
            var kept = await table.Where("price", new("=="), new("", price, context: context), context);
            if (!kept.Success) throw new InvalidOperationException(kept.Error!.Message);
        }));
        Said("sort", await Each(1, async () =>
        {
            var sorted = await table.Sort("name", false, context);
            if (!sorted.Success) throw new InvalidOperationException(sorted.Error!.Message);
        }));
        return 0;
    }

    private global::app.type.table.column.list.@this Column(params string[] name)
    {
        var type = _context.App.type.list;
        return new(name.Select(each => new global::app.type.property.@this { Name = each, Type = type["item"] }), type["row"]);
    }

    private Task Insert(connection connection)
    {
        long id = ++_id;
        return Do(connection, "insert into sale values (@id, @name, @price, @sold, @created)",
            _sale.Row([id, $"product number {id}", id * 0.25, id % 2, "2026-12-29 10:00:00"]));
    }

    private async Task One(connection connection)
    {
        var answer = await Do(connection, "select * from product where id = @id", _product.Row([(long)(_id++ % Rows + 1)]));
        if (((global::app.type.table.@this)answer.Peek()).First(_context) == null) throw new InvalidOperationException("no such row");
    }

    private async Task<global::app.type.table.@this> Select(connection connection)
        => (global::app.type.table.@this)(await Do(connection, "select * from product")).Peek();

    private async Task<global::app.data.@this> Do(connection connection, string sql, global::app.type.item.dict.@this? value = null)
    {
        var answer = await connection.Run(sql, value, _all, _context);
        return answer.Success ? answer : throw new InvalidOperationException(answer.Error!.Message);
    }

    // `name=<plang's>/<SQLite's>`, each its time and its bytes
    private static void Said(string name, (double Us, double Bytes) plang, (double Us, double Bytes) alone)
        => Console.WriteLine($"{name}={Cost(plang)}/{Cost(alone)}");

    // what SQLite has no part in
    private static void Said(string name, (double Us, double Bytes) plang) => Console.WriteLine($"{name}={Cost(plang)}");

    private static string Cost((double Us, double Bytes) cost)
        => FormattableString.Invariant($"{(cost.Us < 1000 ? $"{cost.Us:F1}_us" : $"{cost.Us / 1000:F1}_ms")},_")
            + FormattableString.Invariant($"{(cost.Bytes < 1024 ? $"{cost.Bytes:F0}_B" : cost.Bytes < 1024 * 1024 ? $"{cost.Bytes / 1024:F1}_KB" : $"{cost.Bytes / 1024 / 1024:F1}_MB")}");

    // `work`, which does its thing `times` times, `count` times a round: the median round's time and its bytes, for one
    private static async Task<(double Us, double Bytes)> Each(int count, Func<Task> work, int times = 1)
    {
        var rounds = new List<(double Us, double Bytes)>();
        // warm by the clock too: .NET compiles what runs often once more, behind, a tenth of a second after it got busy
        var warm = System.Diagnostics.Stopwatch.StartNew();
        for (var round = 0; rounds.Count < Rounds; round++)
        {
            var meter = new meter.@this();
            for (var i = 0; i < count; i++) await work();
            var us = meter.Elapsed.TotalMicroseconds;
            if (round >= Warm && warm.ElapsedMilliseconds > WarmMs) rounds.Add((us / count / times, meter.All / (double)count / times));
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
