namespace Bench.mode.db.table;

/// <summary>What SQLite has no part in: a csv of 20,000 rows read to a table, a <c>where</c> on it, and a sort of it.</summary>
internal sealed class @this(born.@this born)
{
    internal async Task Run(Action<string> say)
    {
        await using var app = born.Request();
        var context = app.actor.list.User.Context;
        const string price = "7.25";
        var text = "id,name,price\n" + string.Concat(Enumerable.Range(0, 20_000).Select(i => $"{i},product number {i},{i % 9}.25\n"));
        var table = (global::app.type.table.@this)global::app.type.table.serializer.csv.Read(text, "csv", context)!;
        say($"csv={await cost.@this.Each(() => Task.FromResult(global::app.type.table.serializer.csv.Read(text, "csv", context)), 1, rounds: 5)}");
        var where = await cost.@this.Each(async () =>
            program.@this.Must(await table.Where("price", new("=="), new("", price, context: context), context)), 1, rounds: 5);
        say($"where={where}");
        var sort = await cost.@this.Each(async () => program.@this.Must(await table.Sort("name", false, context)), 1, rounds: 5);
        say($"sort={sort}");
    }
}
