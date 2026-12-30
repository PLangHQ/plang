namespace Bench.mode.db;

/// <summary>What a program's database costs: its steps on a file (<see cref="step"/>), request apps on one file
/// (<see cref="request"/>), an app's start with its Setup (<see cref="start"/>), each beside SQLite alone doing the same
/// work on a file with the same settings (<see cref="alone"/>); and what a table costs where SQLite has no part
/// (<see cref="table"/>); and what a database for each user costs, beside the program's own (<see cref="source"/>). The goals
/// are made in C# and read from their .pr as a program's are. One `key=value` line per number, a value's parts divided by
/// `/`: plang's first, SQLite's last. A part named in <c>BENCH_DB</c> (step, request, start, table, list, source) runs alone;
/// each part's seconds go to stderr.</summary>
internal sealed class @this(setting.@this setting) : mode.@this(setting)
{
    /// <summary>The rows there are to read, and the inserts in a loop.</summary>
    internal const int Rows = 100_000, Loop = 10_000;

    /// <summary>The rows put in <c>product</c>.</summary>
    internal static readonly string Filling = $"with recursive n(x) as (select 1 union all select x + 1 from n where x < {Rows}) "
        + "insert into product select x, 'product number ' || x, x * 0.25, x % 2, '2026-12-29 10:00:00' from n";

    internal override async Task<int> Run()
    {
        var only = Environment.GetEnvironmentVariable("BENCH_DB");
        var whole = new meter.@this();
        foreach (var (name, part) in new (string, Func<Action<string>, Task>)[]
        {
            ("step", new step.@this(Born).Run),
            ("request", new request.@this(Born, Setting.Rest).Run),
            ("start", new start.@this(Born).Run),
            ("table", new table.@this(Born).Run),
            ("list", new list.@this(Born).Run),
            ("source", new source.@this(Born).Run),
        })
        {
            if (only != null && only != name) continue;
            var took = new meter.@this();
            await part(Console.WriteLine);
            Console.Error.WriteLine(FormattableString.Invariant($"{name}: {took.Elapsed.TotalSeconds:F1} s"));
        }
        Say($"seconds={whole.Elapsed.TotalSeconds:F0}");
        return 0;
    }
}
