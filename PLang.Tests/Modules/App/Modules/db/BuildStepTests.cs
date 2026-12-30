using PLang.Tests.Shared;

namespace PLang.Tests.App.Modules.db;

/// <summary>What the build refuses of one step's SQL, and what it warns of, in an app whose Setup made users and orders.</summary>
public class BuildStepTests
{
    // SQL is written from the step's words, so it isn't refused for not being in them
    [Test]
    public async Task SqlTheStepSaysInOtherWords_IsTaken()
    {
        await using var built = await new Built().Goal("/Setup.goal", "create table users, columns: name(text) => " + Built.Db("create", "create table users(id integer primary key, name text)"))
            .Goal("/Start.goal", [.. Built.Step("select * from users where id=%id%", "select", "select * from users where id = @id", "Value={\"id\": %id%}"),
                .. Built.Step("insert into users, name=%name%", "insert", "insert into users(id, name) values (@id, @name)", "Value={\"name\": %name%}")]).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
    }

    // the action's own list holds in the build as it does in a run
    [Test]
    [Arguments("select", "attach database 'x.db' as x")]
    [Arguments("select", "select name from users; delete from users")]
    [Arguments("select", "delete from users")]
    [Arguments("query", "update users set name = 'a'")]
    public async Task SqlItsActionCantHold_StopsTheBuild(string action, string sql)
        => await Assert.That(await Refused("ask it", action, sql)).IsNotEqualTo("");

    [Test]
    public async Task ATableThatIsntThere_IsAnsweredWithTheOnesThatAre()
    {
        var why = await Refused("select everything from user", "select", "select * from user");

        await Assert.That(why).Contains("no such table: user");
        await Assert.That(why).Contains("the tables are orders, users");
    }

    // SQLite reads a name in double quotes that nothing has as a text
    [Test]
    public async Task ANameInDoubleQuotes_ThatNothingHas_StopsTheBuild()
        => await Assert.That(await Refused("select nmae from users", "select", "select \"nmae\" from users")).Contains("nmae");

    [Test]
    public async Task ADelete_WhoseWhereWasDropped_StopsTheBuild()
        => await Assert.That(await Refused("delete from users where id=%id%", "delete", "delete from users", "Value={id: %id%}")).Contains("Value has id, and the SQL has no @id");

    [Test]
    public async Task AField_TheSqlDoesntRead_StopsTheBuild()
        => await Assert.That(await Refused("insert %users% into users, only name, phone", "insert", "insert into users(id, name) values (@id, @name)",
            "Row=%users%, Field={name: \"name\", phone: \"phone\"}")).Contains("Field has phone");

    [Test]
    public async Task ANameTheStepGivesNoValue_StopsTheBuild()
        => await Assert.That(await Refused("select name from users where phone=%phone%", "select", "select name from users where phone = @phone")).Contains("@phone, and no value");

    [Test]
    public async Task AnInsertsId_IsPlangsToGive()
        => await Taken("insert into users, name=%name%", "insert", "insert into users(id, name) values (@id, @name)", "Value={name: %name%}");

    [Test]
    public async Task AnUpdatesId_IsNot()
        => await Assert.That(await Refused("update users, name=%name%", "update", "update users set name = @name where id = @id", "Value={name: %name%}")).Contains("@id, and no value");

    [Test]
    public async Task AWholeDict_MayHoldMoreThanTheSqlUses()
        => await Taken("select name from users by %user%", "select", "select name from users where phone = @phone", "Value=%user%");

    [Test]
    [Arguments("in (@ids)")]
    [Arguments("in ( @ids )")]
    [Arguments("NOT IN (@ids)")]
    public async Task AListReadAsOneValue_StopsTheBuild_AndSaysHowOneIsRead(string list)
        => await Assert.That(await Refused("select name from users where id is in %ids%", "select", $"select name from users where id {list}", "Value={ids: %ids%}"))
            .Contains("json_each(@ids)");

    [Test]
    public async Task AListReadAsOne_IsTaken()
        => await Taken("select name from users where id is in %ids%", "select", "select name from users where id in (select value from json_each(@ids))", "Value={ids: %ids%}");

    [Test]
    [Arguments("insert or replace into users(id, name, email) values (@id, @name, @email) returning id")]
    [Arguments("insert into users(id, name, email) values (@id, @name, @email) on conflict(email) do nothing returning id")]
    [Arguments("insert into users(id, name, email) values (@id, @name, @email) returning id")]
    public async Task AnUpsertThatUpdatesNothing_StopsTheBuild(string sql)
        => await Assert.That(await Refused("insert or update users, name=%name%, email=%email%", "upsert", sql, "Value={name: %name%, email: %email%}"))
            .Contains("on conflict do update set");

    [Test]
    public async Task AnUpsert_ByNothingUnique_StopsTheBuild()
        => await Assert.That(await Refused("insert or update users, name=%name%", "upsert",
            "insert into users(id, name) values (@id, @name) on conflict do update set name = excluded.name returning id", "Value={name: %name%}")).Contains("each run would add a new row");

