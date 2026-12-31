using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.EventSteps;
using static PLang.Tests.App.Modules.db.Program;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// Events on tables: a goal runs for a step, with the rows the step wrote or read. The database says which rows they are;
/// with no event listening a step costs what it did.
/// </summary>
public class EventTests
{
    private const string Items = "create table items(id integer primary key, name text)";
    private const string Users = "create table users(id integer primary key, name text)";
    private const string Orders = "create table orders(id integer primary key, product text, user_id integer references users(id) on delete cascade)";

    // how many rows were handed over
    private const string Counts = "%rows!count%";

    private static Func<Program, Make.StepDef> Add(string table, int id, string name)
        => Insert($"insert into {table}(id, name) values (@id, @name)", ("id", id), ("name", name));

    // ---- what the rows are

    // a delete with no where, run once before anything listens and again after: the statement is kept from the first time
    [Test] public async Task ADeleteOfAll_RunBeforeAndAfterTheEventIsBound_HandsEveryRow()
    {
        await using var program = await Watching(Counts, Create(Items));
        var delete = Sql("delete", null, "delete from items");

        await program.Does(Add("items", 1, "a"), delete);
        await program.Does(Add("items", 2, "b"), Add("items", 3, "c"), After("delete", "items", "Changed"), delete);

        await Assert.That(program.Said()).IsEqualTo("2");
    }

    [Test] public async Task ATableWithoutRowid_HandsItsRows()
    {
        await using var program = await Watching("%rows.name% %rows!old.name%",
            Create("create table tag(id integer primary key, name text) without rowid"));
        await program.Does(Add("tag", 1, "red"));

        await program.Does(After("update", "tag", "Changed"), Sql("update", null, "update tag set name = 'ruby' where id = 1"));

        await Assert.That(program.Said()).IsEqualTo("ruby red");
    }

    // the rows made before the column was there hold no value of their own for it
    [Test] public async Task AColumnAddedLater_TheRowAsItWasHasTheDefault()
    {
        await using var program = await Watching("%rows.note% %rows!old.note%", Create(Items));
        await program.Does(Add("items", 1, "a"));
        await program.Goal("/Setup.goal", Create(Seen), Create(Items), Sql("alter", null, "alter table items add column note text default 'none'"));
        await (await program.Start()).IsSuccess();

        await program.Does(After("update", "items", "Changed"), Sql("update", null, "update items set note = 'new' where id = 1"));

        await Assert.That(program.Said()).IsEqualTo("new none");
    }

    [Test] public async Task AStoredComputedColumn_IsInTheRowAsItIsAndAsItWas()
    {
        await using var program = await Watching("%rows.shout% %rows!old.shout%",
            Create("create table word(id integer primary key, said text, shout text generated always as (upper(said)) stored)"));
        await program.Does(Insert("insert into word(id, said) values (@id, @said)", ("id", 1), ("said", "hi")));

        await program.Does(After("update", "word", "Changed"), Sql("update", null, "update word set said = 'ho' where id = 1"));

        await Assert.That(program.Said()).IsEqualTo("HO HI");
    }

