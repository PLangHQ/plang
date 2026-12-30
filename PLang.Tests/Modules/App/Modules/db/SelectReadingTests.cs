using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;
using context = global::app.actor.context.@this;
using dict = global::app.type.item.dict.@this;
using table = global::app.type.table.@this;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// A select's rows are read when somebody asks for them, and the answer is what was there when the step ran. A run has one
/// open answer at most: before its next step on a database, and when its goal ends, the rows left are read. How many are
/// read is counted in what the table holds: the runtime gets no member for a test to count them with.
/// </summary>
public class SelectReadingTests
{
    private const string AddUser = "insert into users(id, name) values (@id, @name)";
    private const string All = "select id, name from users order by id";
    private const string Rows = "with recursive n(x) as (select 1 union all select x + 1 from n) select x from n";

    // a program whose table users has `count` rows, made past plang
    private static async Task<Program> Users(int count = 1000)
    {
        var program = await Program.With(Create("create table users(id integer primary key, name text)"));
        Past(program, $"insert into users(id, name) with recursive n(x) as (select 1 union all select x + 1 from n limit {count}) select x, 'n' || x from n");
        return program;
    }

    // done to the database by another program
    private static void Past(Program program, string sql)
    {
        SQLitePCL.raw.sqlite3_open_v2(program.Database, out var handle, SQLitePCL.raw.SQLITE_OPEN_READWRITE, null);
        var code = SQLitePCL.raw.sqlite3_exec(handle, sql);
        SQLitePCL.raw.sqlite3_close_v2(handle);
        if (code != SQLitePCL.raw.SQLITE_OK) throw new InvalidOperationException($"{code}: {sql}");
    }

    // a step at which the test looks at the goal that is running
    private static Func<Program, Make.StepDef> Look(int which = 0) => Says($"look {which}", Set("looked", which));

    // runs `step`, and `look` after the step "look 0", `more` after "look 1"
    private static async Task<global::app.data.@this> Run(Program program, Func<context, Task> look, Func<Program, Make.StepDef>[] step, Func<context, Task>? more = null)
    {
        await program.App.actor.list.User.@event.Add(new global::app.@event.code.@this(program.App.type.list["step"], "start", global::app.@event.When.after, async (item, data, context) =>
        {
            var text = ((global::app.goal.step.@this)item).Text;
            if (text == "look 0") await look(context);
            if (text == "look 1") await more!(context);
            return data;
        }, program.App.actor.list.User, global::app.@event.code.@this.Always));
        return await program.Run(step);
    }

    private static async Task<table> Table(context context, string name = "all") => (table)(await context.Variable.Get(name)).Peek();

    // how many rows SQLite has handed out, asking for none: the ones the table holds, and the ones its answer has read ahead
    private static int Read(table table)
    {
        var held = Opened.Rows(table);
        var count = (int)Opened.Field(held, "_count")!;
        if (Opened.Field(held, "_source") is not { } answer) return count;
        return count + (Opened.Field(answer, "_first") == null ? 0 : 1) + ((System.Collections.ICollection?)Opened.Field(answer, "_ahead") ?? Array.Empty<object>()).Count;
    }

    // how many connections the program's database has open, and how many of them nobody has
    private static (int Open, int Free) Pool(Program program)
    {
        var pool = DatabaseRunTests.Database(program).connection;
        return (((System.Collections.ICollection)Opened.Field(pool, "_all")!).Count, ((System.Collections.ICollection)Opened.Field(pool, "_free")!).Count);
    }

    // ---- what is asked for is what is read

    // a select of 1,000 rows
    [Test] public async Task AfterTheStep_OneRowIsRead()
    {
        await using var program = await Users();
        var read = -1;

        await (await Run(program, async context => read = Read(await Table(context)), [Select("all", All), Look()])).IsSuccess();

        await Assert.That(read).IsEqualTo(1);
    }

