using System.Numerics;
using allow = global::app.module.db.code.sqlite.allow;
using connection = global::app.module.db.code.sqlite.connection.@this;
using dict = global::app.type.item.dict.@this;
using raw = SQLitePCL.raw;
using statement = global::app.module.db.code.sqlite.statement.@this;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// A statement's values go in as values and come back as what their columns are declared to hold, and a connection keeps
/// its statements: each under the list it was prepared with, holding nothing of the run before.
/// </summary>
public class SqlStatementTests
{
    // the kept statement for `sql`, as SQLite knows it
    private static SQLitePCL.sqlite3_stmt? Kept(connection connection, string sql, allow.@this allow)
        => ((global::app.module.db.code.sqlite.statement.list.@this)Opened.Field(Opened.Handle(connection), "_statement")!)[sql, allow]?.Handle;

    private static Task<global::app.data.@this> Run(Opened opened, connection connection, string sql, allow.@this allow, params (string, object?)[] values)
        => connection.Run(sql, opened.Values(values), allow, opened.User);

    // ---- kept (19e)

    [Test] public async Task OneStepRunAThousandTimes_IsPreparedOnce()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var asked = new List<int>();

        for (var i = 0L; i < 1000; i++)
        {
            // a list made for each run, as an action makes its own: equal ones are one
            var rows = await Opened.Table(await Run(opened, connection, "select @id as id", new Opened.counting(asked), ("id", i)));
            await Assert.That(((dict)rows.First(opened.User)!.Peek()).Stored("id")).IsEqualTo(i);
        }

