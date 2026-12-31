using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;

namespace PLang.Tests.App.Modules.db;

/// <summary>Update, delete, upsert, execute and query: what each may do, and what it answers.</summary>
public class RowWriteTests
{
    private const string Users = "create table users(id integer primary key, email text unique, name text)";
    private const string AddUser = "insert into users(id, email, name) values (@id, @email, @name)";
    private const string Upsert = AddUser + " on conflict do update set email=excluded.email, name=excluded.name returning id";

    // three users, 1 to 3, and an order of each of the first two that points to its user
    private static async Task<Program> Shop(string pointing = "")
    {
        var program = await Program.With(Create(Users), Create($"create table orders(id integer primary key, user_id integer references users(id) {pointing})"),
            Create("create table archive(id integer primary key, name text)"));
        foreach (var (id, name) in new[] { (1L, "Ada"), (2L, "Bo"), (3L, "Cy") })
            await (await program.Run(Insert(AddUser, ("id", id), ("email", $"{name}@example.is"), ("name", name)))).IsSuccess();
        foreach (var id in new[] { 1L, 2L })
            await (await program.Run(Insert("insert into orders(id, user_id) values (@id, @user)", ("id", id + 10), ("user", id)))).IsSuccess();
        return program;
    }

    private static async Task<string> Stopped(Program program, Func<Program, Make.StepDef> step, string key)
    {
        var stopped = await program.Run(step);
        await Assert.That(stopped.Error?.Key).IsEqualTo(key);
        return stopped.Error!.Message;
    }

    private static Func<Program, Make.StepDef> Fine(string sql, params (string Name, object? Value)[] value)
        => program => Make.Step("it is fine if no row changes", Make.Action(program.Writer, "db", "update", ("Sql", sql), ("Optional", true),
            ("Value", value.ToDictionary(each => each.Name, each => each.Value))));

    // ---- how many

    [Test] public async Task AnUpdate_AnswersHowManyRows()
    {
        await using var program = await Shop();

        await (await program.Run(Sql("update", "changed", "update users set name = upper(name) where id >= @id", ("id", 2L)))).IsSuccess();

        await Assert.That(await program.Has("changed")).IsEqualTo(2L);
        await Assert.That((await program.User.Variable.Get("changed")).Peek()).IsTypeOf<global::app.type.item.number.@this>();
        await Assert.That(program.Ask("select name from users order by id")).IsEqualTo("Ada,BO,CY");
    }

    [Test] public async Task AnUpdateThatChangesNone_Stops_UnlessTheStepSaysThatIsFine()
    {
        await using var program = await Shop();
        const string sql = "update users set name = @name where id = @id";

        await Stopped(program, Sql("update", null, sql, ("name", "x"), ("id", 9L)), "NoRowsAffected");

        var fine = await program.Run(Fine(sql, ("name", "x"), ("id", 9L)));
        await fine.IsSuccess();
        await Assert.That(program.Ask("select name from users order by id")).IsEqualTo("Ada,Bo,Cy");
    }

    // `id in (@ids)` compares with the list's characters, so it changes none and says why
    [Test] public async Task AnUpdateWhoseListIsntRead_SaysHowItIs()
    {
        await using var program = await Shop();
        await program.User.Variable.Set("ids", new List<object?> { 1L, 2L });

        var said = await Stopped(program, Sql("update", null, "update users set name = 'x' where id in (@ids)", ("ids", "%ids%")), "NoRowsAffected");

        await Assert.That(said).Contains("json_each(@ids)");
    }

    // ---- delete, and what a foreign key does with it