    [Test] public async Task AfterADotAndAnIf_StillOne()
    {
        await using var program = await Users();
        var read = -1;

        await (await Run(program, async context => read = Read(await Table(context)), [Select("all", All), Set("name", "%all.name%"),
            each => Make.Step("if %all%, set %is%", Make.Action(each.Writer, "condition", "if", ("Left", "%all%")), Set("is", true)(each).Actions[0]), Look()])).IsSuccess();

        await Assert.That(read).IsEqualTo(1);
        await Assert.That((await program.User.Variable.Get("name")).Peek().ToString()).IsEqualTo("n1");
    }

    [Test] public async Task AfterTheThirdRow_Three()
    {
        await using var program = await Users();
        var read = -1;

        await (await Run(program, async context => read = Read(await Table(context)), [Select("all", All), Set("name", "%all[2].name%"), Look()])).IsSuccess();

        await Assert.That(read).IsEqualTo(3);
        await Assert.That((await program.User.Variable.Get("name")).Peek().ToString()).IsEqualTo("n3");
    }

    [Test] public async Task AfterCount_AllAreRead_AndASecondCountReadsNoMore()
    {
        await using var program = await Users();
        var (read, free) = (-1, -1);

        await (await Run(program, async context => (read, free) = (Read(await Table(context)), Pool(program).Free),
            [Select("all", All), Set("count", "%all!count%"), Set("again", "%all!count%"), Look()])).IsSuccess();

        await Assert.That(read).IsEqualTo(1000);
        // with the last row the connection went back
        await Assert.That(free).IsEqualTo(Pool(program).Open);
        await Assert.That((await program.User.Variable.Get("again")).Peek().ToString()).IsEqualTo("1000");
    }

    // one row asked for: the rest are never read, and the connection is back when the step is done
    [Test] public async Task OneRow_IsAllThatIsRead_AndTheConnectionGoesBack()
    {
        await using var program = await Users();
        var free = -1;

        // rows with no end, which whoever read on would read for as long as it may
        var began = System.Diagnostics.Stopwatch.StartNew();
        await (await Run(program, _ => { free = Pool(program).Free; return Task.CompletedTask; }, [One("one", Rows), Look()])).IsSuccess();

        await Assert.That(began.ElapsedMilliseconds).IsLessThan(3000);
        await Assert.That(free).IsEqualTo(Pool(program).Open);
        await Assert.That((await program.User.Variable.Get("one")).Peek().Clr<object>()).IsEqualTo(1L);
    }

    // the row when it has more columns, and empty when there is none
    [Test] public async Task OneRow_IsTheRow_AndNoneIsEmpty()
    {
        await using var program = await Users(2);

        await (await program.Run(One("user", "select * from users where id = @id", ("id", 2L)), Set("name", "%user.name%"),
            One("none", "select * from users where id = 7"), One("nothing", "select name from users where id = 7"))).IsSuccess();

        await Assert.That((await program.User.Variable.Get("name")).Peek().ToString()).IsEqualTo("n2");
        await Assert.That((await program.User.Variable.Get("none")).IsEmpty().Result).IsTrue();
        await Assert.That((await program.User.Variable.Get("nothing")).IsEmpty().Result).IsTrue();
    }

    // each row, through the step that walks them
    [Test] public async Task ForeachOverATable_RunsOnceForEachRow()
    {
        await using var program = await Users(5);
        await program.Goal("/Note.goal", Set("notes", "%notes%%user.name%,"));

        await (await program.Run(Set("notes", ""), Select("all", All), each => Make.Step("foreach %all%, call Note user=%user%",
            Make.Action(each.Writer, "loop", "foreach", ("Collection", "%all%"), Make.Param(each.Writer, "Item", "%user%", "variable")),
            Make.Action(each.Writer, "goal", "call", ("Name", "Note"))))).IsSuccess();

        await Assert.That((await program.User.Variable.Get("notes")).Peek().ToString()).IsEqualTo("n1,n2,n3,n4,n5,");
    }

    // ---- what is there when the step runs

