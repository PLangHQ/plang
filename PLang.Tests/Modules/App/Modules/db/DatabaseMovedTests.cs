using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;
using raw = SQLitePCL.raw;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// A database whose file is deleted, or has another put in its place, while the program runs: what comes next is what a
/// restart would do, and no write answers success and is lost. A step whose file is gone tries again, so one that never found
/// the new one would never end: each test has a time to end in.
/// </summary>
[Timeout(60_000)]
public class DatabaseMovedTests
{
    private const string All = "select group_concat(product) from (select product from orders order by id)";
    private const string Lines = "select group_concat(line) from (select line from log order by id)";
    private const string Tables = "select group_concat(name) from (select name from sqlite_master where type = 'table' order by name)";

    // a program with a database for each user, and `old`, somebody else's, with a row in each and in its own
    private static async Task<Program> Started()
    {
        var program = new Program();
        await program.Goal("/UserTables.goal", Create(Orders), Create(Log));
        await program.Goal("/Setup.goal", Source("users/%user.id%", "UserTables"), Source("old", path: "shop/old.sqlite"), Create(Orders), Create(Log));
        await program.Goal("/Start.goal");
        System.IO.Directory.CreateDirectory(program.At("shop"));
        File(program.At("shop/old.sqlite"), Orders);
        await (await program.Start()).IsSuccess();
        foreach (var source in new[] { "users/5", "data", "old" })
            await (await program.Run(In(source, Order("first")), In(source, Select("all", "select product from orders")))).IsSuccess();
        return program;
    }

    // a database in the file at `path`, made past plang by `sql`
    private static void File(string path, params string[] sql)
    {
        SQLitePCL.Batteries_V2.Init();
        raw.sqlite3_open(path, out var handle);
        foreach (var each in sql)
            if (raw.sqlite3_exec(handle, each) != raw.SQLITE_OK) throw new InvalidOperationException(raw.sqlite3_errmsg(handle).utf8_to_string());
        raw.sqlite3_close_v2(handle);
    }

    private static string At(Program program, string source) => source == "old" ? program.At("shop/old.sqlite") : program.In(source);

    // the file of `source` goes: with its folder, or alone, and what SQLite has beside it stays
    private static void Delete(Program program, string source, bool isAlone = false)
    {
        if (isAlone)
        {
            System.IO.File.Delete(At(program, source));
            return;
        }
        var folder = System.IO.Path.GetDirectoryName(At(program, source))!;
        for (var tries = 0; ; tries++)
            try
            {
                System.IO.Directory.Delete(folder, true);
                return;
            }
            // one who writes made a new file in it while it went
            catch (System.IO.IOException) when (tries < 100 && System.IO.Directory.Exists(folder)) { }
    }