    // the row an event is handed is the row a select gives: a decimal, a date and a yes or no are what a select makes of them
    [Test]
    [Arguments("price real", 5)]
    [Arguments("price datetime", "2026-12-31T10:00:00")]
    [Arguments("price bool", true)]
    public async Task AValue_IsWhatASelectGives_AsItIsAndAsItWas(string column, object value)
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Create($"create table thing(id integer primary key, {column}, name text)"));
        await program.Goal("/Start.goal");
        await program.Goal("/Changed.goal", Set("is", "%rows.price%"), Set("was", "%rows!old.price%"));
        await (await program.Start()).IsSuccess();
        await program.Does(Insert("insert into thing(id, price, name) values (@id, @price, @name)", ("id", 1), ("price", value), ("name", "a")));

        await program.Does(After("update", "thing", "Changed"), Sql("update", null, "update thing set name = 'b' where id = 1"),
            One("thing", "select price from thing where id = 1"), Set("selected", "%thing%"));

        var selected = await program.Has("selected");
        await Assert.That(await program.Has("is")).IsEqualTo(selected);
        await Assert.That(await program.Has("was")).IsEqualTo(selected);
    }

    // SQLite tells of a whole number put into a decimal column, and of one that is an added column's default, as a whole number
    [Test] public async Task AWholeNumberInADecimalColumn_IsADecimal_InANewRowAndInOneFromBeforeTheColumn()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Create("create table thing(id integer primary key, price real)"));
        await program.Goal("/Start.goal");
        await program.Goal("/Added.goal", Set("price", "%rows.price%"));
        await program.Goal("/Changed.goal", Set("weight", "%rows!old.weight%"));
        await (await program.Start()).IsSuccess();
        await program.Does(After("insert", "thing", "Added"), Insert("insert into thing(id, price) values (@id, @price)", ("id", 1), ("price", 5)));
        var price = await program.Has("price");
        await program.Goal("/Setup.goal", Create("create table thing(id integer primary key, price real)"),
            Sql("alter", null, "alter table thing add column weight real default 5"));
        await (await program.Start()).IsSuccess();

        await program.Does(After("update", "thing", "Changed"), Sql("update", null, "update thing set price = 6 where id = 1"),
            One("selected", "select weight from thing where id = 1"));

        var selected = await program.Has("selected");
        await Assert.That(selected).IsNotTypeOf<long>();
        await Assert.That(price).IsEqualTo(selected);
        await Assert.That(await program.Has("weight")).IsEqualTo(selected);
    }

    // ---- a computed column that is not stored: the database doesn't give its value

    [Test] public async Task AColumnBehindAWorkedOutOne_HasItsValue()
    {
        await using var program = await Watching("%rows.name% %rows!old.name%",
            Create("create table word(id integer primary key, shout text generated always as (upper(name)) virtual, name text)"));
        await program.Does(Add("word", 1, "hi"));

        await program.Does(After("update", "word", "Changed"), Sql("update", null, "update word set name = 'ho' where id = 1"));

        await Assert.That(program.Said()).IsEqualTo("ho hi");
    }

    private const string Worked = "create table word(id integer primary key, said text, shout text generated always as (upper(said)) virtual)";

    [Test] public async Task AStepThatReadsAWorkedOutColumnOfTheRows_Stops_AndSaysToWriteStored()
    {
        await using var program = await Watching("%rows.shout%", Create(Worked));

        var stopped = await program.Run(After("insert", "word", "Changed"),
            Insert("insert into word(id, said) values (@id, @said)", ("id", 1), ("said", "hi")));

        await Assert.That(stopped.Success).IsFalse();
        await Assert.That(stopped.Error!.Message).Contains("shout");
        await Assert.That(stopped.Error!.Message).Contains("stored");
        // the event is after the save
        await Assert.That(program.Ask("select said from word")).IsEqualTo("hi");
    }

    [Test] public async Task AnEventOnAWorkedOutColumn_IsRefused()
    {
        await using var program = await Watching(Counts, Create(Worked));

        var refused = await program.Run(After("update", "word", "Changed", column: "shout"));

        await Assert.That(refused.Success).IsFalse();
        await Assert.That(refused.Error!.Message).Contains("stored");
    }

    [Test] public async Task AnEventOnAWorkedOutColumn_IsRefusedAtBuild()
    {
        await using var built = await new Built()
            .Goal("/Setup.goal", Built.Create("word", Worked))
            .Goal("/Changed.goal", "write out 1 => output.write(Data=1)")
            .Goal("/Start.goal", "after shout in word is updated, call Changed => "
                + $"on.event(Event={Moment("word", "update", "shout")}, When=after, Action=goal.call(Name=\"Changed\"))")
            .Build();

        await Assert.That(built.Why("/Start.goal")).Contains("stored");
    }

    // what it would be isn't known before the step: an after event on it is fine, a before event is not
    [Test] public async Task ABeforeEventOnAStoredComputedColumn_IsRefused()
    {
        await using var program = await Watching(Counts,
            Create("create table word(id integer primary key, said text, shout text generated always as (upper(said)) stored)"));
        await program.Does(After("update", "word", "Changed", column: "shout"));

        var refused = await program.Run(Before("update", "word", "Changed", column: "shout"));

        await Assert.That(refused.Success).IsFalse();
    }

    // ---- a statement that fails

    // `or fail` keeps the rows before the one that failed: they are saved, so their event runs
    [Test]
    [Arguments("")]
    [Arguments(" returning id")]
    public async Task InsertOrFail_TheRowsThatWereSaved_AreHandedOver_AndTheStepFails(string more)
    {
        await using var program = await Watching(Counts, Create(Items));
        await program.Does(Add("items", 3, "taken"));

        var failed = await program.Run(After("insert", "items", "Changed"),
            Sql("execute", null, "insert or fail into items(id, name) values (1, 'a'), (2, 'b'), (3, 'c')" + more));

        await Assert.That(failed.Success).IsFalse();
        await Assert.That(program.Ask("select count(*) from items")).IsEqualTo("3");
        await Assert.That(program.Said()).IsEqualTo("2");
    }

    [Test] public async Task AnInsertThatFails_AndSavesNothing_RunsNoEvent()
    {
        await using var program = await Watching(Counts, Create(Items));
        await program.Does(Add("items", 3, "taken"), After("insert", "items", "Changed"));

        var failed = await program.Run(Sql("execute", null, "insert into items(id, name) values (1, 'a'), (2, 'b'), (3, 'c')"));
        await Assert.That(failed.Success).IsFalse();
        await Assert.That(program.Ask("select count(*) from items")).IsEqualTo("1");
        await program.Does(Add("items", 9, "after"));

        // the one line is the insert that worked
        await Assert.That(program.Said()).IsEqualTo("1");
    }

    // what a row points to is judged when the statement is done, so SQLite told of the row by then
    [Test] public async Task ARowThatPointsToNobody_IsNotSaved_AndRunsNoEvent()
    {
        await using var program = await Watching(Counts, Create(Users), Create(Orders));
        await program.Does(After("insert", "orders", "Changed"));

        var failed = await program.Run(Insert("insert into orders(id, product, user_id) values (@id, @product, @user)", ("product", "hat"), ("user", 9)));

        await Assert.That(failed.Success).IsFalse();
        await Assert.That(program.Ask("select count(*) from orders")).IsEqualTo("0");
        await Assert.That(program.Said()).IsEqualTo("");
    }

    // ---- the room the kept rows take

    // 200 rows of a million characters, each kept as it is and as it was, are more than 256 MB
    [Test, NotInParallel] public async Task MoreRowsThanThereIsRoomFor_TheStepStops_AndNothingIsSaved()
    {
        await using var program = await Watching(Counts, Create("create table page(id integer primary key, body text)"));
        await program.Does(Sql("execute", null, "insert into page(id, body) with recursive n(x) as (select 1 union all select x + 1 from n limit 200) "
            + "select x, hex(zeroblob(500000)) from n"));
        await program.Does(After("update", "page", "Changed"), Sql("update", null, "update page set body = body || 'y' where id = 1"));

        var stopped = await program.Run(Sql("update", null, "update page set body = body || 'x' where id > 0"));

        await Assert.That(stopped.Success).IsFalse();
        await Assert.That(stopped.Error!.Message).Contains("MB");
        await Assert.That(program.Ask("select count(*) from page where body like '%x'")).IsEqualTo("0");
        // the one line is the update of one row, which fits
        await Assert.That(program.Said()).IsEqualTo("1");
    }

    // ---- nobody listening

    // 20,000 rows kept are some 10 MB; the bound stands between that and nothing kept
    private const long Kept = 2_000_000;

    private static async Task<long> Allocated(Program program)
    {
        var update = Sql("update", null, "update items set name = 'x' || (name < 'x') where id > 0");
        await program.Does(update);
        var from = GC.GetTotalAllocatedBytes(precise: true);
        await program.Does(update);
        return GC.GetTotalAllocatedBytes(precise: true) - from;
    }

    private static async Task<Program> ManyItems()
    {
        var program = await Watching(Counts, Create(Items), Create("create table other(id integer primary key, name text)"));
        await program.Does(Sql("execute", null, "insert into items(id, name) with recursive n(x) as (select 1 union all select x + 1 from n limit 20000) select x, 'a' from n"));
        return program;
    }

    [Test, NotInParallel] public async Task AnEventThatIsTakenOff_TheUpdateCostsWhatItDid()
    {
        await using var program = await ManyItems();
        var before = await Allocated(program);

        await program.Does(After("update", "items", "Changed"), Set("event", "%!data%"));
        var bound = await Allocated(program);
        await program.Does(Do("on", "unbind", ("Event", "%event%")));
        var after = await Allocated(program);

        // the control: a listener is what costs
        await Assert.That(bound).IsGreaterThan(before + Kept);
        await Assert.That(after).IsLessThan(before + Kept);
    }

    [Test, NotInParallel] public async Task AnEventOnAnotherTable_TheUpdateCostsWhatItDid()
    {
        await using var program = await ManyItems();
        var before = await Allocated(program);

        await program.Does(After("update", "other", "Changed"));
        var after = await Allocated(program);

        await Assert.That(after).IsLessThan(before + Kept);
    }

    // ---- the paths of a module: its nodes are found before its actions, and brackets find the action

    [Test] public async Task EveryActionOfEveryModule_IsReachedByItsName_ButTheOneANodeOfItsModuleHas()
    {
        await using var program = await Watching(Counts, Create(Items));
        var node = new List<string>();
        foreach (var module in program.App.module.list.Items().ToList())
            foreach (var action in module.Action.Items(program.User).Select(row => row.Peek()).Cast<global::app.goal.step.action.@this>().ToList())
            {
                var parent = new global::app.data.@this(module.Name, module, context: program.User);
                await Assert.That((await module.Get(parent, action.Name, true)).Peek()).IsSameReferenceAs(action);
                // a name every module has a member of (file.list) is that member
                if (typeof(global::app.module.@this).GetProperty(action.Name, System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase) != null) continue;
                if (!ReferenceEquals((await module.Get(parent, action.Name)).Peek(), action)) node.Add($"{module.Name}.{action.Name}");
            }

        await Assert.That(string.Join(", ", node)).IsEqualTo("db.source");
    }

    // a class beside a module's actions that only plang uses is no node of the module
    [Test]
    [Arguments("build", "goal")]
    [Arguments("db", "row")]
    public async Task WhatPlangKeepsForItself_IsNotReached(string name, string kept)
    {
        await using var program = await Watching(Counts, Create(Items));
        var module = program.App.Module(name);
        await Assert.That(typeof(global::app.@this).Assembly.GetType($"app.module.{name}.{kept}.list.this")).IsNotNull();

        var reached = await module.Get(new global::app.data.@this(name, module, context: program.User), kept);

        await Assert.That(reached.IsInitialized).IsFalse();
    }

    // the action that makes a data source, reached by brackets: outside Setup it is refused, but it starts
    [Test] public async Task AnEventOnTheActionSource_IsReachedByBrackets()
    {
        await using var program = await Watching(Counts, Create(Items));
        await program.Goal("/Before.goal", Set("ran", "yes"));

        var refused = await program.Run(OnPath("%!db[\"source\"].on.start%", "before", "Before"), Source("shop"));

        await Assert.That(refused.Error!.Key).IsEqualTo("OutsideSetup");
        await Assert.That(await program.Has("ran")).IsEqualTo("yes");
    }

    private static Func<Program, Make.StepDef> OnPath(string path, string when, string goal)
        => program => Make.Step($"{when} {path}, call {goal}", Make.Action(program.Writer, "on", "event",
            ("Event", path), ("When", when), ("Action", Make.Call(program.Writer, goal))));

    [Test]
    [Arguments("%!db.source.on.start%", "%!db[\"source\"].on.start%")]
    [Arguments("%!db.source[\"data\"].on.start%", ".table[")]
    // moments every item has, and no table or column ever comes to
    [Arguments("%!db.table[\"items\"].on.start%", "insert, update, delete")]
    [Arguments("%!db.table[\"items\"].on.create%", "insert, update, delete")]
    [Arguments("%!db.source[\"data\"].table[\"items\"].on.error%", "insert, update, delete")]
    [Arguments("%!db.table[\"items\"].column[\"name\"].on.start%", "update or select")]
    [Arguments("%!db.source[\"shop\"].table[\"items\"].on.insert%", "There is no data source shop: the app's are data")]
    [Arguments("%!db.source[\"data\"].table[\"itmes\"].on.insert%", "There is no table itmes in data: the tables are items")]
    public async Task APathOfADataSource_ThatNoEventCanBeOn_IsRefused_AtBuildAndWhenItRuns(string path, string says)
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Create("items", Items))
            .Goal("/Changed.goal", "write out 1 => output.write(Data=1)")
            .Goal("/Start.goal", $"before that, call Changed => on.event(Event={path}, When=before, Action=goal.call(Name=\"Changed\"))")
            .Build();
        await using var program = await With(Create(Items));
        await program.Goal("/Changed.goal");

        await Assert.That(built.Why("/Start.goal")).Contains(says);
        await Assert.That((await program.Run(OnPath(path, "before", "Changed"))).Error!.Message).Contains(says);
    }

    [Test]
    [Arguments("after insert into items in data source shop", "%!db.source[\"shop\"].table[\"items\"].on.insert%")]
    [Arguments("after insert into items in data source users/%user.id%", "%!db.source[\"users/%user.id%\"].table[\"items\"].on.insert%")]
    [Arguments("after insert into items in data source data", "%!db.source[\"data\"].table[\"items\"].on.insert%")]
    [Arguments("after create data source", "%!db[\"source\"].on.start%")]
    public async Task APathOfADataSource_Builds(string words, string path)
    {
        await using var built = await On(words, path);

        await Assert.That(string.Join("; ", built.Error.Select(goal => $"{goal.Key}: {goal.Value.Message}"))).IsEqualTo("");
        await Assert.That(built.Warning).DoesNotContain("source");
    }

    // a step on the data source each user has is on no other, and its words say the variable that the path has to hold
    [Test]
    [Arguments("%!db.source[\"shop\"].table[\"items\"].on.insert%", "%user.id% is in the step but not in your answer")]
    [Arguments("%!db.source[\"users/5\"].table[\"items\"].on.insert%", "%user.id% is in the step but not in your answer")]
    [Arguments("%!db.source[\"users/%name%\"].table[\"items\"].on.insert%", "%user.id% is in the step but not in your answer")]
    [Arguments("%!db.source[\"users/%name%\"].table[\"items\"].on.insert%", "%name% isn't in the step")]
    [Arguments("%!db.table[\"items\"].on.insert%", "%user.id% is in the step but not in your answer")]
    [Arguments("%!db.source[\"users/%user.id%\"].table[\"itmes\"].on.insert%", "There is no table itmes in users/%user.id%")]
    public async Task AStepOnTheDataSourceOfEachUser_WithAnotherPath_IsRefusedAtBuild(string path, string says)
    {
        await using var built = await On("after insert into items in data source users/%user.id%", path);

        await Assert.That(built.Why("/Start.goal")).Contains(says);
    }

    // a variable in a path is one the step names, as any other is
    [Test]
    [Arguments("%!db.table[%name%].on.insert%", "%name% isn't in the step")]
    [Arguments("%!db.table[name].on.insert%", "%name% isn't in the step")]
    [Arguments("%!db.source[\"users/%user.id%\"].table[\"items\"].on.insert%", "%user.id% isn't in the step")]
    public async Task APathWithAVariableTheStepDoesNotName_IsRefusedAtBuild(string path, string says)
    {
        await using var built = await On("after insert into items", path);

        await Assert.That(built.Why("/Start.goal")).Contains(says);
    }

    // a first build: the goal the event is on is built after the one that binds it
    [Test] public async Task AnEventOnAGoalThatIsBuiltLater_Builds_WithAWarning()
    {
        await using var built = await new Built()
            .Goal("/Changed.goal", "write out 1 => output.write(Data=1)")
            .Goal("/Start.goal", "before goal Work, call Changed => on.event(Event=%!app.goal[\"/Work\"].on.start%, When=before, Action=goal.call(Name=\"Changed\"))")
            .Goal("/Work.goal", "write out 2 => output.write(Data=2)")
            .Build();

        await Assert.That(built.Error.ContainsKey("/Start.goal")).IsFalse();
        await Assert.That(built.Warning).Contains("EventUnreached");
    }

    // the goal the event is on has a .pr of an older format, which this build writes anew
    [Test] public async Task AnEventOnAGoalWithAnOutdatedPr_Builds_WithAWarning()
    {
        await using var built = new Built()
            .Goal("/Changed.goal", "write out 1 => output.write(Data=1)")
            .Goal("/Start.goal", "before goal Work, call Changed => on.event(Event=%!app.goal[\"/Work\"].on.start%, When=before, Action=goal.call(Name=\"Changed\"))")
            .Goal("/Work.goal", "write out 2 => output.write(Data=2)");
        await built.Build("/Work.goal");
        var pr = built.At(".build/work.pr");
        var written = System.IO.File.ReadAllText(pr);
        System.IO.File.WriteAllText(pr, written.Replace("\"property\"", "\"parameters\""));
        await Assert.That(System.IO.File.ReadAllText(pr)).IsNotEqualTo(written);

        await built.Build();

        await Assert.That(built.Error.ContainsKey("/Start.goal")).IsFalse();
        await Assert.That(built.Warning).Contains("EventUnreached");
    }

    // what a variable holds is known when the step runs
    [Test]
    [Arguments("%!db.table[%name%].on.insert%")]
    [Arguments("%!db.table[\"items\"].column[%name%].on.update%")]
    [Arguments("%!db.source[%name%].table[\"items\"].on.insert%")]
    [Arguments("%!app.goal[%name%].on.start%")]
    [Arguments("%!app.channel[%name%].on.write%")]
    [Arguments("%!app.module[%name%].on.start%")]
    [Arguments("%!app.variable[%name%].on.set%")]
    public async Task APathWithAVariableInIt_Builds_WithAWarning(string path)
    {
        await using var built = await On("after that of %name%", path);

        await Assert.That(string.Join("; ", built.Error.Select(goal => $"{goal.Key}: {goal.Value.Message}"))).IsEqualTo("");
        await Assert.That(built.Warning).Contains("EventUnreached").And.Contains("[%name%]");
    }

    // what is before the variable is looked at all the same
    [Test] public async Task APathWithAVariableAfterATableThatIsNotThere_IsRefusedAtBuild()
    {
        await using var built = await On("after %name% in itmes is updated", "%!db.table[\"itmes\"].column[%name%].on.update%");

        await Assert.That(built.Why("/Start.goal")).Contains("There is no table itmes");
    }

    [Test] public async Task AnEventOnATableAVariableNames_IsOnThatTable()
    {
        await using var program = await Watching("heard", Create(Items));

        await program.Does(Set("name", "items"), OnPath("%!db.table[%name%].on.insert%", "after", "Changed"), Add("items", 1, "a"));

        await Assert.That(program.Said()).IsEqualTo("heard");
    }

    /// <summary>A build of an app with <c>items</c> of its own, in <c>shop</c> and in the data source each user has, whose step
    /// says <paramref name="words"/> and is answered with an event on <paramref name="path"/>.</summary>
    private static Task<Built> On(string words, string path) => new Built()
        .Goal("/Setup.goal", Built.Create("items", Items), Built.Source("shop", "ShopTables"), Built.Source("users/%user.id%", "ShopTables"))
        .Goal("/ShopTables.goal", Built.Create("items", Items))
        .Goal("/Changed.goal", "write out 1 => output.write(Data=1)")
        .Goal("/Start.goal", "set %name% = \"items\" => variable.set(Name=%name%, Value=\"items\")",
            $"{words}, call Changed => on.event(Event={path}, When=after, Action=goal.call(Name=\"Changed\"))")
        .Build();

    /// <summary>A program with <c>items</c> of its own and in the data source <c>shop</c>, whose setup goal has the steps
    /// <paramref name="more"/> too.</summary>
    private static async Task<Program> WithShop(params Func<Program, Make.StepDef>[] more)
    {
        var program = new Program();
        await program.Goal("/ShopTables.goal", [Create(Seen), Create(Items), .. more]);
        await program.Goal("/Setup.goal", Create(Seen), Create(Items), Source("shop", "ShopTables"));
        await program.Goal("/Start.goal");
        await (await program.Start()).IsSuccess();
        return program;
    }

    [Test] public async Task AnEvent_IsForEveryDataSource_OrForTheOneItSays()
    {
        await using var program = await WithShop();
        await program.Goal("/Everywhere.goal", Say("everywhere %rows.name%"));
        await program.Goal("/InShop.goal", Say("shop %rows.name%"));

        await program.Does(After("insert", "items", "Everywhere"), After("insert", "items", "InShop", source: "shop"),
            Add("items", 1, "Anna"), In("shop", Add("items", 2, "Bjorn")));

        await Assert.That(program.Said()).IsEqualTo("everywhere Anna");
        await Assert.That(program.Said("shop")).IsEqualTo("everywhere Bjorn;shop Bjorn");
    }

    // the step that needs the setup starts its own
    [Test] public async Task WhatASetupGoalInserts_StartsNoEvent()
    {
        await using var program = await WithShop(Add("items", 1, "Admin"));
        await program.Goal("/Changed.goal", Say("%rows.name%"));

        await program.Does(After("insert", "items", "Changed", source: "shop"), In("shop", Add("items", 2, "Anna")));

        await Assert.That(program.Said("shop")).IsEqualTo("Anna");
        await Assert.That(program.Ask("shop", "select count(*) from items")).IsEqualTo("2");
    }

    // a name with a variable is said as Setup writes it: one user's database is none by itself, as the event is for them all
    [Test] public async Task ADataSourceForEachUser_IsReachedAsSetupWritesIt()
    {
        await using var program = await Program.WithUsers(Create(Program.Orders), Create(Seen));
        await program.Goal("/Changed.goal", Say("%rows.product%"));

        await program.Does(Is(7), After("insert", "orders", "Changed", source: "users/%user.id%"));
        await program.Does(Is(5), In("users/%user.id%", Program.Order("sock")));
        var refused = await program.Run(After("insert", "orders", "Changed", source: "users/5"));

        await Assert.That(program.Said("users/5")).IsEqualTo("sock");
        await Assert.That(refused.Error!.Message).Contains("users/%user.id%");
    }

    // ---- a table or a column that isn't there

    private static Task<Built> Binding(string words, string moment)
        => new Built().Goal("/Setup.goal", Built.Create("users", Users), Built.Create("orders", Orders))
            .Goal("/Changed.goal", "write out 1 => output.write(Data=1)")
            .Goal("/Start.goal", $"{words}, call Changed => on.event(Event={moment}, When=after, Action=goal.call(Name=\"Changed\"))")
            .Build();

    [Test] public async Task ATableThatIsntThere_TheBuildSaysSo_AndNamesThoseThatAre()
    {
        await using var built = await Binding("after insert into customer", Moment("customer", "insert"));

        var said = built.Why("/Start.goal") + built.Warning;
        await Assert.That(said).Contains("users");
        await Assert.That(said).Contains("orders");
    }

    [Test] public async Task AColumnThatIsntThere_TheBuildSaysSo_AndNamesThoseThatAre()
    {
        await using var built = await Binding("after mobil in users is updated", Moment("users", "update", "mobil"));

        await Assert.That(built.Why("/Start.goal") + built.Warning).Contains("name");
    }

    // ---- what an actor keeps

    private static int Lists(Program program)
        => ((System.Collections.ICollection)Opened.Field(program.App.actor.list.User.@event, "_on")!).Count;

    // an actor keeps a list for each thing it was asked about, as long as it lives: a table by the data source as Setup
    // writes it, never one for each user
    [Test] public async Task AThousandUsersDatabases_TheActorsListsOfEventsDontGrow()
    {
        await using var program = await Program.WithUsers(Create(Program.Orders), Create(Seen));
        await program.Goal("/Changed.goal", Say("ran"));
        // one goal for all of them, so that what differs from user to user is their database alone
        await program.Goal("/Order.goal", In("users/%user.id%", Program.Order("hat")));
        await program.Does(After("insert", "orders", "Changed"));

        async Task Order(int user)
        {
            await program.User.Variable.Set("user", new Dictionary<string, object?> { ["id"] = user });
            await (await program.Run("/Order.goal")).IsSuccess();
        }

        await Order(1);
        await Order(2);
        var two = Lists(program);
        for (var user = 3; user <= 1000; user++) await Order(user);

        await Assert.That(Lists(program)).IsEqualTo(two);
        await Assert.That(program.Said("users/1000")).IsEqualTo("ran");
    }

    // ---- a file somebody else made, with triggers and a view of its own

    private static async Task<Program> Brought()
    {
        var program = new Program();
        SQLitePCL.Batteries_V2.Init();
        SQLitePCL.raw.sqlite3_open(program.At("old.sqlite"), out var file);
        using (file)
            // one trigger writes where plang marks the steps of Setup, and one changes a row of a table with an event
            await Assert.That(SQLitePCL.raw.sqlite3_exec(file, """
                create table orders(id integer primary key, product text);
                create table audit(id integer primary key, line text);
                create table stock(id integer primary key, n integer);
                insert into stock values (1, 5);
                create table seen(id integer primary key, line text);
                create table plang_setup(key text primary key, at datetime not null) without rowid;
                create view store as select n from stock;
                create trigger mark after insert on audit begin insert into plang_setup values ('x', 'now'); end;
                create trigger taken after insert on orders begin update stock set n = n - 1 where id = 1; end;
                create table refill(id integer primary key);
                create trigger refilled after insert on refill begin insert or replace into stock values (1, 50); end;
                create table empty(id integer primary key);
                create trigger emptied after insert on empty begin delete from stock; end;
                create table bin(number integer primary key, name text);
                insert into bin values (1, 'a');
                """)).IsEqualTo(SQLitePCL.raw.SQLITE_OK);
        await program.Goal("/Setup.goal", Source("old", path: "old.sqlite"));
        await program.Goal("/Start.goal");
        await program.Goal("/Changed.goal", Say("%rows.n% %rows!old.n%"));
        await (await program.Start()).IsSuccess();
        return program;
    }

    private static Func<Program, Make.StepDef> OrderOld()
        => In("old", Sql("execute", null, "insert into orders(id, product) values (1, 'hat')"));

    [Test] public async Task ARowATriggerOfTheFileChanges_StartsItsEventToo()
    {
        await using var program = await Brought();

        await program.Does(After("update", "stock", "Changed", source: "old"), OrderOld());

        await Assert.That(AskFile(program.At("old.sqlite"), "select line from seen")).IsEqualTo("4 5");
    }

    [Test] public async Task ATriggerOfTheFileThatWritesInSetupsTable_IsStopped_WithAnEventBound()
    {
        await using var program = await Brought();
        await program.Does(After("update", "stock", "Changed", source: "old"));

        var stopped = await program.Run(In("old", Insert("insert into audit(id, line) values (@id, @line)", ("line", "x"))));

        await Assert.That(stopped.Success).IsFalse();
        await Assert.That(AskFile(program.At("old.sqlite"), "select count(*) from plang_setup where key = 'x'")).IsEqualTo("0");
    }

    [Test] public async Task AViewOfTheFile_CanBeRead_WithAnEventBound()
    {
        await using var program = await Brought();

        await program.Does(After("update", "stock", "Changed", source: "old"), In("old", One("left", "select n from store")));

        await Assert.That((await program.Has("left"))?.ToString()).Contains("5");
    }

    // ---- the pool

    // two runs at once, each standing with rows it hasn't read, so each on a connection of its own, and then each inserting.
    // Answers how many connections were held while both stood there
    private static async Task<int> TwoAtOnce(Program program, int first, CancellationToken stop)
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var there = await program.Meet(2, release.Task);

        async Task<global::app.data.@this> Beside(int id)
        {
            using var run = program.User.Child(program.User.Actor, CancellationToken.None);
            var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked", new[]
                { Select("held", "select name from items"), Sleep(1), Add("items", id, "x"), Set("count", "%held!count%") }
                .Select(each => each(program)).ToArray()));
            return await goal.Start(run);
        }

        var runs = new[] { Beside(first), Beside(first + 1) };
        await there.WaitAsync(stop);
        var pool = Opened.Databases(program.App.Code.Get<global::app.module.db.code.IDatabase>("sqlite").Item1!)[program.Database].connection;
        var held = ((System.Collections.ICollection)Opened.Field(pool, "_all")!).Count
            - ((System.Collections.ICollection)Opened.Field(pool, "_free")!).Count;
        release.SetResult();
        foreach (var each in runs) await (await each).IsSuccess();
        return held;
    }

    [Test, Timeout(60_000)] public async Task AnEventBoundAfterTwoConnectionsWereMade_IsHeardOnBoth(CancellationToken stop)
    {
        await using var program = await Watching(Counts, Create(Items));
        await program.Does(Add("items", 1, "a"), Add("items", 2, "b"));

        await Assert.That(await TwoAtOnce(program, 3, stop)).IsEqualTo(2);
        await program.Does(After("insert", "items", "Changed"));
        await Assert.That(await TwoAtOnce(program, 5, stop)).IsEqualTo(2);

        await Assert.That(program.Said()).IsEqualTo("1;1");
    }

    [Test] public async Task TheRowsOfAStatementThatFailedHalfway_StartNothing_ThenOrLater()
    {
        await using var program = await Watching(Counts, Create(Items));
        await program.Does(Add("items", 1, "a"), After("insert", "items", "Changed"));

        var failed = await program.Run(Sql("execute", null, "insert into items(id, name) values (10, 'x'), (11, 'y'), (1, 'taken')"));
        await Assert.That(failed.Success).IsFalse();
        await Assert.That(program.Said()).IsEqualTo("");
        await program.Does(Add("items", 2, "b"));

        await Assert.That(program.Said()).IsEqualTo("1");
    }

    // ---- one step, one event

    // each row of the list is a statement of its own, and which of them were there is only known as they are written
    [Test] public async Task AnUpsertOfAList_HandsTheNewRowsAsInserted_AndTheOthersAsUpdated()
    {
        await using var program = await Watching("inserted %rows!count% %rows.name%", Create(Items));
        await program.Goal("/Updated.goal", Say("updated %rows!count% %rows!old.name% %rows.name%"));
        await program.Does(Add("items", 1, "a"), After("insert", "items", "Changed"), After("update", "items", "Updated"),
            Set("list", DatabaseRunTests.Rows(new { id = 1, name = "b" }, new { id = 2, name = "c" })));

        await program.Does(Each("upsert", null,
            "insert into items(id, name) values (@id, @name) on conflict(id) do update set name = excluded.name returning id", "%list%", "id, name"));

        await Assert.That(program.Said().Split(';').Order()).IsEquivalentTo(["inserted 1 c", "updated 1 a b"]);
    }

    // the goal of a before event writes to the same table, and sets what the step then writes: nothing is held while it runs
    [Test] public async Task ABeforeEventsGoal_WritesToTheSameTable_AndSetsWhatTheStepWrites()
    {
        await using var program = await Watching(Counts, Create(Items));
        await program.Goal("/Before.goal", Add("items", 9, "log"), Set("name", "set"));
        await program.Does(Add("items", 1, "a"), Set("name", "b"), Before("update", "items", "Before"));

        await program.Does(Sql("update", null, "update items set name = @name where id = @id", ("name", "%name%"), ("id", 1)));

        await Assert.That(program.Ask("select name from items order by id")).IsEqualTo("set,log");
    }

    // ---- a run that is saved and goes on

    [Test] public async Task AnEventOnAColumn_ComesBackWithTheSavedRun()
    {
        await using var program = await Watching(Counts, Create(Items));
        await program.Goal("/Bind.goal", After("update", "items", "Changed", column: "name"), Set("event", "%!data%"));
        await program.Does(Add("items", 1, "a"));
        await (await program.Run("/Bind.goal")).IsSuccess();
        var saved = await program.App.Snapshot(program.User).Saved();
        await program.Does(Do("on", "unbind", ("Event", "%event%")));
        await program.Does(Sql("update", null, "update items set name = 'b' where id = 1"));
        await Assert.That(program.Said()).IsEqualTo("");

        await program.App.Restore(saved, program.User);
        await program.Does(Sql("update", null, "update items set name = 'c' where id = 1"));

        await Assert.That(program.Said()).IsEqualTo("1");
    }

    // an event on a table of one data source is still on that one alone, and one that says none on every one's
    [Test]
    [Arguments("shop", null, "", "1")]
    [Arguments("shop", "name", "", "1")]
    [Arguments(null, null, "1", "1")]
    [Arguments(null, "name", "1", "1")]
    public async Task AnEvent_ComesBackWithTheSavedRun_OnItsDataSource(string? source, string? column, string saidInData, string saidInShop)
    {
        await using var program = await WithShop();
        await program.Goal("/Changed.goal", Say(Counts));
        await program.Goal("/Bind.goal", After("update", "items", "Changed", column, source), Set("event", "%!data%"));
        await program.Does(Add("items", 1, "a"), In("shop", Add("items", 1, "a")));
        await (await program.Run("/Bind.goal")).IsSuccess();
        var saved = await program.App.Snapshot(program.User).Saved();
        await program.Does(Do("on", "unbind", ("Event", "%event%")));

        await program.App.Restore(saved, program.User);
        var update = Sql("update", null, "update items set name = 'b' where id = 1");
        await program.Does(update, In("shop", update));

        await Assert.That(program.Said()).IsEqualTo(saidInData);
        await Assert.That(program.Said("shop")).IsEqualTo(saidInShop);
    }

    // the name is kept as Setup writes it, and no user's is put in it: not the one's who saved, nor the one's who restores
    [Test] public async Task AnEventOnATableOfEachUser_ComesBackForThemAll()
    {
        await using var program = await Program.WithUsers(Create(Program.Orders), Create(Seen));
        await program.Goal("/Changed.goal", Say("%rows.product%"));
        await program.Goal("/Bind.goal", After("insert", "orders", "Changed", source: "users/%user.id%"), Set("event", "%!data%"));
        await program.Does(Is(7));
        await (await program.Run("/Bind.goal")).IsSuccess();
        var saved = await program.App.Snapshot(program.User).Saved();
        await program.Does(Do("on", "unbind", ("Event", "%event%")));

        await program.App.Restore(saved, program.User);
        await program.Does(Is(5), In("users/%user.id%", Program.Order("sock")));

        await Assert.That(program.Said("users/5")).IsEqualTo("sock");
    }

    // it is not the table of every data source instead
    [Test] public async Task ASavedTable_WhoseDataSourceIsNoName_IsRefused()
    {
        await using var program = await Watching(Counts, Create(Items));
        var saved = new global::app.data.@this("table", null, context: program.User);

        var table = global::app.module.db.table.@this.Create(
            Make.Dict(new Dictionary<string, object?> { ["name"] = "items", ["source"] = "shop//" }, program.User), null, saved);

        await Assert.That(table).IsNull();
        await Assert.That(saved.Error!.Key).IsEqualTo("DataSourceNameRefused");
    }

    // ---- the tables are changed by another program after a step was looked at, and before it runs

    /// <summary>Runs <paramref name="step"/>, before which the goal <c>Before</c> runs, and gives <c>items</c> a column meanwhile.</summary>
    private static async Task WithAColumnMeanwhile(Program program, Func<Program, Make.StepDef> step, CancellationToken stop)
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var there = await program.Meet(1, release.Task);
        var run = program.Run(step);
        await there.WaitAsync(stop);
        SQLitePCL.raw.sqlite3_open_v2(program.Database, out var other, SQLitePCL.raw.SQLITE_OPEN_READWRITE, null);
        using (other)
            await Assert.That(SQLitePCL.raw.sqlite3_exec(other, "alter table items add column note text default 'new'")).IsEqualTo(SQLitePCL.raw.SQLITE_OK);
        release.SetResult();
        await (await run).IsSuccess();
    }

    [Test, Timeout(60_000)] public async Task ATableChangedWhileTheBeforeEventRuns_IsWrittenAsItIsNow_AndTheEventRanOnce(CancellationToken stop)
    {
        await using var program = await Watching("%rows.name% %rows.note%", Create(Items));
        await program.Goal("/Before.goal", Say("before"), Sleep(1));
        await program.Does(Before("insert", "items", "Before"), After("insert", "items", "Changed"));

        await WithAColumnMeanwhile(program, Add("items", 1, "a"), stop);

        await Assert.That(program.Said()).IsEqualTo("before;a new");
    }

    [Test, Timeout(60_000)] public async Task ATableChangedWhileTheBeforeEventRuns_IsReadAsItIsNow_AndTheEventRanOnce(CancellationToken stop)
    {
        await using var program = await Watching(Counts, Create(Items));
        await program.Goal("/Before.goal", Say("before"), Sleep(1));
        await program.Does(Add("items", 1, "a"), Before("select", "items", "Before"));

        await WithAColumnMeanwhile(program, One("row", "select * from items where id = 1"), stop);
        await program.Does(Set("note", "%row.note%"));

        await Assert.That(await program.Has("note")).IsEqualTo("new");
        await Assert.That(program.Said()).IsEqualTo("before");
    }

    // ---- a before event guards every way the app has to delete

    private static Task<Program> Guarded(params Func<Program, Make.StepDef>[] more)
        => Watching("guard", [Create(Users), .. more]);

    private static Func<Program, Make.StepDef> OrReplace(int id, string name)
        => Insert("insert or replace into users(id, name) values (@id, @name)", ("id", id), ("name", name));

    [Test] public async Task InsertOrReplaceOfARowThatIsThere_IsStopped_AndSaysInsertOrUpdate()
    {
        await using var program = await Guarded();
        await program.Does(Add("users", 1, "Anna"), Before("delete", "users", "Changed"));

        var stopped = await program.Run(OrReplace(1, "Bjorn"));

        await Assert.That(stopped.Success).IsFalse();
        await Assert.That(stopped.Error!.Message).Contains("insert or update");
        await Assert.That(program.Ask("select name from users")).IsEqualTo("Anna");
    }

    [Test] public async Task InsertOrUpdate_AndANewRow_GoThroughTheBeforeDeleteEvent()
    {
        await using var program = await Guarded();
        await program.Does(Add("users", 1, "Anna"), Before("delete", "users", "Changed"));

        await program.Does(Sql("upsert", null, "insert into users(id, name) values (@id, @name) on conflict(id) do update set name = excluded.name returning id",
            ("id", 1), ("name", "Bjorn")));
        await program.Does(OrReplace(2, "Carl"));

        await Assert.That(program.Ask("select name from users order by id")).IsEqualTo("Bjorn,Carl");
        await Assert.That(program.Said()).IsEqualTo("");
    }

    // the orders go with their user: their guard runs before the delete of the user
    [Test] public async Task ADeleteThatTakesOtherRowsWithIt_RunsTheirBeforeEventFirst()
    {
        await using var program = await Guarded(Create(Orders));
        await program.Goal("/Guard.goal",One("left", "select count(*) as n from orders"), Say("%left%"));
        await program.Does(Add("users", 1, "Anna"), Insert("insert into orders(id, product, user_id) values (@id, @product, @user)",
            ("product", "hat"), ("user", 1)), Before("delete", "orders", "Guard"));

        await program.Does(Sql("delete", null, "delete from users where id = 1"));

        await Assert.That(program.Said()).IsEqualTo("1");
        await Assert.That(program.Ask("select count(*) from orders")).IsEqualTo("0");
    }

    // ---- a before event guards every way the app has to update

    // a row put in the place of another is that one rewritten, and SQLite calls it no update
    [Test]
    [Arguments(null, "insert or replace into users(id, name) values (1, 'Bjorn')")]
    [Arguments("name", "replace into users(id, name) values (1, 'Bjorn')")]
    [Arguments("name", "update or replace users set id = 1 where id = 2")]
    [Arguments(null, "insert into tag(id, name) values (1, 'ruby')")]
    public async Task ARowPutInThePlaceOfAnother_IsStoppedByTheBeforeUpdateEvent_AndSaysInsertOrUpdate(string? column, string sql)
    {
        await using var program = await Guarded(Create("create table tag(id integer primary key on conflict replace, name text)"));
        await program.Does(Add("users", 1, "Anna"), Add("users", 2, "Carl"), Add("tag", 1, "red"),
            Before("update", "users", "Changed", column), Before("update", "tag", "Changed", column));

        var stopped = await program.Run(Sql("execute", null, sql));

        await Assert.That(stopped.Success).IsFalse();
        await Assert.That(stopped.Error!.Message).Contains("insert or update");
        await Assert.That(stopped.Error.Key).IsEqualTo("UpdateGuarded");
        await Assert.That(program.Ask("select name from users order by id") + program.Ask("select name from tag")).IsEqualTo("Anna,Carlred");
    }

    [Test] public async Task ANewRowAndADelete_GoThroughTheBeforeUpdateEvent()
    {
        await using var program = await Guarded();
        await program.Does(Add("users", 1, "Anna"), Before("update", "users", "Changed"), Before("update", "users", "Changed", "name"));

        await program.Does(OrReplace(2, "Carl"), Sql("delete", null, "delete from users where id = 1"));

        await Assert.That(program.Ask("select name from users")).IsEqualTo("Carl");
        await Assert.That(program.Said()).IsEqualTo("");
    }

    // a row here goes with the one it is under, so SQLite says of an insert or replace too that it deletes
    [Test] public async Task ATableThatPointsToItself_AReplaceIsStopped_AndADeleteTakesWhatIsUnderIt()
    {
        await using var program = await Guarded(
            Create("create table node(id integer primary key, name text, node_id integer references node(id) on delete cascade)"));
        static Func<Program, Make.StepDef> Node(string sql, int id, int? under) => Sql("execute", null, $"{sql} into node(id, name, node_id) values ({id}, 'n{id}', {(under is { } its ? its : "null")})");
        await program.Does(Node("insert", 1, null), Node("insert", 2, 1), Node("insert", 3, 2), Before("update", "node", "Changed"));

        foreach (var id in new[] { 1, 3 })
            await Assert.That((await program.Run(Node("insert or replace", id, null))).Error?.Key).IsEqualTo("UpdateGuarded");
        await Assert.That(program.Ask("select count(*) from node")).IsEqualTo("3");
        await program.Does(Node("insert or replace", 4, 1), Sql("delete", null, "delete from node where id = 2"));

        await Assert.That(program.Ask("select id from node order by id")).IsEqualTo("1,4");
        await Assert.That(program.Said()).IsEqualTo("");
    }

    // the user is replaced, and nothing guards that: its visit goes by the key and the other's is changed, so none is replaced
    [Test] public async Task RowsThatGoOrChangeWithAReplacedOne_AreNotStoppedByTheirBeforeUpdateEvent()
    {
        await using var program = await Guarded(Create("create table visit(id integer primary key, "
            + "host_id integer references users(id) on delete cascade, guest_id integer references users(id) on delete set null)"));
        await program.Does(Add("users", 1, "Anna"), Add("users", 2, "Carl"),
            Sql("execute", null, "insert into visit(id, host_id, guest_id) values (1, 1, 2), (2, 2, 1)"), Before("update", "visit", "Changed"));

        await program.Does(Sql("execute", null, "insert or replace into users(id, name) values (1, 'Bjorn')"));

        await Assert.That(program.Ask("select id, coalesce(guest_id, 'none') from visit")).IsEqualTo("2 none");
        await Assert.That(program.Said()).IsEqualTo("guard");
    }

    [Test]
    [Arguments("refill", "UpdateGuarded", "5")]
    [Arguments("empty", null, "")]
    public async Task ATriggerOfTheFile_ThatReplacesARowIsStopped_AndOneThatDeletesItIsNot(string table, string? key, string left)
    {
        await using var program = await Brought();
        await program.Does(Before("update", "stock", "Changed", source: "old"));

        var answer = await program.Run(In("old", Sql("execute", null, $"insert into {table}(id) values (1)")));

        await Assert.That(answer.Error?.Key).IsEqualTo(key);
        await Assert.That(AskFile(program.At("old.sqlite"), "select n from stock")).IsEqualTo(left);
    }

    // the number SQLite knows a row by is the column that is the table's key, whatever name the SQL has for it
    [Test]
    [Arguments("rowid")]
    [Arguments("_rowid_")]
    [Arguments("oid")]
    [Arguments("id")]
    public async Task TheIdSetByAnotherName_RunsTheBeforeEventOfTheColumn(string name)
    {
        await using var program = await Guarded();
        await program.Does(Add("users", 1, "Anna"), Before("update", "users", "Changed", "id"), Before("update", "users", "Changed", "name"));

        await program.Does(Sql("update", null, $"update users set {name} = 9 where id = 1"));

        await Assert.That(program.Said()).IsEqualTo("guard");
        await Assert.That(program.Ask("select id from users")).IsEqualTo("9");
    }

    [Test] public async Task TheKeyOfAFileSomebodyElseMade_SetAsRowid_RunsItsBeforeEvent()
    {
        await using var program = await Brought();
        await program.Goal("/Guard.goal", Say("guard"));
        await program.Does(Before("update", "bin", "Guard", "number", source: "old"));

        await program.Does(In("old", Sql("update", null, "update bin set rowid = 9 where number = 1")));

        await Assert.That(AskFile(program.At("old.sqlite"), "select line from seen")).IsEqualTo("guard");
    }

    // ---- one user's rows are never handed to another's event

    [Test] public async Task AnEventWithNoDataSource_IsHandedOnlyTheRowsOfTheDatabaseThatWasWritten()
    {
        await using var program = await Program.WithUsers(Create(Program.Orders), Create(Seen));
        await program.Goal("/Changed.goal", Say("%rows!count% %rows.product%"));
        await program.Does(Is(6), In("users/%user.id%", Program.Order("shoes")));
        await program.Does(Is(5), In("users/%user.id%", Program.Order("sock")));

        await program.Does(After("update", "orders", "Changed"), Is(5),
            In("users/%user.id%", Sql("update", null, "update orders set product = 'hat' where id > 0")));

        await Assert.That(program.Said("users/5")).IsEqualTo("1 hat");
        await Assert.That(program.Said("users/6")).IsEqualTo("");
    }
}