    // half read, then what changes underneath: every row is as it was when the step ran
    [Test] public async Task AnotherConnectionUpdatesAll_TheRowsAreAsTheyWere()
    {
        await using var program = await Users();

        await (await Run(program, _ => { Past(program, "update users set name = 'new'"); return Task.CompletedTask; },
            [Select("all", All), Set("name", "%all[2].name%"), Look(), Set("last", "%all[999].name%"), Set("count", "%all!count%")])).IsSuccess();

        await Assert.That((await program.User.Variable.Get("last")).Peek().ToString()).IsEqualTo("n1000");
        await Assert.That((await Table(program.User)).Items(program.User).Any(row => ((dict)row.Peek()).Stored("name") is "new")).IsFalse();
    }

    [Test] public void TheSameTransactionUpdatesAll_TheRowsAreAsTheyWere() => Assert.Fail("Not implemented");
    [Test] public void TheSameTransactionDeletesAll_EveryRowIsStillThere() => Assert.Fail("Not implemented");

    // a select half read, a write by another connection, and a second select in the same goal: it sees the write, and the
    // first one's rows, read before it ran, are as they were. The run is on the one connection all the while
    [Test] public async Task ASecondSelect_SeesWhatWasWrittenSinceTheFirst()
    {
        await using var program = await Users();
        var (rows, open) = (-1, -1);

        await (await Run(program, _ => { Past(program, "update users set name = 'new'"); return Task.CompletedTask; },
            [Select("all", All), Look(), Select("again", All), Look(1), Set("now", "%again.name%"), Set("then", "%all[5].name%")],
            async context => (rows, open) = (Read(await Table(context)), Pool(program).Open))).IsSuccess();

        await Assert.That(rows).IsEqualTo(1000);
        await Assert.That(open).IsEqualTo(1);
        await Assert.That((await program.User.Variable.Get("now")).Peek().ToString()).IsEqualTo("new");
        await Assert.That((await program.User.Variable.Get("then")).Peek().ToString()).IsEqualTo("n6");
    }

    // the same from a goal that is called, which its caller's open answer is outward from
    [Test] public async Task ACalledGoalsSelect_SeesWhatWasWritten()
    {
        await using var program = await Users();
        await program.Goal("/Again.goal", One("now", All + " limit 1"));

        await (await Run(program, _ => { Past(program, "update users set name = 'new'"); return Task.CompletedTask; },
            [Select("all", All), Look(), Do("goal", "call", ("Name", "Again")), Look(1)],
            context => { read = Pool(program); return Task.CompletedTask; })).IsSuccess();

        // the caller's answer was read before it, so nobody holds a connection
        await Assert.That(read.Free).IsEqualTo(read.Open);
        await Assert.That(((await program.User.Variable.Get("now")).Peek() as dict)?.Stored("name")).IsEqualTo("new");
    }
    private (int Open, int Free) read;

    // ---- nobody asks for the rest

    // nobody read them and the goal ends: the connection is back in the pool
    [Test] public async Task UnreadRows_AtTheGoalsEnd_TheConnectionGoesBack()
    {
        await using var program = await Users();
        var (free, open) = (-1, -1);

        await (await Run(program, _ => { (open, free) = Pool(program); return Task.CompletedTask; }, [Select("all", All), Look()])).IsSuccess();

        // held while the goal ran, back after
        await Assert.That(free).IsEqualTo(open - 1);
        await Assert.That(Pool(program).Free).IsEqualTo(open);
    }

    // the variable lives on in the caller
    [Test] public async Task UnreadRows_ReadByTheCaller_AreAllThere()
    {
        await using var program = await Users();
        await program.Goal("/Find.goal", Select("all", All), Do("goal", "return", ("Data", "%all%")));

        await (await program.Run(each => Make.Step("call Find, write to %found%",
            [.. Do("goal", "call", ("Name", "Find"))(each).Actions, .. Set("found", "%!data%")(each).Actions]), Set("count", "%found!count%"), Set("last", "%found[999].name%"))).IsSuccess();

        await Assert.That((await program.User.Variable.Get("count")).Peek().ToString()).IsEqualTo("1000");
        await Assert.That((await program.User.Variable.Get("last")).Peek().ToString()).IsEqualTo("n1000");
    }

