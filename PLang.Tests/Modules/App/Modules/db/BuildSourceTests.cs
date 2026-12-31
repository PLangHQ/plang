using PLang.Tests.Shared;

namespace PLang.Tests.App.Modules.db;

/// <summary>Which data source a step is checked on when its app has more than its own database, and what is said of one whose
/// tables nobody knows.</summary>
public class BuildSourceTests
{
    private const string One = "set %x% = 1 => variable.set(Name=%x%, Value=1)";
    private const string If = "if %x% is 1 => condition.if(Left=%x%, Operator=\"==\", Right=1)";

    private static readonly string Price = "select price from sale => " + Built.Db("select", "select price from sale");
    private static readonly string Name = "select name from users => " + Built.Db("select", "select name from users");
    private static readonly string Sale = Built.Create("sale", "create table sale(id integer primary key, price number)");

    // ---- the order

    // the goals a data source names are built right after Setup, wherever they stand, and no other is taken for one: these are
    // named as a table, a column or a word of Setup's is
    [Test]
    [Arguments("Apple")]
    [Arguments("Users")]
    [Arguments("Orders")]
    [Arguments("Create")]
    [Arguments("Data")]
    public async Task ASetupGoal_IsBuiltAfterSetup_AndBeforeTheRest(string name)
    {
        await using var built = await Built.Shop().Goal($"/{name}.goal", Price).Build();

        await Assert.That(string.Join(" ", built.Asked)).IsEqualTo($"/Setup.goal /ShopTables.goal /{name}.goal");
        await Assert.That(built.Why($"/{name}.goal")).IsEqualTo("");
        await Assert.That(built.Count).IsEqualTo(3);
    }

