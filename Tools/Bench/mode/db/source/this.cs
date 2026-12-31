using PLang.Tests.Shared;
using SQLitePCL;

namespace Bench.mode.db.source;

/// <summary>A database for each user (<c>users/%user.id%</c>, whose setup goal makes two tables and an index): a step on one
/// that is open beside the same on the program's own, what a step ten goals deep costs, the first write and the first read
/// for a user nobody has come for, one that was closed since, and what one that is open holds.</summary>
internal sealed class @this(born.@this born)
{
    private const int Times = 100, Users = 40, Warm = 10;

    internal async Task Run(Action<string> say)
    {
        await using var program = new program.@this(born);
        var insert = program.Insert("insert into orders(id, product) values (@id, @product)", ("product", "%product%"));
        var one = program.One("select * from orders where id = @id", ("id", 1));
        string[] table = ["create table orders(id integer primary key, product text)", "create table line(id integer primary key, place integer, words text)",
            "create index by_place on line(place)"];
        await program.Goal("UserTables", [.. table.Select(sql => program.Step(sql, program.Create(sql)))]);
        await program.Goal("Setup", [program.Step("create data source", program.Source("users/%user%", "UserTables")),
            .. table.Select(sql => program.Step(sql, program.Create(sql)))]);
        await program.Goal("Start");
        await program.Repeated("Insert", Times, insert);
        await program.Repeated("One", Times, one);
        await program.Repeated("InsertIn", Times, program.In("users/%user%", program.Insert("insert into orders(id, product) values (@id, @product)", ("product", "%product%"))));
        await program.Repeated("OneIn", Times, program.In("users/%user%", program.One("select * from orders where id = @id", ("id", 1))));
        await program.Goal("InsertOn", program.Step("set data source", program.On("users/%user%")), program.Step("call", program.Call("Insert")));
        await program.Goal("OneOn", program.Step("set data source", program.On("users/%user%")), program.Step("call", program.Call("One")));
        for (var i = 0; i < 9; i++) await program.Goal($"Deep{i}", program.Step("call", program.Call(i == 8 ? "One" : $"Deep{i + 1}")));
        await program.Goal("First", program.Step("insert", program.In("users/%user%", program.Insert("insert into orders(id, product) values (@id, @product)", ("product", "%product%")))));
        await program.Goal("Read", program.Step("select", program.In("users/%user%", program.One("select * from orders where id = @id", ("id", 1)))));

        await using var app = program.App();
        db.program.@this.Must(await app.Start());
        var context = app.actor.list.User.Context;
        await context.Variable.Set("product", "hat");
        async Task Start(string name) => db.program.@this.Must(await (await db.program.@this.Read(app, name)).Start(context));
        async Task For(object user, string name)
        {
            await context.Variable.Set("user", user);
            await Start(name);
        }

        await For("warm", "InsertIn");
        var warm = System.Diagnostics.Stopwatch.StartNew();
        while (warm.ElapsedMilliseconds < 2000)
            foreach (var name in new[] { "Insert", "InsertIn", "One", "OneIn", "InsertOn", "OneOn" }) await Start(name);

        // a step on one that is open: said in the step, and set above it; beside them the program's own
        foreach (var name in new[] { "Insert", "One" })
            say($"user{name.ToLowerInvariant()}={await cost.@this.Each(() => Start($"{name}In"), Times)}/{await cost.@this.Each(() => Start($"{name}On"), Times)}/"
                + $"{await cost.@this.Each(() => Start(name), Times)}");
        // the way out through ten goals, to find that none is set
        say($"deep={await cost.@this.Each(() => Start("Deep0"), Times)}/{await cost.@this.Each(() => Start("One"), Times)}");

        // the first read and the first write for one nobody has come for
        async Task<cost.@this> Firsts(string who, string goal, int count = Users)
        {
            var costs = new List<cost.@this>();
            for (var i = 0; i < count; i++)
            {
                var first = await cost.@this.Of(() => For($"{who}{i}", goal));
                if (i >= Warm) costs.Add(first);
            }
            return cost.@this.Median(costs);
        }
        say($"firstread={await Firsts("read", "Read")}");
        say($"firstwrite={await Firsts("write", "First")}");

        // what one that is open holds: .NET's memory, SQLite's, and the files
        var (held, native, files) = (heap.@this.Held(), raw.sqlite3_memory_used(), Files());
        await using (var other = program.App())
        {
            db.program.@this.Must(await other.Start());
            var its = other.actor.list.User.Context;
            await its.Variable.Set("product", "hat");
            async Task Open(int user)
            {
                await its.Variable.Set("user", $"open{user}");
                db.program.@this.Must(await (await db.program.@this.Read(other, "First")).Start(its));
            }
            await Open(0);
            (held, native, files) = (heap.@this.Held(), raw.sqlite3_memory_used(), Files());
            for (var i = 1; i <= Users; i++) await Open(i);
            say(FormattableString.Invariant($"open={(heap.@this.Held() - held) * 1024 / Users:F1}_KB/{(raw.sqlite3_memory_used() - native) / 1024.0 / Users:F1}_KB/{(Files() - files) / (double)Users:F1}_files"));
        }

        // a step on one that was closed for the others that came since
        await Firsts("other", "First", 200);
        say($"again={await Firsts("write", "First")}");
    }

    private static int Files() => Directory.Exists("/proc/self/fd") ? Directory.GetFiles("/proc/self/fd").Length : 0;
}
