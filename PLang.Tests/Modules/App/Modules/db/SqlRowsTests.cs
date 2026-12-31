using allow = global::app.module.db.code.sqlite.allow;
using dict = global::app.type.item.dict.@this;
using table = global::app.type.table.@this;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// The rows a select answers: read as they are asked for, kept once they are, and there whatever the connection does next.
/// </summary>
public class SqlRowsTests
{
    private const string Endless = Opened.Numbers + " select x from n";

    // a select that fails at its third row
    private const string Failing = Opened.Numbers + " select abs(case x when 3 then -9223372036854775807 - 1 else x end) as v from n limit 5";

    private static long X(global::app.data.@this? row) => (long)((dict)row!.Peek()).Stored("x")!;

    // how many rows of the table are read, asking for none
    private static int Read(table table) => (int)Opened.Field(Opened.Rows(table), "_count")!;

    [Test] public async Task ARowThatIsAskedFor_IsAllThatIsRead()
    {
        await using var opened = await Opened.Memory();
        var context = opened.User;
        using var connection = await opened.Database.connection.Take(opened.User);
        var rows = await Opened.Table(await connection.Run(Endless + " limit 100000", null, new allow.select(), context));
        await Assert.That(Read(rows)).IsEqualTo(0);

        // whether there are any, and a column of the first
        await Assert.That(await rows.IsEmpty(context)).IsFalse();
        await Assert.That(rows.IsTruthy()).IsTrue();
        await Assert.That((await new global::app.data.@this("order", rows, context: context).Get("x")).Peek().Clr<object>()).IsEqualTo(1L);
        await Assert.That(Read(rows)).IsEqualTo(1);

        await Assert.That(X(rows.At(4, context))).IsEqualTo(5L);
        await Assert.That(X(rows.At(1, context))).IsEqualTo(2L);
        await Assert.That(Read(rows)).IsEqualTo(5);

        // walked, each as it comes
        await Assert.That(rows.Items(context).Take(8).Sum(X)).IsEqualTo(36L);
        await Assert.That(Read(rows)).IsEqualTo(8);
        await Assert.That((await rows.Any("x", new("=="), new("", 12, context: context), context)).ToBoolean()).IsTrue();
        await Assert.That(Read(rows)).IsEqualTo(12);
    }

    [Test] public async Task HowMany_ReadsTheRest_AndARowIsReadOnce()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var rows = await opened.Rows(connection, Endless + " limit 1000");
        var third = X(rows.At(2, opened.User));

