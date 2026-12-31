using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// Create data source writes what one is, in Setup alone. Its setup goal runs when its database is first written to: all of
/// it is saved or none, on one connection, with the variables of its name.
/// </summary>
public class DataSourceSetupTests
{
    private const string Products = "select product from orders order by id";
    private const string Lines = "select line from log order by id";
    private const string User = "users/%user.id%";

    // a program whose Setup is `setup`, with the goal UserTables, started
    private static async Task<(Program Program, global::app.data.@this Answer)> With(params Func<Program, Make.StepDef>[] setup)
    {
        var program = new Program();
        await program.Goal("/UserTables.goal", Create(Orders), Create(Log));
        await program.Goal("/Setup.goal", setup);
        await program.Goal("/Start.goal");
        return (program, await program.Start());
    }

    // ---- create data source

    [Test] public async Task CreateDataSource_MakesNoDatabase_AndTheStepsAfterItAreOnData()
    {
        var (program, answer) = await With(Source(User, "UserTables"), Create(Log), Line("setup"));
        await using var _ = program;

        await answer.IsSuccess();

        await Assert.That(program.Ask(Lines)).IsEqualTo("setup");
        await Assert.That(System.IO.Directory.GetDirectories(program.At(".data/.db")).Length).IsEqualTo(1);
        // seen at once in the same process, and by the next
        for (var i = 0; i < 2; i++)
        {
            await (await program.Run(In("users/5", Order("hat")))).IsSuccess();
            await (await program.Start()).IsSuccess();
        }
        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("hat,hat");
    }

    [Test]
    [Arguments("data", null, null, "DataSourceNameRefused")]
    [Arguments("Main", null, null, "DataSourceNameRefused")]
    [Arguments("temp", null, null, "DataSourceNameRefused")]
    [Arguments("%a%/%a%", null, null, "DataSourceNameRefused")]
    [Arguments("shop", "%file%.sqlite", null, "DataSourceNameRefused")]
    // every user's would be the one file
    [Arguments("shops/%user.id%", "shop.sqlite", null, "DataSourceNameRefused")]
    [Arguments("shop", null, "oracle", null)]
    [Arguments("shop", null, "../x.dll", null)]
    // it could be the program's own
    [Arguments("%name%", null, null, "DataSourceTwice")]
    public async Task ADataSourceThatCantBe_IsRefused(string name, string? path, string? kind, string? key)
    {
        var (program, answer) = await With(Create(Log), Set("file", "shop"), Source(name, "UserTables", path, kind));
        await using var _ = program;

        await answer.IsFailure();
        if (key != null) await Assert.That(answer.Error!.Key).IsEqualTo(key);
        await Assert.That((await (await program.App.store.GetAll<global::app.type.item.@this>("db.source")).Value())!.CountRaw).IsEqualTo(0);
        await Assert.That(System.IO.Directory.GetDirectories(program.At(".data/.db")).Length).IsEqualTo(1);
    }

    // two values beside each other in one part would be one name for two pairs of them; a step that says one isn't read
    [Test]
    [Arguments("user-%id%")]
    [Arguments("%a%-%b%")]
    [Arguments("%a%%b%")]
    [Arguments("users//x")]
    [Arguments("users/")]
    [Arguments("/users")]
    [Arguments("users/..")]
    [Arguments("./users")]
    [Arguments("")]
    public async Task ANameThatIsNone_IsRefused(string name)
    {
        await using var program = new Program();

        foreach (var step in new[] { Source(name, "UserTables"), On(name), In(name, Order("x")) })
            await Assert.That(Assert.Throws<global::app.error.AppException>(() => step(program)).Error.Key).IsEqualTo("DataSourceNameRefused");
    }

    // one whose name another's could be too, and two with one file
    [Test]
    [Arguments("users/%user.id%", "users/5", null, null)]
    [Arguments("users/5", "users/%id%", null, null)]
    [Arguments("a/%x%", "%x%/b", null, null)]
    [Arguments("shop", "store", "shop.sqlite", "Shop.sqlite")]
    public async Task TwoThatCouldBeOneDatabase_AreRefused(string first, string second, string? firstPath, string? secondPath)
    {
        var (program, answer) = await With(Source(first, "UserTables", firstPath), Source(second, "UserTables", secondPath));
        await using var _ = program;

        await Assert.That(answer.Error!.Key).IsEqualTo("DataSourceTwice");
    }

