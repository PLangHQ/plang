using PLang.Tests.Shared;
using raw = SQLitePCL.raw;
using static PLang.Tests.App.Modules.db.Program;

namespace PLang.Tests.App.Modules.db;

/// <summary>What Setup changes after the first start: columns, names, tables dropped and made again. Each of its steps runs
/// once, and no row is lost that the step didn't name.</summary>
public class SetupChangeTests
{
    private const string Users = "create table users(id integer primary key, name text, email text)";
    private const string AddUser = "insert into users(id, name) values (@id, @name)";

    private static Func<Program, Make.StepDef> Alter(string sql) => Do("db", "alter", ("Sql", sql));
    private static Func<Program, Make.StepDef> Drop(string sql) => Do("db", "drop", ("Sql", sql));

    // a Setup that has run, and then has `step` after what it had
    private static async Task<(Program, global::app.data.@this)> Then(Func<Program, Make.StepDef>[] before, params Func<Program, Make.StepDef>[] step)
    {
        var program = await Program.With(before);
        await program.Goal("/Setup.goal", [.. before, .. step]);
        return (program, await program.Start());
    }

    private static string Columns(Program program, string table = "users") => program.Ask($"select group_concat(name) from pragma_table_info('{table}')");

    // the connection the program has next, as SQLite says its foreign keys are
    private static async Task<int> Keyed(Program program)
    {
        using var connection = await DatabaseRunTests.Database(program).connection.Take(program.User);
        raw.sqlite3_db_config((SQLitePCL.sqlite3)Opened.Field(Opened.Handle(connection), "_handle")!, raw.SQLITE_DBCONFIG_ENABLE_FKEY, -1, out int now);
        return now;
    }

    // ---- each action, twice

