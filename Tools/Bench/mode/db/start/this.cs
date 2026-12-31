namespace Bench.mode.db.start;

/// <summary>Row 6: an app's start, as <c>plang</c> in its folder does it — made, started, disposed. The first one in a
/// folder that has no <c>.data</c>, with 20 steps in <c>Setup</c>; each one after; and the same two of an app with no
/// <c>Setup</c>. Beside them SQLite alone opens a file and does the same 20 statements, each saved with a mark.</summary>
internal sealed class @this(born.@this born)
{
    private const int Warm = 3, Rounds = 11;

    internal async Task Run(Action<string> say)
    {
        var sql = Enumerable.Range(0, 5).Select(table => $"create table t{table} (id integer primary key, name text)")
            .Concat(Enumerable.Range(0, 15).Select(row => $"insert into t{row % 5}(id, name) values (@id, 'row {row}')")).ToList();

        var (first, after) = await Measured(sql);
        var (bare, bareAfter) = await Measured(null);

        var count = 0;
        using var folder = new folder.@this();
        var aloneFirst = await cost.@this.Each(() =>
        {
            using var database = new alone.@this(folder.At($"{count++}.sqlite"));
            for (var i = 0; i < sql.Count; i++) database.Once(sql[i].Replace("@id", i.ToString()), $"step:{i}");
            return Task.CompletedTask;
        }, 1, warm: Warm, warmMs: 0, rounds: Rounds);
        var aloneAfter = await cost.@this.Each(() =>
        {
            using var database = new alone.@this(folder.At("0.sqlite"));
            if (database.Marks() != sql.Count) throw new InvalidOperationException("the marks are not all there");
            return Task.CompletedTask;
        }, 1, warm: Warm, warmMs: 0, rounds: Rounds);

        say($"setupfirst={first}/{aloneFirst}");
        say($"setupafter={after}/{aloneAfter}");
        say($"barefirst={bare}");
        say($"bareafter={bareAfter}");
    }

    // the first start of a program in a folder of its own, and the ones after it: with Setup's steps, or with none
    private async Task<(cost.@this First, cost.@this After)> Measured(List<string>? setup)
    {
        var fresh = new List<program.@this>();
        try
        {
            for (var i = 0; i < Warm + Rounds; i++)
            {
                var program = new program.@this(born);
                fresh.Add(program);
                if (setup != null)
                    await program.Goal("Setup", setup.Select(sql => program.Step(sql,
                        sql.StartsWith("create", StringComparison.Ordinal) ? program.Create(sql) : program.Insert(sql))).ToArray());
                await program.Goal("Start", program.Step("set %x% = 1", program.Set("x", 1)));
            }
            var firsts = new List<cost.@this>();
            for (var i = 0; i < fresh.Count; i++)
            {
                var one = await cost.@this.Of(fresh[i].Start);
                if (i >= Warm) firsts.Add(one);
            }
            if (setup != null)
            {
                using var made = new alone.@this(fresh[0].Database);
                if (made.Marks() != setup.Count) throw new InvalidOperationException("Setup did not run its steps");
            }
            var after = await cost.@this.Each(fresh[0].Start, 1, warm: Warm, warmMs: 0, rounds: Rounds);
            return (cost.@this.Median(firsts), after);
        }
        finally
        {
            foreach (var program in fresh) await program.DisposeAsync();
        }
    }
}