    [Test]
    public async Task AnUpsert_ByTheRowsId_IsTaken()
        => await Taken("insert or update users, id=%id%, name=%name%", "upsert",
            "insert into users(id, name) values (@id, @name) on conflict do update set name = excluded.name returning id", "Value={id: %id%, name: %name%}");

    [Test]
    public async Task AnUpsert_ByAUniqueColumn_IsTaken()
        => await Taken("insert or update users, name=%name%, email=%email%", "upsert",
            "insert into users(id, name, email) values (@id, @name, @email) on conflict do update set name = excluded.name returning id", "Value={name: %name%, email: %email%}");

    // an index of two columns is unique by both of them
    [Test]
    [Arguments("name, phone", true)]
    [Arguments("name, status", false)]
    public async Task AnUpsert_ByAUniqueIndex_NamesAllItsColumns(string column, bool isTaken)
    {
        var name = column.Split(", ");
        await using var built = await new Built().Goal("/Setup.goal", [.. Built.Users, "a user is unique by name and phone => " + Built.Db("create", "create unique index one on users(name, phone)")])
            .Goal("/Start.goal", Built.Step($"insert or update users, {name[0]}=%a%, {name[1]}=%b%", "upsert",
                $"insert into users(id, {column}) values (@id, @{name[0]}, @{name[1]}) on conflict do update set name = excluded.name returning id",
                $"Value={{{name[0]}: %a%, {name[1]}: %b%}}")).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Why("/Start.goal") == "").IsEqualTo(isTaken);
    }

    // ---- warnings

    [Test]
    public async Task ATextTheStepDoesntSay_Warns()
    {
        var warning = await Taken("select name from users that are in use", "select", "select name from users where status = 'active'");

        await Assert.That(warning).Contains("TextNotSaid");
        await Assert.That(warning).Contains("'active'");
    }

    [Test]
    [Arguments("select the active from users", "select name from users where status = 'active'")]
    [Arguments("select name from users with no status", "select name from users where status = ''")]
    [Arguments("select name and status from users", "select name || ', ' || status from users")]
    [Arguments("select name from users with a phone of today", "select name from users where phone > datetime('now', 'start of day')")]
    public async Task ATextTheStepSays_OrThatIsNoWord_DoesNot(string words, string sql)
        => await Assert.That(await Taken(words, "select", sql)).DoesNotContain("TextNotSaid");

    [Test]
    public async Task AColumnTheStepSays_AndTheSqlDoesnt_Warns()
    {
        var warning = await Taken("select name and phone from users", "select", "select name from users");

        await Assert.That(warning).Contains("ColumnNotUsed");
        await Assert.That(warning).Contains("phone");
    }

    [Test]
    [Arguments("select name and phone from users", "select * from users")]
    [Arguments("select the names from users", "select name from users")]
    public async Task AColumnTheStepDoesntSay_OrThatIsRead_DoesNot(string words, string sql)
        => await Assert.That(await Taken(words, "select", sql)).DoesNotContain("ColumnNotUsed");

    [Test]
    public async Task AVariableNamedAsAColumn_IsNoColumn()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users).Goal("/Start.goal",
            $"select name from users, write to %phone% => {Built.Db("select", "select name from users")}; variable.set(Name=%phone%, Value=%!data%)").Build();

        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(built.Warning).DoesNotContain("ColumnNotUsed");
    }

    [Test]
    public async Task AListWithItsColumnsNamed_HasNoWarning()
        => await Assert.That(await Taken("insert %users% into users, only name, email", "insert", "insert into users(id, name, email) values (@id, @name, @email)",
            "Row=%users%, Field={name: \"name\", email: \"email\"}")).IsEqualTo("");

    // ---- what a step touches is the database's to say

    [Test]
    public async Task AView_AndTheTableItReads_AreBothNamed()
    {
        await using var built = await new Built().Goal("/Setup.goal", [.. Built.Users, "a view of names => " + Built.Db("create", "create view names as select name from users")])
            .Goal("/Start.goal", "select from names => " + Built.Db("select", "select * from names")).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(built.Touches("/Start.goal")).IsEqualTo("""{"names":{"read":["*"]},"users":{"read":["name"]}}""");
    }

    [Test]
    public async Task ASetupStep_SaysNothingOfWhatItTouches()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Touches("/Setup.goal")).IsNull();
    }

    // why the step isn't built
    private static async Task<string> Refused(string words, string action, string sql, string rest = "")
    {
        await using var built = await Asking(words, action, sql, rest);
        await Assert.That(built.Why("/Start.goal")).IsNotEqualTo("");
        return built.Why("/Start.goal");
    }

    // the step is built, with these warnings
    private static async Task<string> Taken(string words, string action, string sql, string rest = "")
    {
        await using var built = await Asking(words, action, sql, rest);
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        return built.Warning;
    }

    private static Task<Built> Asking(string words, string action, string sql, string rest)
        => new Built().Goal("/Setup.goal", Built.Users).Goal("/Start.goal", Built.Step(words, action, sql, rest)).Build();
}