    [Test] public async Task EveryAction_IsAStepOfSetup_AndRunsOnce()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal",
            Create("create table log(id integer primary key, name text)"),
            Create("create table old(id integer primary key)"),
            Insert("insert into log(id, name) values (@id, 'insert')"),
            Sql("update", null, "update log set name = name || '+'"),
            Sql("upsert", null, "insert into log(id, name) values (@id, 'upsert') on conflict do update set name = 'again' returning id"),
            Sql("execute", null, "insert into log(id, name) select snowflake(), 'execute'"),
            Sql("delete", null, "delete from log where name = 'execute'"),
            Sql("query", "columns", "pragma table_info(log)"),
            Alter("alter table log add column at text"),
            Alter("alter table log rename column name to label"),
            Drop("drop table old"));
        await program.Goal("/Start.goal");

        for (var i = 0; i < 2; i++)
        {
            await (await program.Start()).IsSuccess();
            await Assert.That(program.Error).IsEqualTo("");
            await Assert.That(program.Ask("select label from log order by id")).IsEqualTo("insert+,upsert");
            await Assert.That(Columns(program, "log")).IsEqualTo("id,label,at");
            await Assert.That(program.Ask("select count(*) from sqlite_master where name = 'old'")).IsEqualTo("0");
            // the query changes nothing here, so its mark is the app's
            await Assert.That(program.Ask("select count(*) from plang_setup")).IsEqualTo("10");
        }
    }

    // ---- a column

    // the warning names the column and the table, and the steps after it run
    [Test]
    [Arguments("alter table users add column email text")]
    [Arguments("alter table Users add EMAIL text")]
    [Arguments("alter table \"users\" add column \"email\" text not null default 'none'")]
    public async Task AColumnThatIsThere_IsAWarning(string sql)
    {
        var (program, answer) = await Then([Create(Users), Create("create table \"a \"\"b\"(id integer primary key, email text)")], Alter(sql), Insert(AddUser, ("name", "after")));
        await using var _ = program;

        await answer.IsSuccess();

        await Assert.That(program.Error.ToLowerInvariant()).Contains("the column email is in the table users already");
        await Assert.That(Columns(program)).IsEqualTo("id,name,email");
        await Assert.That(program.Ask("select name from users")).IsEqualTo("after");
        await (await program.Start()).IsSuccess();
        await Assert.That(program.Error).IsEqualTo("");
    }

    // anything else that stops one is an error, as it is
    [Test]
    [Arguments("alter table nobody add column email text")]
    [Arguments("alter table users add column phone text not null")]
    [Arguments("alter table users add column at text default current_timestamp")]
    [Arguments("alter table users rename column name to email")]
    [Arguments("alter table users rename column nothing to phone")]
    [Arguments("alter table users drop column nothing")]
    [Arguments("alter table users drop column id")]
    [Arguments("alter table users rename to log")]
    public async Task WhatElseStopsAnAlter_IsAnError(string sql)
    {
        var (program, answer) = await Then([Create(Users), Create("create table log(id integer primary key)"), Insert(AddUser, ("name", "a"))], Alter(sql));
        await using var _ = program;

        await answer.IsFailure();

        await Assert.That(program.Error).DoesNotContain("already, so nothing");
        await Assert.That(Columns(program)).IsEqualTo("id,name,email");
        await Assert.That(program.Ask("select count(*) from plang_setup")).IsEqualTo("3");
    }

    // ---- the table of what Setup has run

    [Test]
    [Arguments("alter", "alter table plang_setup drop column at")]
    [Arguments("alter", "alter table plang_setup rename column at to day")]
    [Arguments("alter", "alter table plang_setup rename to other")]
    [Arguments("alter", "alter table PLANG_setup add column more")]
    [Arguments("drop", "drop table plang_setup")]
    [Arguments("drop", "drop table if exists main.\"Plang_Setup\"")]
    public async Task TheMarks_AreNoStepsToChange(string action, string sql)
    {
        var (program, answer) = await Then([Create(Users)], Do("db", action, ("Sql", sql)));
        await using var _ = program;

        await Assert.That(answer.Error?.Key).IsEqualTo("SqlRefused");
        await Assert.That(Columns(program, "plang_setup")).IsEqualTo("key,at");
        await Assert.That(program.Ask("select count(*) from plang_setup")).IsEqualTo("1");
    }

    // in a database with no marks yet, a table by that name would be read as them
    [Test] public async Task ATableRenamedToTheMarks_IsUndone()
    {
        await using var program = new Program();
        await program.Goal("/Setup.goal", Says("make it and rename it", Create(Users), each => Make.Action(each.Writer, "db", "alter", ("Sql", "alter table users rename to plang_setup"))));
        await program.Goal("/Start.goal");

        var stopped = await program.Start();

        await Assert.That(stopped.Error!.Key).IsEqualTo("SqlRefused");
        await Assert.That(stopped.Error.Message).Contains("plang_setup");
        await Assert.That(program.Ask("select name from sqlite_master where type = 'table'")).IsEqualTo("users");
    }

    // ---- drop

    private const string Orders = "create table orders(id integer primary key, user_id integer references users(id) on delete cascade)";

    private static Func<Program, Make.StepDef>[] Shop => [Create(Users), Create(Orders), Insert(AddUser, ("id", 1L), ("name", "Ada")),
        Insert("insert into orders(id, user_id) values (@id, 1)", ("id", 11L))];

    // the orders point to a table that is gone: they are still there, and a warning says so
    [Test] public async Task ADrop_TakesNoOtherTablesRows_AndSaysWhoStillPointsToIt()
    {
        var (program, answer) = await Then(Shop, Drop("drop table users"));
        await using var _ = program;

        await answer.IsSuccess();

        await Assert.That(program.Ask("select id, user_id from orders")).IsEqualTo("11 1");
        await Assert.That(program.Error).Contains("users is gone, and orders still points to it");
        await Assert.That(await Keyed(program)).IsEqualTo(1);
    }

    // what pointed to it went with it
    [Test] public async Task ADropOfATableThatPointsToItself_SaysNothing()
    {
        var (program, answer) = await Then([Create("create table folder(id integer primary key, parent integer references folder(id))")], Drop("drop table folder"));
        await using var _ = program;

        await answer.IsSuccess();

        await Assert.That(program.Ask("select count(*) from sqlite_master where name = 'folder'")).IsEqualTo("0");
        await Assert.That(program.Error).DoesNotContain("points to it");
    }

    // a table made again with a foreign key it lacked: the rows are moved, and who points to it still does
    [Test] public async Task ATable_IsMadeAgain_WithAForeignKey()
    {
        const string stores = "create table stores(id integer primary key)";
        var (program, answer) = await Then([.. Shop, Create(stores)],
            Create("create table users_new(id integer primary key, name text, store integer references stores(id))"),
            Sql("execute", null, "insert into users_new(id, name) select id, name from users"),
            Drop("drop table users"), Alter("alter table users_new rename to users"));
        await using var _ = program;

        await answer.IsSuccess();

        await Assert.That(program.Ask("select id, name from users")).IsEqualTo("1 Ada");
        await Assert.That(program.Ask("select count(*) from orders")).IsEqualTo("1");
        await Assert.That(program.Ask("select \"table\" from pragma_foreign_key_list('orders')")).IsEqualTo("users");
        await Assert.That(program.Ask("select count(*) from pragma_foreign_key_check")).IsEqualTo("0");
        // both keys hold
        await Assert.That((await program.Run(Insert("insert into users(id, store) values (@id, 5)"))).Error?.Key).IsEqualTo("RowMissing");
        await (await program.Run(Sql("delete", null, "delete from users"))).IsSuccess();
        await Assert.That(program.Ask("select count(*) from orders")).IsEqualTo("0");
    }

    [Test]
    [Arguments("drop table nobody", false)]
    [Arguments("drop view nobody", false)]
    [Arguments("drop index nobody", false)]
    [Arguments("drop table if exists nobody", true)]
    [Arguments("drop view if exists nobody", true)]
    [Arguments("drop index if exists nobody", true)]
    public async Task WhatIsntThere_IsAnErrorInADrop_UnlessTheStepSaysOtherwise(string sql, bool isFine)
    {
        var (program, answer) = await Then([Create(Users)], Drop(sql));
        await using var _ = program;

        await Assert.That(answer.Success).IsEqualTo(isFine);
        await Assert.That(program.Error.Contains("still point")).IsFalse();
        // however it ended, rows are held to their foreign keys again
        await Assert.That(await Keyed(program)).IsEqualTo(1);
    }

    [Test] public async Task AViewAndAnIndex_AreDropped()
    {
        var (program, answer) = await Then([Create(Users), Create("create view names as select name from users"), Create("create index by_name on users(name)")],
            Drop("drop view names"), Drop("drop index by_name"));
        await using var _ = program;

        await answer.IsSuccess();

        await Assert.That(program.Ask("select name from sqlite_master where name in ('users', 'names', 'by_name')")).IsEqualTo("users");
    }

    // a drop says what is dropped, and is nothing else
    [Test]
    [Arguments("delete from users")]
    [Arguments("alter table users drop column name")]
    [Arguments("create table t(id integer primary key)")]
    public async Task ADrop_DoesNothingElse(string sql)
    {
        var (program, answer) = await Then(Shop, Drop(sql));
        await using var _ = program;

        await Assert.That(answer.Error?.Key).IsEqualTo("SqlRefused");
        await Assert.That(program.Ask("select name from users")).IsEqualTo("Ada");
        await Assert.That(await Keyed(program)).IsEqualTo(1);
    }

    // stopped by its run, or by another program that writes: the connection goes back holding rows to their keys
    [Test, Timeout(30_000)] public async Task ADropThatIsStopped_LeavesForeignKeysOn(CancellationToken stop)
    {
        await using var program = await Program.With(Shop);
        using var limit = new CancellationTokenSource();
        using var run = program.User.Child(program.App.actor.list.User, limit.Token);
        var database = DatabaseRunTests.Database(program);
        int off = 1;

        using (var connection = await database.connection.Take(run))
        {
            var answer = await connection.Unkeyed(() => connection.Write(async () =>
            {
                raw.sqlite3_db_config((SQLitePCL.sqlite3)Opened.Field(Opened.Handle(connection), "_handle")!, raw.SQLITE_DBCONFIG_ENABLE_FKEY, -1, out off);
                await limit.CancelAsync();
                return await connection.Do(new("drop table users", program.App.type.list["text"]), null, new global::app.module.db.code.sqlite.allow.drop(), run);
            }, run), run);
            await Assert.That(answer.Error!.Key).IsEqualTo("Cancelled");
        }

        await Assert.That(off).IsEqualTo(0);
        await Assert.That(await Keyed(program)).IsEqualTo(1);
        await Assert.That(program.Ask("select name from users")).IsEqualTo("Ada");
    }

    // given back in the middle, its foreign keys off: whoever takes it next has them on
    [Test] public async Task AConnectionGivenBackUnkeyed_IsKeyedForTheNext()
    {
        await using var program = await Program.With(Shop);
        var connection = await DatabaseRunTests.Database(program).connection.Take(program.User);
        await connection.Unkeyed(() => { connection.Dispose(); return Task.FromResult(program.User.Ok()); }, program.User);

        await Assert.That(await Keyed(program)).IsEqualTo(1);
    }

    // ---- a warning

    // nobody hears it, so the step says why
    [Test]
    [Arguments("create", "create table users(id integer primary key)")]
    [Arguments("alter", "alter table users add column email text")]
    [Arguments("drop", "drop table users")]
    public async Task AWarningThatCantBeWritten_IsTheStepsError(string action, string sql)
    {
        await using var program = await Program.With(Shop);
        await program.Goal("/Setup.goal", [.. Shop, Do("db", action, ("Sql", sql))]);
        var app = await program.Made();
        var closed = new System.IO.MemoryStream();
        closed.Dispose();
        app.actor.list.User.Channel.Register(new StreamChannel(app.actor.list.User.Channel, global::app.channel.list.@this.Error, closed,
            ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });

        await (await app.Start()).IsFailure();
    }
}