    [Test] public async Task ADelete_AnswersHowMany_AndNoneIsFine()
    {
        await using var program = await Shop("on delete cascade");
        await program.User.Variable.Set("ids", new List<object?> { 2L, 3L, 9L });
        const string sql = "delete from users where id in (select value from json_each(@ids))";

        await (await program.Run(Sql("delete", "first", sql, ("ids", "%ids%")), Sql("delete", "second", sql, ("ids", "%ids%")))).IsSuccess();

        await Assert.That((await program.Has("first"), await program.Has("second"))).IsEqualTo((2L, 0L));
        await Assert.That(program.Ask("select name from users")).IsEqualTo("Ada");
    }

    // the orders go along, or lose their user; only the users are counted
    [Test]
    [Arguments("on delete cascade", "11 1")]
    [Arguments("on delete set null", "11 1,12 none")]
    [Arguments("on delete set default", "11 1,12 none")]
    public async Task WhatAForeignKeyDoesWithADelete_IsAllowed_AndNotCounted(string pointing, string orders)
    {
        await using var program = await Shop(pointing);

        await (await program.Run(Sql("delete", "taken", "delete from users where id = @id", ("id", 2L)))).IsSuccess();

        await Assert.That(await program.Has("taken")).IsEqualTo(1L);
        await Assert.That(program.Ask("select id, coalesce(user_id, 'none') from orders order by id")).IsEqualTo(orders);
    }

    [Test] public async Task ADeleteThatLeavesARowPointingAtNothing_Stops()
    {
        await using var program = await Shop();

        await Stopped(program, Sql("delete", null, "delete from users where id = 1"), "RowMissing");
    }

    // an action does what its name says: the first thing the SQL writes tells what it is, also after a with
    [Test]
    [Arguments("delete", "update users set name = 'x'", "update users")]
    [Arguments("delete", "with one as (select 1 as id) update users set name = 'x' where id in (select id from one)", "update users")]
    [Arguments("delete", "insert into users(id) values (9)", "insert into users")]
    [Arguments("update", "delete from users", "delete from users")]
    [Arguments("update", "with one as (select 1 as id) delete from users where id in (select id from one)", "delete from users")]
    [Arguments("update", "insert into users(id) values (9)", "insert into users")]
    [Arguments("upsert", "update users set name = 'x' returning id", "update users")]
    [Arguments("upsert", "delete from users returning id", "delete from users")]
    // replace takes the row that is there out first
    [Arguments("insert", "update users set name = 'x'", "update users")]
    [Arguments("query", "delete from users", "delete from users")]
    [Arguments("query", "explain delete from users", "delete from users")]
    [Arguments("execute", "drop table users", "drop a table")]
    [Arguments("execute", "alter table users add column a", "alter the table users")]
    [Arguments("execute", "begin", "transaction")]
    [Arguments("query", "pragma table_list", "table_list")]
    [Arguments("query", "pragma temp.table_info(users)", "table_info")]
    [Arguments("query", "select * from pragma_table_info('users', 'temp')", "table_info")]
    public async Task AnActionsSql_IsWhatTheActionIs(string action, string sql, string act)
    {
        await using var program = await Shop("on delete cascade");

        var said = await Stopped(program, Do("db", action, ("Sql", sql)), "SqlRefused");

        await Assert.That(said).Contains(act);
        await Assert.That(program.Ask("select name from users order by id")).IsEqualTo("Ada,Bo,Cy");
    }

    [Test]
    [Arguments("execute", "begin transaction")]
    [Arguments("execute", "begin immediate")]
    [Arguments("execute", "commit")]
    [Arguments("execute", "end transaction")]
    [Arguments("execute", "rollback")]
    [Arguments("execute", "savepoint a")]
    [Arguments("execute", "release a")]
    [Arguments("query", "begin transaction")]
    [Arguments("update", "begin transaction")]
    public async Task ATransaction_IsRefused_AndSaidAsNotThereYet(string action, string sql)
    {
        await using var program = await Shop("on delete cascade");

        var said = await Stopped(program, Do("db", action, ("Sql", sql)), "SqlRefused");

        await Assert.That(said).Contains("no transactions yet").And.Contains("saved by itself").And.Contains("out of the step");
    }