    // in the order the data sources stand in, one of them in a folder
    [Test]
    public async Task SetupGoals_AreBuiltAsTheirDataSourcesStand()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Source("shop", "zoo/ShopTables"), Built.Source("archive", "ArchiveTables"))
            .Goal("/zoo/ShopTables.goal", Sale).Goal("/ArchiveTables.goal", Built.Users).Goal("/Apple.goal", Price).Build();

        await Assert.That(string.Join(" ", built.Asked)).IsEqualTo("/Setup.goal /zoo/ShopTables.goal /ArchiveTables.goal /Apple.goal");
        await Assert.That(built.Error.Count).IsEqualTo(0);
    }

    // Setup isn't built this time, and what its last build saved names the setup goal
    [Test]
    public async Task WithSomeFilesBuilt_TheSavedSetupSaysTheOrder()
    {
        await using var built = await Built.Shop().Build();
        await built.Goal("/ShopTables.goal", Sale, Built.Create("item", "create table item(id integer primary key, size number)"))
            .Goal("/Apple.goal", "select size from item => " + Built.Db("select", "select size from item")).Build("Apple.goal", "ShopTables.goal");

        await Assert.That(string.Join(" ", built.Asked)).IsEqualTo("/ShopTables.goal /Apple.goal");
        await Assert.That(built.Why("/Apple.goal")).IsEqualTo("");
    }

    // said as that, and never as two with one database
    [Test]
    public async Task ADataSourceMadeTwice_StopsTheBuild_AndIsSaidAsThat()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Source("shop", "ShopTables"), Built.Source("shop", "ShopTables", "/db/shop.sqlite"))
            .Goal("/ShopTables.goal", Sale).Build();

        await Assert.That(built.Why("/Setup.goal")).Contains("The data source shop is made twice");
        await Assert.That(built.Why("/Setup.goal")).DoesNotContain("shop and shop");
    }

    // with some files built, the other goals are as the last build saved them
    [Test]
    public async Task WithOneFileBuilt_TheSavedSetupGoalMakesTheTables()
    {
        await using var built = await Built.Shop().Goal("/Start.goal", Price).Build("Setup.goal", "ShopTables.goal");
        await built.Build("Start.goal");

        await Assert.That(string.Join(" ", built.Asked)).IsEqualTo("/Start.goal");
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
    }

    // said as that, never as bad SQL
    [Test]
    public async Task ASetupGoalWhoseStepIsntBuilt_IsSaidAsThat()
    {
        await using var built = await Built.Shop("shop", "make the table sale").Goal("/Start.goal", Price).Build();

        await Assert.That(built.Why("/Start.goal")).Contains("ShopTables isn't built");
        await Assert.That(built.Why("/Start.goal")).DoesNotContain("no such table");
    }

    // a step there is checked on the ones before it, and says whose tables it means
    [Test]
    public async Task AStepOfASetupGoal_IsCheckedOnTheOnesBeforeIt()
    {
        await using var built = await Built.Shop("shop", "add a column => " + Built.Db("alter", "alter table sale add column name text"), Sale).Build();

        await Assert.That(built.Why("/ShopTables.goal")).Contains("no such table: sale");
        await Assert.That(built.Why("/ShopTables.goal")).Contains("By ShopTables, there is no table yet");
    }

    [Test]
    public async Task ATableMadeUnderAnIf_InASetupGoal_StopsTheBuild()
    {
        await using var built = await Built.Shop("users/%user.id%", Sale, "if %user.id% is 1 => condition.if(Left=%user.id%, Operator=\"==\", Right=1)", "    " + Built.Create("more", "create table more(id integer primary key)")).Build();

        await Assert.That(built.Why("/ShopTables.goal")).Contains("made, changed and dropped in Setup, by a step of its own");
    }

    [Test]
    public async Task TwoDataSourcesWithOneGoal_HaveTheSameTables()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Source("shop", "ShopTables"), Built.Source("stock", "ShopTables")).Goal("/ShopTables.goal", Sale)
            .Goal("/Start.goal", Built.Set("stock"), Price, "select price from sale, in data source shop => " + Built.Db("select", "select price from sale", "Source=\"shop\"")).Build();

        await Assert.That(built.Why("/ShopTables.goal")).IsEqualTo("");
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(built.Warning).IsEqualTo("");
    }

    // ---- which one a step is on

    // Price fits shop alone and Name data alone, so a step that is surely on the other one is refused
    [Test]
    [Arguments("before")]
    [Arguments("inside the if")]
    [Arguments("in a loop's turn")]
    [Arguments("the last of two")]
    public async Task ASetThatHasSurelyRun_IsTheOneAStepIsOn(string place)
    {
        await using var built = await Built.Shop().Goal("/Start.goal", place switch
        {
            "before" => [Built.Set("shop"), Name],
            "inside the if" => [One, If, "    " + Built.Set("shop"), "    " + Name],
            "in a loop's turn" => [Rows, "foreach %rows%, set data source shop, select name from users => loop.foreach(Collection=%rows%); db.set(Name=\"shop\"); " + Built.Db("select", "select name from users")],
            _ => [Built.Set("data"), Built.Set("shop"), Name],
        }).Build();

        await Assert.That(built.Why("/Start.goal")).Contains("doesn't fit the data source shop, which the step is on. It fits data");
    }

    // one that may have run, or whose turn is over, says nothing for sure, so the step may be on any
    [Test]
    [Arguments("after the if")]
    [Arguments("after an if in one line")]
    [Arguments("in the else")]
    [Arguments("after the loop")]
    [Arguments("after one whose error is taken")]
    [Arguments("in a recovery")]
    public async Task ASetThatMayHaveRun_LeavesTheStepOnAny(string place)
    {
        await using var built = await Built.Shop().Goal("/Start.goal", place switch
        {
            "after the if" => [One, If, "    " + Built.Set("shop"), Name],
            "after an if in one line" => [One, "if %x% is 1, set data source shop => condition.if(Left=%x%, Operator=\"==\", Right=1) { db.set(Name=\"shop\") }", Name],
            "in the else" => [One, "if %x% is 1, set data source shop, else select name from users => condition.if(Left=%x%, Operator=\"==\", Right=1) { db.set(Name=\"shop\") }; condition.else() { "
                + Built.Db("select", "select name from users") + " }"],
            "after the loop" => [Rows, "foreach %rows%, set data source shop => loop.foreach(Collection=%rows%); db.set(Name=\"shop\")", Name],
            "after one whose error is taken" => ["set data source shop, on error write out \"no\" => db.set(Name=\"shop\"); on.error(Recovery=[output.write(Data=\"no\")])", Name],
            _ => ["set data source data, on error select price from sale => db.set(Name=\"data\"); on.error(Recovery=[" + Built.Db("select", "select price from sale") + "])"],
        }).Build();

        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(built.Warning).DoesNotContain("DataSourceUnsaid");
    }

    // data is set for sure, and shop may be after it: what fits shop alone may be right
    [Test]
    [Arguments("after the if")]
    [Arguments("after an if in one line")]
    [Arguments("after a recovery")]
    [Arguments("after the if in an if")]
    public async Task ASetThatMayHaveRun_TakesTheOneBeforeItAway(string place)
    {
        var price = "select price from sale => " + Built.Db("select", "select price from sale");
        await using var built = await Built.Shop().Goal("/Start.goal", [Built.Set("data"), One, .. place switch
        {
            "after the if" => new[] { If, "    " + Built.Set("shop") },
            "after an if in one line" => ["if %x% is 1, set data source shop => condition.if(Left=%x%, Operator=\"==\", Right=1) { db.set(Name=\"shop\") }"],
            "after the if in an if" => [If, "    " + If, "        " + Built.Set("shop")],
            _ => ["write out %x%, on error set data source shop => output.write(Data=%x%); on.error(Recovery=[db.set(Name=\"shop\")])"],
        }, price]).Build();

        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
    }

    [Test]
    public async Task AStepThatFitsNone_IsToldWhatEachHas()
    {
        await using var built = await Built.Shop().Goal("/Start.goal", "select color from sale => " + Built.Db("select", "select color from sale")).Build();

        await Assert.That(built.Why("/Start.goal")).Contains("In data: The database can't run this SQL: no such table: sale. By Setup, the tables are orders, users.");
        await Assert.That(built.Why("/Start.goal")).Contains("In shop: The database can't run this SQL: no such column: color. By ShopTables, sale has id, price.");
    }

    // what is wrong with the step itself is said, not which tables the other data sources have
    [Test]
    public async Task AStepWrongInItself_IsToldThatAlone()
    {
        await using var built = await Built.Shop().Goal("/Start.goal", "select price from sale where id=%id% => " + Built.Db("select", "select price from sale where id = @id")).Build();

        await Assert.That(built.Why("/Start.goal")).Contains("The SQL has @id, and no value is given for it");
        await Assert.That(built.Why("/Start.goal")).DoesNotContain("In data");
    }

    // on more than one, the .pr says what is touched in any of them: the user's orders go in the one, and the user's log in the
    // other
    [Test]
    public async Task OnTwo_ThePr_SaysWhatIsTouchedInEither()
    {
        await using var built = await Built.Shop("shop", Built.Create("users", "create table users(id integer primary key, name text)"),
                Built.Create("log", "create table log(id integer primary key, person integer references users(id) on delete cascade)"))
            .Goal("/Start.goal", "delete the user %id% => " + Built.Db("delete", "delete from users where id = @id", "Value={id: %id%}")).Build();

        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(built.Touches("/Start.goal"))
            .IsEqualTo("""{"orders":{"read":["user"],"delete":["*"]},"users":{"read":["id"],"delete":["*"]},"log":{"read":["person"],"delete":["*"]}}""");
    }

    // ---- what a setup may be, and do

    // a step of Setup that makes a table makes it in the program's own database, also when it names another
    [Test]
    public async Task ACreateOfSetup_OnAnotherDataSource_StopsTheBuild()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Source("shop", "ShopTables"),
                "create table item, in data source shop => " + Built.Db("create", "create table item(id integer primary key)", "Source=\"shop\""))
            .Goal("/ShopTables.goal", Sale).Build();

        await Assert.That(built.Why("/Setup.goal")).Contains("by a step of its own");
    }

    [Test]
    public async Task SetupAsASetupGoal_StopsTheBuild()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Source("shop", "Setup")).Build();

        await Assert.That(built.Why("/Setup.goal")).Contains("Setup can't be the setup goal");
    }

    // what stops the start stops the build, in the same words, and no database is made for it: a file in an app's store, a
    // path that is no file, a value too long for a folder, a setup goal whose name climbs
    [Test]
    [Arguments("shop", "ShopTables", ".data/.db/data/data.sqlite", "PermissionDenied")]
    [Arguments("shop", "ShopTables", "http://example.com/shop.sqlite", "DataSourcePathRefused")]
    [Arguments("long", "ShopTables", null, "DataSourceValueRefused")]
    [Arguments("shop", "x/../ShopTables", null, "GoalNameClimbs")]
    public async Task WhatTheRunRefuses_TheBuildRefuses_InTheSameWords(string name, string setup, string? path, string key)
    {
        if (name == "long") name = new string('s', 300);
        await using var program = new Program();
        await program.Goal("/ShopTables.goal", Program.Create(Program.Orders));
        await program.Goal("/Setup.goal", Program.Source(name, setup, path));
        await program.Goal("/Start.goal");
        var run = (await program.Start()).Error!;

        await using var built = await new Built().Goal("/Setup.goal", Built.Source(name, setup, path)).Goal("/ShopTables.goal", Sale).Build();

        await Assert.That(run.Key).IsEqualTo(key);
        await Assert.That(built.Why("/Setup.goal")).Contains(run.Message.Replace(program.Folder, built.Folder));
        await Assert.That(System.IO.Directory.Exists(built.At(".data/.db"))).IsFalse();
    }

    // what hangs on the machine a program runs on, and on what it is allowed there, is the run's to say
    [Test]
    public async Task APathOutsideTheApp_IsBuilt()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Source("shop", "ShopTables", "//tmp/plang-elsewhere/shop.sqlite"))
            .Goal("/ShopTables.goal", Sale).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
    }

    // a goal under another file's own is found by no call from outside, so it isn't one for the build either
    [Test]
    public async Task AGoalUnderAnotherFilesOwn_IsNoSetupGoal()
    {
        await using var built = new Built().Goal("/Setup.goal", Built.Source("shop", "ShopTables"));
        System.IO.File.WriteAllText(built.At("/Zoo.goal"), "Zoo\n- variable.set(Name=%x%, Value=1)\n\nShopTables\n");
        await built.Build("Setup.goal", "Zoo.goal");

        await Assert.That(built.Why("/Setup.goal")).Contains("The setup goal ShopTables of the data source shop isn't there");
    }

    // the if does nothing to the database itself, and the step under it does
    [Test]
    public async Task AnIfWithADbStepUnderIt_InASetupGoal_IsTaken()
    {
        await using var built = await Built.Shop("users/%user.id%", Sale, "if %user.id% is 1 => condition.if(Left=%user.id%, Operator=\"==\", Right=1)",
            "    add a sale => " + Built.Db("insert", "insert into sale(id) values (@id)")).Build();

        await Assert.That(built.Why("/ShopTables.goal")).IsEqualTo("");
    }

    [Test]
    public async Task WhatAnEarlierActionOfTheStepWrote_IsReadInASetupGoal()
    {
        await using var built = await Built.Shop("shop", Sale, "read the ids to %rows%, add one with price %rows% => " + Built.Db("select", "select id from sale")
            + "; variable.set(Name=%rows%, Value=%!data%); " + Built.Db("insert", "insert into sale(id, price) values (@id, @price)", "Value={price: %rows%}")).Build();

        await Assert.That(built.Why("/ShopTables.goal")).IsEqualTo("");
    }

    // a name goes into the llm's message, so one that is no name's length stays out of it, and the others are there
    [Test]
    public async Task ADataSourceNameTooLong_IsLeftOutOfWhatTheWriterIsShown()
    {
        var name = string.Join("/", Enumerable.Repeat("abcdefghij", 7));
        await using var built = await Built.Shop(name).Goal("/Start.goal", Name).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Message["/Start.goal"]).Contains("users");
        await Assert.That(built.Message["/Start.goal"]).DoesNotContain("abcdefghij");
    }

    // ---- a name the step doesn't say

    // both data sources have the table, so nothing else would stop it: the step would be on another database with no word
    [Test]
    [Arguments("select price from sale => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    [Arguments("add a sale => db.insert(Sql=\"insert into sale(id) values (@id)\", Source=\"shop\")", "shop")]
    [Arguments("select price from sale, in data source stock => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    [Arguments("set data source stock => db.set(Name=\"shop\")", "shop")]
    [Arguments("delete data source stock => db.remove(Name=\"shop\")", "shop")]
    [Arguments("select price from sale, in data source users/%x% => db.select(Sql=\"select price from sale\", Source=\"clients/%x%\")", "clients/%x%")]
    // a piece of a word is another word, in any language
    [Arguments("select price from sale in the database => db.select(Sql=\"select price from sale\", Source=\"data\")", "data")]
    [Arguments("select price from sale in the workshop => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    [Arguments("select price from sale, the shops => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    [Arguments("select price from sale, þshop => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    [Arguments("select price from sale, shopé => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    [Arguments("select price from sale, shope\u0301 => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    [Arguments("select price from sale, 2shop => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    [Arguments("select price from sale, shop٣ => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    [Arguments("select price from sale, shop_old => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    // and a piece of a longer name, or of a variable's, is another name
    [Arguments("select price from sale, in data source shop/main => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    [Arguments("select price from sale, in data source main/shop => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    [Arguments("select price from sale where id=%data% => db.select(Sql=\"select price from sale where id = @id\", Value={id: %data%}, Source=\"data\")", "data")]
    [Arguments("select price from sale where id=%data.id% => db.select(Sql=\"select price from sale where id = @id\", Value={id: %data.id%}, Source=\"data\")", "data")]
    [Arguments("select price from sale, note \"the workshop\" => db.select(Sql=\"select price from sale\", Source=\"shop\")", "shop")]
    public async Task ADataSourceTheStepDoesntSay_StopsTheBuild(string step, string name)
    {
        await using var built = await Several().Goal("/Start.goal", One, step).Build();

        await Assert.That(built.Why("/Start.goal")).Contains($"your answer writes \"{name}\", which the step doesn't");
    }

    // it would be made under a name no step can find it by
    [Test]
    public async Task ADataSourceMadeByAnotherName_StopsTheBuild()
    {
        await using var built = await new Built().Goal("/Setup.goal", "create data source shop, setup goal ShopTables => db.source(Name=\"stock\", Setup=\"ShopTables\")")
            .Goal("/ShopTables.goal", Sale).Build();

        await Assert.That(built.Why("/Setup.goal")).Contains("your answer writes \"stock\", which the step doesn't");
    }

    // the step's own words, in any case; and a step in formal says what it writes
    [Test]
    [Arguments("select price from sale, in data source Shop => db.select(Sql=\"select price from sale\", Source=\"shop\")")]
    [Arguments("select price from sale, in data source shop => db.select(Sql=\"select price from sale\", Source=\"SHOP\")")]
    [Arguments("select price from sale, in data source users/%x% => db.select(Sql=\"select price from sale\", Source=\"users/%x%\")")]
    [Arguments("set data source users/%x% => db.set(Name=\"users/%x%\")")]
    [Arguments("delete data source users/%x% => db.remove(Name=\"users/%x%\")")]
    [Arguments("db.select(Sql=\"select price from sale\", Source=\"shop\")")]
    // whatever is no letter and no digit may stand beside it, and a piece of a word before it hides nothing
    [Arguments("in shop, select price from sale => db.select(Sql=\"select price from sale\", Source=\"shop\")")]
    [Arguments("shop: select price from sale => db.select(Sql=\"select price from sale\", Source=\"shop\")")]
    [Arguments("select price from sale, in data source \"shop\" => db.select(Sql=\"select price from sale\", Source=\"shop\")")]
    [Arguments("select price from sale in data source 'users/%x%', all of them => db.select(Sql=\"select price from sale\", Source=\"users/%x%\")")]
    [Arguments("select price from sale in data source shop/main => db.select(Sql=\"select price from sale\", Source=\"shop/main\")")]
    [Arguments("select price from sale, for the workshop, in shop. => db.select(Sql=\"select price from sale\", Source=\"shop\")")]
    [Arguments("select price from sale in data source data => db.select(Sql=\"select price from sale\", Source=\"data\")")]
    public async Task ADataSourceTheStepSays_IsBuilt(string step)
    {
        await using var built = await Several().Goal("/Start.goal", One, step).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
    }

    // an app whose every data source has the table sale, and its own database too
    private static Built Several()
        => new Built().Goal("/Setup.goal", Sale, Built.Source("shop", "ShopTables"), Built.Source("stock", "ShopTables"), Built.Source("users/%user.id%", "ShopTables"),
            Built.Source("clients/%user.id%", "ShopTables"), Built.Source("shop/main", "ShopTables")).Goal("/ShopTables.goal", Sale);

    [Test]
    [Arguments("set data source stock => db.set(Name=\"stock\")")]
    [Arguments("select price from sale, in data source stock => db.select(Sql=\"select price from sale\", Source=\"stock\")")]
    [Arguments("delete data source stock => db.remove(Name=\"stock\")")]
    public async Task ADataSourceThatIsntThere_StopsTheBuild(string step)
    {
        await using var built = await Built.Shop().Goal("/Start.goal", step).Build();

        await Assert.That(built.Why("/Start.goal")).Contains("There is no data source stock: the app's are data, shop");
    }

    [Test]
    public async Task ADeleteOfTheProgramsOwn_OrOfSomebodyElses_StopsTheBuild()
    {
        await using var built = await new Built().Goal("/Setup.goal", [.. Built.Users, Built.Source("shop", "ShopTables"), Built.Source("legacy", path: "/legacy.sqlite")]).Goal("/ShopTables.goal", Sale)
            .Goal("/One.goal", "delete data source data => db.remove(Name=\"data\")")
            .Goal("/Two.goal", "delete data source legacy => db.remove(Name=\"legacy\")")
            .Goal("/Three.goal", "delete data source shop => db.remove(Name=\"shop\")").Build();

        await Assert.That(built.Why("/One.goal")).Contains("is the program's own database");
        await Assert.That(built.Why("/Two.goal")).Contains("has no setup goal");
        await Assert.That(built.Why("/Three.goal")).IsEqualTo("");
    }

    // ---- a step that was built before

    [Test]
    public async Task ASavedStep_ThatNoLongerFitsTheOneItIsOn_IsBuiltAgain()
    {
        await using var built = await Built.Shop().Goal("/Start.goal", Built.Set("shop"), Price).Build();
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");

        await built.Goal("/ShopTables.goal", "create table sale, with a cost => " + Built.Db("create", "create table sale(id integer primary key, cost number)")).Build();

        await Assert.That(built.Why("/Start.goal")).Contains("no such column: price");
    }

    // a step written before it puts it on another data source
    [Test]
    public async Task ASavedStep_WithASetWrittenBeforeIt_IsJudgedAgain()
    {
        await using var built = await Built.Shop().Goal("/Start.goal", Name).Build();
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");

        await built.Goal("/Start.goal", Built.Set("shop"), Name).Build();

        await Assert.That(built.Why("/Start.goal")).Contains("doesn't fit the data source shop");
    }

    // ---- one that somebody else made

    [Test]
    [Arguments("select nobody, n.knows from anything a join others n on n.id = a.id", "")]
    [Arguments("select * from (select x from t where y = 1) order by x", "")]
    [Arguments("select lost", "no such column: lost")]
    [Arguments("select from where", "syntax error")]
    [Arguments("select a from b; select c from d", "more than one statement")]
    [Arguments("delete from b", "")]
    [Arguments("select nofunction(a) from b", "no such function")]
    [Arguments("select a from b where c in (@list)", "json_each(@list)")]
    public async Task OnOneWithNoSetupGoal_WhatIsKnownOfTheSqlIsChecked(string sql, string why)
    {
        await using var built = await Legacy("ask it, in data source legacy", "select", sql, "Source=\"legacy\"" + (sql.Contains("@list") ? ", Value={list: %list%}" : ""));

        if (sql.StartsWith("delete")) await Assert.That(built.Why("/Start.goal")).IsNotEqualTo("");
        else if (why != "") await Assert.That(built.Why("/Start.goal")).Contains(why);
        else
        {
            await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
            await Assert.That(built.Warning).Contains("DataSourceUnchecked: The data source legacy has no setup goal");
            await Assert.That(built.Warning).DoesNotContain("ColumnsUnknown");
            await Assert.That(built.Touches("/Start.goal")).IsNull();
        }
    }

    [Test]
    [Arguments("insert", "insert into things(id, name) values (@id, @name)")]
    [Arguments("upsert", "insert into things(id, name) values (@id, @name) on conflict(name) do update set name = excluded.name returning id")]
    [Arguments("update", "update things set name = @name")]
    public async Task OnOneWithNoSetupGoal_ARowIsWritten(string action, string sql)
    {
        await using var built = await Legacy("write it, name=\"a\", in data source legacy", action, sql, "Value={name: \"a\"}, Source=\"legacy\"");

        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
    }

    // what one step names isn't there for the next: nothing is known of it, each time
    [Test]
    public async Task OnOneWithNoSetupGoal_NothingIsKeptOfAStep()
    {
        await using var built = await Legacy("ask it, in data source legacy", "select", "select a from b", "Source=\"legacy\"");
        var schema = await built.App.goal.list.Setup.source.data.Schema(null, [], built.User);

        await Assert.That((await schema.Table(built.User)).Count).IsEqualTo(0);
    }

    // it never counts as one a step fits
    [Test]
    public async Task AStepThatSaysNone_IsNeverTakenForOneWithNoSetupGoal()
        => await Assert.That((await Legacy("select a from b", "select", "select a from b")).Why("/Start.goal")).Contains("no such table: b");

    // Setup is built before the goal that makes the other's tables, so there they aren't known until the next build
    [Test]
    public async Task AStepOfSetup_OnAnother_IsCheckedOnceThatOneIsBuilt()
    {
        var setup = new[] { Built.Source("shop", "ShopTables"), "add a sale, in data source shop => " + Built.Db("insert", "insert into sale(id, colour) values (@id, 1)", "Source=\"shop\"") };
        await using var built = await new Built().Goal("/Setup.goal", setup).Goal("/ShopTables.goal", Sale).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Warning).Contains("The data source shop isn't built yet");

        await built.Build();
        await Assert.That(built.Why("/Setup.goal")).Contains("no column named colour");
    }

    // a data source is there for the steps of Setup after the one that makes it
    [Test]
    public async Task AStepOfSetup_BeforeTheDataSourceIsMade_StopsTheBuild()
    {
        await using var built = await new Built().Goal("/Setup.goal", "add a sale, in data source shop => " + Built.Db("insert", "insert into sale(id) values (@id)", "Source=\"shop\""), Built.Source("shop", "ShopTables"))
            .Goal("/ShopTables.goal", Sale).Build();

        await Assert.That(built.Why("/Setup.goal")).Contains("There is no data source shop");
    }

    // ---- what who writes the steps is shown

    [Test]
    public async Task TheWriter_IsShownTheTablesOfEach_UnderItsName()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users[0], Built.Source("users/%user.id%", "ShopTables"), Built.Source("legacy", path: "/legacy.sqlite"))
            .Goal("/ShopTables.goal", Sale).Goal("/Start.goal", Price).Build();

        await Assert.That(built.Message["/Start.goal"]).StartsWith("""
            This app's tables:
              in data source data:
              users(id INTEGER, name TEXT, email TEXT, phone TEXT, status TEXT)
              in data source users/%user.id%:
              sale(id INTEGER, price number)
              in data source legacy: its tables aren't known here
            Goal, as written:
            """);
    }

    // with the program's own alone, its name isn't said
    [Test]
    public async Task TheWriter_OfAnAppWithItsOwnAlone_IsShownNoName()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users[0]).Goal("/Start.goal", Name).Build();

        await Assert.That(built.Message["/Start.goal"]).StartsWith("""
            This app's tables:
              users(id INTEGER, name TEXT, email TEXT, phone TEXT, status TEXT)
            Goal, as written:
            """);
    }

    // ---- a variable after a like

    [Test]
    [Arguments("select name from users where name like '%apple%'", true)]
    [Arguments("select name from users where name not like \"%apple%\"", true)]
    [Arguments("select name from users where name LIKE '%apple% pie'", true)]
    [Arguments("select name from users where name like '\\%apple\\%'", false)]
    [Arguments("select name from users where name contains apple", false)]
    [Arguments("select name from users where name = '%apple%'", false)]
    [Arguments("select name from users where name like '%'", false)]
    public async Task AVariableInQuotesAfterLike_StopsTheBuild_BeforeTheWriterIsAsked(string words, bool isStopped)
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users).Goal("/Start.goal", $"{words} => {Built.Db("select", "select name from users")}").Build();

        await Assert.That(built.Message.ContainsKey("/Start.goal")).IsEqualTo(!isStopped);
        await Assert.That(built.Why("/Start.goal").Contains("write like '\\%apple\\%', or contains apple. For what the variable holds, write contains %apple%.")).IsEqualTo(isStopped);
    }

    // saved by a build that didn't ask: the .goal is as it was, and the step stops all the same
    [Test]
    public async Task ASavedStep_WithAVariableInQuotesAfterLike_StopsTheBuild()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users)
            .Goal("/Start.goal", Like("liked")).Build();
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        var pr = built.At(".build/start.pr");
        await System.IO.File.WriteAllTextAsync(pr, (await System.IO.File.ReadAllTextAsync(pr)).Replace("is liked '", "is like '"));

        await built.Goal("/Start.goal", Like("like")).Build();

        static string[] Like(string word) => Built.Step($"select name from users where name is {word} '%apple%'", "select", "select name from users where name like @apple", "Value={apple: %apple%}");


        await Assert.That(built.Why("/Start.goal")).Contains("reads the variable %apple%, in quotes too");
    }

    private const string Rows = "set %rows% = [1] => variable.set(Name=%rows%, Value=[1])";

    // an app with a data source of its own and one somebody else made, and a goal of one step
    private static Task<Built> Legacy(string words, string action, string sql, string rest = "")
        => new Built().Goal("/Setup.goal", [.. Built.Users, Built.Source("legacy", path: "/legacy.sqlite")]).Goal("/Start.goal", Built.Step(words, action, sql, rest)).Build();
}