    // refused where create is
    [Test] public async Task CreateDataSource_OutsideSetup_IsRefused()
    {
        await using var program = await Program.WithUsers(Source("shop", "UserTables"));
        await Assert.That((await program.Run(Source("shop"))).Error!.Key).IsEqualTo("OutsideSetup");
        // nor is it a step of a setup goal
        await Assert.That((await program.Run(In("users/5", Order("x")))).Error!.Key).IsEqualTo("OutsideSetup");

        await program.Goal("/Make.goal", Source("shop", "UserTables"));
        await program.Goal("/Setup.goal", Create(Log), Call("/Make"));
        await Assert.That((await program.Start()).Error!.Key).IsEqualTo("OutsideSetup");
    }

    // a step's mark is its words, and they would be the same for another database
    [Test] public async Task SetDataSource_InSetup_IsRefused_AndSaysWhatToWrite()
    {
        var (program, answer) = await With(Source(User, "UserTables"), On("users/5"));
        await using var _ = program;

        await Assert.That(answer.Error!.Key).IsEqualTo("SetInSetup");
        await Assert.That(answer.Error.Message).Contains("in data source users/5");
    }

    // a step of Setup that says another data source: its rows and its mark are there, once
    [Test] public async Task ASetupStepInAnotherDataSource_RunsOnce_AndIsMarkedThere()
    {
        var (program, answer) = await With(Source(User, "UserTables"), In("users/5", Order("hat")));
        await using var _ = program;
        await answer.IsSuccess();

        await (await program.Start()).IsSuccess();

        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("hat");
        await Assert.That(program.Ask("users/5", "select count(*) from plang_setup")).IsEqualTo("3");
        // the user's database deleted: both what it is made of and the step's row are made again
        await program.App.DisposeAsync();
        System.IO.Directory.Delete(program.At(".data/.db/users"), true);
        await (await program.Start()).IsSuccess();
        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("hat");
    }

    // the variable in its name was set by a step that doesn't run again: at the next start it can't be told where the step's
    // mark is, and the step has run
    [Test] public async Task AStepOfSetup_OnADataSourceNamedByAnEarlierStepsVariable_RunsOnce()
    {
        await using var program = new Program();
        await program.Goal("/UserTables.goal", Create(Log));
        await program.Goal("/Setup.goal", Source(User, "UserTables"), Is(5), In(User, Line("seed")));
        await program.Goal("/Start.goal");

        for (var i = 0; i < 3; i++)
        {
            await (await program.Start()).IsSuccess();
            await program.App.DisposeAsync();
        }

        await Assert.That(program.Ask("users/5", Lines)).IsEqualTo("seed");
    }

    // the same words in the setup goal and in Setup, on one database: two steps, and each runs
    [Test] public async Task TheSameWords_InTheSetupGoalAndInSetup_AreTwoSteps()
    {
        await using var program = new Program();
        var words = "add a line";
        await program.Goal("/UserTables.goal", Create(Log), Says(words, Line("x")));
        await program.Goal("/Setup.goal", Source(User, "UserTables"), Says(words, In("users/5", Line("x"))));
        await program.Goal("/Start.goal");

        for (var i = 0; i < 2; i++) await (await program.Start()).IsSuccess();

        await Assert.That(program.Ask("users/5", "select count(*) from log")).IsEqualTo("2");
    }

    // ---- its setup goal

    // the variables there are the name's, as text, wherever its value came from; the program's own aren't there
    [Test]
    [Arguments("number")]
    [Arguments("text")]
    [Arguments("written out")]
    public async Task ItsVariable_IsText_HoweverTheNameWasSaid(string how)
    {
        await using var program = await Program.WithUsers(Create("create table owner(id integer primary key, whole integer, kind)"),
            Insert("insert into owner(id, whole, kind) values (@id, @user, typeof(@user))", ("user", "%user.id%")));

        await (await program.Run(how == "text" ? Is("5") : Is(how == "number" ? 5 : 7),
            In(how == "written out" ? "users/5" : User, Sql("execute", null, "delete from owner where whole = 6")))).IsSuccess();

        await Assert.That(program.Ask("users/5", "select whole, typeof(whole), kind from owner")).IsEqualTo("5 integer text");
    }