    // SQL that only reads, or only explains, isn't a change
    [Test]
    [Arguments("update", "select 1 as id")]
    [Arguments("delete", "select 1 as id")]
    [Arguments("insert", "select @id as id")]
    [Arguments("upsert", "select @id as id")]
    [Arguments("execute", "select 1 as id")]
    [Arguments("execute", "explain delete from users")]
    [Arguments("delete", "explain delete from users")]
    public async Task SqlThatChangesNothing_IsRefused(string action, string sql)
    {
        await using var program = await Shop();

        await Assert.That(await Stopped(program, Do("db", action, ("Sql", sql)), "SqlRefused")).Contains("changes nothing");
    }

    // ---- upsert

    // by its email, which is there already; by its id; and by nothing that is there
    [Test] public async Task AnUpsert_AnswersTheIdTheRowHas()
    {
        await using var program = await Shop();

        await (await program.Run(
            Sql("upsert", "old", Upsert, ("email", "Bo@example.is"), ("name", "Bob")),
            Sql("upsert", "key", Upsert, ("id", 3L), ("email", "new@example.is"), ("name", "Cyd")),
            Sql("upsert", "new", Upsert, ("email", "di@example.is"), ("name", "Di")))).IsSuccess();

        await Assert.That((await program.Has("old"), await program.Has("key"))).IsEqualTo((2L, 3L));
        await Assert.That($"{await program.Has("new")}").IsEqualTo(program.Ask("select id from users where name = 'Di'"));
        await Assert.That(program.Ask("select id, email, name from users where id < 9 order by id"))
            .IsEqualTo("1 Ada@example.is Ada,2 Bo@example.is Bob,3 new@example.is Cyd");
        await Assert.That(program.Ask("select count(*) from orders")).IsEqualTo("2");
    }

    // its email is one user's and its id another's
    [Test] public async Task AnUpsertWithTwoRowsInTheWay_Stops()
    {
        await using var program = await Shop();

        await Stopped(program, Sql("upsert", null, Upsert, ("id", 1L), ("email", "Bo@example.is"), ("name", "x")), "ValueExists");

        await Assert.That(program.Ask("select name from users order by id")).IsEqualTo("Ada,Bo,Cy");
    }