    // rows with no end that nobody asks for: the goal ends after the five seconds they get, and who asks past the ones that
    // were read is told why
    [Test, Timeout(60_000)] public async Task RowsWithNoEnd_NobodyReads_EndWithTheGoal(CancellationToken stop)
    {
        await using var program = await Users(1);
        // far apart, so few are read in that time
        var began = System.Diagnostics.Stopwatch.StartNew();

        await (await program.Run(Select("all", Rows + " where x % 100000 = 1"))).IsSuccess();

        await Assert.That(began.ElapsedMilliseconds).IsBetween(4500, 15_000);
        var pool = Pool(program);
        await Assert.That(pool.Free).IsEqualTo(pool.Open);
        var all = await Table(program.User);
        await Assert.That(((dict)all.First(program.User)!.Peek()).Stored("x")).IsEqualTo(1L);
        var late = await Assert.That(() => all.CountRaw).Throws<global::app.error.AppException>();
        await Assert.That(late!.Error.Key).IsEqualTo("RowsUnread");
        await Assert.That(late.Error.Message).Contains("5 seconds");
    }

    // ---- a stop

    // between two rows it stops the one who asks, and the table goes on when it is asked again
    [Test] public async Task AStopBetweenTwoRows_StopsTheAsker_AndTheTableGoesOn()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        using var limit = new CancellationTokenSource();
        using var run = opened.User.Child(opened.App.actor.list.User, limit.Token);
        // the step's own time limit, which is over with the step
        var rows = (table)(await connection.Run($"{Rows} limit 1000", null, new global::app.module.db.code.sqlite.allow.select(), run)).Peek();
        var deadline = new CancellationTokenSource();
        run.PushCancellation(deadline);
        deadline.Cancel();

        await Assert.That((await Assert.That(() => rows.At(4, run)).Throws<global::app.error.AppException>())!.Error.Key).IsEqualTo("Cancelled");
        run.PopCancellation();