    [Test] public async Task ItSeesNoVariableOfWhoCame()
    {
        await using var program = await Program.WithUsers(Create(Log), Line("%secret%"));

        var stopped = await program.Run(Set("secret", "the caller's"), In("users/5", Line("x")));

        await Assert.That(stopped.Error!.Key).IsEqualTo("VariableNotFound");
        await Assert.That(program.Ask("users/5", "select count(*) from sqlite_master")).IsEqualTo("0");
    }

    // drop in the middle, with rows that point to what it drops: they stay, keys are held again after it, and a step that
    // fails after it undoes all of it
    [Test] public async Task ItIsSavedWhole_WithADropInTheMiddle()
    {
        await using var program = new Program();
        const string child = "create table line(id integer primary key, place integer references orders(id))";
        var steps = new List<Func<Program, Make.StepDef>>
        {
            Create(Orders), Create(child), Insert("insert into orders(id, product) values (@id, @product)", ("id", 1), ("product", "hat")),
            Insert("insert into line(id, place) values (@id, @place)", ("place", 1)),
            Do("db", "drop", ("Sql", "drop table orders")), Says("orders again", Create(Orders)),
        };
        await program.Goal("/UserTables.goal", [.. steps, Insert("insert into line(id, place) values (@id, @place)", ("place", 99))]);
        await program.Goal("/Setup.goal", Source(User, "UserTables"));
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();

        // the last row points to nothing
        for (var i = 0; i < 2; i++)
        {
            var stopped = await program.Run(In("users/5", Order("x")));
            await stopped.IsFailure();
            await Assert.That(stopped.Error!.Message).Contains("point");
            await Assert.That(program.Ask("users/5", "select count(*) from sqlite_master")).IsEqualTo("0");
        }

        await program.Goal("/UserTables.goal", [.. steps]);
        await (await program.Start()).IsSuccess();
        await (await program.Run(In("users/5", Order("x")))).IsSuccess();
        await Assert.That(program.Ask("users/5", "select place from line")).IsEqualTo("1");
        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("x");
    }

