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

    [Test] public void ATableOnlyAnotherDataSourceHas_InAGoalThatSetsOne_StopsTheBuild_AndNamesThatDataSource()
        => Assert.Fail("Not implemented");

    // said as that, never as bad SQL
    [Test]
    public async Task ASetupThatIsNotBuiltYet_IsSaidAsSetup()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users)
            .Goal("/Start.goal", "select name from users => " + Built.Db("select", "select name from users")).Build("Start.goal");

        await Assert.That(built.Why("/Start.goal")).Contains("/Setup.goal, which isn't built");
        await Assert.That(built.Why("/Start.goal")).DoesNotContain("no such table");
    }

    [Test] public void AGoalThatSetsNone_WithATableTwoDataSourcesHave_Warns_AndNamesBoth()
        => Assert.Fail("Not implemented");

    [Test] public void TheSameStep_SayingInDataSourceData_HasNoWarning()
        => Assert.Fail("Not implemented");

    // a table added in Setup is now in two data sources, and the goal that reads it isn't built again
    [Test] public void ASavedStep_WhoseTableIsNowInTwo_Warns()
        => Assert.Fail("Not implemented");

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
    [Test] public void CreateDataSource_OutsideSetup_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void ASetupGoal_ThatIsNotThere_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void ASetupGoal_NamedByAVariable_StopsTheBuild() => Assert.Fail("Not implemented");

    [Test]
    public async Task BothMainSetupFiles_StopTheBuild()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users).Goal("/setup/Setup.goal", Built.Users).Build();

        await Assert.That(built.Goals.Error?.Key).IsEqualTo("SetupTwice");
    }

    [Test] public void TwoNamesWithTheSameWrittenParts_StopTheBuild() => Assert.Fail("Not implemented");
    [Test] public void ALiteralNameBesideTheOneWithAVariable_StopsTheBuild() => Assert.Fail("Not implemented");

    // a setup goal holds only db steps, all on its own database, reading only the whole paths in its name
    [Test] public void InAUsersSetupGoal_AStepThatIsNoDbStep_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void InAUsersSetupGoal_APathOtherThanTheNames_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void InAUsersSetupGoal_AStepThatNamesData_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void InAUsersSetupGoal_SetDataSource_StopsTheBuild() => Assert.Fail("Not implemented");

    // the same rules where the name has no variable
    [Test] public void InASetupGoalWithNoVariable_AStepThatIsNoDbStep_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void InASetupGoalWithNoVariable_AStepThatNamesData_StopsTheBuild() => Assert.Fail("Not implemented");
    [Test] public void InASetupGoalWithNoVariable_SetDataSource_StopsTheBuild() => Assert.Fail("Not implemented");

    [Test] public void OneSetupGoalForTwoDataSources_WithAStepThatFitsOne_StopsTheBuild_AndNamesTheOther()
        => Assert.Fail("Not implemented");

    // the path is given in create data source: a build makes no file there, or anywhere else
    [Test] public void ABuild_OfAnAppWhoseDataSourceHasAPath_MakesNoFile()
        => Assert.Fail("Not implemented");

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