        await Assert.That(rows.CountRaw).IsEqualTo(1000);
        await Assert.That(rows.CountRaw).IsEqualTo(1000);
        await Assert.That(X(rows.Last(opened.User))).IsEqualTo(1000L);
        await Assert.That(rows.At(1000, opened.User)).IsNull();
        await Assert.That(X(rows.At(2, opened.User))).IsEqualTo(third);
    }

    // a change takes the rows as a list that shares them, and from then on that is where they are
    [Test] public async Task RowsAChangeHasTaken_AreKeptOnce()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var rows = await opened.Rows(connection, $"{Opened.Numbers} select x from n limit 10");

        var turned = rows.Reverse();

        await Assert.That(((object?[])Opened.Field(Opened.Rows(rows), "_rows")!).Length).IsEqualTo(0);
        await Assert.That(rows.CountRaw).IsEqualTo(10);
        await Assert.That(rows.Items(opened.User).Select(row => X(row))).IsEquivalentTo(Enumerable.Range(1, 10).Select(x => (long)x));
        await Assert.That(X(rows.First(opened.User))).IsEqualTo(1);
        await Assert.That(X(turned.First(opened.User))).IsEqualTo(10);
    }

    [Test] public async Task NoRows_IsEmpty_WithItsColumns()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);

        var rows = await opened.Rows(connection, "select 1 as x where 1 = 0");

        await Assert.That(await rows.IsEmpty(opened.User)).IsTrue();
        await Assert.That(rows.IsTruthy()).IsFalse();
        await Assert.That(rows.CountRaw).IsEqualTo(0);
        await Assert.That(rows.First(opened.User)).IsNull();
        await Assert.That(rows.Column[0].Name).IsEqualTo("x");
    }

    // every member of a list on rows nobody has read, against the same rows in a table that holds them all
    [Test] public async Task EveryListStep_AnswersAsForRowsThatAreThere()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var context = opened.User;
        var type = opened.App.type.list["table"];
        Func<table, Task<object?>>[] asks =
        [
            table => Task.FromResult<object?>(table.ToString()),
            table => Said(table.Reverse()),
            table => Said(table.Copy()),
            table => Said(table.RemoveAt(3)),
            table => Said(table.SetAt(0, table.At(5, context)!)),
            table => Answered(table.Add(context.Ok(table), -1, context)),
            table => Said(table.Insert(2, table.At(7, context)!)),
            table => Answered(table.Sort("x", true, context)),
            table => Answered(table.Where("x", new(">"), new("", 5, context: context), context)),
            table => Answered(table.Unique(context)),
            table => Answered(table.Group("x", group => Task.FromResult<global::app.data.@this>(context.Ok(group)), context)),
            table => Task.FromResult<object?>(((List<object?>)table.Clr(typeof(List<object?>))!).Count),
            table => Task.FromResult<object?>(((object?[])table.Clr(typeof(object[]))!).Length),
            async table => await global::app.View.Send.Text(context.Ok(table), context),
        ];
        for (var i = 0; i < asks.Length; i++)
        {
            var rows = await opened.Rows(connection, Endless + " limit 10");
            var there = new table(rows.Column, System.Collections.Immutable.ImmutableList.CreateRange(
                Enumerable.Range(1, 10).Select(x => (object?)new object?[] { (long)x })), type);

            var said = await asks[i](rows);
            await Assert.That(said).IsEqualTo(await asks[i](there)).Because($"ask {i}");
            await Assert.That(said).IsNotNull();
        }

        Task<object?> Said(global::app.type.item.@this value) => Task.FromResult<object?>(value.ToString());
        async Task<object?> Answered(Task<global::app.data.@this> ask)
        {
            var answer = await ask;
            await answer.IsSuccess();
            return answer.Peek().ToString();
        }
    }

    // many who ask at once share the one reading: each gets every row once, in order
    [Test] public async Task ManyWhoAskAtOnce_ShareTheReading()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var rows = await opened.Rows(connection, Endless + " limit 20000");

        var seen = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => rows.Items(opened.User).Select(X).ToArray())));

        await Assert.That(seen[0].Length).IsEqualTo(20000);
        foreach (var other in seen)
            await Assert.That(other.SequenceEqual(Enumerable.Range(1, 20000).Select(x => (long)x))).IsTrue();
        await Assert.That(X(rows.Last(opened.User))).IsEqualTo(20000L);
    }

    // ---- what the connection does next

    [Test]
    [Arguments("update product set price = 2")]
    [Arguments("delete from product")]
    [Arguments("drop table product")]
    [Arguments("insert into product values (0, 7)")]
    public async Task TheSameConnectionChanges_TheRowsAreAsTheyWere(string sql)
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, $"create table product as {Opened.Numbers} select x, 1 as price from n limit 1000")).IsSuccess();
        var rows = await opened.Rows(connection, "select x, price from product");
        await Assert.That(X(rows.At(5, opened.User))).IsEqualTo(6L);

        await (await opened.Run(connection, sql)).IsSuccess();

        await Assert.That(rows.CountRaw).IsEqualTo(1000);
        await Assert.That(rows.Items(opened.User).All(row => ((dict)row.Peek()).Stored("price") is 1L)).IsTrue();
        await Assert.That(rows.Items(opened.User).Sum(X)).IsEqualTo(500_500L);
    }

    // another action's statement, refused, between two reads: each is held to its own list, and the rows go on
    [Test] public async Task AnotherActionsStatementBetweenTwoReads_ChangesNothingForEither()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        // read as a table, so SQLite asks about it again while it runs
        await (await opened.Run(connection, "create table product(a, b, c, d)")).IsSuccess();
        var rows = await Opened.Table(await connection.Run("pragma table_info(product)", null, new allow.query(), opened.User));

        for (var i = 1; i < 4; i++)
        {
            await Assert.That((await connection.Run("create table other(a)", null, new allow.select(), opened.User)).Error!.Key).IsEqualTo("SqlRefused");
            await Assert.That((await connection.Run("select 1 as one", null, new allow.nothing(), opened.User)).Error!.Key).IsEqualTo("SqlRefused");
            await Assert.That(((dict)rows.At(i, opened.User)!.Peek()).Stored("cid")).IsEqualTo((long)i);
        }
        await Assert.That(rows.CountRaw).IsEqualTo(4);
    }

    // the rows share their names, and a change to one is that one's alone
    [Test] public async Task AFieldAddedToOneRow_IsInNoOther()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var rows = await opened.Rows(connection, Endless + " limit 3");
        var row = (dict)rows.At(1, opened.User)!.Peek();

        var changed = row.Set("price", 7L).Set("x", 20L);

        await Assert.That($"{changed.Stored("x")} {changed.Stored("price")}").IsEqualTo("20 7");
        await Assert.That(rows.Items(opened.User).Any(other => ((dict)other.Peek()).Has("price"))).IsFalse();
        await Assert.That(rows.Items(opened.User).Sum(X)).IsEqualTo(6L);
    }

    // a new column in a table most of whose rows nobody has read: each has its values where they were, and who had the table
    // before reads on
    [Test] public async Task ANewColumn_InATableStillBeingRead()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var rows = await opened.Rows(connection, Opened.Numbers + " select x, x * 2 as twice from n limit 1000");
        await Assert.That(X(rows.First(opened.User))).IsEqualTo(1L);

        var changed = rows.SetAt(1, opened.User.Ok(opened.Values(("total", 5L), ("x", 2L))));

        await Assert.That(string.Join(",", ((table)changed).Column.Select(column => column.Name))).IsEqualTo("x,twice,total");
        var said = changed.Items(opened.User).Select(row => (dict)row.Peek())
            .Select(row => $"{row.Stored("x")} {row.Stored("twice") ?? "-"} {row.Stored("total") ?? "-"}").ToArray();
        await Assert.That(string.Join(",", said.Take(4))).IsEqualTo("1 2 -,2 - 5,3 6 -,4 8 -");
        await Assert.That(said.Length).IsEqualTo(1000);
        await Assert.That(said[^1]).IsEqualTo("1000 2000 -");
        await Assert.That(string.Join(",", rows.Column.Select(column => column.Name))).IsEqualTo("x,twice");
        await Assert.That(rows.Items(opened.User).Any(row => ((dict)row.Peek()).Has("total"))).IsFalse();
    }

    // given back with rows nobody read, and used by the next one: they are all there, and the next one waits for none
    [Test] public async Task TheConnectionGoesBack_TheRowsAreAllThere()
    {
        await using var opened = await Opened.Memory();
        table rows, unread;
        object handle;
        using (var connection = await opened.Database.connection.Take(opened.User))
        {
            handle = Opened.Handle(connection);
            rows = await opened.Rows(connection, Endless + " limit 1000");
            await Assert.That(X(rows.First(opened.User))).IsEqualTo(1L);
            unread = await opened.Rows(connection, Endless + " limit 500");
        }
        // back in the pool it owes nobody a row
        await Assert.That(Opened.Field(handle, "_open")).IsNull();
        using var next = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(next, "create table product(name text)")).IsSuccess();

        await Assert.That(rows.Items(opened.User).Sum(X)).IsEqualTo(500_500L);
        await Assert.That(unread.CountRaw).IsEqualTo(500);
    }

    // a rollback takes away what is read, so the rows are read before it
    [Test] public async Task ARollback_TheRowsAreAsTheyWere()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table product(id integer primary key)")).IsSuccess();
        await (await opened.Run(connection, "begin")).IsSuccess();
        await (await opened.Run(connection, $"insert into product {Opened.Numbers} select x from n limit 1000")).IsSuccess();
        var rows = await opened.Rows(connection, "select id from product");

        await (await opened.Run(connection, "rollback")).IsSuccess();

        await Assert.That(rows.CountRaw).IsEqualTo(1000);
        await Assert.That(await opened.Cell(connection, "select count(*) as many from product")).IsEqualTo(0L);
    }

    // whoever takes it next begins with nothing of what the one before left undone
    [Test] public async Task AConnectionThatGoesBack_UndoesItsOpenTransaction()
    {
        await using var opened = await Opened.Memory();
        var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table product(id integer primary key)")).IsSuccess();
        await (await opened.Run(connection, "begin")).IsSuccess();
        await (await opened.Run(connection, "insert into product(id) values (1)")).IsSuccess();
        var handle = Opened.Handle(connection);

        connection.Dispose();

        using var next = await opened.Database.connection.Take(opened.User);
        await Assert.That(ReferenceEquals(Opened.Handle(next), handle)).IsTrue();
        await Assert.That(await opened.Cell(next, "select count(*) as many from product")).IsEqualTo(0L);
        await (await opened.Run(next, "begin")).IsSuccess();
        await (await opened.Run(next, "rollback")).IsSuccess();
    }

    // a table nobody has any more, half read: the rest of its rows are read for nobody, neither by a change nor by the
    // connection going back, and its statement is free. They have no end and are far apart, so whoever read them would go on
    // until the time is up.
    [Test] public async Task RowsNobodyHasAnyMore_AreNotRead()
    {
        await using var opened = await Opened.Memory();
        using var limit = new CancellationTokenSource(10_000);
        using var run = opened.User.Child(opened.App.actor.list.User, limit.Token);
        var connection = await opened.Database.connection.Take(opened.User);

        for (var i = 0; i < 3; i++)
        {
            Drop();
            GC.Collect();
            await (await opened.Run(connection, $"create table t{i}(name text)")).IsSuccess();
        }
        Drop();
        GC.Collect();
        connection.Dispose();
        await Assert.That(limit.IsCancellationRequested).IsFalse();

        // on a thread that ends, so no stack and no task holds the table after
        void Drop()
        {
            long first = 0;
            string? error = null;
            var thread = new Thread(() =>
            {
                try { first = X(((table)connection.Run(Endless + " where x % 1000000 = 1", null, new allow.select(), run).Result.Peek()).First(run)); }
                catch (Exception stopped) { error = stopped.Message; }
            });
            thread.Start();
            thread.Join();
            if (first != 1) throw new InvalidOperationException($"the first row is {first}: {error}");
        }
    }

    // ---- an error on the way

    // it stops nobody who asks for the rows before it, and everybody who asks past them, each time
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnErrorOnTheWay_IsThrownToWhoeverAsksForThoseRows(bool isGivenBack)
    {
        await using var opened = await Opened.Memory();
        var connection = await opened.Database.connection.Take(opened.User);
        var rows = await opened.Rows(connection, Failing);
        if (isGivenBack) connection.Dispose();

        await Assert.That(((dict)rows.At(1, opened.User)!.Peek()).Stored("v")).IsEqualTo(2L);
        for (var i = 0; i < 2; i++)
        {
            await Assert.That((await Assert.That(() => rows.At(2, opened.User)).Throws<global::app.error.AppException>())!.Error.Key).IsEqualTo("SqlInvalid");
            await Assert.That(() => rows.CountRaw).Throws<global::app.error.AppException>();
            await Assert.That(() => rows.Items(opened.User).ToList()).Throws<global::app.error.AppException>();
        }
        await Assert.That(await rows.IsEmpty(opened.User)).IsFalse();
        await Assert.That(((dict)rows.At(0, opened.User)!.Peek()).Stored("v")).IsEqualTo(1L);

        // the connection works on
        if (!isGivenBack) await Assert.That(await opened.Cell(connection, "select 1 as one")).IsEqualTo(1L);
        connection.Dispose();
    }

    // SQL that fails at its first row is the run's own error, before anybody has a table
    [Test] public async Task AnErrorAtTheFirstRow_IsTheRunsOwn()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);

        await Assert.That((await opened.Run(connection, "select abs(-9223372036854775807 - 1) as v")).Error!.Key).IsEqualTo("SqlInvalid");
    }

    // ---- born

    // one table is born for each select, and none of its rows
    [Test] public async Task ATablesBirth_RunsOnceForEachSelect()
    {
        await using var opened = await Opened.Memory();
        var user = opened.App.actor.list.User;
        List<object?> tables = [], dicts = [], ones = [];
        await On("table", tables);
        await On("dict", dicts);
        await On("row", ones);
        using var connection = await opened.Database.connection.Take(opened.User);

        var rows = await opened.Rows(connection, Endless + " limit 100");
        await Assert.That(rows.CountRaw).IsEqualTo(100);

        await Assert.That(tables.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(tables[0], rows)).IsTrue();
        await Assert.That(dicts.Count + ones.Count).IsEqualTo(0);

        async Task On(string type, List<object?> born) => await user.@event.Add(new global::app.@event.code.@this(opened.App.type.list[type],
            "create", global::app.@event.When.after, (_, data, _) => { born.Add(data.Peek()); return Task.FromResult(data); }, user, global::app.@event.code.@this.Always));
    }

    // a column named as what plang marks a value's own layer with
    [Test] public async Task AColumnPlangKeepsTheNameOf_IsRefused()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);

        await Assert.That((await opened.Run(connection, "select 1 as \"@schema\"")).Error!.Key).IsEqualTo("ReservedKey");
        await Assert.That(await opened.Cell(connection, "select 1 as one")).IsEqualTo(1L);
    }

    // ---- what they weigh

    // a table keeps a row as its values in an array, and nothing beside them. All a row weighs is made on the thread that asks
    // for it, so it weighs no more than what that thread makes, which no other test and no collection changes: 230 to 270 B a
    // row, and 540 when the row itself is kept. The bound lies halfway between the two.
    [Test]
    [Arguments("select")]
    [Arguments("csv")]
    public async Task TenThousandRowsOfFiveColumns_AreKeptAsTheirValues(string from)
    {
        const int Rows = 10_000;
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var csv = "id,name,price,sold,created\n" + string.Concat(Enumerable.Range(1, Rows).Select(i => $"{i},n{i},{i}.5,1,2026\n"));
        // what is made once is made
        Made();

        var before = GC.GetAllocatedBytesForCurrentThread();
        var rows = Made();
        var row = (GC.GetAllocatedBytesForCurrentThread() - before) / Rows;

        Console.WriteLine($"{from}: {row} B a row");
        await Assert.That(rows.CountRaw).IsEqualTo(Rows);
        // its values alone are more than the floor, so a measure of nothing is red
        await Assert.That(row).IsBetween(150, 400);

        table Made()
        {
            var made = from == "csv"
                ? (table)global::app.type.table.serializer.csv.Read(csv, "csv", opened.User)!
                : opened.Rows(connection, $"{Opened.Numbers} select x as id, 'n' || x as name, x + 0.5 as price, 1 as sold, '2026' as created from n limit {Rows}").Result;
            _ = made.CountRaw;
            return made;
        }
    }
}
