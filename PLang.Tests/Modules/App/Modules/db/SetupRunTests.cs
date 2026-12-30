using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// Setup runs each step once. A data source's setup goal runs at the database's first write, on the call stack of the
/// step that needed it; create, alter and drop run nowhere but there and in Setup.
/// </summary>
public class SetupRunTests
{
    private const string Users = "create table users(id integer primary key, name text not null, email text unique)";
    private const string AddUser = "insert into users(id, name, email) values (@id, @name, @email)";

    private static Func<Program, Make.StepDef> User(string name) => Insert(AddUser, ("name", name), ("email", $"{name}@example.is"));

    private static Task Throw(Program program) => program.Goal("/Start.goal", Do("error", "throw", ("Message", "Start ran"), ("Key", "StartRan")));

    // ---- each step once

    [Test] public async Task Setup_RunsBeforeStart_AndEachStepOnce()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Create(Users), User("Admin"), Do("file", "save", ("Path", "config.txt"), ("Value", "made by setup")));
        await program.Goal("/Start.goal", One("name", "select name from users"),
            Do("file", "save", ("Path", "start.txt"), ("Value", "%name%")));

        await (await program.Start()).IsSuccess();

        await Assert.That(await System.IO.File.ReadAllTextAsync(program.At("start.txt"))).IsEqualTo("Admin");
        await Assert.That(await System.IO.File.ReadAllTextAsync(program.At("config.txt"))).IsEqualTo("made by setup");
        System.IO.File.Delete(program.At("config.txt"));

        await (await program.Start()).IsSuccess();

        await Assert.That(program.Ask("select name from users")).IsEqualTo("Admin");
        await Assert.That(System.IO.File.Exists(program.At("config.txt"))).IsFalse();
        await Assert.That(program.Error).IsEqualTo("");
    }

    // wherever in the file it stands
    [Test] public async Task AStepThatIsAdded_RunsAtTheNextStart()
    {
        await using var program = await Program.With(Create(Users), User("Admin"));

        await program.Goal("/Setup.goal", Create("create table product(id integer primary key, name text)"), Create(Users), User("Guest"), User("Admin"));
        await (await program.Start()).IsSuccess();

        await Assert.That(program.Ask("select name from users order by id")).IsEqualTo("Admin,Guest");
        await Assert.That(program.Ask("select count(*) from product")).IsEqualTo("0");
    }

    // the same words twice are two steps, and each runs once
    [Test] public async Task TwoInsertsWithTheSameWords_BothRun_AndNeitherAgain()
    {
        var log = Insert("insert into log(id, name) values (@id, @name)", ("name", "x"));
        await using var program = await Program.With(Create("create table log(id integer primary key, name text)"), log, log);
        await Assert.That(program.Ask("select count(*) from log")).IsEqualTo("2");

        await (await program.Start()).IsSuccess();

        await Assert.That(program.Ask("select count(*) from log")).IsEqualTo("2");
    }

    // a database that marks its own work is asked, and the app's store for the rest: so many marks in each
    [Test] public async Task AStep_IsMarkedWhereItsWorkIs()
    {
        await using var program = await Program.With(Create(Users), Set("x", 1), User("Admin"));

        await Assert.That(program.Ask("select count(*) from plang_setup")).IsEqualTo("2");
        await Assert.That((await (await program.App.store.GetAll<global::app.type.item.@this>("setup")).Value())!.CountRaw).IsEqualTo(1);
    }

    // rows a goal adds for a step of Setup are not the step's own work: it is marked when they are all there
    [Test] public async Task AGoalThatSetupCalls_AddsItsRows_Once()
    {
        await using var program = new Program();
        await program.Goal("/Start.goal");
        await program.Goal("/setup/Names.goal", User("a"), User("b"));
        await program.Goal("/Setup.goal", Create(Users), Says("add the names", Do("goal", "call", ("Name", "/setup/Names"))));

        await (await program.Start()).IsSuccess();
        await (await program.Start()).IsSuccess();

        await Assert.That(program.Ask("select name from users order by name")).IsEqualTo("a,b");
    }

    // a step's mark stands for all its work, so its last insert is the one that saves it
    [Test] public async Task AStepWithTwoInserts_AddsBoth_Once()
    {
        await using var program = await Program.With(Create(Users), Says("add two", User("a"), each => User("b")(each).Actions[0]));
        await Assert.That(program.Ask("select name from users order by name")).IsEqualTo("a,b");

        await (await program.Start()).IsSuccess();

        await Assert.That(program.Ask("select name from users order by name")).IsEqualTo("a,b");
    }

    // and an insert a loop runs has more to come
    [Test] public async Task AnInsertInALoop_AddsEachRow_Once()
    {
        await using var program = await Program.With(Create(Users), Says("add each", program => Make.Step("each",
            Make.Action(program.Writer, "loop", "foreach", ("Collection", new List<object?> { "a", "b", "c" }), Make.Param(program.Writer, "Item", "%name%", "variable"))),
            each => User("%name%")(each).Actions[0]));
        await Assert.That(program.Ask("select name from users order by name")).IsEqualTo("a,b,c");

        await (await program.Start()).IsSuccess();

        await Assert.That(program.Ask("select name from users order by name")).IsEqualTo("a,b,c");
    }

    // ---- which goal it is

    [Test] public async Task SetupInItsFolder_Runs_AndTheOthersThereAreOrdinaryGoals()
    {
        await using var program = new Program();
        await program.Goal("/setup/Setup.goal", Create(Users));
        await program.Goal("/setup/Names.goal", User("a"));
        await program.Goal("/Start.goal", Do("goal", "call", ("Name", "/setup/Names")));

        await (await program.Start()).IsSuccess();

        await Assert.That(program.Ask("select name from users")).IsEqualTo("a");
    }

    // its name is the same in any case, as a goal's is to a call; a program may come without its .goal files
    [Test]
    [Arguments("/Setup/Setup.goal", true)]
    [Arguments("/SETUP/setup.goal", true)]
    [Arguments("/setup.goal", true)]
    [Arguments("/Setup/Setup.goal", false)]
    [Arguments("/setup.goal", false)]
    public async Task Setup_Runs_WhateverItsCase(string path, bool hasSource)
    {
        await using var program = new Program();
        await program.Goal(path, Create(Users));
        await program.Goal("/Start.goal");
        if (!hasSource) System.IO.File.Delete(program.At(path.TrimStart('/')));

        await (await program.Start()).IsSuccess();

        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("0");
    }

    [Test] public async Task TwoSetupsThatDifferInCaseAlone_StopTheStart()
    {
        await using var program = new Program();
        await program.Goal("/Setup/Setup.goal", Create(Users));
        // where the disk takes the two names for one folder there is one setup
        if (System.IO.Directory.Exists(program.At("setup"))) return;
        await program.Goal("/setup/Setup.goal", Create(Users));
        await Throw(program);

        await Assert.That((await program.Start()).Error!.Key).IsEqualTo("SetupTwice");
    }

    [Test] public async Task TwoSetups_StopTheStart_AndSaySo()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Create(Users));
        await program.Goal("/setup/Setup.goal", Create(Users));
        await Throw(program);

        var stopped = await program.Start();

        await Assert.That(stopped.Error!.Key).IsEqualTo("SetupTwice");
        await Assert.That(stopped.Error.Message).Contains("/setup/Setup.goal");
        await Assert.That(System.IO.File.Exists(program.Database)).IsFalse();
    }

    [Test] public async Task ASetupThatIsntBuilt_StopsTheStart()
    {
        await using var program = new Program();
        await program.Goal("/Start.goal");
        await System.IO.File.WriteAllTextAsync(program.At("Setup.goal"), "Setup\n- create table users\n");

        await Assert.That((await program.Start()).Error!.Key).IsEqualTo("GoalNotBuilt");
    }

    [Test] public async Task AProgramWithNoSetup_Starts_AndMakesNoDatabase()
    {
        await using var program = new Program();
        await program.Goal("/Start.goal", Set("x", 1));

        await (await program.Start()).IsSuccess();

        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db"))).IsFalse();
    }

    [Test] public async Task ABuild_RunsNoSetup()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Create(Users));
        await program.Goal("/Start.goal");
        var app = await program.Made();
        app.Building();

        // the folder isn't an app yet, so the build stops there
        await Assert.That((await app.Start()).Error!.Key).IsEqualTo("NoAppFound");

        await Assert.That(System.IO.File.Exists(program.Database)).IsFalse();
    }

    // a goal by that name that came from somewhere else than its file
    [Test] public async Task AGoalNamedSetup_SentToTheApp_NeverRuns()
    {
        await using var program = new Program();
        await program.Goal("/Start.goal");
        var app = await program.Made();
        var sent = await RealGoalLoad.ViaChannel(app, Make.Goal(program.Writer, "Setup", "/Setup.goal", Create(Users)(program)));
        app.goal.list.Add(sent);

        await (await app.Start()).IsSuccess();
        await Assert.That(System.IO.File.Exists(program.Database)).IsFalse();

        await Assert.That((await sent.Start(program.User)).Error!.Key).IsEqualTo("OutsideSetup");
        await Assert.That(System.IO.File.Exists(program.Database)).IsFalse();
    }

    // ---- create, only as Setup's own step

    // an ordinary call of UserTables stops at its first create table, and nothing is made
    [Test] public async Task CallingASetupGoal_StopsAtItsFirstCreate()
    {
        await using var program = new Program();
        await program.Goal("/setup/UserTables.goal", Create(Users), Create("create table product(id integer primary key)"));
        await program.Goal("/Start.goal", Do("goal", "call", ("Name", "/setup/UserTables")));

        await Assert.That((await program.Start()).Error!.Key).IsEqualTo("OutsideSetup");
        await Assert.That(System.IO.File.Exists(program.Database)).IsFalse();
    }

    [Test] public async Task AGoalThatSetupCalls_MakesNoTable()
    {
        await using var program = new Program();
        await program.Goal("/Tables.goal", Create("create table product(id integer primary key)"));
        await program.Goal("/Setup.goal", Create(Users), Do("goal", "call", ("Name", "Tables")));
        await program.Goal("/Start.goal");

        await Assert.That((await program.Start()).Error!.Key).IsEqualTo("OutsideSetup");
        await Assert.That(program.Ask("select count(*) from sqlite_master where name = 'product'")).IsEqualTo("0");
    }

    [Test] public async Task AnEventsCreate_WhileSetupRuns_IsRefused()
    {
        await using var program = new Program();
        await program.Goal("/Tables.goal", Create("create table product(id integer primary key)"));
        await program.Goal("/Setup.goal", Create(Users), Set("x", 1));
        await program.Goal("/Start.goal");
        var app = await program.Made();
        var asked = await OnEachStepOfSetup(app, "/Tables.goal");

        await app.Start();

        await Assert.That(asked.Count).IsGreaterThan(0);
        await Assert.That(asked.All(answer => answer.Error?.Key == "OutsideSetup")).IsTrue();
        await Assert.That(program.Ask("select count(*) from sqlite_master where name = 'product'")).IsEqualTo("0");
    }

    // an event on each step, whose goal says drop table, while a database is being set up
    [Test]
    [Arguments("drop", "drop table users")]
    [Arguments("alter", "alter table users add column phone text")]
    public async Task AnEventsDrop_WhileADatabaseIsSetUp_IsRefused(string action, string sql)
    {
        await using var program = new Program();
        await program.Goal("/Tables.goal", Do("db", action, ("Sql", sql)));
        await program.Goal("/Setup.goal", Create(Users), Set("x", 1));
        await program.Goal("/Start.goal");
        var app = await program.Made();
        var asked = await OnEachStepOfSetup(app, "/Tables.goal");

        await app.Start();

        await Assert.That(asked.Count).IsGreaterThan(0);
        await Assert.That(asked.All(answer => answer.Error?.Key == "OutsideSetup")).IsTrue();
        await Assert.That(program.Ask("select group_concat(name) from pragma_table_info('users')")).IsEqualTo("id,name,email");
    }

    // runs the goal at `path` after each step of Setup, and holds what it answers
    private static async Task<List<global::app.data.@this>> OnEachStepOfSetup(global::app.@this app, string path)
    {
        var answers = new List<global::app.data.@this>();
        await app.actor.list.User.@event.Add(new global::app.@event.code.@this(app.type.list["step"], "start", global::app.@event.When.after, async (item, data, context) =>
        {
            if (((global::app.goal.step.@this)item).Goal!.Name != "Setup") return data;
            var goal = (await app.goal.Load(path)).Peek();
            answers.Add(await ((Goal)goal).Start(context));
            return data;
        }, app.actor.list.User, global::app.@event.code.@this.Always));
        return answers;
    }

    // ---- many at once

    // one database, its setup run once, both rows
    [Test] public async Task TwoFirstWritesAtOnce_MakeOneDatabase()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Create(Users), User("Admin"));
        await program.Goal("/Start.goal");
        await using var one = global::PLang.Tests.Root.App(program.Folder).TestSigning();
        await using var other = global::PLang.Tests.Root.App(program.Folder).TestSigning();

        var answers = await Task.WhenAll(Task.Run(() => one.Start()), Task.Run(() => other.Start()));

        foreach (var answer in answers) await answer.IsSuccess();
        await Assert.That(program.Ask("select name from users")).IsEqualTo("Admin");
        await Assert.That(program.Ask("select count(*) from plang_setup")).IsEqualTo("2");
    }

    // the setup goal has an insert, and an event on each step inserts into the same database: the setup runs once,
    // nothing hangs, and the rows are there
    [Test] public async Task AnEventsWriteDuringSetup_TakesPartAndNeverStartsItAgain()
    {
        await using var program = new Program();
        await program.Goal("/Log.goal", Insert("insert into log(id, name) values (@id, @name)", ("name", "event")));
        await program.Goal("/Setup.goal", Create("create table log(id integer primary key, name text)"),
            Insert("insert into log(id, name) values (@id, @name)", ("name", "setup")));
        await program.Goal("/Start.goal");
        var app = await program.Made();
        var answers = await OnEachStepOfSetup(app, "/Log.goal");

        await (await app.Start()).IsSuccess();

        await Assert.That(answers.Count).IsEqualTo(2);
        await Assert.That(program.Ask("select name from log order by id")).IsEqualTo("event,setup,event");
    }

    // a table the insert itself answers is told to nobody while it has the place to write
    [Test, Timeout(30_000)] public async Task AnEventOnATablesBirth_NeverWaitsForTheStepThatRunsIt(CancellationToken stop)
    {
        await using var program = new Program();
        const string returning = "insert into log(id, name) values (@id, @name) returning id";
        await program.Goal("/Log.goal", Insert("insert into log(id, name) values (@id, @name)", ("name", "event")));
        await program.Goal("/Setup.goal", Create("create table log(id integer primary key, name text)"), Insert(returning, ("name", "setup")));
        await program.Goal("/Start.goal");
        var app = await program.Made();
        await app.actor.list.User.@event.Add(new global::app.@event.code.@this(app.type.list["table"], "create", global::app.@event.When.after, async (_, data, context) =>
        {
            await ((Goal)(await app.goal.Load("/Log.goal")).Peek()).Start(context);
            return data;
        }, app.actor.list.User, global::app.@event.code.@this.Always));

        await (await app.Start()).IsSuccess();

        await Assert.That(program.Ask("select name from log")).IsEqualTo("setup");
    }

    // ---- a step that fails

    // in Setup: loud, what ran before it stays, and the next start goes on from the failed step
    [Test] public async Task AFailingSetupStep_IsLoud_AndTheNextStartGoesOnFromIt()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Create(Users), User("Admin"),
            Says("read the list", Do("file", "read", ("Path", "list.txt"))), User("Guest"));
        await Throw(program);

        var stopped = await program.Start();

        await stopped.IsFailure();
        await Assert.That(stopped.Error!.Key).IsNotEqualTo("StartRan");
        await Assert.That(program.Ask("select name from users")).IsEqualTo("Admin");
        await Assert.That(program.Error).Contains("list.txt");

        await System.IO.File.WriteAllTextAsync(program.At("list.txt"), "x");
        await Assert.That((await program.Start()).Error!.Key).IsEqualTo("StartRan");
        await Assert.That(program.Ask("select name from users order by id")).IsEqualTo("Admin,Guest");
    }

    // nothing of the step is saved, and no mark, so it is tried again
    [Test] public async Task AStepThatFails_SavesNeitherItsWorkNorItsMark()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Create("create table users(name text)"));
        await program.Goal("/Start.goal");

        for (var i = 0; i < 2; i++)
        {
            var stopped = await program.Start();
            await Assert.That(stopped.Error!.Key).IsEqualTo("TableIdMissing");
            await Assert.That(stopped.Error.Message).Contains("id integer primary key");
            await Assert.That(program.Ask("select count(*) from sqlite_master")).IsEqualTo("0");
        }

        // work that is done while its mark can't be saved is undone with it
        await program.Goal("/Setup.goal", Create(Users));
        await (await program.Start()).IsSuccess();
        await program.Goal("/Setup.goal", Create(Users), User("Admin"));
        Past(program, "create trigger full before insert on plang_setup begin select raise(abort, 'full'); end");
        await (await program.Start()).IsFailure();
        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("0");
        await Assert.That(program.Ask("select count(*) from plang_setup")).IsEqualTo("1");
    }

    // done to the file by another program
    internal static void Past(Program program, string sql)
    {
        SQLitePCL.raw.sqlite3_open_v2(program.Database, out var handle, SQLitePCL.raw.SQLITE_OPEN_READWRITE, null);
        var code = SQLitePCL.raw.sqlite3_exec(handle, sql);
        SQLitePCL.raw.sqlite3_close_v2(handle);
        if (code != SQLitePCL.raw.SQLITE_OK) throw new InvalidOperationException($"{code}: {sql}");
    }

    [Test]
    [Arguments("create table t(id text primary key, name text)")]
    [Arguments("create table t(key integer primary key, name text)")]
    [Arguments("create table t(id integer, name text)")]
    [Arguments("create table t(id integer, name text, primary key(id, name))")]
    public async Task ATableWithoutItsId_IsNotMade(string sql)
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Create(sql));
        await program.Goal("/Start.goal");

        await Assert.That((await program.Start()).Error!.Key).IsEqualTo("TableIdMissing");
        await Assert.That(program.Ask("select count(*) from sqlite_master")).IsEqualTo("0");
    }

    [Test] public async Task AStopWhileSetupRuns_StopsTheStart()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Create(Users), User("Admin"));
        await Throw(program);
        var app = await program.Made();
        await app.actor.list.User.@event.Add(new global::app.@event.code.@this(app.type.list["step"], "start", global::app.@event.When.after,
            (_, data, _) => { app.RequestShutdown(); return Task.FromResult(data); }, app.actor.list.User, global::app.@event.code.@this.Always));

        await Assert.That((await app.Start()).Error!.Key).IsEqualTo("Cancelled");
        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("0");
    }

    // in a user's setup goal: loud, nothing of that run is saved, and it's tried again at that database's next use
    [Test] public async Task AFailingStepInAUsersSetupGoal_SavesNothing_AndIsTriedAgain()
    {
        await using var program = await Program.WithUsers(Create(Orders), Order("first"), Says("read the list", Do("file", "read", ("Path", "list.txt"))));

        for (var i = 0; i < 2; i++)
        {
            var stopped = await program.Run(In("users/5", Order("own")));
            // the step's own error, whole
            await Assert.That(stopped.Error!.Message).Contains("list.txt");
            await Assert.That(program.Ask("users/5", "select count(*) from sqlite_master")).IsEqualTo("0");
        }

        await System.IO.File.WriteAllTextAsync(program.At("list.txt"), "x");
        await (await program.Run(In("users/5", Order("own")))).IsSuccess();
        await Assert.That(program.Ask("users/5", "select product from orders order by id")).IsEqualTo("first,own");
        await Assert.That(program.Ask("users/5", "select count(*) from plang_setup")).IsEqualTo("3");
    }

    // the main database's folder deleted and the app started again: its tables are made again, the config file
    // Setup wrote isn't
    [Test] public async Task ADeletedMainDatabase_GetsItsTablesAgain_ButNoOtherStepRunsAgain()
    {
        await using var program = await Program.With(Create(Users), User("Admin"), Do("file", "save", ("Path", "config.txt"), ("Value", "made by setup")));
        await program.App.DisposeAsync();
        System.IO.Directory.Delete(program.At(".data/.db"), true);
        System.IO.File.Delete(program.At("config.txt"));

        await (await program.Start()).IsSuccess();

        await Assert.That(program.Ask("select name from users")).IsEqualTo("Admin");
        await Assert.That(System.IO.File.Exists(program.At("config.txt"))).IsFalse();
    }

    // a setup step whose text is changed is a new step: it runs, and the build warned
    [Test] public async Task AChangedSetupStep_Runs_AndTheBuildWarned()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users).Goal("/Start.goal", "write out 1 => output.write(Data=1)").Build();
        await Started();

        await built.Goal("/Setup.goal", Built.Users[0], Built.Create("notes", "create table notes(id integer primary key, body text)")).Build();
        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Warning).Contains("SetupChanged: \"create table orders\"");

        // the table of the step it was is there still, and so is the new one's
        await Started("select body from notes", "select product from orders");

        async Task Started(params string[] sql)
        {
            await using var app = global::PLang.Tests.Root.App(built.Folder).TestSigning();
            await (await app.Start()).IsSuccess();
            var user = app.actor.list.User.Context;
            foreach (var each in sql) await (await (await user.Action(Built.Db("select", each))).Start(user)).IsSuccess();
        }
    }

    // a column added, dropped, and added again with the same words: all three run, and the column is there
    [Test] public async Task TwoStepsWithTheSameWords_AreTwoSteps()
    {
        await using var program = new Program();
        var add = Says("add column phone to users", Do("db", "alter", ("Sql", "alter table users add column phone text")));
        await program.Goal("/Setup.goal", Create(Users), add,
            Says("drop column phone in users", Do("db", "alter", ("Sql", "alter table users drop column phone"))), add);
        await program.Goal("/Start.goal");

        for (var i = 0; i < 2; i++)
        {
            await (await program.Start()).IsSuccess();
            await Assert.That(program.Error).IsEqualTo("");
            await Assert.That(program.Ask("select name from pragma_table_info('users') where name = 'phone'")).IsEqualTo("phone");
            await Assert.That(program.Ask("select count(*) from plang_setup")).IsEqualTo("4");
        }
    }

    // create data source with its path changed, and the app started again: the row in the system database says the
    // new path, and there is one row
    [Test] public async Task AChangedCreateDataSource_TakesTheOldRowsPlace()
    {
        await using var program = new Program();
        await program.Goal("/Tables.goal", Create(Orders));
        await program.Goal("/Start.goal");
        foreach (var path in new[] { "one.sqlite", "two.sqlite" })
        {
            await program.Goal("/Setup.goal", Source("shop", "Tables", path));
            await (await program.Start()).IsSuccess();
            await (await program.Run(In("shop", Order(path)))).IsSuccess();
        }

        await Assert.That(Program.AskFile(program.At("one.sqlite"), "select product from orders")).IsEqualTo("one.sqlite");
        await Assert.That(Program.AskFile(program.At("two.sqlite"), "select product from orders")).IsEqualTo("two.sqlite");
        await Assert.That((await (await program.App.store.GetAll<global::app.type.item.@this>("db.source")).Value())!.CountRaw).IsEqualTo(1);
    }

    // ---- what is there already

    // a table, a view and an index that are there already: a warning for each, and Setup goes on
    [Test]
    [Arguments("")]
    [Arguments("if not exists ")]
    public async Task WhatIsThereAlready_WarnsForEach(string unless)
    {
        await using var program = await Program.With(Create(Users), Create("create view names as select name from users"),
            Create("create index by_name on users(name)"));

        await program.Goal("/Setup.goal",
            Create($"create table {unless}users(id integer primary key, name text not null, email text unique)", "a table"),
            Create($"create view {unless}names as select name from users", "a view"),
            Create($"create index {unless}by_name on users(name)", "an index"),
            User("Admin"));
        await (await program.Start()).IsSuccess();

        foreach (var said in new[] { "table users", "view names", "index by_name" })
            await Assert.That(program.Error).Contains($"{said} is there already");
        await Assert.That(program.Ask("select name from users")).IsEqualTo("Admin");

        // each has run, so the next start says nothing
        await (await program.Start()).IsSuccess();
        await Assert.That(program.Error).IsEqualTo("");
    }

    // the table that is there lacks a column the step names
    [Test] public async Task ATableThatIsThereAndLacksAColumn_TheWarningNamesIt()
    {
        await using var program = await Program.With(Create(Users));

        await program.Goal("/Setup.goal", Create("create table Users(id integer primary key, Name text, phone text, address text)"));
        await (await program.Start()).IsSuccess();

        await Assert.That(program.Error).Contains("no column phone, address");
        await Assert.That(program.Ask("select count(*) from pragma_table_info('users')")).IsEqualTo("3");
    }

    // a channel that is the program's own goal, which writes in the database: it waits for nobody
    [Test, Timeout(30_000)] public async Task AWarning_IsSaid_WhenThePlaceToWriteIsFree(CancellationToken stop)
    {
        await using var program = await Program.With(Create(Users));
        await program.Goal("/Setup.goal", Create("create table users(id integer primary key)"));
        await program.Goal("/Log.goal", User("Warned"));
        var app = await program.Made();
        app.actor.list.User.Channel.Register(await Make.GoalChannel(global::app.channel.list.@this.Error,
            Make.Call(program.User, "Log"), app.actor.list.User));

        await (await app.Start()).IsSuccess();

        await Assert.That(program.Ask("select name from users")).IsEqualTo("Warned");
    }

    // ---- an app made by another

    // on its maker's folder it has its maker's stores, where all has run
    [Test] public async Task ASubAppOnItsMakersFolder_RunsNoSetup()
    {
        await using var program = await Program.With(Create(Users));
        await program.Goal("/Setup.goal", Create(Users), User("Admin"));

        await using (var sub = global::PLang.Tests.Root.Sub(program.App.actor.list.User, program.Folder))
            await (await sub.Start()).IsSuccess();

        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("0");
    }

    // in a folder of its own it is an app of its own
    [Test] public async Task ASubAppInItsOwnFolder_RunsItsSetup()
    {
        await using var program = await Program.With(Create(Users));
        var folder = program.At("shop");
        System.IO.Directory.CreateDirectory(folder);
        foreach (var file in new[] { "Setup.goal", "Start.goal", ".build/setup.pr", ".build/start.pr" })
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.Combine(folder, file))!);
            System.IO.File.Copy(program.At(file), System.IO.Path.Combine(folder, file));
        }

        // the first finds no database and makes it, and ends; the next, and the next, open the same one
        for (var i = 0; i < 3; i++)
            await using (var sub = global::PLang.Tests.Root.Sub(program.App.actor.list.User, folder))
                await (await sub.Start()).IsSuccess();

        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(folder, ".data/.db/data/data.sqlite"))).IsTrue();
    }

    // an app that only asked, and ended, before there was a database: the next one makes it
    [Test] public async Task AnAppThatOnlyAsked_LeavesTheDatabaseToTheNext()
    {
        await using var program = await Program.With();
        var folder = program.At("shop");
        System.IO.Directory.CreateDirectory(folder);
        for (var i = 0; i < 2; i++)
            await using (var sub = global::PLang.Tests.Root.Sub(program.App.actor.list.User, folder))
                await (await sub.goal.list.Setup.source.data.Mark(sub.actor.list.User.Context)).IsSuccess();
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(folder, "Start.goal"), "Start\n");
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(folder, ".build"));
        System.IO.File.Copy(program.At(".build/start.pr"), System.IO.Path.Combine(folder, ".build/start.pr"));
        await program.Goal("/Setup.goal", Create(Users));
        System.IO.File.Copy(program.At(".build/setup.pr"), System.IO.Path.Combine(folder, ".build/setup.pr"));

        await using (var sub = global::PLang.Tests.Root.Sub(program.App.actor.list.User, folder))
            await (await sub.Start()).IsSuccess();

        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(folder, ".data/.db/data/data.sqlite"))).IsTrue();
    }

    // an app a test makes has its stores in memory: its Setup runs, for it alone, and nothing is on disk
    [Test] public async Task AnAppATestMakes_RunsItsSetup_InMemory()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Create(Users), User("Admin"));
        await program.Goal("/Start.goal", One("name", "select name from users"),
            Do("file", "save", ("Path", "start.txt"), ("Value", "%name%")));
        await using var test = await global::PLang.Tests.Parent.App(program.Folder).OneTest();

        for (var i = 0; i < 2; i++)
        {
            await using var app = global::PLang.Tests.Root.Sub(test.actor.list.User, program.Folder);
            await (await app.Start()).IsSuccess();
            await Assert.That(await System.IO.File.ReadAllTextAsync(program.At("start.txt"))).IsEqualTo("Admin");
        }
        await Assert.That(System.IO.File.Exists(program.Database)).IsFalse();
    }
}