    // the next id plang gives; none that is asked for later comes before it
    private static long Next(Program program)
    {
        var sqlite = program.App.Code.Get<global::app.module.db.code.IDatabase>("sqlite").Item1!;
        var id = Opened.Field(sqlite, "_id")!;
        var ahead = ((global::app.module.db.code.sqlite.id.@this)id).Next() + (1L << 40);
        id.GetType().GetField("_last", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(id, ahead);
        return ahead + 1;
    }

    // another program gave its row the id that plang gives next here: it stops as an insert does, and the row is as it was
    [Test]
    [Arguments("id integer primary key")]
    [Arguments("id int primary key")]
    // a row that its trigger adds beside it, in the same table, is none of its own
    [Arguments("id integer primary key", "create trigger t before update on item begin insert into item(id) values (new.id + 5) on conflict do nothing; end")]
    public async Task AnUpsertWhoseNewIdAnotherRowHas_Stops_AndChangesNothing(string column, string? trigger = null)
    {
        const string Item = "insert into item(id, name) values (@id, @name) on conflict do update set name=excluded.name returning id";
        await using var program = await Program.With(Create($"create table item({column}, name text unique)"));
        // no step makes a trigger, and a file made elsewhere may have one
        SQLitePCL.raw.sqlite3_open(program.Database, out var file);
        await Assert.That(SQLitePCL.raw.sqlite3_exec(file, trigger ?? "")).IsEqualTo(SQLitePCL.raw.SQLITE_OK);
        SQLitePCL.raw.sqlite3_close_v2(file);
        var next = Next(program);
        await (await program.Run(Sql("insert", null, "insert into item(id, name) values (@id, @name)", ("id", next), ("name", "Theirs")))).IsSuccess();

        await Stopped(program, Sql("upsert", null, Item, ("name", "Mine")), "ValueExists");

        await Assert.That(program.Ask("select id, name from item")).IsEqualTo($"{next} Theirs");

        // the next one is nobody's, and is added; then its name is there, and so is its id when the step gives that
        await (await program.Run(
            Sql("upsert", "new", Item, ("name", "Mine")),
            Sql("upsert", "again", Item, ("name", "Mine")),
            Sql("upsert", "given", Item, ("id", next + 1), ("name", "Mine")))).IsSuccess();
        await Assert.That((await program.Has("new"), await program.Has("again"), await program.Has("given"))).IsEqualTo((next + 1, next + 1, next + 1));
    }

    // the third of a list: the two before it aren't saved either, and the error says which it was
    [Test] public async Task AListWithOneWhoseNewIdAnotherRowHas_SavesNone()
    {
        await using var program = await Program.With(Create("create table item(id integer primary key, name text unique)"));
        var next = Next(program);
        await (await program.Run(Sql("insert", null, "insert into item(id, name) values (@id, @name)", ("id", next + 2), ("name", "Theirs")))).IsSuccess();
        await program.User.Variable.Set("rows", DatabaseRunTests.Rows(new { name = "a" }, new { name = "b" }, new { name = "c" }));

        var said = await Stopped(program, Each("upsert", null,
            "insert into item(id, name) values (@id, @name) on conflict do update set name=excluded.name returning id", "%rows%", "name"), "ValueExists");

        await Assert.That(said).Contains("3");
        await Assert.That(program.Ask("select name from item")).IsEqualTo("Theirs");
    }

    // a table whose rows have no number of their own, as a file made elsewhere may have
    [Test] public async Task AnUpsertInATableWithNoRowNumbers_AddsAndChanges()
    {
        const string Item = "insert into item(id, name) values (@id, @name) on conflict do update set name=excluded.name returning id";
        await using var program = await Program.With(Create("create table item(id integer primary key, name text unique) without rowid"));

        await (await program.Run(Sql("upsert", "new", Item, ("name", "Mine")), Sql("upsert", "again", Item, ("name", "Mine")))).IsSuccess();

        await Assert.That(await program.Has("new")).IsEqualTo(await program.Has("again"));
        await Assert.That(program.Ask("select count(*) from item")).IsEqualTo("1");
    }

    [Test]
    [Arguments("insert into users(id, name) values (@id, @name) on conflict do update set name=excluded.name")]
    [Arguments("insert into users(id, name) values (@id, @name) on conflict do update set name=excluded.name returning name")]
    [Arguments("insert into users(id, name) values (@id, @name) on conflict do update set name=excluded.name returning id, name")]
    [Arguments("insert into users(name) values (@name) on conflict do update set name=excluded.name returning id")]
    public async Task AnUpsertThatAnswersNoId_IsRefused_AndSaysHowItIsWritten(string sql)
    {
        await using var program = await Shop();

        var said = await Stopped(program, Sql("upsert", null, sql, ("name", "x")), "SqlIdMissing");

        await Assert.That(said).Contains("on conflict do update set");
        await Assert.That(said).Contains("returning id");
        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("3");
    }

    // ---- execute

    [Test]
    [Arguments("insert into archive(id, name) select snowflake(), name from users", 3L)]
    [Arguments("insert or replace into users(id, name) values (1, 'x')", 1L)]
    [Arguments("update users set name = 'x' where id = 9", 0L)]
    [Arguments("delete from users", 3L)]
    public async Task AnExecute_AnswersHowManyRows(string sql, long changed)
    {
        await using var program = await Shop("on delete cascade");

        await (await program.Run(Sql("execute", "changed", sql))).IsSuccess();

        await Assert.That(await program.Has("changed")).IsEqualTo(changed);
    }

    // a file somebody gave may have a view or a trigger that calls it: it is only the program's own SQL that may
    [Test] public async Task Snowflake_InAViewOrATrigger_IsRefused()
    {
        await using var program = await Program.With(Create(Users), Create("create view next as select snowflake() as id"));
        SetupRunTests.Past(program, "create trigger t after insert on users begin update users set name = snowflake() where id = new.id; end");

        await (await program.Run(One("id", "select snowflake()"))).IsSuccess();
        await (await program.Run(One("id", "select id from next"))).IsFailure();
        await (await program.Run(Sql("execute", null, "insert into users(id) values (1)"))).IsFailure();
        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("0");
    }

    // ---- lists

    // each list by itself: the first is read, the second compared with as one value
    [Test]
    [Arguments("select", "select * from users where id in (select value from json_each(@a)) and name in (@b)")]
    [Arguments("query", "select * from users where id in (select value from json_each(@a)) and name in (@b)")]
    [Arguments("delete", "delete from users where id in (select value from json_each(@a)) or name in (@b)")]
    public async Task OfTwoLists_TheOneThatIsntRead_StopsTheStep(string action, string sql)
    {
        await using var program = await Shop("on delete cascade");
        await program.User.Variable.Set("a", new List<object?> { 1L });
        await program.User.Variable.Set("b", new List<object?> { "Ada" });

        var said = await Stopped(program, Sql(action, null, sql, ("a", "%a%"), ("b", "%b%")), "SqlListUnread");
        await Assert.That(said).Contains("@a and @b");
        await (await program.Run(Sql(action, null, sql.Replace("(@b)", "(select value from json_each(@b))"), ("a", "%a%"), ("b", "%b%")))).IsSuccess();
    }

    // where a row gets values, a list can be one of them
    [Test] public async Task AList_CanBeAColumnsValue()
    {
        await using var program = await Shop();
        await program.User.Variable.Set("a", new List<object?> { 1L, 2L });

        await (await program.Run(Sql("update", null, "update users set name = @a where id = 1", ("a", "%a%")),
            Sql("execute", null, "update users set name = @a where id = 2", ("a", "%a%")),
            Sql("upsert", null, Upsert, ("id", 3L), ("email", "x"), ("name", "%a%")))).IsSuccess();

        await Assert.That(program.Ask("select name from users")).IsEqualTo("[1,2],[1,2],[1,2]");
    }

    // ---- query

    [Test]
    [Arguments("pragma table_info(users)", 3)]
    [Arguments("pragma main.table_info(users)", 3)]
    [Arguments("select * from pragma_index_list('users')", 1)]
    [Arguments("explain query plan select * from users where id = 1", 1)]
    [Arguments("select * from users", 3)]
    public async Task AQuery_AnswersATable(string sql, int rows)
    {
        await using var program = await Shop();

        await (await program.Run(Sql("query", "answer", sql))).IsSuccess();

        var table = (global::app.type.table.@this)(await program.User.Variable.Get("answer")).Peek();
        await Assert.That(table.Items(program.User).Count()).IsEqualTo(rows);
    }

    [Test] public async Task AQuery_MakesNoDatabase()
    {
        await using var program = await Program.With();

        await (await program.Run(Sql("query", "answer", "pragma table_info(users)"))).IsSuccess();

        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db"))).IsFalse();
    }

    [Test]
    [Arguments("update", "update users set name = '%name%'")]
    [Arguments("delete", "delete from users where name = '%name%'")]
    [Arguments("upsert", "insert into users(id) values ('%name%') returning id")]
    [Arguments("execute", "delete from users where name = '%name%'")]
    [Arguments("query", "select '%name%'")]
    public async Task AVariableInTheSql_IsRefused(string action, string sql)
    {
        await using var program = await Shop();
        await program.User.Variable.Set("name", "x");

        await Stopped(program, Do("db", action, ("Sql", sql)), "SqlVariable");
    }
}
