using Goal = global::app.goal.@this;

namespace Bench.mode.db.step;

/// <summary>Rows 1, 2, 3 and 7: a program's steps on its database in a file, each beside SQLite alone on a file with the
/// same settings; and the same insert and select asked of plang's connection in C#, with no step around them, which says
/// what the action adds and what the connection does.</summary>
internal sealed class @this(born.@this born)
{
    // how many times a goal has its step, so what the goal itself costs is spread over them
    private const int Times = 100, Full = 20;

    internal async Task Run(Action<string> say)
    {
        await using var program = new program.@this(born);
        await Write(program);
        await program.Start();
        using var seeded = new alone.@this(program.Database);
        seeded.Do(db.@this.Filling);
        using var alone = new alone.@this(program.Folder.At("alone.sqlite"));
        alone.Fill();

        await using var app = program.App();
        var heard = new listener.@this();
        heard.Register(app);
        var context = app.actor.list.User.Context;
        await context.Variable.Set("name", "product number 1");
        await context.Variable.Set("price", 0.25m);
        await context.Variable.Set("sold", true);
        await context.Variable.Set("created", DateTimeOffset.UtcNow);
        await context.Variable.Set("loop", Enumerable.Range(0, db.@this.Loop).Select(each => (object?)(long)each).ToList());
        await context.Variable.Set("id", 1L);

        var goal = new Dictionary<string, Goal>();
        foreach (var name in new[] { "Insert", "Bare", "Written", "One", "Loop", "First", "All", "Normal", "Full" })
            goal[name] = await db.program.@this.Read(app, name);
        async Task Start(string name) => db.program.@this.Must(await goal[name].Start(context));

        Task AloneInsert(int times)
        {
            for (var i = 0; i < times; i++) alone.Insert();
            return Task.CompletedTask;
        }

        // .NET compiles what runs often once more, behind, and the whole way from a step to SQLite takes longer to get there
        // than one goal's warm-up: without this the first number measured is twice what it is after
        var warm = System.Diagnostics.Stopwatch.StartNew();
        while (warm.ElapsedMilliseconds < 2000)
            foreach (var name in new[] { "Insert", "One", "Bare", "Written" }) await Start(name);

        // 1: an insert step, and a select of one row by its id
        var id = 0;
        var inserted = await cost.@this.Each(() => Start("Insert"), Times);
        var connected = await Connected(app);
        say($"insert={inserted}/{connected.Insert}/{await cost.@this.Each(() => AloneInsert(Times), Times)}");
        say($"novalue={await cost.@this.Each(() => Start("Bare"), Times)}");
        say($"written={await cost.@this.Each(() => Start("Written"), Times)}");
        var one = await cost.@this.Each(async () =>
        {
            await context.Variable.Set("id", (long)(++id % db.@this.Rows + 1));
            await Start("One");
        }, Times);
        say($"one={one}/{connected.One}/{await cost.@this.Each(() =>
        {
            id++;
            for (var i = 0; i < Times; i++) alone.One(id % db.@this.Rows + 1);
            return Task.CompletedTask;
        }, Times)}");

        // 2: 10,000 inserts in a loop
        var looped = await cost.@this.Each(() => Start("Loop"), 1, warm: 2, rounds: 5);
        say($"loop={looped}/{await cost.@this.Each(() => AloneInsert(db.@this.Loop), 1, warm: 2, rounds: 5)}");

        // 7: an insert with %!db.setting.synchronous% normal, and full
        var normal = await cost.@this.Each(() => Start("Normal"), Times);
        say($"normal={cost.@this.Time(normal.Us)}/{cost.@this.Time((await cost.@this.Each(() => AloneInsert(Times), Times)).Us)}");
        var full = await cost.@this.Each(() => Start("Full"), Full, warm: 2, rounds: 7);
        alone.Do("pragma synchronous=full");
        say($"full={cost.@this.Time(full.Us)}/{cost.@this.Time((await cost.@this.Each(() => AloneInsert(Full), Full, warm: 2, rounds: 7)).Us)}");
        await Start("Normal");

        // 3: select * of 100,000 rows. The first row is what the program has when its write of it arrives; the goal is what
        // the same two steps cost to their end, where nothing more is asked of the rows
        var firsts = new List<cost.@this>();
        var goals = new List<cost.@this>();
        for (var round = 0; round < 42; round++)
        {
            heard.Listen();
            var whole = await cost.@this.Of(() => Start("First"));
            await context.Variable.Remove("rows");
            // .NET compiles a method once more after its thirtieth call, and each round calls these once
            if (round < 35) continue;
            goals.Add(whole);
            firsts.Add(heard.Heard ?? throw new InvalidOperationException("the first row was never written"));
        }
        say($"first={cost.@this.Median(firsts)}/{await cost.@this.Each(() => { alone.First(); return Task.CompletedTask; }, 1)}");
        say($"firstgoal={cost.@this.Median(goals)}");