    // two who come first at once, in one process and in two: one database, set up once
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    public async Task ManyWhoComeFirst_SetItUpOnce(int process)
    {
        await using var program = await Program.WithUsers(Create(Orders), Order("first"), Create(Log), Line("one"));
        await using var other = global::PLang.Tests.Root.App(program.Folder).TestSigning();
        await (await other.Start()).IsSuccess();
        var context = process == 1 ? program.User : other.actor.list.User.Context;

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Task.Run(async () =>
        {
            var from = i % 2 == 0 ? program.User : context;
            using var run = from.Child(from.Actor, CancellationToken.None);
            var goal = await RealGoalLoad.ViaChannel(from.App, Make.Goal(program.Writer, "Asked", In("users/5", Order("own"))(program)));
            return await goal.Start(run);
        })));

        foreach (var answer in answers) await answer.IsSuccess();
        await Assert.That(program.Ask("users/5", "select count(*) from orders where product = 'first'")).IsEqualTo("1");
        await Assert.That(program.Ask("users/5", "select count(*) from orders where product = 'own'")).IsEqualTo("8");
        await Assert.That(program.Ask("users/5", "select count(*) from plang_setup")).IsEqualTo("4");
    }

    // an event's goal writes in the database that is being set up, also when its step names it: it is on the connection that has
    // it, and starts nothing again
    [Test, Timeout(30_000)]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnEventsWriteWhileItIsSetUp_IsPartOfIt(bool isNamed, CancellationToken stop)
    {
        await using var program = await Program.WithUsers(Create(Log), Line("setup"));
        await program.Goal("/Log.goal", isNamed ? In("users/5", Line("event")) : Line("event"));
        await program.AfterEachStep("/Log");

        await (await program.Run(In("users/5", Line("own")))).IsSuccess();

        await Assert.That(program.Ask("users/5", "select line, count(*) from log group by line order by line")).IsEqualTo("event 3,own 1,setup 1");
        await Assert.That(program.Ask(Lines)).IsEqualTo("");
    }

    // a step of the setup goal may name the database it sets up, by the name's own variable too
    [Test]
    [Arguments("users/5")]
    [Arguments(User)]
    public async Task ASetupGoalsStep_MayNameItsOwnDatabase(string name)
    {
        await using var program = await Program.WithUsers(Create(Log), In(name, Line("setup")));

        await (await program.Run(In("users/5", Line("own")))).IsSuccess();

        await Assert.That(program.Ask("users/5", Lines)).IsEqualTo("setup,own");
        await Assert.That(program.Ask(Lines)).IsEqualTo("");
    }

    // and so may a goal it calls on another actor, whose call stack is its own: it is on the connection that has the database
    [Test, Timeout(30_000)] public async Task AGoalItCallsOnAnotherActor_MayNameItToo(CancellationToken stop)
    {
        await using var program = await Program.WithUsers(Create(Log), Do("goal", "call", ("Name", "/Log"), ("Actor", "system")));
        await program.Goal("/Log.goal", In("users/5", Line("system")));

        await (await program.Run(In("users/5", Line("own")))).IsSuccess();

        await Assert.That(program.Ask("users/5", Lines)).IsEqualTo("system,own");
        await Assert.That(program.Ask(Lines)).IsEqualTo("");
    }

    // an event's goal creates nothing there, nor does an ordinary call of the setup goal
    [Test] public async Task OnlyItsOwnStepsMakeTables()
    {
        await using var program = await Program.WithUsers();
        await Assert.That((await program.Run(On("users/5"), Call("/UserTables"))).Error!.Key).IsEqualTo("OutsideSetup");
        await Assert.That(System.IO.File.Exists(program.In("users/5"))).IsFalse();

        await program.Goal("/More.goal", Create("create table more(id integer primary key)"));
        await program.AfterEachStep("/More");
        await program.Run(In("users/5", Order("x")));

        await Assert.That(program.Ask("users/5", "select count(*) from sqlite_master where name = 'more'")).IsEqualTo("0");
    }

    // two setups, each with an event's goal that writes in the other's database: they end
    [Test, Timeout(60_000)] public async Task TwoSetupsThatWriteInEachOthers_End(CancellationToken stop)
    {
        await using var program = await Program.WithUsers(Create(Log), Create(Orders));
        await program.Goal("/Cross.goal", Sleep(300), In("users/%other%", Line("cross")));
        await program.AfterEachStep("/Cross");
        async Task<global::app.data.@this> First(int user, int other)
        {
            using var run = program.User.Child(program.User.Actor, CancellationToken.None);
            var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked", In($"users/{user}", Order("own"))(program)));
            await run.Variable.Set("other", other);
            return await goal.Start(run);
        }

        var began = System.Diagnostics.Stopwatch.StartNew();
        await Task.WhenAll(Task.Run(() => First(1, 2)), Task.Run(() => First(2, 1)));

        await Assert.That(began.ElapsedMilliseconds).IsLessThan(40_000);
        // whoever didn't get through is not half there
        foreach (var user in new[] { "users/1", "users/2" })
            await Assert.That(program.Ask(user, "select count(*) from sqlite_master where name in ('log', 'orders', 'plang_setup')")).IsEqualTo("3").Or.IsEqualTo("0");
    }

    // a step added later runs on a database that is there before the first step that uses it, a select too
    [Test] public async Task AStepAddedLater_RunsBeforeTheFirstThatUsesIt()
    {
        await using var program = await Program.WithUsers();
        await (await program.Run(In("users/5", Order("hat")))).IsSuccess();
        await program.Goal("/UserTables.goal", Create(Orders), Create(Log), Do("db", "alter", ("Sql", "alter table orders add column price integer default 7")));
        await (await program.Start()).IsSuccess();
        await Assert.That(program.Ask("users/5", "select count(*) from pragma_table_info('orders') where name = 'price'")).IsEqualTo("0");

        await (await program.Run(In("users/5", One("price", "select price from orders")))).IsSuccess();

        await Assert.That(await program.Has("price")).IsEqualTo(7L);
        await Assert.That(program.Ask("users/5", "select count(*) from pragma_table_info('orders') where name = 'price'")).IsEqualTo("1");
    }

    // a step of it on another database would be marked in this one
    [Test] public async Task AStepOfItOnAnotherDatabase_IsRefused()
    {
        await using var program = await Program.WithUsers(Create(Log), In("data", Line("x")));

        await Assert.That((await program.Run(In("users/5", Line("y")))).Error!.Key).IsEqualTo("SetupOutside");
        await Assert.That(program.Ask(Lines)).IsEqualTo("");
    }

    // ---- somebody else's

    // plang makes no file for a data source that says no setup goal
    [Test] public async Task WithNoSetupGoal_ItIsNeverMade_AndIsReadAndWrittenWhenItIsThere()
    {
        var (program, answer) = await With(Source("old", path: "old.sqlite"), Create(Log));
        await using var _ = program;
        await answer.IsSuccess();

        foreach (var step in new[] { Order("x"), One("seen", Products) })
            await Assert.That((await program.Run(In("old", step))).Error!.Key).IsEqualTo("DatabaseMissing");
        await Assert.That(System.IO.File.Exists(program.At("old.sqlite"))).IsFalse();

        SQLitePCL.raw.sqlite3_open(program.At("old.sqlite"), out var handle);
        SQLitePCL.raw.sqlite3_exec(handle, Orders);
        SQLitePCL.raw.sqlite3_close_v2(handle);
        await (await program.Run(In("old", Order("hat")), In("old", One("seen", Products)))).IsSuccess();
        await Assert.That(await program.Has("seen")).IsEqualTo("hat");
        await Assert.That(Program.AskFile(program.At("old.sqlite"), "select count(*) from sqlite_master")).IsEqualTo("1");
    }

    // a view in it with no end, each row a megabyte, that nobody reads: the goal ends when 256 of them are read, long before
    // the five seconds are up, and who asks past them is told
    [Test, NotInParallel] public async Task AViewOfLargeValues_NobodyReads_TakesNoMoreThanItsRoom()
    {
        var (program, answer) = await With(Source("old", path: "old.sqlite"), Create(Log));
        await using var _ = program;
        await answer.IsSuccess();
        SQLitePCL.raw.sqlite3_open(program.At("old.sqlite"), out var handle);
        SQLitePCL.raw.sqlite3_exec(handle, $"create view large as {Opened.Numbers} select x, zeroblob(1000000) as body from n");
        SQLitePCL.raw.sqlite3_close_v2(handle);

        var began = System.Diagnostics.Stopwatch.StartNew();
        await (await program.Run(In("old", Select("all", "select x, body from large")))).IsSuccess();

        await Assert.That(began.ElapsedMilliseconds).IsLessThan(4500);
        var all = (global::app.type.table.@this)(await program.User.Variable.Get("all")).Peek();
        var late = await Assert.That(() => all.CountRaw).Throws<global::app.error.AppException>();
        await Assert.That(late!.Error.Key).IsEqualTo("RowsUnread");
        await Assert.That(late.Error.Message).Contains("256 MB");
        await Assert.That(all.At(200, program.User)).IsNotNull();
    }

    // a file that is said and has a setup goal is made there, and no folder among the app's stores
    [Test] public async Task AGivenPath_IsWhereItsDatabaseIs()
    {
        var (program, answer) = await With(Source("shop", "UserTables", "shop.sqlite"));
        await using var _ = program;
        await answer.IsSuccess();

        await (await program.Run(In("shop", Order("hat")), In("shop", One("seen", Products)))).IsSuccess();

        await Assert.That(Program.AskFile(program.At("shop.sqlite"), Products)).IsEqualTo("hat");
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/shop"))).IsFalse();
    }

    // ---- its step is changed

    // it is as the step says now, and the database it had stays where it is, with what is in it
    [Test] public async Task AChangedStep_SaysWhatItIs_AndItsDatabaseStaysWhereItWas()
    {
        var (program, _) = await With(Source("shop", "UserTables"));
        await using var __ = program;
        await (await program.Run(In("shop", Order("hat")))).IsSuccess();

        await program.Goal("/Setup.goal", Source("shop", "UserTables", "shop.sqlite"));
        await (await program.Start()).IsSuccess();
        await (await program.Run(In("shop", Order("cap")))).IsSuccess();

        await Assert.That(Program.AskFile(program.At("shop.sqlite"), Products)).IsEqualTo("cap");
        await Assert.That(program.Ask("shop", Products)).IsEqualTo("hat");
    }

    // another setup goal runs on the database that is there, whose rows stay
    [Test] public async Task AStepWithAnotherSetupGoal_SetsUpTheDatabaseThatIsThere()
    {
        var (program, _) = await With(Source("shop", "UserTables"));
        await using var __ = program;
        await (await program.Run(In("shop", Order("hat")))).IsSuccess();

        await program.Goal("/ShopTables.goal", Create("create table item(id integer primary key, name text)"));
        await program.Goal("/Setup.goal", Source("shop", "ShopTables"));
        await (await program.Start()).IsSuccess();
        await (await program.Run(In("shop", Insert("insert into item(id, name) values (@id, 'x')")))).IsSuccess();

        await Assert.That(program.Ask("shop", Products)).IsEqualTo("hat");
        await Assert.That(program.Ask("shop", "select name from item")).IsEqualTo("x");
    }

    // a step taken out, or with another name in it, leaves the data source it made: the app keeps it
    [Test] public async Task AStepTakenOut_LeavesItsDataSource()
    {
        var (program, _) = await With(Source("shop", "UserTables"));
        await using var __ = program;

        await program.Goal("/Setup.goal", Source("store", "UserTables"));
        await (await program.Start()).IsSuccess();

        await (await program.Run(In("shop", Order("hat")), In("store", Order("cap")))).IsSuccess();
        await Assert.That($"{program.Ask("shop", Products)} {program.Ask("store", Products)}").IsEqualTo("hat cap");
    }

    // ---- a test's

    // in memory by its own name, the same for the apps of one test, and there after its first write
    [Test] public async Task InATest_EachIsInMemory_AndSharedByItsApps()
    {
        await using var program = new Program();
        await program.Goal("/UserTables.goal", Create(Orders), Order("setup"));
        await program.Goal("/Setup.goal", Source(User, "UserTables"));
        await program.Goal("/Start.goal", In("users/5", Order("5")), In("users/6", Order("6")),
            In("users/5", Select("rows", Products)), Do("file", "save", ("Path", "rows.txt"), ("Value", "%rows!count%")));
        await using var test = await global::PLang.Tests.Parent.App(program.Folder).OneTest();

        for (var i = 0; i < 2; i++)
        {
            await using var app = global::PLang.Tests.Root.Sub(test.actor.list.User, program.Folder);
            await (await app.Start()).IsSuccess();
            await Assert.That(await System.IO.File.ReadAllTextAsync(program.At("rows.txt"))).IsEqualTo($"{2 + i}");
        }
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db"))).IsFalse();
    }

    // ---- whether it is done, for apps that share a database

    // what the first app's setup did there says nothing of the second's; the new step only writes a row, so no SQL would fail
    [Test] public async Task AStepAddedBetweenTwoAppsOfOneTest_RunsForTheSecond()
    {
        await using var program = new Program();
        await program.Goal("/UserTables.goal", Create(Orders), Order("setup"));
        await program.Goal("/Setup.goal", Source(User, "UserTables"));
        await program.Goal("/Start.goal", In("users/5", Order("5")),
            In("users/5", One("rows", "select group_concat(product, ' ') from (select product from orders order by id)")),
            Do("file", "save", ("Path", "rows.txt"), ("Value", "%rows%")));
        await using var test = await global::PLang.Tests.Parent.App(program.Folder).OneTest();
        async Task Start()
        {
            await using var app = global::PLang.Tests.Root.Sub(test.actor.list.User, program.Folder);
            await (await app.Start()).IsSuccess();
        }
        await Start();
        await program.Goal("/UserTables.goal", Create(Orders), Order("setup"), Order("added"));

        await Start();

        await Assert.That(await System.IO.File.ReadAllTextAsync(program.At("rows.txt"))).IsEqualTo("setup 5 added 5");
    }

    // Setup's .pr is gone, so whoever looked for the setup goal again would be told so: a step doesn't, one user after another,
    // nor does an app made for a request, whose data sources are its maker's
    [Test] public async Task OnceItIsDone_NobodyLooksForItsGoalAgain()
    {
        await using var program = await Program.WithUsers();
        await (await program.Run(In("users/5", Order("5")), In("users/6", Order("6")))).IsSuccess();
        System.IO.File.Delete(program.At(".build/setup.pr"));

        await (await program.Run(In("users/5", Order("5")), In("users/6", Order("6")))).IsSuccess();
        await using var app = global::PLang.Tests.Root.Sub(program.App.actor.list.User, program.Folder);
        await (await program.Run(app.actor.list.User.Context, In("users/5", Order("5")), In("users/6", One("seen", "select count(*) from orders")))).IsSuccess();

        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("5,5,5");
        // and one that isn't set up yet does look
        await Assert.That((await program.Run(In("users/7", Order("7")))).Error!.Key).IsEqualTo("GoalNotBuilt");
    }
}
