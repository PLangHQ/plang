namespace Bench.mode.db.request;

/// <summary>Rows 4 and 5: request apps made by one started server app in a program's folder, none in test mode, as a
/// server's are. Each reads one row of the database in the file and puts one in — 3,000 one after another, with what is
/// held after each thousand (and after <c>BENCH_REST</c> seconds, when given), and then 100 at once. The same 3,000 of a
/// request that has no database step say how much of what is held is the database's. Beside them SQLite alone does the two
/// statements on one connection, behind a lock where 100 ask at once.</summary>
internal sealed class @this(born.@this born, int rest)
{
    private const int Total = 3000, Block = 1000, Warm = 200, AtOnce = 100, Waves = 20;

    internal async Task Run(Action<string> say)
    {
        await using var program = new program.@this(born);
        await program.Goal("Setup",
            program.Step("create product", program.Create($"create table product {db.alone.@this.Table}")),
            program.Step("create bought", program.Create($"create table bought {db.alone.@this.Table}")));
        await program.Goal("Start");
        await program.Goal("Request",
            program.Step("select one", program.One("select * from product where id = @id", ("id", "%id%"))),
            program.Step("insert one", program.Insert("insert into bought(id, name) values (@id, @name)", ("name", "product number 1"))));
        await program.Goal("Bare", program.Step("set %x% = 1", program.Set("x", 1)));
        await program.Start();
        using var seeded = new alone.@this(program.Database);
        seeded.Do(db.@this.Filling);
        using var alone = new alone.@this(program.Folder.At("alone.sqlite"));
        alone.Fill();

        // the server, as it lives: started, so what requests share is its own
        await using var server = program.App();
        db.program.@this.Must(await server.Start());

        var asked = 0;
        async Task Request(string goal)
        {
            await using var app = born.Sub(server.actor.list.User, program.Folder.Path);
            var context = app.actor.list.User.Context;
            await context.Variable.Set("id", (long)(Interlocked.Increment(ref asked) % db.@this.Rows + 1));
            db.program.@this.Must(await (await db.program.@this.Read(app, goal)).Start(context));
        }
        void Alone(int id)
        {
            alone.One(id % db.@this.Rows + 1);
            alone.Insert();
        }

        // the requests of `goal` one after another: what one cost, and the MB held before them and after each thousand
        async Task<(cost.@this Each, List<double> Held)> Series(string goal)
        {
            for (var i = 0; i < Warm; i++) await Request(goal);
            var held = new List<double> { heap.@this.Held() };
            double us = 0, bytes = 0;
            for (var block = 0; block < Total / Block; block++)
            {
                var thousand = new meter.@this();
                for (var i = 0; i < Block; i++) await Request(goal);
                us += thousand.Elapsed.TotalMicroseconds;
                bytes += thousand.All;
                held.Add(heap.@this.Held());
            }
            return (new(us / Total, bytes / Total), held);
        }
        static string Said(List<double> held)
            => string.Join("_→_", held.Select(one => one.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)));

        // 4: one after another
        var (each, held) = await Series("Request");
        var beside = await cost.@this.Each(() =>
        {
            for (var i = 0; i < Block; i++) Alone(i);
            return Task.CompletedTask;
        }, Block, warm: 1, warmMs: 0, rounds: 3);
        say($"request={each}/{beside}");
        // a rest, then collect again: what a library lets go only on its own timer is let go by now
        if (rest > 0)
        {
            await Task.Delay(rest * 1000);
            held.Add(heap.@this.Held());
        }
        say($"held={Said(held)}");
        var (bare, bareHeld) = await Series("Bare");
        say($"bare={bare}");
        say($"bareheld={Said(bareHeld)}");

        // 5: a hundred at once
        var gate = new Lock();
        var atonce = await Waved(() => Request("Request"));
        say($"atonce={atonce}/{await Waved(() =>
        {
            lock (gate) Alone(++asked);
            return Task.CompletedTask;
        })}");
        say($"bareatonce={await Waved(() => Request("Bare"))}");
    }

    // `work` by a hundred at once, wave after wave: how many a second, the one that took longest of every hundred (the 99th
    // percentile over all of them), and how many failed
    private static async Task<string> Waved(Func<Task> work)
    {
        var took = new System.Collections.Concurrent.ConcurrentBag<double>();
        var failed = 0;
        string? why = null;
        Task Wave() => Task.WhenAll(Enumerable.Range(0, AtOnce).Select(_ => Task.Run(async () =>
        {
            var meter = new meter.@this();
            try { await work(); }
            catch (Exception thrown)
            {
                Interlocked.Increment(ref failed);
                why ??= thrown.Message;
            }
            took.Add(meter.Elapsed.TotalMicroseconds);
        })));
        await Wave();
        await Wave();
        took.Clear();
        var whole = new meter.@this();
        for (var i = 0; i < Waves; i++) await Wave();
        var seconds = whole.Elapsed.TotalSeconds;
        if (failed > 0) Console.Error.WriteLine($"at once: {failed} failed, the first: {why}");
        var sorted = took.Order().ToList();
        return FormattableString.Invariant($"{AtOnce * Waves / seconds:F0}_a_second,_p99_{cost.@this.Time(sorted[sorted.Count * 99 / 100])},_{failed}_failed");
    }
}