        await Assert.That(asked.Count).IsEqualTo(1);
    }

    // the same characters under another action's list: its own is asked, and refuses when that is what it says
    [Test] public async Task TheSameSqlUnderAnotherList_IsPreparedAgain_AndRefusedWhenThatSaysSo()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        List<int> one = [], other = [];
        const string sql = "select 1 as one";

        await (await Run(opened, connection, sql, new Opened.counting(one))).IsSuccess();
        await (await Run(opened, connection, sql, new Opened.counting(other))).IsSuccess();
        await (await Run(opened, connection, sql, new Opened.counting(one))).IsSuccess();
        await Assert.That((one.Count, other.Count)).IsEqualTo((1, 1));

        var refused = await Run(opened, connection, sql, new allow.nothing());
        await Assert.That(refused.Error!.Key).IsEqualTo("SqlRefused");
        await Assert.That((await Run(opened, connection, "pragma table_info(product)", new allow.query())).Error).IsNull();
        await Assert.That((await Run(opened, connection, "pragma table_info(product)", new allow.select())).Error!.Key).IsEqualTo("SqlRefused");
    }

    // a list that says no while its own statement runs: what it says holds then, not what it said when it was prepared
    [Test] public async Task AKeptStatement_IsHeldToItsListWhenItRunsAgain()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table product(name text)")).IsSuccess();
        await (await Run(opened, connection, "select * from product", new allow.select())).IsSuccess();
        // the table changes, so SQLite prepares it again as it runs, and asks again: under the statement's own list
        await (await opened.Run(connection, "drop table product")).IsSuccess();
        await (await opened.Run(connection, "create temp table product(name text)")).IsSuccess();

        var refused = await Run(opened, connection, "select * from product", new allow.select());

        await Assert.That(refused.Error!.Key).IsEqualTo("SqlRefused");
    }

    [Test] public async Task MoreThanAConnectionKeeps_TheOneUsedLongestAgoGoes()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var most = global::app.module.db.code.sqlite.statement.list.@this.Most;
        var asked = new List<int>();
        var list = new Opened.counting(asked);
        for (var i = 0; i < most; i++) await (await Run(opened, connection, $"select {i} as n", list)).IsSuccess();
        // the first is used again, so the second is the one used longest ago
        await (await Run(opened, connection, "select 0 as n", list)).IsSuccess();
        await (await Run(opened, connection, "select 'more' as n", list)).IsSuccess();
        await Assert.That(asked.Count).IsEqualTo(most + 1);

        await (await Run(opened, connection, "select 0 as n", list)).IsSuccess();
        await Assert.That(asked.Count).IsEqualTo(most + 1);
        await (await Run(opened, connection, "select 1 as n", list)).IsSuccess();
        await Assert.That(asked.Count).IsEqualTo(most + 2);
    }

    // one as long as a list of rows written out isn't run twice: kept, it is only weight
    [Test]
    [Arguments(9_000, 1)]
    [Arguments(11_000, 2)]
    public async Task SqlThatIsLong_IsntKept(int length, int prepared)
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var asked = new List<int>();
        var sql = $"select '{new string('a', length)}' as word";

        for (var i = 0; i < 2; i++)
            await Assert.That((await Opened.Table(await Run(opened, connection, sql, new Opened.counting(asked)))).CountRaw).IsEqualTo(1);

        await Assert.That(asked.Count).IsEqualTo(prepared);
    }

    [Test] public async Task AValueFromTheRunBefore_IsNeverThere()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var list = new allow.select();
        const string sql = "select @secret as secret";
        await Assert.That((await Opened.Table(await Run(opened, connection, sql, list, ("secret", "abc")))).CountRaw).IsEqualTo(1);

        // the statement itself holds none
        var kept = Kept(connection, sql, list)!;
        await Assert.That(raw.sqlite3_bind_parameter_count(kept)).IsEqualTo(1);
        var handle = (global::app.module.db.code.sqlite.connection.handle.@this)Opened.Handle(connection);
        var statement = handle.Take(connection, sql, list, null, out _)!;
        await Assert.That(ReferenceEquals(statement.Handle, kept)).IsTrue();
        await Assert.That(handle.Step(statement, default, long.MaxValue, out _)).IsTrue();
        await Assert.That(raw.sqlite3_column_type(kept, 0)).IsEqualTo(raw.SQLITE_NULL);
        handle.Give(statement);
        // and a run that gives none is told so
        await Assert.That((await Run(opened, connection, sql, list)).Error!.Key).IsEqualTo("SqlValueMissing");
        await Assert.That((await connection.Run(sql, null, list, opened.User)).Error!.Key).IsEqualTo("SqlValueMissing");
    }

    // nor what the run before was given: a row's value is its asker's alone
    [Test] public async Task AKeptStatement_HoldsNoRowItGave()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var list = new allow.select();
        const string sql = "select @a || @b as word";
        WeakReference? word = null;

        // on a thread that ends, so no stack and no task holds the row after
        var thread = new Thread(() =>
        {
            var rows = Opened.Table(Run(opened, connection, sql, list, ("a", "made"), ("b", "up")).Result).Result;
            if (rows.CountRaw == 1) word = new(((dict)rows.First(opened.User)!.Peek()).Stored("word"));
        });
        thread.Start();
        thread.Join();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        await Assert.That(Kept(connection, sql, list)).IsNotNull();
        await Assert.That(word).IsNotNull();
        await Assert.That(word!.IsAlive).IsFalse();
    }

    // a file somebody else made may keep its text in UTF-16
    [Test, Arguments("UTF-8"), Arguments("UTF-16le"), Arguments("UTF-16be")]
    public async Task AText_IsWhole_WhateverTheFileKeepsItIn(string encoding)
    {
        await using var opened = await Opened.File();
        raw.sqlite3_open(opened.At("other.sqlite"), out var other);
        raw.sqlite3_exec(other, $"pragma encoding='{encoding}'; create table note(name text, at datetime, day date, done bool)");
        raw.sqlite3_close(other);
        using var database = new global::app.module.db.code.sqlite.@this(await opened.Asked("other.sqlite"), false, opened.User, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await database.connection.Take(opened.User);
        await Assert.That(await opened.Cell(connection, "pragma encoding")).IsEqualTo(encoding);

        const string sql = "insert into note values (@name, '2026-12-29 10:30:00', '2026-12-29', 'maybe')";
        foreach (var name in new[] { "hello", "", "\u00fe\0b", "\U0001F600" })
        {
            await (await opened.Run(connection, sql, ("name", name))).IsSuccess();
            await Assert.That(await opened.Cell(connection, "select name from note order by rowid desc limit 1")).IsEqualTo(name);
        }
        await Assert.That(await opened.Cell(connection, "select at from note")).IsEqualTo(new DateTimeOffset(2026, 12, 29, 10, 30, 0, TimeSpan.Zero));
        await Assert.That(await opened.Cell(connection, "select day from note")).IsEqualTo(new DateOnly(2026, 12, 29));
        await Assert.That(await opened.Cell(connection, "select done from note")).IsEqualTo("maybe");
    }

    // a megabyte of text is laid out once for SQLite, not in the three it could be at most
    [Test] public async Task ALongText_IsLaidOutAtItsLength()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var values = opened.Values(("text", new string('a', 1_000_000)));
        const string sql = "select length(@text) as length";
        await (await connection.Run(sql, values, new allow.select(), opened.User)).IsSuccess();

        var before = GC.GetAllocatedBytesForCurrentThread();
        var run = connection.Run(sql, values, new allow.select(), opened.User);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(run.IsCompletedSuccessfully).IsTrue();
        await Assert.That(bytes).IsLessThan(2_000_000);
    }

    [Test] public async Task TheSameSqlWhileItsFirstAnswerIsHalfRead_BothAreWhole()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var sql = $"{Opened.Numbers} select x + @more as x from n limit 1000";

        var first = await opened.Rows(connection, sql, ("more", 0L));
        await Assert.That(first.At(10, opened.User)).IsNotNull();
        var second = await opened.Rows(connection, sql, ("more", 5000L));
        await Assert.That(second.At(20, opened.User)).IsNotNull();
        var third = await opened.Rows(connection, sql, ("more", 9000L));

        await Assert.That(Sum(first)).IsEqualTo(500_500L);
        await Assert.That(Sum(third)).IsEqualTo(9_500_500L);
        await Assert.That(Sum(second)).IsEqualTo(5_500_500L);

        long Sum(global::app.type.table.@this table) => table.Items(opened.User).Sum(row => (long)((dict)row.Peek()).Stored("x")!);
    }

    // a statement that is done holds no old view: another connection writes at once, and the same select sees it
    [Test]
    [Arguments("memory")]
    [Arguments("file")]
    public async Task AKeptStatement_HoldsNoOldView(string medium)
    {
        await using var opened = await Opened.In(medium);
        using var reader = await opened.Database.connection.Take(opened.User);
        using var writer = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(reader, "create table product(id integer primary key)")).IsSuccess();

        for (var i = 0L; i < 3; i++)
        {
            await Assert.That(await opened.Cell(reader, "select count(*) as many from product")).IsEqualTo(i);
            await (await opened.Run(writer, "insert into product default values")).IsSuccess();
        }
    }

    // a column added to the table is in the rows of a select that was kept
    [Test] public async Task AColumnThatIsAdded_IsInAKeptSelect()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table product(id integer primary key)")).IsSuccess();
        await (await opened.Run(connection, "insert into product default values")).IsSuccess();
        await Assert.That((await opened.Rows(connection, "select * from product")).Column.Count).IsEqualTo(1);

        await (await opened.Run(connection, "alter table product add column sold boolean default 1")).IsSuccess();

        var rows = await opened.Rows(connection, "select * from product");
        await Assert.That(string.Join(", ", rows.Column.Select(column => $"{column.Name} {column.Type.Name}"))).IsEqualTo("id number, sold bool");
        await Assert.That(((dict)rows.First(opened.User)!.Peek()).Stored("sold")).IsEqualTo(true);
    }

    // ---- values

    [Test] public async Task AValue_IsNeverSql()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table product(name text)")).IsSuccess();
        const string name = "'); drop table product; -- %name% @name";

        await (await opened.Run(connection, "insert into product values (@name)", ("name", name))).IsSuccess();

        await Assert.That(await opened.Cell(connection, "select name from product where name = @name", ("NAME", name))).IsEqualTo(name);
    }

    [Test]
    [Arguments("select ? as a")]
    [Arguments("select ?1 as a")]
    [Arguments("select :a as a")]
    [Arguments("select $a as a")]
    [Arguments("select @a as a, ? as b")]
    public async Task AValueWithNoNameOfItsOwn_IsRefused(string sql)
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);

        await Assert.That((await opened.Run(connection, sql, ("a", 1L), ("b", 2L))).Error!.Key).IsEqualTo("SqlInvalid");
    }

    // each value as C# holds it: how it is kept, and what comes back from a column declared to hold it
    public static IEnumerable<(string Declared, object? Value, string Kept, object? Back, string Type)> Kinds() =>
    [
        ("integer", 7, "integer", 7L, "number"),
        ("bigint", long.MaxValue, "integer", long.MaxValue, "number"),
        ("bigint", (ulong)5, "integer", 5L, "number"),
        ("bigint", new BigInteger(-5), "integer", -5L, "number"),
        ("real", 7.25, "real", 7.25, "number"),
        ("decimal(10,2)", 7.25m, "real", 7.25, "number"),
        ("double precision", 7.5f, "real", 7.5, "number"),
        ("boolean", true, "integer", true, "bool"),
        ("bool", false, "integer", false, "bool"),
        ("boolean", 7L, "integer", 7L, "bool"),
        ("text", "Þórður 🙂", "text", "Þórður 🙂", "text"),
        ("text", "", "text", "", "text"),
        ("text", "a\0b", "text", "a\0b", "text"),
        ("varchar(20)", new string('ð', 5000), "text", new string('ð', 5000), "text"),
        ("datetime", new DateTimeOffset(2026, 12, 29, 10, 30, 0, TimeSpan.Zero), "text", new DateTimeOffset(2026, 12, 29, 10, 30, 0, TimeSpan.Zero), "datetime"),
        ("timestamp", new DateTimeOffset(2026, 12, 29, 10, 30, 0, 125, TimeSpan.FromHours(2)), "text", new DateTimeOffset(2026, 12, 29, 8, 30, 0, 125, TimeSpan.Zero), "datetime"),
        ("datetime", "2026-12-29T10:30:00+01:00", "text", new DateTimeOffset(2026, 12, 29, 9, 30, 0, TimeSpan.Zero), "datetime"),
        ("datetime", "2026-12-29", "text", new DateTimeOffset(2026, 12, 29, 0, 0, 0, TimeSpan.Zero), "datetime"),
        ("datetime", "tomorrow", "text", "tomorrow", "datetime"),
        ("date", new DateOnly(2026, 12, 29), "text", new DateOnly(2026, 12, 29), "date"),
        ("time", new TimeOnly(10, 30, 5), "text", new TimeOnly(10, 30, 5), "time"),
        ("text", null, "null", null, "text"),
        ("boolean", null, "null", null, "bool"),
        ("datetime", null, "null", null, "datetime"),
    ];

    [Test]
    [MethodDataSource(nameof(Kinds))]
    public async Task AValue_ComesBackAsItsColumnIsDeclared(string declared, object? value, string kept, object? back, string type)
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, $"create table t(v {declared})")).IsSuccess();

        await (await opened.Run(connection, "insert into t values (@v)", ("v", value))).IsSuccess();

        await Assert.That(await opened.Cell(connection, "select typeof(v) as v from t")).IsEqualTo(kept);
        var rows = await opened.Rows(connection, "select v from t");
        var held = ((dict)rows.First(opened.User)!.Peek()).Stored("v");
        await Assert.That(held?.GetType()).IsEqualTo(back?.GetType());
        await Assert.That(held).IsEqualTo(back);
        await Assert.That(rows.Column[0].Type.Name).IsEqualTo(type);
    }

    [Test]
    [Arguments(0)]
    [Arguments(3000)]
    public async Task Bytes_ComeBackAsBytes(int count)
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table t(v blob)")).IsSuccess();
        var bytes = Enumerable.Range(0, count).Select(i => (byte)i).ToArray();

        await (await opened.Run(connection, "insert into t values (@v)", ("v", bytes))).IsSuccess();

        await Assert.That(await opened.Cell(connection, "select typeof(v) as v from t")).IsEqualTo("blob");
        var rows = await opened.Rows(connection, "select v from t");
        await Assert.That(((byte[])((dict)rows.First(opened.User)!.Peek()).Stored("v")!).SequenceEqual(bytes)).IsTrue();
        await Assert.That(rows.Column[0].Type.Name).IsEqualTo("binary");
    }

    // a value of plang's own, a list and a dict as their json, and one that is worked out has no declared type
    [Test] public async Task APlangValue_GoesInAsWhatItIs()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var types = opened.App.type.list;

        await Assert.That(await Given(global::app.type.item.@this.Create(5, opened.User))).IsEqualTo(5L);
        await Assert.That(await Given(opened.User.Ok(global::app.type.item.@this.Create("hat", opened.User)))).IsEqualTo("hat");
        await Assert.That(await Given(new global::app.type.item.@null.@this(types["null"]))).IsNull();
        await Assert.That(await opened.Cell(connection, "select group_concat(value || typeof(value)) as v from json_each(@v)",
            ("v", new List<object?> { 1, "two" }))).IsEqualTo("1integer,twotext");
        await Assert.That(await Given(new Dictionary<string, object?> { ["a"] = 1 })).IsEqualTo("{\"a\":1}");
        await Assert.That((await opened.Rows(connection, "select 1 as v")).Column[0].Type.Name).IsEqualTo("item");

        Task<object?> Given(object? value) => opened.Cell(connection, "select @v as v", ("v", value));
    }

    // a list a select never reads would find nothing and say nothing; what only stores it takes it whole
    [Test] public async Task AListThatIsntRead_IsRefused_InASelectAlone()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table users(id integer primary key, tag text)")).IsSuccess();
        var ids = new List<object?> { 1, 2 };

        await (await opened.Run(connection, "insert into users(tag) values (@tag)", ("tag", ids))).IsSuccess();
        await Assert.That(await opened.Cell(connection, "select tag from users")).IsEqualTo("[1,2]");
        var refused = await opened.Run(connection, "select id from users where id in (@ids)", ("ids", ids));
        await Assert.That(refused.Error!.Key).IsEqualTo("SqlListUnread");
        await Assert.That(refused.Error.Message).Contains("json_each(@ids)");
        // each time it is asked, the statement being kept
        await Assert.That((await opened.Run(connection, "select id from users where id in (@ids)", ("ids", ids))).Error!.Key).IsEqualTo("SqlListUnread");
        await Assert.That(await opened.Cell(connection, "select id from users where id in (select value from json_each(@ids))", ("ids", ids))).IsEqualTo(1L);
        await Assert.That((await opened.Rows(connection, "select id from users where id in (select value from json_each(@ids))", ("ids", new List<object?>()))).CountRaw).IsEqualTo(0);
    }

    // a date in a list is written as a date in a column is, so the two are the same
    [Test] public async Task ADateInAList_IsAsADateInAColumn()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table orders(id integer primary key, created datetime, day date, took time)")).IsSuccess();
        var at = new DateTimeOffset(2026, 3, 4, 15, 6, 7, 120, TimeSpan.FromHours(2));
        object[] values = [at, new DateOnly(2026, 3, 4), new TimeOnly(9, 5, 1)];
        await (await opened.Run(connection, "insert into orders values (1, @created, @day, @took)", ("created", values[0]), ("day", values[1]), ("took", values[2]))).IsSuccess();

        foreach (var (column, value) in new[] { "created", "day", "took" }.Zip(values))
            await Assert.That((await opened.Rows(connection, $"select id from orders where {column} in (select value from json_each(@list))",
                ("list", new List<object?> { value }))).CountRaw).IsEqualTo(1).Because(column);
    }

    // each value in a list is what its column would hold: a number a number, a time its text, a row and a list their json
    [Test] public async Task AListsValues_AreWrittenAsAColumnHoldsThem()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var list = new List<object?>
        {
            7L, 3000000000L, 1.5, 12.75m, true, null, "tea",
            new DateTimeOffset(2026, 3, 4, 15, 6, 7, TimeSpan.FromHours(2)), new DateOnly(2026, 3, 4), new TimeOnly(9, 5, 1),
            new Dictionary<string, object?> { ["name"] = "Ann", ["age"] = 3L }, new List<object?> { 1L, "two" },
        };

        await Assert.That(await opened.Cell(connection, "select group_concat(coalesce(value, 'null') || ':' || type, '|') as v from json_each(@v)", ("v", list)))
            .IsEqualTo("7:integer|3000000000:integer|1.5:real|12.75:real|1:true|null:null|tea:text|2026-03-04 13:06:07:text|2026-03-04:text|09:05:01:text|"
                + "{\"name\":\"Ann\",\"age\":3}:object|[1,\"two\"]:array");
    }

    // json has no form for either, so the step stops rather than write something else
    [Test] public async Task AListWithBytes_OrANumberTooBig_IsRefused()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);

        foreach (var (value, why) in new (object, string)[] { (new byte[] { 1, 2 }, "holds bytes"), (ulong.MaxValue, "bigger than a database holds"), (double.PositiveInfinity, "holds one that is no number") })
        {
            var refused = await opened.Run(connection, "select value from json_each(@v)", ("v", new List<object?> { value }));
            await Assert.That(refused.Error!.Key).IsEqualTo("ValueRefused").Because(why);
            await Assert.That(refused.Error.Message).Contains(why);
        }
    }

    [Test] public async Task SqlLongerThanTheDatabaseTakes_IsSaidAsThat()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);

        var refused = await opened.Run(connection, $"select '{new string('a', 2_000_000)}' as v");

        await Assert.That(refused.Error!.Key).IsEqualTo("SqlTooLong");
        await Assert.That(refused.Error.Message).DoesNotContain("aaaa");
    }

    // a secret the step names goes with its characters; one inside something bigger stops the step
    [Test] public async Task ASecret_GoesWhole_AndOneInsideStops()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var secret = new global::app.type.item.sensitive.@this("made-up-for-this-test", opened.App.type.list["sensitive"]);

        await Assert.That(await opened.Cell(connection, "select @v as v", ("v", secret))).IsEqualTo("made-up-for-this-test");

        var inside = await opened.Run(connection, "select @v as v", ("v", new Dictionary<string, object?> { ["key"] = secret }));
        await Assert.That(inside.Error!.Key).IsEqualTo("SecretInside");
        await Assert.That(inside.Error.Message).DoesNotContain("made-up");
    }

    [Test] public async Task ANumberADatabaseCantHold_IsRefused()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);

        foreach (var number in new object[] { ulong.MaxValue, BigInteger.Pow(2, 63), Int128.MinValue, double.NaN })
        {
            var refused = await opened.Run(connection, "select @price as price", ("price", number));
            await Assert.That(refused.Error!.Key).IsEqualTo("ValueRefused");
            await Assert.That(refused.Error.Message).Contains("@price");
        }
        // and the statement is free for the next
        await Assert.That(await opened.Cell(connection, "select @price as price", ("price", 1L))).IsEqualTo(1L);
    }

    // a row holds one of each name, so two would lose one
    [Test] public async Task TwoColumnsOfOneName_AreRefused()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);

        var twice = await opened.Run(connection, "select 1 as id, 2 as ID");

        await Assert.That(twice.Error!.Key).IsEqualTo("ColumnTwice");
        await Assert.That(twice.Error.Message).Contains("as other");
    }

    // a change that answers rows is made whole, however many of them are asked for
    [Test] public async Task AChangeThatAnswersRows_IsMadeWhole()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table product(id integer primary key)")).IsSuccess();

        var rows = await opened.Rows(connection, $"insert into product {Opened.Numbers} select x from n limit 500 returning id");

        await Assert.That(await opened.Cell(connection, "select count(*) as many from product")).IsEqualTo(500L);
        await Assert.That(rows.CountRaw).IsEqualTo(500);
    }
}