        await Assert.That(((dict)rows.At(4, run)!.Peek()).Stored("x")).IsEqualTo(5L);
        await Assert.That(rows.CountRaw).IsEqualTo(1000);
    }

    // the run is stopped while the goal holds half read rows: they are closed, not read
    [Test, Timeout(30_000)] public async Task ACancelInTheMiddle_ClosesTheReading(CancellationToken stop)
    {
        await using var program = await Users(1);
        using var limit = new CancellationTokenSource();
        using var run = program.User.Child(program.App.actor.list.User, limit.Token);
        await program.App.actor.list.User.@event.Add(new global::app.@event.code.@this(program.App.type.list["step"], "start", global::app.@event.When.after,
            (_, data, _) => { limit.Cancel(); return Task.FromResult(data); }, program.App.actor.list.User, global::app.@event.code.@this.Always));
        var began = System.Diagnostics.Stopwatch.StartNew();

        var stopped = await program.Run(run, Select("all", Rows), Set("x", 1));

        await Assert.That(stopped.Error!.Key).IsEqualTo("Cancelled");
        // rows with no end, which would have been read for five seconds
        await Assert.That(began.ElapsedMilliseconds).IsLessThan(3000);
        var pool = Pool(program);
        await Assert.That(pool.Free).IsEqualTo(pool.Open);
    }

    // SQL that fails when it runs: the select step's own on error is asked, never a later step's
    [Test] public async Task SqlThatFailsWhenItRuns_FailsInItsOwnStep()
    {
        await using var program = await Users(1);

        await (await program.Run(
            Says("select what fails, on error set %asked%", Select("all", "select abs(-9223372036854775807 - 1) as v"),
                each => Make.Action(each.Writer, "on", "error", Make.Recovery(each.Writer, Set("asked", "select")(each).Actions[0]))),
            Set("after", 1))).IsSuccess();

        await Assert.That((await program.User.Variable.Get("asked")).IsInitialized).IsTrue();
        await Assert.That((await program.User.Variable.Get("after")).IsInitialized).IsTrue();
    }

    // ---- many at once

    // many runs, each with an open answer, more of them than the pool has connections
    [Test, Timeout(60_000)] public async Task MoreOpenSelectsThanConnections_AreAllRead(CancellationToken stop)
    {
        await using var program = await Users();
        var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked",
            Select("all", All)(program), Look()(program), Set("last", "%all[999].name%")(program)));
        var there = 0;
        var together = new TaskCompletionSource();
        await program.App.actor.list.User.@event.Add(new global::app.@event.code.@this(program.App.type.list["step"], "start", global::app.@event.When.after, async (item, data, _) =>
        {
            // each stands with its answer open until all of them have one
            if (((global::app.goal.step.@this)item).Text != "look 0") return data;
            if (Interlocked.Increment(ref there) == 40) together.SetResult();
            await together.Task;
            return data;
        }, program.App.actor.list.User, global::app.@event.code.@this.Always));
        var runs = Enumerable.Range(0, 40).Select(_ => program.User.Child(program.App.actor.list.User, default)).ToList();

        foreach (var answer in await Task.WhenAll(runs.Select(run => Task.Run(() => goal.Start(run))))) await answer.IsSuccess();

        foreach (var run in runs)
        {
            await Assert.That((await run.Variable.Get("last")).Peek().ToString()).IsEqualTo("n1000");
            run.Dispose();
        }
        var pool = Pool(program);
        await Assert.That(pool.Open).IsLessThanOrEqualTo(16);
        await Assert.That(pool.Free).IsEqualTo(pool.Open);
    }

    // every connection held by statements that run: the step stops with an error after a time, and doesn't hang
    [Test, Timeout(60_000)] public async Task APoolHeldByOthers_StopsWithAnError(CancellationToken stop)
    {
        await using var program = await Users(1);
        using var limit = new CancellationTokenSource();
        var runs = Enumerable.Range(0, 16).Select(_ => program.User.Child(program.App.actor.list.User, limit.Token)).ToList();
        // SQLite's own step holds a thread for as long as it runs, so each has one of its own
        var running = runs.Select(run => Task.Factory.StartNew(() => program.Run(run, One("most", $"select max(x) as most from ({Rows})")),
            CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap()).ToList();
        for (var i = 0; i < 200 && Pool(program) is not (16, 0); i++) await Task.Delay(25);
        await Assert.That(Pool(program)).IsEqualTo((16, 0));

        var began = System.Diagnostics.Stopwatch.StartNew();
        var busy = await program.Run(Select("all", All));

        await Assert.That(busy.Error!.Key).IsEqualTo("DatabaseBusy");
        await Assert.That(began.ElapsedMilliseconds).IsBetween(4500, 20_000);
        limit.Cancel();
        await Task.WhenAll(running);
        await (await program.Run(Select("all", All))).IsSuccess();
        foreach (var run in runs) run.Dispose();
    }

    // a select half read, then an ask that waits
    [Test] public async Task BeforeAnAskThatWaits_TheConnectionGoesBack_AndEveryRowIsThereAfter()
    {
        await using var program = await Users();
        program.App.actor.list.User.Channel.Register(new Waits(program.App.actor.list.User.Channel));

        var waits = await program.Run(Select("all", All), Set("name", "%all[2].name%"), Do("output", "ask", ("Question", "go on?")));

        await Assert.That(waits.Exits).IsTrue();
        var pool = Pool(program);
        await Assert.That(pool.Free).IsEqualTo(pool.Open);
        await Assert.That((await Table(program.User)).CountRaw).IsEqualTo(1000);
    }

    private sealed class Waits : global::app.channel.type.message.@this
    {
        internal Waits(global::app.channel.list.@this channels) : base(channels)
        {
            Name = "input";
            Direction = ChannelDirection.Bidirectional;
        }

        public override Task<global::app.data.@this> Write(global::app.data.@this data, CancellationToken ct = default) => Task.FromResult(data.Context.Ok());

        public override Task<global::app.data.@this> Read(CancellationToken ct = default) => Task.FromResult(Context!.Null());
    }
}
