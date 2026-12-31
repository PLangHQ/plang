using PLang.Tests.Shared;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// The build makes the app's data sources in memory and checks every step's SQL against them. The llm's answer is a
/// canned one (the decider's and the writer's handler), so what is tested is the check.
/// </summary>
public class BuildCheckTests
{
    [Test]
    public async Task AColumnNoTableHas_StopsTheBuild_AndNamesTheColumns()
    {
        await using var built = await Asking("select birthday from users", "select", "select birthday from users");

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Why("/Start.goal")).Contains("no such column: birthday");
        foreach (var column in new[] { "users", "id", "name", "email", "phone", "status" })
            await Assert.That(built.Why("/Start.goal")).Contains(column);
        await Assert.That(built.Why("/Start.goal")).DoesNotContain("product");
    }

    [Test]
    public async Task ATableOnlyAnotherDataSourceHas_InAGoalThatSetsOne_StopsTheBuild_AndNamesThatDataSource()
    {
        await using var built = await Built.Shop().Goal("/Start.goal", Built.Set("shop"), "select name from users => " + Built.Db("select", "select name from users")).Build();

        await Assert.That(built.Why("/ShopTables.goal")).IsEqualTo("");
        await Assert.That(built.Why("/Start.goal")).Contains("doesn't fit the data source shop");
        await Assert.That(built.Why("/Start.goal")).Contains("in data source data");
    }

    // whatever else the step does and wherever it stands, what is said is that there are no transactions
    [Test]
    [Arguments("begin transaction", "execute", "")]
    [Arguments("begin transaction on data", "execute", "Source=\"data\"")]
    [Arguments("begin transaction", "query", "")]
    public async Task ATransaction_StopsTheBuild_AndIsSaidAsNotThereYet(string step, string action, string more)
    {
        var written = Built.Db(action, "begin transaction", more);
        var add = Built.Db("insert", "insert into sale(id) values (@id)");
        await using var built = await Built.Shop()
            .Goal("/Start.goal", $"{step} => {written}")
            .Goal("/Both.goal", $"add a sale, {step} => {written}; {add}")
            .Goal("/On.goal", Built.Set("shop"), $"{step} => {written}")
            .Goal("/Bare.goal", "write out \"a\" => output.write(Data=\"a\")", $"{step} => {written}").Build();

        foreach (var goal in new[] { "/Start.goal", "/Both.goal", "/On.goal", "/Bare.goal" })
            await Assert.That(built.Why(goal)).Contains("no transactions yet").And.Contains("saved by itself").And.Contains("out of the step");
    }

    // said as that, never as bad SQL
    [Test]
    public async Task ASetupThatIsNotBuiltYet_IsSaidAsSetup()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users)
            .Goal("/Start.goal", "select name from users => " + Built.Db("select", "select name from users")).Build("Start.goal");

        await Assert.That(built.Why("/Start.goal")).Contains("/Setup.goal, which isn't built");
        await Assert.That(built.Why("/Start.goal")).DoesNotContain("no such table");
    }

    [Test]
    public async Task AGoalThatSetsNone_WithATableTwoDataSourcesHave_Warns_AndNamesBoth()
    {
        await using var built = await Two("select name from users => " + Built.Db("select", "select name from users")).Build();

        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(built.Warning).Contains("DataSourceUnsaid: The SQL fits the data sources data and shop");
        await Assert.That(built.Warning).EndsWith("in data source data.");
        await Assert.That(built.Touches("/Start.goal")).IsEqualTo("""{"users":{"read":["name"]}}""");
    }

    [Test]
    public async Task TheSameStep_SayingInDataSourceData_HasNoWarning()
    {
        await using var built = await Two("select name from users, in data source data => " + Built.Db("select", "select name from users", "Source=\"data\"")).Build();

        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(built.Warning).DoesNotContain("DataSourceUnsaid");
    }

    // a table added in Setup is now in two data sources, and the goal that reads it isn't built again
    [Test]
    public async Task ASavedStep_WhoseTableIsNowInTwo_Warns()
    {
        await using var built = await Asking("select name from users", "select", "select name from users");
        await Assert.That(built.Warning).IsEqualTo("");
        var pr = await System.IO.File.ReadAllTextAsync(built.At("/.build/start.pr"));

        await built.Goal("/Setup.goal", [.. Built.Users, Built.Source("shop", "ShopTables")]).Goal("/ShopTables.goal", Built.Users).Build();

        await Assert.That(string.Join(" ", built.Asked)).IsEqualTo("/Setup.goal /ShopTables.goal");
        await Assert.That(built.Warning.Split("DataSourceUnsaid").Length).IsEqualTo(2);
        await Assert.That(await System.IO.File.ReadAllTextAsync(built.At("/.build/start.pr"))).IsEqualTo(pr);
    }

    // a column dropped in Setup that a saved step reads: the step is built again, and the build stops when nothing fits
    [Test]
    public async Task ASavedStep_WhoseColumnIsDropped_IsBuiltAgain()
    {
        await using var built = await Asking("select phone from users", "select", "select phone from users");
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");

        await built.Goal("/Setup.goal", [.. Built.Users, "drop phone from users => " + Built.Db("alter", "alter table users drop column phone")]).Build();

        await Assert.That(string.Join(" ", built.Asked)).IsEqualTo("/Setup.goal /Start.goal");
        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Why("/Start.goal")).Contains("no such column: phone");
    }

    // the build stops each time, and its error says what to do
    [Test]
    public async Task CreateDataSource_OutsideSetup_StopsTheBuild()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users).Goal("/Start.goal", Built.Source("shop", "ShopTables")).Build();

        await Assert.That(built.Why("/Start.goal")).Contains("A data source is made in Setup, by a step of its own");
    }

    // under an if it may not run, and a data source is there or it isn't
    [Test]
    public async Task CreateDataSource_UnderAnIfInSetup_StopsTheBuild()
    {
        await using var built = await new Built().Goal("/Setup.goal", [.. Built.Users, "set %x% = 1 => variable.set(Name=%x%, Value=1)",
                "if %x% is 1 => condition.if(Left=%x%, Operator=\"==\", Right=1)", "    " + Built.Source("shop", "ShopTables")])
            .Goal("/ShopTables.goal", Built.Users).Build();

        await Assert.That(built.Why("/Setup.goal")).Contains("by a step of its own");
    }
    [Test]
    public async Task ASetupGoal_ThatIsNotThere_StopsTheBuild()
        => await Assert.That(await Setup(Built.Source("shop", "Nowhere"))).Contains("The setup goal Nowhere of the data source shop isn't there");
    [Test]
    public async Task ASetupGoal_NamedByAVariable_StopsTheBuild()
        => await Assert.That(await Setup(Built.Source("shop", "%goal%"))).Contains("is written out, never a variable");

    [Test]
    public async Task BothMainSetupFiles_StopTheBuild()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users).Goal("/setup/Setup.goal", Built.Users).Build();

        await Assert.That(built.Goals.Error?.Key).IsEqualTo("SetupTwice");
    }

    [Test]
    public async Task TwoNamesWithTheSameWrittenParts_StopTheBuild()
        => await Assert.That(await Setup(Built.Source("users/%user.id%", "ShopTables"), Built.Source("users/%admin.id%", "ShopTables")))
            .Contains("users/%user.id% and users/%admin.id% would have one database");
    [Test]
    public async Task ALiteralNameBesideTheOneWithAVariable_StopsTheBuild()
        => await Assert.That(await Setup(Built.Source("users/%user.id%", "ShopTables"), Built.Source("users/admin", "ShopTables"))).Contains("would have one database for some names");

    // each value of the variable has a database of its own, and a path is one file
    [Test]
    public async Task ANameWithAVariable_AndAPath_StopsTheBuild()
        => await Assert.That(await Setup(Built.Source("users/%user.id%", "ShopTables", "/db/users.sqlite"))).Contains("a path is one file, which they would all be in");

    [Test]
    [Arguments("data")]
    [Arguments("temp")]
    [Arguments("shop//x")]
    public async Task ANameNoDataSourceCanHave_StopsTheBuild(string name)
        => await Assert.That(await Setup(Built.Source(name, "ShopTables"))).IsNotEqualTo("");

    [Test]
    public async Task TwoOnOnePath_StopTheBuild()
        => await Assert.That(await Setup(Built.Source("shop", "ShopTables", "/db/one.sqlite"), Built.Source("stock", "ShopTables", "/db/One.sqlite"))).Contains("a database has one name");

    // a setup goal holds only db steps, all on its own database, reading only the whole paths in its name; the same rules where
    // the name has no variable
    [Test]
    [Arguments("users/%user.id%")]
    [Arguments("shop")]
    public async Task InASetupGoal_AStepThatIsNoDbStep_StopsTheBuild(string name)
        => await Assert.That(await Tables(name, "write out \"made\" => output.write(Data=\"made\")")).Contains($"makes the tables of the data source {name}: each step there does");
    [Test]
    [Arguments("%user.id%", "")]
    [Arguments("%user.name%", "%user.name% isn't there when ShopTables runs. It makes the database of the data source users/%user.id%, and has %user.id% alone")]
    [Arguments("%user%", "%user% isn't there")]
    public async Task InAUsersSetupGoal_APathOtherThanTheNames_StopsTheBuild(string path, string why)
    {
        var said = await Tables("users/%user.id%", Insert(path));

        if (why == "") await Assert.That(said).IsEqualTo("");
        else await Assert.That(said).Contains(why);
    }

    [Test]
    public async Task InASetupGoal_AVariableAnEarlierStepWrote_StopsTheBuild()
    {
        var why = await Tables("shop", "select id from sale, write to %rows% => " + Built.Db("select", "select id from sale") + "; variable.set(Name=%rows%, Value=%!data%)", Insert("%rows%"));

        await Assert.That(why).Contains("%rows% isn't there when ShopTables runs. It makes the database of the data source shop, and has no variable.");
        await Assert.That(why).DoesNotContain("step 1 ");
    }

    // what plang answers itself is there in every goal
    [Test]
    public async Task InASetupGoal_TheTimeNow_IsTaken()
        => await Assert.That(await Tables("shop", Insert("%Now%"))).IsEqualTo("");
    [Test]
    [Arguments("users/%user.id%", "data", "The setup goal of the data source users/%user.id% has a step on data")]
    [Arguments("shop", "data", "The setup goal of the data source shop has a step on data")]
    [Arguments("users/%user.id%", "users/%other.id%", "has a step on users/%other.id%")]
    [Arguments("users/%user.id%", "users/%user.id%", "")]
    public async Task InASetupGoal_AStepThatNamesAnother_StopsTheBuild(string name, string source, string why)
    {
        var said = await Tables(name, $"add a sale, in data source {source} => " + Built.Db("insert", "insert into sale(id) values (@id)", $"Source=\"{source}\""));

        if (why == "") await Assert.That(said).IsEqualTo("");
        else await Assert.That(said).Contains(why);
    }
    [Test]
    [Arguments("users/%user.id%")]
    [Arguments("shop")]
    public async Task InASetupGoal_SetDataSource_StopsTheBuild(string name)
        => await Assert.That(await Tables(name, Built.Set("data"))).Contains("No data source is set in a setup goal");

    [Test]
    public async Task InSetup_SetDataSource_StopsTheBuild()
        => await Assert.That(await Setup(Built.Set("data"))).Contains("No data source is set in a setup goal");

    [Test]
    public async Task InASetup_DeleteDataSource_StopsTheBuild()
    {
        const string delete = "delete data source shop => db.remove(Name=\"shop\")";

        await Assert.That(await Tables("shop", delete)).Contains("No database is deleted while a setup runs");
        await Assert.That(await Setup(Built.Source("shop", "ShopTables"), delete)).Contains("No database is deleted while a setup runs");
    }

    [Test]
    public async Task OneSetupGoalForTwoDataSources_WithAStepThatFitsOne_StopsTheBuild_AndNamesTheOther()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Source("users/%user.id%", "ShopTables"), Built.Source("teams/%team.id%", "ShopTables"))
            .Goal("/ShopTables.goal", Sale, Insert("%user.id%")).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Why("/ShopTables.goal")).Contains("the data source teams/%team.id%, and has %team.id% alone");
        await Assert.That(built.Why("/ShopTables.goal")).DoesNotContain("the data source users/");
    }

    // the path is given in create data source: a build makes no file there, or anywhere else
    [Test]
    public async Task ABuild_OfAnAppWhoseDataSourceHasAPath_MakesNoFile()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Source("shop", "ShopTables", "/db/shop.sqlite")).Goal("/ShopTables.goal", Sale)
            .Goal("/Start.goal", Built.Set("shop"), "select price from sale => " + Built.Db("select", "select price from sale")).Build();

        foreach (var goal in new[] { "/Setup.goal", "/ShopTables.goal", "/Start.goal" }) await Assert.That(built.Why(goal)).IsEqualTo("");
        // the app's own settings are the one database there is
        await Assert.That(built.Files.Where(file => file.EndsWith("sqlite") && !file.Contains("/.data/setting/")).ToArray()).IsEmpty();
        await Assert.That(System.IO.Directory.Exists(built.At("/db"))).IsFalse();
    }

    // The .pr says which tables and columns a step reads, updates, inserts into or deletes from, as the database
    // found them.
    [Test]
    public async Task ThePr_OfSelectStar_SaysItReadsEveryColumn_AndNamesNone()
        => await Assert.That(await Touched("select", "select * from users")).IsEqualTo("""{"users":{"read":["*"]}}""");

    [Test]
    public async Task ThePr_OfSelectNameWherePhone_ReadsNameAndPhone()
        => await Assert.That(await Touched("select", "select name from users where phone = @phone", "Value={phone: \"5\"}"))
            .IsEqualTo("""{"users":{"read":["name","phone"]}}""");

    [Test]
    public async Task ThePr_OfAJoin_NamesBothTables()
        => await Assert.That(await Touched("select", "select u.name, o.product from users u join orders o on o.user = u.id"))
            .IsEqualTo("""{"orders":{"read":["product","user"]},"users":{"read":["id","name"]}}""");

    [Test]
    public async Task ThePr_OfAnUpdate_NamesTheColumnItUpdates()
        => await Assert.That(await Touched("update", "update users set name = @name where id = @id", "Value={name: \"Ann\", id: 1}"))
            .IsEqualTo("""{"users":{"read":["id"],"update":["name"]}}""");

    [Test]
    public async Task ThePr_OfAnInsert_NamesTheColumnsTheStepNames()
        => await Assert.That(await Touched("insert", "insert into users(id, name) values (@id, @name)", "Value={name: \"Ann\"}"))
            .IsEqualTo("""{"users":{"insert":["id","name"]}}""");

    [Test]
    public async Task ThePr_OfADeleteThatTakesRowsAlong_DeletesFromBothTables()
        => await Assert.That(await Touched("delete", "delete from users where id = @id", "Value={id: 1}"))
            .IsEqualTo("""{"orders":{"read":["user"],"delete":["*"]},"users":{"read":["id"],"delete":["*"]}}""");

    [Test]
    public async Task ThePr_OfACount_ReadsNoColumn()
        => await Assert.That(await Touched("select", "select count(*) from users")).IsEqualTo("""{"users":{"read":[]}}""");

    [Test]
    public async Task ThePr_OfASelectThatNamesEveryColumn_SaysWhatAStarSays()
        => await Assert.That(await Touched("select", "select id, name, email, phone, status from users")).IsEqualTo("""{"users":{"read":["*"]}}""");

    [Test]
    public async Task ThePr_OfAnInsertThatNamesNoColumn_SaysEveryOne()
        => await Assert.That(await Touched("insert", "insert into orders values (@id, @product, @user)", "Value={product: \"tea\", user: 1}"))
            .Contains("\"insert\":[\"*\"]");

    // columns the llm's answer claims are not taken: the database's are
    [Test]
    public async Task WhatTheLlmSaysIsTouched_IsNotTaken()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users)
            .Goal("/Start.goal", "read it => db.select(Sql=\"select name from users\", Table={users: {read: [\"phone\"]}}) => " + Built.Db("select", "select name from users")).Build();

        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(built.Touches("/Start.goal")).IsEqualTo("""{"users":{"read":["name"]}}""");
    }

    [Test]
    public async Task AWholeList_WithNoColumnNamed_Warns()
    {
        await using var built = await Asking("insert %users% into users", "insert", "insert into users(id, name, email) values (@id, @name, @email)", "Row=%users%");

        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(built.Warning).Contains("ColumnNotSaid");
    }

    [Test]
    public async Task AColumnTheTableLacks_InAWholeList_StopsTheBuild()
    {
        await using var built = await Asking("insert %users% into users, only name, birthday", "insert",
            "insert into users(id, name, birthday) values (@id, @name, @birthday)", "Row=%users%, Field={name: \"name\", birthday: \"birthday\"}");

        await Assert.That(built.Why("/Start.goal")).Contains("birthday");
        await Assert.That(built.Why("/Start.goal")).Contains("phone");
    }

    private static readonly string Sale = Built.Create("sale", "create table sale(id integer primary key, price number)");

    // a step that adds a sale whose price is `variable`
    private static string Insert(string variable) => $"add a sale, price={variable} => " + Built.Db("insert", "insert into sale(id, price) values (@id, @price)", $"Value={{price: {variable}}}");

    // an app whose data and shop both have users, and a goal of `step`
    private static Built Two(string step) => Built.Shop("shop", Built.Users).Goal("/Start.goal", step);

    // why a Setup of `step` isn't built, beside a goal ShopTables
    private static async Task<string> Setup(params string[] step)
    {
        await using var built = await new Built().Goal("/Setup.goal", step).Goal("/ShopTables.goal", Sale).Build();
        return built.Why("/Setup.goal");
    }

    // why ShopTables, the setup goal of the data source `name`, isn't built with `step` after the one that makes sale
    private static async Task<string> Tables(string name, params string[] step)
    {
        await using var built = await Built.Shop(name, [Sale, .. step]).Build();
        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        return built.Why("/ShopTables.goal");
    }

    // an app with users and orders, and a goal of one step
    private static Task<Built> Asking(string words, string action, string sql, string rest = "")
        => new Built().Goal("/Setup.goal", Built.Users).Goal("/Start.goal", $"{words} => {Built.Db(action, sql, rest)}").Build();

    // what the .pr says a step touches, once it is written
    private static async Task<string?> Touched(string action, string sql, string rest = "")
    {
        await using var built = await Asking(rest.Contains('1') ? "ask it, with 1" : "ask it", action, sql, rest);
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        return built.Touches("/Start.goal");
    }
}