    // another file is put in the place of the one of `source`, with the row `backup`
    private static void Replace(Program program, string source, bool isAlone)
    {
        File(program.At("backup.sqlite"), Orders, "insert into orders(id, product) values (1, 'backup')");
        if (!isAlone)
        {
            Delete(program, source);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(At(program, source))!);
        }
        System.IO.File.Move(program.At("backup.sqlite"), At(program, source), overwrite: true);
    }

    // what a new app on the folder reads
    private static async Task<object?> Restarted(Program program, string source, string sql)
    {
        await (await program.Start()).IsSuccess();
        await (await program.Run(In(source, One("seen", sql)))).IsSuccess();
        return await program.Has("seen");
    }

    // ---- its file is gone

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AUsersFileIsGone_TheNextWriteMakesItAnew_AndItsRowIsInIt(bool isAlone)
    {
        await using var program = await Started();
        Delete(program, "users/5", isAlone);

        await (await program.Run(In("users/5", Order("next")), In("users/5", Line("a")), In("users/5", One("seen", All)))).IsSuccess();

        await Assert.That(await program.Has("seen")).IsEqualTo("next");
        await Assert.That(await Restarted(program, "users/5", All)).IsEqualTo("next");
        await Assert.That(await Restarted(program, "users/5", Lines)).IsEqualTo("a");
    }

    // the program's own is made by Setup, as it starts: until then a write stops, each time, and nothing is made
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheProgramsOwnFileIsGone_AWriteStops_AndTheNextStartMakesIt(bool isAlone)
    {
        await using var program = await Started();
        Delete(program, "data", isAlone);

        for (var i = 0; i < 2; i++)
        {
            var stopped = await program.Run(Order("next"));
            await Assert.That(stopped.Error!.Key).IsEqualTo("DatabaseMissing");
            await Assert.That(stopped.Error.Message).Contains("start it again");
        }
        await Assert.That((await program.Run(One("seen", All))).Error!.Key).IsEqualTo("DatabaseMissing");
        await Assert.That(System.IO.File.Exists(program.Database)).IsFalse();

        await (await program.Start()).IsSuccess();
        await (await program.Run(Order("after"))).IsSuccess();
        await Assert.That(await Restarted(program, "data", All)).IsEqualTo("after");
    }

    // Setup runs again in the same process, as a second start of the app does: it makes what is gone from its first step
    [Test] public async Task TheProgramsOwnFileIsGone_SetupMakesItAgain_InTheSameApp()
    {
        await using var program = await Started();
        Delete(program, "data");

        await (await program.App.Start()).IsSuccess();
        await (await program.Run(Order("after"))).IsSuccess();

        await Assert.That(await Restarted(program, "data", All)).IsEqualTo("after");
    }

    // it was closed before its file went, since more of the users' are open than may be: it stops all the same, also when
    // nothing but Setup, which found all of it done, was on it
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheProgramsOwnFileIsGone_AfterItWasClosed_AWriteStops(bool isStartedAgain)
    {
        await using var program = await Started();
        if (isStartedAgain) await (await program.Start()).IsSuccess();
        await (await program.Run(Set("!db.setting.open.max", 3))).IsSuccess();
        for (var id = 100; id < 105; id++) await (await program.Run(In($"users/{id}", Order("x")))).IsSuccess();
        Delete(program, "data");

        await Assert.That((await program.Run(Order("next"))).Error!.Key).IsEqualTo("DatabaseMissing");
        await Assert.That(System.IO.File.Exists(program.Database)).IsFalse();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SomebodyElsesFileIsGone_AWriteStops_AndNoneIsMade(bool isAlone)
    {
        await using var program = await Started();
        Delete(program, "old", isAlone);

        for (var i = 0; i < 2; i++) await Assert.That((await program.Run(In("old", Order("next")))).Error!.Key).IsEqualTo("DatabaseMissing");
        await Assert.That(System.IO.File.Exists(program.At("shop/old.sqlite"))).IsFalse();
    }

    // ---- another file is there

    // alone, the old one's journal is left beside it: nothing of that is read into the new one
    [Test]
    [Arguments("users/5", false)]
    [Arguments("users/5", true)]
    [Arguments("data", false)]
    [Arguments("data", true)]
    [Arguments("old", false)]
    [Arguments("old", true)]
    public async Task AnotherFileIsThere_ItIsOpened_AndTheRowIsInIt(string source, bool isAlone)
    {
        await using var program = await Started();
        Replace(program, source, isAlone);

        await (await program.Run(In(source, Order("next")), In(source, One("seen", All)))).IsSuccess();

        await Assert.That(await program.Has("seen")).IsEqualTo("backup,next");
        // a user's has no marks, so what its setup goal makes and it lacks is made
        if (source == "users/5") await Assert.That(Program.AskFile(program.In(source), Tables)).IsEqualTo("log,orders,plang_setup");
        await Assert.That(await Restarted(program, source, All)).IsEqualTo("backup,next");
    }

    // nobody wrote after it was put there: the program ends, and leaves nothing of the old one for the next to read
    [Test] public async Task AnotherFileIsThere_AndTheProgramEnds_ItIsWhatIsRead()
    {
        await using var program = await Started();
        Replace(program, "users/5", isAlone: true);

        await Assert.That(await Restarted(program, "users/5", All)).IsEqualTo("backup");
    }

    // ---- at the same time

    // many at once, and a select half read that began before: it has the old rows to their end, and every write is there
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ManyWriteAtOnce_WhenItIsGone_EachRowIsThere(bool isReplaced)
    {
        await using var program = await Started();
        await (await program.Run([.. Enumerable.Range(0, 5).Select(i => In("users/5", Order($"{i}")))])).IsSuccess();
        using var run = program.User.Child(program.User.Actor, CancellationToken.None);
        var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked", In("users/5", Select("all", "select product from orders"))(program),
            Sleep(1000)(program), Set("many", "%all!count%")(program)));
        var reading = goal.Start(run);
        await Task.Delay(300);
        if (isReplaced) Replace(program, "users/5", isAlone: true); else Delete(program, "users/5");

        var all = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => Task.Run(() => Beside(program, In("users/5", Order($"next{i}"))))));

        foreach (var answer in all) await answer.IsSuccess();
        await (await reading).IsSuccess();
        await Assert.That((await run.Variable.Get("many")).Peek().ToString()).IsEqualTo("6");
        await Assert.That(program.Ask("users/5", "select count(*) from orders where product like 'next%'")).IsEqualTo("20");
        if (isReplaced) await Assert.That(program.Ask("users/5", "select count(*) from orders")).IsEqualTo("21");
    }

    // a select that reads the orders, and takes a second or so
    private static readonly Func<Program, Make.StepDef> _long = In("users/5", One("long",
        "with recursive n(x) as (select 1 union all select x + 1 from n limit 4000000) select count(*) + (select count(*) from orders) from n"));

    // the one connection there is runs a statement when another file is put there: whoever comes meanwhile is never on the old
    // one, nor on the new one beside the old one's journal
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnotherFileIsThere_WhileAStatementRuns_WhoComesIsOnIt(bool isWriting)
    {
        await using var program = await Started();
        var running = Task.Run(() => Beside(program, _long));
        await Task.Delay(150);
        Replace(program, "users/5", isAlone: true);

        Func<Program, Make.StepDef>[] steps = [.. isWriting ? new[] { In("users/5", Order("next")) } : [], In("users/5", One("seen", All))];
        var answer = await program.Run(steps);
        await (await running).IsSuccess();
        // on a machine that is busy the statement takes longer than anybody waits: then nothing was done, and who comes after it is on
        // the new one
        if (answer.Error?.Key == "DatabaseBusy") answer = await program.Run(steps);

        await answer.IsSuccess();
        await Assert.That(await program.Has("seen")).IsEqualTo(isWriting ? "backup,next" : "backup");
        await Assert.That(await Restarted(program, "users/5", All)).IsEqualTo(isWriting ? "backup,next" : "backup");
    }

    // nothing moved: who comes gets a connection beside the one that is busy, and doesn't wait for it
    [Test] public async Task AStatementRuns_AndTheFileIsWhereItWas_NobodyWaits()
    {
        await using var program = await Started();
        var running = Task.Run(() => Beside(program, _long));
        await Task.Delay(100);

        await (await Beside(program, In("users/5", Order("next")), In("users/5", One("seen", All)))).IsSuccess();

        await Assert.That(running.IsCompleted).IsFalse();
        await (await running).IsSuccess();
    }

    // the file goes while others write: each that began after it was gone has its row in the one that is there
    [Test] public async Task TheFileGoes_WhileOthersWrite_NoneThatCameAfterIsLost()
    {
        await using var program = await Started();
        var isGone = false;
        var after = new System.Collections.Concurrent.ConcurrentBag<string>();
        var writing = Enumerable.Range(0, 4).Select(writer => Task.Run(async () =>
        {
            for (int i = 0, late = 0; late < 20; i++)
            {
                var isAfter = Volatile.Read(ref isGone);
                var answer = await Beside(program, In("users/5", Order($"{writer}-{i}")));
                await answer.IsSuccess();
                if (!isAfter) continue;
                after.Add($"{writer}-{i}");
                late++;
            }
        })).ToList();
        await Task.Delay(50);
        Delete(program, "users/5");
        Volatile.Write(ref isGone, true);
        await Task.WhenAll(writing);

        var kept = program.Ask("users/5", "select product from orders").Split(',');
        await Assert.That(after.Count).IsEqualTo(80);
        await Assert.That(after.Except(kept).Count()).IsEqualTo(0);
    }

    // selects at once need more connections than there are, and one more can't be opened on the old file: they read what is there
    [Test] public async Task ManyReadAtOnce_WhenItIsGone_NoneFails()
    {
        await using var program = await Started();
        Delete(program, "users/5");

        var all = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => Beside(program, In("users/5", Select("all", "select product from orders")), Sleep(200)))));

        foreach (var answer in all) await answer.IsSuccess();
        await Assert.That(System.IO.File.Exists(program.In("users/5"))).IsFalse();
    }

    // its setup goal is running when the folder goes: all of it is done again on the one that is made
    [Test] public async Task ItGoes_WhileItIsSetUp_TheRowIsThereInTheEnd()
    {
        await using var program = new Program();
        await program.Goal("/UserTables.goal", Create(Orders), Sleep(500), Create(Log));
        await program.Goal("/Setup.goal", Source("users/%user.id%", "UserTables"));
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();
        var writing = Beside(program, In("users/5", Order("hat")));
        await Task.Delay(250);
        Delete(program, "users/5");

        await (await writing).IsSuccess();

        await Assert.That(await Restarted(program, "users/5", All)).IsEqualTo("hat");
        await Assert.That(program.Ask("users/5", Tables)).IsEqualTo("log,orders,plang_setup");
    }

    private static async Task<global::app.data.@this> Beside(Program program, params Func<Program, Make.StepDef>[] step)
    {
        using var run = program.User.Child(program.User.Actor, CancellationToken.None);
        var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked", step.Select(each => each(program)).ToArray()));
        return await goal.Start(run);
    }

    // ---- many rows

    [Test] public async Task ManyRowsInOneStatement_WhenItIsGone_AreAllThere()
    {
        await using var program = await Started();
        Delete(program, "users/5");
        var rows = Enumerable.Range(0, 200).Select(i => (object?)new Dictionary<string, object?> { ["product"] = $"p{i}" }).ToList();

        await (await program.Run(In("users/5", Each("insert", null, "insert into orders(id, product) values (@id, @product)", rows, "product=product")))).IsSuccess();

        await Assert.That(await Restarted(program, "users/5", "select count(*) from orders")).IsEqualTo(200L);
    }

    // a step came before that was found, and asks for its connection after the pool has ended: it is told why there is none, so
    // it is done on the new one
    [Test] public async Task ItIsGone_WhoAsksForAConnectionLater_IsToldSo()
    {
        await using var opened = await Opened.File();
        using (var connection = await opened.Database.connection.Take(opened.User)) await (await opened.Run(connection, Orders)).IsSuccess();
        await Assert.That(opened.Database.Enter()).IsTrue();
        System.IO.Directory.Delete(opened.At("sub"), true);
        await Assert.That(opened.Database.IsLost).IsTrue();

        foreach (var isEnded in new[] { false, true })
        {
            if (isEnded) await opened.Database.Close(opened.User);
            var stopped = await Assert.That(async () => await opened.Database.connection.Take(opened.User)).Throws<global::app.error.AppException>();
            await Assert.That(stopped!.Error.Key).IsEqualTo("DatabaseMissing");
        }
    }

    // it was gone before a transaction began: none of its work is done, a setup goal's steps among it
    [Test] public async Task ItIsGone_BeforeATransaction_NoneOfItsWorkIsDone()
    {
        await using var opened = await Opened.File();
        using var connection = await opened.Database.connection.Take(opened.User);
        System.IO.Directory.Delete(opened.At("sub"), true);
        var isDone = false;

        var answer = await connection.Write(() =>
        {
            isDone = true;
            return Task.FromResult<global::app.data.@this>(opened.User.Ok());
        }, opened.User);

        await Assert.That(answer.Error!.Key).IsEqualTo("DatabaseMissing");
        await Assert.That(isDone).IsFalse();
    }

    // it goes between the first row and the save: nothing is said to be saved
    [Test] public async Task ItGoes_InATransaction_NothingIsSaidToBeSaved()
    {
        await using var opened = await Opened.File();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, Orders)).IsSuccess();

        var answer = await connection.Write(async () =>
        {
            var done = await opened.Run(connection, "insert into orders(product) values ('hat')");
            System.IO.Directory.Delete(opened.At("sub"), true);
            return done;
        }, opened.User);

        await Assert.That(answer.Error!.Key).IsEqualTo("DatabaseMissing");
    }
}