        async Task All()
        {
            await Start("All");
            await context.Variable.Remove("rows");
        }
        Task AloneAll()
        {
            foreach (var row in alone.All()) _ = row[1];
            return Task.CompletedTask;
        }
        var all = await cost.@this.Each(All, 1, warm: 2, warmMs: 0, rounds: 5);
        say($"all={all}/{await cost.@this.Each(AloneAll, 1, warm: 2, warmMs: 0, rounds: 5)}");

        await context.Variable.Remove("row");
        await context.Variable.Remove("seen");
        var before = heap.@this.Held();
        await Start("All");
        var weighs = heap.@this.Held() - before;
        var seen = await (await context.Variable.Get("seen")).Value();
        if (seen?.ToString() != $"product number {db.@this.Rows}")
            throw new InvalidOperationException($"the foreach did not come to the last row: {seen}");
        before = heap.@this.Held();
        var rows = alone.All();
        say(FormattableString.Invariant($"weigh={weighs:F1}_MB/{heap.@this.Held() - before:F1}_MB"));
        GC.KeepAlive(rows);
    }

    private static async Task Write(program.@this program)
    {
        await program.Goal("Setup",
            program.Step("create product", program.Create($"create table product {alone.@this.Table}")),
            program.Step("create bought", program.Create($"create table bought {alone.@this.Table}")));
        await program.Goal("Start");
        var insert = program.Insert("insert into bought(id, name, price, sold, created) values (@id, @name, @price, @sold, @created)",
            ("name", "%name%"), ("price", "%price%"), ("sold", "%sold%"), ("created", "%created%"));
        await program.Repeated("Insert", Times, insert);
        // the insert's parts: with no Value, and with its four values written in the step, not held in variables
        await program.Repeated("Bare", Times, program.Insert("insert into bought(id, name) values (@id, 'product number 1')"));
        await program.Repeated("Written", Times, program.Insert("insert into bought(id, name, price, sold, created) values (@id, @name, @price, @sold, @created)",
            ("name", "product number 1"), ("price", 0.25m), ("sold", true), ("created", "2026-12-29 10:00:00")));
        await program.Repeated("One", Times, program.One("select * from product where id = @id", ("id", "%id%")));
        await program.Goal("Loop", program.Step("foreach, insert", program.Foreach("loop", "each"), insert));
        await program.Goal("First",
            program.Step("select all", program.Select("select * from product"), program.Set("rows", "%!data%")),
            program.Step("write the first", program.Write("%rows[0].name%")));
        await program.Goal("All",
            program.Step("select all", program.Select("select * from product"), program.Set("rows", "%!data%")),
            program.Step("foreach, set", program.Foreach("rows", "row"), program.Set("seen", "%row.name%")));
        foreach (var (name, synchronous, times) in new[] { ("Normal", "normal", Times), ("Full", "full", Full) })
            await program.Goal(name, [program.Step("set synchronous", program.Set("!db.setting.synchronous", synchronous)),
                .. Enumerable.Range(0, times).Select(at => program.Step($"insert {at}", insert))]);
    }

    // the insert and the select asked of a connection, one taken and given back each time: no step, no action
    private static async Task<(cost.@this Insert, cost.@this One)> Connected(global::app.@this app)
    {
        var context = app.actor.list.User.Context;
        // the program's database is in the app's stores: the app opens it, as the database's own code does
        var file = new global::app.module.db.source.@this(context).File;
        var allowed = await file.Authorize(global::app.type.item.path.verb.write, app.actor.list.System.Context);
        db.program.@this.Must(allowed);
        using var database = new global::app.module.db.code.sqlite.@this((global::app.type.item.path.file.place.@this)allowed.Peek(), context,
            new global::app.module.db.code.sqlite.id.@this());
        var type = app.type.list;
        global::app.type.table.column.list.@this Column(params string[] name)
            => new(name.Select(each => new global::app.type.property.@this { Name = each, Type = type["item"] }), type["row"]);
        var bought = Column("id", "name", "price", "sold", "created");
        var product = Column("id");
        var everything = new everything();
        long id = 1L << 40;

        async Task Ask(string sql, global::app.type.item.dict.@this value)
        {
            using var connection = await database.connection.Take(context);
            var answer = await connection.Run(sql, value, everything, context);
            db.program.@this.Must(answer);
            if (answer.Peek() is global::app.type.table.@this table && table.First(context) == null)
                throw new InvalidOperationException("no such row");
        }

        var insert = await cost.@this.Each(async () =>
        {
            for (var i = 0; i < Times; i++)
                await Ask("insert into bought values (@id, @name, @price, @sold, @created)",
                    bought.Row([++id, "product number 1", 0.25, 1L, "2026-12-29 10:00:00"]));
        }, Times);
        var one = await cost.@this.Each(async () =>
        {
            for (var i = 0; i < Times; i++) await Ask("select * from product where id = @id", product.Row([++id % db.@this.Rows + 1]));
        }, Times);
        return (insert, one);
    }

    // a statement may do anything here: what each action may do is not what is measured
    private sealed record everything : global::app.module.db.code.sqlite.allow.@this
    {
        public override string Name => "everything";
        protected override bool Names(global::app.module.db.code.sqlite.allow.act.@this act,
            global::app.module.db.code.sqlite.allow.act.@this? first) => true;
    }
}
