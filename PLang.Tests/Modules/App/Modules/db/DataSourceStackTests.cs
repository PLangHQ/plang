using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// Which data source a step uses follows the call stack: the one it names, else the one set nearest to it, else data.
/// Never a guess.
/// </summary>
public class DataSourceStackTests
{
    private const string Products = "select product from orders order by id";
    private const string Lines = "select line from log order by id";
    private const string User = "users/%user.id%";

    private static readonly Dictionary<string, object?> _one = new() { ["id"] = 1 }, _two = new() { ["id"] = 2 };

    // the goal sets none and only the users' databases have the table
    [Test] public async Task CalledUnderAUser_ReadsThatUsers()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/shop/Receipt.goal", One("seen", Products));
        await program.Goal("/AddOrder.goal", On(User), Order("hat"), Call("/shop/Receipt"));

        await (await program.Run(Is(5), Call("/AddOrder"), Line("mine"))).IsSuccess();

        await Assert.That(await program.Has("seen")).IsEqualTo("hat");
        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("hat");
        // the goal that called it is on what it had
        await Assert.That(program.Ask(Lines)).IsEqualTo("mine");
        await Assert.That(program.Ask("users/5", Lines)).IsEqualTo("");
    }

    // stops, names the data source that has it, and nothing is read
    [Test] public async Task CalledWithNothingSet_Stops_AndNamesTheDataSourceThatHasIt()
    {
        await using var program = await Program.WithUsers();

        var stopped = await program.Run(Is(5), One("seen", Products));

        await Assert.That(stopped.Error!.Key).IsEqualTo("DataSourceUnfit");
        await Assert.That(stopped.Error.Message).Contains("in data source users/%user.id%");
        // why it didn't fit is there too
        await Assert.That(stopped.Error.list.Single().Key).IsEqualTo("SqlInvalid");
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/users"))).IsFalse();
    }

    // the same on a user's, whose table the program's own has; with a table that two others have, both are named, and with
    // one nobody has the step's own error is all there is
    [Test] public async Task ATableTheDataSourceDoesntHave_NamesThoseThatHaveIt()
    {
        await using var program = new Program();
        await program.Goal("/UserTables.goal", Create(Orders));
        await program.Goal("/ShopTables.goal", Create(Orders), Create("create table stock(id integer primary key)"));
        await program.Goal("/Setup.goal", Create(Log), Source(User, "UserTables"), Source("shop", "ShopTables"));
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();

        var one = await program.Run(Is(5), In(User, Line("x")));
        await Assert.That(one.Error!.Key).IsEqualTo("DataSourceUnfit");
        await Assert.That(one.Error.Message).Contains("It fits data:");

        var two = await program.Run(Order("x"));
        await Assert.That(two.Error!.Message).Contains("It fits users/%user.id% and shop:");

        var none = await program.Run(Select("all", "select * from nothing"));
        await Assert.That(none.Error!.Key).IsEqualTo("SqlInvalid");
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/shop"))).IsFalse();
    }

    // the name got its value when set ran
    [Test] public async Task TheVariableChangedAfterSet_StillTheFirstCustomers()
    {
        await using var program = await Program.WithUsers();

        await (await program.Run(Is(1), On(User), Is(2), Order("hat"))).IsSuccess();

        await Assert.That(program.Ask("users/1", Products)).IsEqualTo("hat");
        await Assert.That(System.IO.File.Exists(program.In("users/2"))).IsFalse();
    }

    // a goal called in parallel keeps what held when it was called, also when its caller then sets another
    [Test] public async Task AParallelCall_KeepsWhatItWasCalledWith()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Late.goal", Sleep(400), Order("late"));

        await (await program.Run(Is(1), On(User), Begin("/Late", "task"), Is(2), On(User), Order("own"),
            Do("task", "wait", ("Task", "%task%")))).IsSuccess();

        await Assert.That(program.Ask("users/1", Products)).IsEqualTo("late");
        await Assert.That(program.Ask("users/2", Products)).IsEqualTo("own");
    }

    // it holds from the step it is said in: one set twice in a goal, each step on the last before it
    [Test] public async Task SetTwice_EachStepIsOnTheLastBeforeIt()
    {
        await using var program = await Program.WithUsers();

        await (await program.Run(Line("0"), On("users/1"), Order("a"), On("users/2"), Order("b"), On("data"), Line("c"))).IsSuccess();

        await Assert.That(program.Ask("users/1", Products)).IsEqualTo("a");
        await Assert.That(program.Ask("users/2", Products)).IsEqualTo("b");
        await Assert.That(program.Ask(Lines)).IsEqualTo("0,c");
    }

    // a goal another actor runs is on the program's own
    [Test] public async Task AGoalCalledOnAnotherActor_IsOnData()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Log.goal", Line("system"));

        await (await program.Run(Is(1), On(User), Order("hat"), Do("goal", "call", ("Name", "/Log"), ("Actor", "system")), Line("own"))).IsSuccess();

        await Assert.That(program.Ask(Lines)).IsEqualTo("system");
        await Assert.That(program.Ask("users/1", Lines)).IsEqualTo("own");
    }

    // the same in parallel, where the call has its caller's frames to look on, with what was set there
    [Test] public async Task AGoalCalledInParallelOnAnotherActor_IsOnData()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Log.goal", Line("system"));

        await (await program.Run(Is(1), On(User), Order("hat"),
            As("call /Log as system in parallel", Do("goal", "call", ("Name", "/Log"), ("Actor", "system"), ("Parallel", true)), Set("task", "%!data%")),
            Do("task", "wait", ("Task", "%task%")), Line("own"))).IsSuccess();

        await Assert.That(program.Ask(Lines)).IsEqualTo("system");
        await Assert.That(program.Ask("users/1", Lines)).IsEqualTo("own");
    }

    // the caller's next step is on its own, however the called goal that set one ended
    [Test] public async Task AfterTheCalledGoalFails_AndTheCallerHandlesIt_TheCallerIsOnItsOwn()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Other.goal", On("users/2"), Order("b"), Do("error", "throw", ("Message", "stop"), ("Key", "Stop")));

        await (await program.Run(On("users/1"), Says("call Other, on error ignore", Call("/Other"), Ignore), Order("a"))).IsSuccess();

        await OnItsOwn(program);
    }

    [Test] public async Task AfterTheCalledGoalIsCancelled_TheCallerIsOnItsOwn()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Other.goal", On("users/2"), Order("b"), Set("there", true), Sleep(60_000));
        // the caller goes on when the other has written, and is at its sleep
        await program.Meet(2);

        await (await program.Run(On("users/1"), Begin("/Other", "task"), Sleep(1), Do("task", "cancel", ("Task", "%task%")), Order("a"))).IsSuccess();

        await OnItsOwn(program);
    }

    [Test] public async Task AfterTheCalledGoalRunsOutOfTime_TheCallerIsOnItsOwn()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Other.goal", On("users/2"), Order("b"), Sleep(60_000));

        await (await program.Run(On("users/1"), Says("call Other, at most a second, on error ignore", Call("/Other"),
            each => Make.Action(each.Writer, "on", "timeout", ("After", TimeSpan.FromMilliseconds(1000))), Ignore), Order("a"))).IsSuccess();

        await OnItsOwn(program);
    }

    private static global::app.goal.step.action.@this Ignore(Program program) => Make.Action(program.Writer, "on", "error", ("Ignore", true));

    private static async Task OnItsOwn(Program program)
    {
        await Assert.That(program.Ask("users/1", Products)).IsEqualTo("a");
        await Assert.That(program.Ask("users/2", Products)).IsEqualTo("b");
    }

    // ---- an event

    // an event on each step, whose goal inserts into log, a table both have
    [Test] public async Task AnEventsGoal_WithNothingSaid_WritesInTheStepsDataSource()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Log.goal", Line("event"));

        // both databases are there, so no step of their setup runs with the event
        await (await program.Run(In("users/1", Order("first")), In("users/2", Order("first")))).IsSuccess();
        await program.AfterEachStep("/Log");
        await (await program.Run(On("users/1"), Order("a"))).IsSuccess();
        // of a step that says its own, that one
        await (await program.Run(In("users/2", Order("b")))).IsSuccess();

        await Assert.That(program.Ask("users/1", Lines)).IsEqualTo("event,event");
        await Assert.That(program.Ask("users/2", Lines)).IsEqualTo("event");
        await Assert.That(program.Ask(Lines)).IsEqualTo("");
    }

    [Test] public async Task AnEventsGoal_SayingInDataSourceData_WritesInTheMainOne()
    {
        await using var program = await Program.WithUsers();
        await (await program.Run(On("users/1"), Order("first"))).IsSuccess();
        await program.Goal("/Log.goal", In("data", Line("event")));

        await program.AfterEachStep("/Log");
        await (await program.Run(On("users/1"), Order("a"))).IsSuccess();

        await Assert.That(program.Ask(Lines)).IsEqualTo("event,event");
        await Assert.That(program.Ask("users/1", Lines)).IsEqualTo("");
    }

    // the step's variable is another user's by the time the event's goal writes: the step itself changed it, or the goal did
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AnEventsGoal_IsOnTheStepsDataSource_WhenItsVariableHasChanged(bool isByTheStep)
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Log.goal", isByTheStep ? [Line("event")] : [Set("user", _two), Line("event")]);
        await (await program.Run(In("users/1", Order("first")), In("users/2", Order("first")), Is(1))).IsSuccess();

        await program.AfterEachStep("/Log");
        await (await program.Run(isByTheStep ? As("add, and go on", In(User, Order("a")), Set("user", _two)) : In(User, Order("a")))).IsSuccess();

        await Assert.That(program.Ask("users/1", Lines)).IsEqualTo("event");
        await Assert.That(program.Ask("users/1", Products)).IsEqualTo("first,a");
        await Assert.That(program.Ask("users/2", Lines)).IsEqualTo("");
    }

    // an event before is on what the name says then, and the step on what it says when the step writes: here the event's goal
    // changes the variable in between
    [Test]
    [Arguments("step")]
    [Arguments("action")]
    public async Task AnEventsGoalBeforeTheStep_ThatChangesTheVariable_ChangesWhereTheStepWrites(string type)
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Log.goal", Line("event"), Set("user", _two));
        await (await program.Run(In("users/1", Order("first")), In("users/2", Order("first")), Is(1))).IsSuccess();

        await program.Each(type, "before", "/Log");
        await (await program.Run(In(User, Order("a")))).IsSuccess();

        await Assert.That(program.Ask("users/1", Lines)).IsEqualTo("event");
        await Assert.That(program.Ask("users/2", Lines)).IsEqualTo("");
        await Assert.That(program.Ask("users/1", Products)).IsEqualTo("first");
        await Assert.That(program.Ask("users/2", Products)).IsEqualTo("first,a");
    }

    // the step sets the variable itself, after the event before it has asked: with the event it writes where it does without
    [Test]
    [Arguments("step", true)]
    [Arguments("step", false)]
    [Arguments("action", true)]
    [Arguments("action", false)]
    public async Task AnEventsGoalBeforeTheStep_NeverDecidesWhereTheStepWrites(string type, bool isSetBefore)
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Log.goal", Line("event"));
        await (await program.Run(In("users/1", Order("first")), In("users/2", Order("first")))).IsSuccess();
        if (isSetBefore) await (await program.Run(Is(1))).IsSuccess();

        await program.Each(type, "before", "/Log");
        await (await program.Run(As("the user is 2, add", Set("user", _two), In(User, Order("a"))))).IsSuccess();

        await Assert.That(program.Ask("users/1", Products)).IsEqualTo("first");
        await Assert.That(program.Ask("users/2", Products)).IsEqualTo("first,a");
        // a name that says nothing yet leaves the event on what holds where the step stands
        await Assert.That(program.Ask("users/1", Lines)).IsEqualTo(isSetBefore ? "event" : "");
        await Assert.That(program.Ask(Lines)).IsEqualTo(isSetBefore ? "" : "event");
        // before the insert itself its name says user 2
        await Assert.That(program.Ask("users/2", Lines)).IsEqualTo(type == "action" ? "event" : "");
    }

    // what the step wrote in stays its events' to its end, whatever its later actions do with the variable
    [Test] public async Task AnEventsGoalBeforeALaterAction_IsOnWhatTheStepWroteIn()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Log.goal", Line("event"));
        await (await program.Run(In("users/1", Order("first")), In("users/2", Order("first")), Is(1))).IsSuccess();

        await program.Each("action", "before", "/Log");
        await (await program.Run(As("add, and go on", In(User, Order("a")), Set("user", _two), Set("seen", true)))).IsSuccess();

        await Assert.That(program.Ask("users/1", Lines)).IsEqualTo("event,event,event");
        await Assert.That(program.Ask("users/2", Lines)).IsEqualTo("");
    }

    // a retry reads all the step says again, so the row and the data source are one user's
    [Test] public async Task ARetriedStep_IsOnWhatItsNameSaysThen()
    {
        await using var program = await Program.WithUsers(Create("create table orders(id integer primary key, product text check(product <> 'of 1'))"), Create(Program.Log));
        await program.Goal("/Log.goal", Line("event"));
        await program.Goal("/Next.goal", Set("user", _two));
        await (await program.Run(In("users/1", Order("first")), In("users/2", Order("first")), Is(1))).IsSuccess();

        await program.Each("action", "before", "/Log");
        await (await program.Run(Says("add, on error call Next, retry once", In(User, Order("of %user.id%")), each => Make.Action(each.Writer, "on", "error",
            Make.Recovery(each.Writer, Make.Call(each.Writer, "/Next")), ("Order", "GoalFirst"), ("RetryCount", 1))))).IsSuccess();

        await Assert.That(program.Ask("users/1", Products)).IsEqualTo("first");
        await Assert.That(program.Ask("users/2", Products)).IsEqualTo("first,of 2");
        // each try has its own event before it
        await Assert.That(program.Ask("users/1", Lines)).IsEqualTo("event");
        await Assert.That(program.Ask("users/2", Lines)).IsEqualTo("event");
    }

    // a loop's step is on as many databases as it has items, so an event of the step is on what holds where the step stands
    [Test] public async Task AnEventsGoalAfterALoopsStep_IsOnNoItems()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Log.goal", Line("event"));
        await (await program.Run([.. new[] { 1, 2, 9 }.Select(id => In($"users/{id}", Order("first"))), Is(9)])).IsSuccess();

        await program.AfterEachStep("/Log");
        await (await program.Run(Each(false, In(User, Order("a"))))).IsSuccess();

        await Assert.That(program.Ask(Lines)).IsEqualTo("event");
        foreach (var id in new[] { 1, 2, 9 }) await Assert.That(program.Ask($"users/{id}", Lines)).IsEqualTo("");
        await Assert.That(program.Ask("users/2", Products)).IsEqualTo("first,a");
    }

    // an event asks for a name that no data source has: that is said, and nothing is written elsewhere
    [Test] public async Task AnEventsGoalBeforeAStepOnNoDataSource_WritesNowhere()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Log.goal", Line("event"));

        await program.Each("step", "before", "/Log");
        var stopped = await program.Run(In("shops/%user.id%", Order("a")));

        await Assert.That(stopped.Error!.Key).IsEqualTo("DataSourceNotFound");
        await Assert.That(program.Ask(Lines)).IsEqualTo("");
    }

    // the second try can't tell its name, so an event after it isn't on what the first try wrote in
    [Test] public async Task AnEventsGoalAfterARetryWithNoName_IsNotOnTheFirstTrys()
    {
        await using var program = await Program.WithUsers(Create("create table orders(id integer primary key, product text check(product <> 'bad'))"), Create(Program.Log));
        await program.Goal("/Log.goal", Line("event"));
        await program.Goal("/Next.goal", Set("user", new Dictionary<string, object?> { ["id"] = "" }));
        await (await program.Run(In("users/1", Order("first")), Is(1))).IsSuccess();

        await program.AfterEachStep("/Log");
        await program.Run(Says("add, on error call Next, retry once, ignore", In(User, Order("bad")), each => Make.Action(each.Writer, "on", "error",
            Make.Recovery(each.Writer, Make.Call(each.Writer, "/Next")), ("Order", "GoalFirst"), ("RetryCount", 1), ("Ignore", true))));

        await Assert.That(program.Ask("users/1", Lines)).IsEqualTo("");
    }

    // ---- a kept answer

    private static global::app.goal.step.action.@this Cache(Program program)
        => Make.Action(program.Writer, "on", "cache", ("Duration", TimeSpan.FromMinutes(5)));

    // what is kept for one user is never another's, however the step comes to its data source, and is still found for the same
    [Test]
    [Arguments("set")]
    [Arguments("said")]
    [Arguments("setting")]
    [Arguments("called")]
    public async Task ACachedAnswer_IsItsDataSourcesOwn(string by)
    {
        await using var program = await Program.WithUsers();
        await (await program.Run(In("users/1", Order("a")), In("users/2", Order("b")))).IsSuccess();
        await program.Goal("/Read.goal", One("seen", Products));
        if (by == "setting") program.User.Setting.Set("app.module.db.select.setting.source", User);
        var step = by switch
        {
            "set" => Says("read, cache", Do("db", "select", ("Sql", Products), ("One", true)), Cache),
            "called" => Says("call Read, cache", Call("/Read"), Cache),
            _ => Says("read, cache", by == "said" ? In(User, Do("db", "select", ("Sql", Products), ("One", true))) : Do("db", "select", ("Sql", Products), ("One", true)), Cache),
        };
        async Task<object?> Read(int id)
        {
            await (await program.Run([Is(id), .. by is "set" or "called" ? new[] { On(User) } : [], As("read", step, Set("answer", "%!data%"))])).IsSuccess();
            return await program.Has("answer");
        }

        await Assert.That(await Read(1)).IsEqualTo("a");
        await Assert.That(await Read(2)).IsEqualTo("b");
        // the row is another now, and the first user has what was kept
        await (await program.Run(In("users/1", Do("db", "update", ("Sql", "update orders set product = 'c'"))))).IsSuccess();
        await Assert.That(await Read(1)).IsEqualTo("a");
    }

    // a key that can't say which database the action is on is none: the step stops with the error it has without a cache, and
    // its own on error is asked
    [Test]
    [Arguments("userz/5", "DataSourceNotFound")]
    [Arguments(User, "VariableNotFound")]
    public async Task ACachedStep_WhoseDataSourceCantBeTold_HasNoKey(string name, string key)
    {
        await using var program = await Program.WithUsers();
        var read = In(name, Do("db", "select", ("Sql", Products), ("One", true)));
        var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked", read(program)));

        await Assert.That((await goal.Step.Items().First().Code.Items().First().Fingerprint(program.User)).Error!.Key).IsEqualTo(key);

        await Assert.That((await program.Run(Says("read, cache", read, Cache))).Error!.Key).IsEqualTo(key);
        await (await program.Run(Says("read, cache, on error set", read, Cache, each => Make.Action(each.Writer, "on", "error",
            Make.Recovery(each.Writer, Set("asked", "yes")(each).Actions[0]))))).IsSuccess();
        await Assert.That(await program.Has("asked")).IsEqualTo("yes");
    }

    // ---- a loop

    private static Func<Program, Make.StepDef> Each(bool isParallel, params Func<Program, Make.StepDef>[] body)
        => program =>
        {
            List<(string, object?)> property = [("Collection", new List<object?> { _one, _two }), Make.Param(program.Writer, "Item", "%user%", "variable")];
            if (isParallel) property.Add(("Parallel", true));
            return As("for each user", [each => Make.Step("each", Make.Action(each.Writer, "loop", "foreach", [.. property])), .. body])(program);
        };

    // side by side, each item on its own: one user's row is never in the other's
    [Test] public async Task ALoopSideBySide_EachItemIsOnItsOwn()
    {
        await using var program = await Program.WithUsers();

        for (var i = 0; i < 5; i++)
            await (await program.Run(Each(true, On(User), Sleep(50), Order("of %user.id%")), Do("task", "wait", ("Task", "%!data%")))).IsSuccess();

        await Assert.That(program.Ask("users/1", "select distinct product from orders")).IsEqualTo("of 1");
        await Assert.That(program.Ask("users/2", "select distinct product from orders")).IsEqualTo("of 2");
        await Assert.That(program.Ask("users/2", "select count(*) from orders")).IsEqualTo("5");
    }

    // one after another, and what an item left running writes when the next has set its own
    [Test] public async Task WhatALoopsItemCallsInParallel_IsOnThatItems()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Late.goal", Sleep(400), Order("late"));

        await (await program.Run(Each(false, On(User), Call("/Late", true)), Sleep(1500))).IsSuccess();

        await Assert.That(program.Ask("users/1", Products)).IsEqualTo("late");
        await Assert.That(program.Ask("users/2", Products)).IsEqualTo("late");
    }

    [Test] public async Task AfterALoop_TheGoalIsOnWhatItHad()
    {
        await using var program = await Program.WithUsers();

        await (await program.Run(On("users/9"), Each(false, On(User), Order("in")), Order("after"))).IsSuccess();

        await Assert.That(program.Ask("users/1", Products)).IsEqualTo("in");
        await Assert.That(program.Ask("users/2", Products)).IsEqualTo("in");
        await Assert.That(program.Ask("users/9", Products)).IsEqualTo("after");
    }

    // ---- the way out

    // to look for one makes nothing on any frame it passes
    [Test] public async Task LookingForOne_MakesNoPropertyOnAnyFrame()
    {
        await using var program = await Program.WithUsers();
        for (var i = 0; i < 9; i++) await program.Goal($"/G{i}.goal", Call($"/G{i + 1}"));
        await program.Goal("/G9.goal", Line("deep"), Set("there", true));
        var made = new List<string>();
        var deepest = 0;
        await program.App.actor.list.User.@event.Add(new global::app.@event.code.@this(program.App.type.list["step"], "start", global::app.@event.When.after,
            (item, data, context) =>
            {
                var depth = 0;
                for (var frame = context.call.Current; frame != null; frame = frame.Caller, depth++)
                    if (frame.GetItem<global::app.type.item.property.list.@this>() != null) made.Add($"{item}");
                deepest = Math.Max(deepest, depth);
                return Task.FromResult(data);
            }, program.App.actor.list.User, global::app.@event.code.@this.Always));

        await (await program.Run(Call("/G0"))).IsSuccess();

        await Assert.That(program.Ask(Lines)).IsEqualTo("deep");
        await Assert.That(deepest).IsGreaterThan(10);
        await Assert.That(string.Join(",", made)).IsEqualTo("");
    }

    // two with steps in turn: each has its own file, and its own rows
    [Test] public async Task TwoInTurn_EachHasItsOwn()
    {
        await using var program = await Program.WithUsers();

        await (await program.Run(In("users/1", Order("a")), Line("x"), In("users/2", Order("b")), In("users/1", Order("c")), Line("y"),
            In("users/1", One("first", Products)), In("users/2", One("second", Products)))).IsSuccess();

        await Assert.That(await program.Has("first")).IsEqualTo("a");
        await Assert.That(await program.Has("second")).IsEqualTo("b");
        await Assert.That(program.Ask("users/1", Products)).IsEqualTo("a,c");
        await Assert.That(program.Ask(Lines)).IsEqualTo("x,y");
    }

    // a run is owed the rows of one select, whichever database it is on
    [Test] public async Task ASelectHalfRead_IsWhole_AfterAnInsertInAnother()
    {
        await using var program = await Program.WithUsers();
        await (await program.Run(Line("1"), Line("2"), Line("3"))).IsSuccess();

        await (await program.Run(Select("all", Lines), Set("first", "%all[0].line%"), In("users/5", Order("hat")),
            Set("last", "%all[2].line%"), Set("many", "%all!count%"))).IsSuccess();

        await Assert.That(await program.Has("first")).IsEqualTo("1");
        await Assert.That(await program.Has("last")).IsEqualTo("3");
        await Assert.That((await program.User.Variable.Get("many")).Peek().ToString()).IsEqualTo("3");
    }

    // ---- a run that was saved

    // set data source, a stop that waits, and the goal goes on in a new run from its snapshot
    [Test] public async Task AfterAnAskThatWaited_TheGoalIsOnTheSameUsers()
    {
        await using var program = await Program.WithUsers();
        await program.Goal("/Shop.goal", Is(5), On(User), Is(6), As("save the run", Do("snapshot", "save"), Set("saved", "%!data%")), Order("hat"));
        await (await program.Run("/Shop.goal")).IsSuccess();
        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("hat");

        await (await program.Run(Do("snapshot", "resume", ("Snapshot", "%saved%")))).IsSuccess();

        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("hat,hat");
        await Assert.That(System.IO.File.Exists(program.In("users/6"))).IsFalse();
    }

    // a program can write where it is kept: what isn't of its form stops the step, and a value there is judged as a step's is
    [Test] public async Task WhatAProgramWritesWhereItIsKept_IsJudgedAsAStepsIs()
    {
        await using var program = await Program.WithUsers();
        global::app.type.item.dict.@this Kept(params object?[] part) => Make.Dict(new Dictionary<string, object?>
            { ["part"] = Make.List(part, program.User), ["place"] = Make.List(new object?[] { 0 }, program.User) }, program.User);

        foreach (var (kept, key) in new (object, string)[]
        {
            ("users/1", "DataSourceSetRefused"),
            (Make.List(new object?[] { "users/1" }, program.User), "DataSourceSetRefused"),
            (Make.List(new object?[] { Kept("other", "1") }, program.User), "DataSourceNotFound"),
            (Make.List(new object?[] { Kept("users", "") }, program.User), "DataSourceValueRefused"),
        })
        {
            var setting = await program.User.call.Setting();
            await using var frame = program.User.call.Push(Make.Goal(program.Writer, "Outer"), setting);
            frame.property.Add("db.source", new global::app.data.@this("db.source", kept, context: program.User));
            await Assert.That((await program.Run(Order("x"))).Error!.Key).IsEqualTo(key);
        }
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db/users"))).IsFalse();
    }

    // ---- an app made by another

    // a sub app, started from a goal on users/5, with a users/%user.id% of its own: on its own data, and nothing of
    // its maker's is read or written
    [Test] public async Task ASubApp_BeginsOnItsOwnData_AndTouchesNothingOfItsMakers()
    {
        await using var program = await Program.WithUsers();
        await (await program.Run(On("users/5"), Order("maker's"))).IsSuccess();
        var folder = program.At("shop");
        foreach (var file in new[] { "UserTables.goal", "Setup.goal", "Start.goal", ".build/usertables.pr", ".build/setup.pr" })
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.Combine(folder, file))!);
            System.IO.File.Copy(program.At(file), System.IO.Path.Combine(folder, file));
        }
        await program.Goal("/Start.goal", Line("sub"), In("users/5", Order("sub's")));
        System.IO.File.Copy(program.At(".build/start.pr"), System.IO.Path.Combine(folder, ".build/start.pr"));

        var setting = await program.User.call.Setting();
        await using (var frame = program.User.call.Push(Make.Goal(program.Writer, "Outer"), setting))
        {
            await (await program.Run(On("users/5"))).IsSuccess();
            await using var sub = global::PLang.Tests.Root.Sub(program.App.actor.list.User, folder);
            await (await sub.Start()).IsSuccess();
        }

        await Assert.That(Program.AskFile(System.IO.Path.Combine(folder, ".data/.db/data/data.sqlite"), Lines)).IsEqualTo("sub");
        await Assert.That(Program.AskFile(System.IO.Path.Combine(folder, ".data/.db/users/5/data.sqlite"), Products)).IsEqualTo("sub's");
        await Assert.That(program.Ask(Lines)).IsEqualTo("");
        await Assert.That(program.Ask("users/5", Products)).IsEqualTo("maker's");
    }
}
