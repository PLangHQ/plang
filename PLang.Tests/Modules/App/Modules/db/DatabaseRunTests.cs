using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;

namespace PLang.Tests.App.Modules.db;

/// <summary>What a step on a database does when it is slow, wrong, large or many at once.</summary>
public class DatabaseRunTests
{
    private const string Users = "create table users(id integer primary key, name text not null, email text unique, born date)";
    private const string AddUser = "insert into users(id, name) values (@id, @name)";
    private const string Endless = "with recursive n(x) as (select 1 union all select x + 1 from n) select max(x) as most from n";

    private static async Task<object?> Held(Program program, string name)
        => (await (await program.User.Variable.Get(name)).Value())?.Clr<object>();

    // ---- one that runs on

    // an endless query under a step's time limit: it stops on time, and the next step on that database works
    [Test, Timeout(30_000)] public async Task AnEndlessQuery_UnderATimeLimit_Stops_AndTheNextStepWorks(CancellationToken stop)
    {
        await using var program = await Program.With(Create(Users));
        var began = System.Diagnostics.Stopwatch.StartNew();

        var stopped = await program.Run(Says("select the most", One("most", Endless),
            each => Make.Action(each.Writer, "on", "timeout", ("After", TimeSpan.FromMilliseconds(100)))));

        await Assert.That(stopped.Error!.Key).IsEqualTo("Timeout");
        await Assert.That(began.ElapsedMilliseconds).IsLessThan(5000);
        await (await program.Run(One("count", "select count(*) from users"))).IsSuccess();
        await Assert.That(await Held(program, "count")).IsEqualTo(0L);
    }

    [Test, Timeout(30_000)] public async Task AnEndlessQuery_Cancelled_Stops_AndTheNextStepWorks(CancellationToken stop)
    {
        await using var program = await Program.With(Create(Users));
        using var limit = new CancellationTokenSource(100);
        using var run = program.User.Child(program.App.actor.list.User, limit.Token);

        var stopped = await program.Run(run, One("most", Endless));

        await Assert.That(stopped.Error!.Key).IsEqualTo("Cancelled");
        await (await program.Run(One("count", "select count(*) from users"))).IsSuccess();
    }

    // ---- one the database refuses

    // plang's own key for each, and no value of the row in the message
    private static async Task Refused(string key, Func<Program, Make.StepDef> setup, Func<Program, Make.StepDef> step)
    {
        await using var program = await Program.With(setup, Create("create table orders(id integer primary key, user_id integer not null references users(id), note text)"));

        var refused = await program.Run(step);

        await Assert.That(refused.Error!.Key).IsEqualTo(key);
        await Assert.That(refused.Error.Message).DoesNotContain("Secretname");
    }

    [Test] public Task AUniqueValueTwice_IsPlangsOwnError_WithNoRowValue()
        => Refused("ValueExists", Create("create table users(id integer primary key, name text unique)"), program => Make.Step("twice",
            [.. Insert(AddUser, ("name", "Secretname"))(program).Actions, .. Insert(AddUser, ("name", "Secretname"))(program).Actions]));

    [Test] public Task AMissingRequiredValue_IsPlangsOwnError_WithNoRowValue()
        => Refused("ValueMissing", Create(Users), Insert("insert into users(id, email) values (@id, @email)", ("email", "Secretname")));

    [Test] public Task AForeignKeyToNothing_IsPlangsOwnError_WithNoRowValue()
        => Refused("RowMissing", Create(Users), Insert("insert into orders(id, user_id, note) values (@id, @user, @note)", ("user", 7L), ("note", "Secretname")));

    // which of its fields go in is the step's to say
    [Test]
    [Arguments("insert", AddUser)]
    [Arguments("update", "update users set name = @name where id = @id")]
    [Arguments("upsert", "insert into users(id, name) values (@id, @name) on conflict do update set name=excluded.name returning id")]
    public async Task AWholeList_WithNoColumnNamed_Stops(string action, string sql)
    {
        await using var program = await Program.With(Create(Users));
        await program.User.Variable.Set("users", Rows(new { name = "a" }));

        var stopped = await program.Run(Do("db", action, ("Sql", sql), ("Row", "%users%")));

        await Assert.That(stopped.Error!.Key).IsEqualTo("FieldMissing");
        await Assert.That(stopped.Error.Message).Contains("name=");
        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("0");
    }

    // a list of dicts, each with the members one of these has
    internal static List<object?> Rows(params object[] row)
        => row.Select(each => (object?)each.GetType().GetProperties().ToDictionary(field => field.Name, field => field.GetValue(each))).ToList();

    // the third of five has no field the table needs: the step stops, names the field, and no row is saved
    [Test] public async Task ARowWithoutARequiredField_SavesNoRow()
    {
        await using var program = await Program.With(Create(Users));
        await program.User.Variable.Set("people", Rows(new { fullName = "a", mail = "1" }, new { fullName = "b", mail = "2" },
            new { mail = "Secretname" }, new { fullName = "d", mail = "4" }, new { fullName = "e", mail = "5" }));

        var stopped = await program.Run(Each("insert", "ids", "insert into users(id, name, email) values (@id, @name, @email)", "%people%", "name=fullName, email=mail"));

        await Assert.That(stopped.Error!.Key).IsEqualTo("ValueMissing");
        await Assert.That(stopped.Error.Message).Contains("Row 3");
        await Assert.That(stopped.Error.Message).Contains("nothing in: fullName");
        await Assert.That(stopped.Error.Message).DoesNotContain("Secretname");
        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("0");
        // the database goes on as before
        await (await program.Run(Insert(AddUser, ("name", "f")))).IsSuccess();
    }

    // ---- the id

    // an insert answers its row's id: plang's own, else the one the step gives
    [Test] public async Task AnInsert_AnswersItsId()
    {
        await using var program = await Program.With(Create(Users));

        await (await program.Run(InsertTo("first", AddUser, ("name", "a")), InsertTo("second", AddUser, ("name", "b")),
            InsertTo("given", AddUser, ("name", "c"), ("id", 5L)))).IsSuccess();

        var (first, second) = ((long)(await Held(program, "first"))!, (long)(await Held(program, "second"))!);
        await Assert.That(second).IsGreaterThan(first);
        await Assert.That(await Held(program, "given")).IsEqualTo(5L);
        await Assert.That(program.Ask("select id from users order by name")).IsEqualTo($"{first},{second},5");
    }

    // no row, so no id: neither plang's nor the one the step gives
    [Test]
    [Arguments("insert or ignore into users(id, name, email) values (@id, @name, @email)")]
    [Arguments("insert into users(id, name, email) values (@id, @name, @email) on conflict do nothing")]
    [Arguments("insert into users(id, name, email) select @id, @name, @email where @name <> 'b'")]
    public async Task AnInsertThatAddsNoRow_AnswersEmpty(string sql)
    {
        await using var program = await Program.With(Create(Users));

        await (await program.Run(InsertTo("first", sql, ("name", "a"), ("email", "a@example.is")),
            InsertTo("second", sql, ("name", "b"), ("email", "a@example.is")),
            InsertTo("third", sql, ("name", "b"), ("email", "a@example.is"), ("id", 5L)))).IsSuccess();

        await Assert.That(program.Ask("select id from users")).IsEqualTo($"{await Held(program, "first")}");
        await Assert.That(await Held(program, "second")).IsNull();
        await Assert.That(await Held(program, "third")).IsNull();
    }

    // the mark is saved after the row, and doesn't answer for it
    [Test] public async Task AnInsertThatAddsNoRow_InSetup_AnswersEmpty_AndIsMarked()
    {
        await using var program = new Program();
        const string sql = "insert or ignore into users(id, name, email) values (@id, @name, @email)";
        await program.Goal("/Setup.goal", Create(Users), Insert(sql, ("name", "a"), ("email", "a@example.is")),
            InsertTo("id", sql, ("name", "b"), ("email", "a@example.is")),
            Says("save the id", InsertTo(null, AddUser, ("name", "%id%"))));
        await program.Goal("/Start.goal");

        var stopped = await program.Start();

        await Assert.That(stopped.Error!.Key).IsEqualTo("ValueMissing");
        await Assert.That(program.Ask("select count(*) from plang_setup")).IsEqualTo("3");
    }

    // it is told by who runs it, never by what is there: a row whose id isn't said gets none, so it's refused
    [Test]
    [Arguments("insert into users(name) values (@name)")]
    [Arguments("insert into users(name) values ('@id')")]
    public async Task AnInsertThatNamesNoId_IsRefused(string sql)
    {
        await using var program = await Program.With(Create(Users));

        var refused = await program.Run(sql.Contains("(@name)") ? Insert(sql, ("name", "a")) : Insert(sql));

        await Assert.That(refused.Error!.Key).IsEqualTo("SqlIdMissing");
        await Assert.That(refused.Error.Message).Contains("@id");
        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("0");
    }

    // 100,000 ids made from eight threads
    [Test] public async Task IdsFromManyThreads_NeverRepeat()
    {
        var id = new global::app.module.db.code.sqlite.id.@this();

        var made = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => Enumerable.Range(0, 12_500).Select(_ => id.Next()).ToArray())));

        await Assert.That(made.SelectMany(each => each).Distinct().Count()).IsEqualTo(100_000);
        // one thread's are in the order they were made
        foreach (var each in made) await Assert.That(each.Zip(each.Skip(1)).All(pair => pair.First < pair.Second)).IsTrue();
    }

    // two request apps made from one: one counter, so no two rows get one id
    [Test] public async Task TwoRequestAppsAtOnce_NeverGetTheSameId()
    {
        await using var program = await Program.With(Create(Users));
        var maker = program.App.actor.list.User;

        var ids = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
        {
            await using var app = global::PLang.Tests.Root.Sub(maker, program.Folder);
            var goal = await RealGoalLoad.ViaChannel(app, Make.Goal(program.Writer, "Asked", InsertTo("id", AddUser, ("name", "x"))(program)));
            var made = new List<object?>();
            for (var i = 0; i < 200; i++)
            {
                await (await goal.Start(app.actor.list.User.Context)).IsSuccess();
                made.Add((await (await app.actor.list.User.Context.Variable.Get("id")).Value())!.Clr<object>());
            }
            return made;
        })));

        await Assert.That(ids.SelectMany(each => each).Distinct().Count()).IsEqualTo(400);
        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("400");
    }

    // a whole list and an insert … select: each row its own id
    [Test] public async Task EachRowOfAListAndOfAnInsertSelect_GetsItsOwnId()
    {
        await using var program = await Program.With(Create(Users), Create("create table archive(id integer primary key, name text)"));
        await program.User.Variable.Set("people", Rows(new { name = "a" }, new { name = "b" }, new { name = "c" }));

        await (await program.Run(Each("insert", "ids", AddUser, "%people%", "name"),
            Sql("execute", "moved", "insert into archive(id, name) select snowflake(), name from users order by name"))).IsSuccess();

        await Assert.That(program.Ask("select id from users order by name")).IsEqualTo((string)(await program.Has("ids"))!);
        await Assert.That(await program.Has("moved")).IsEqualTo(3L);
        var all = program.Ask("select id from users union all select id from archive order by 1").Split(',').Select(long.Parse).ToList();
        await Assert.That(all.Distinct().Count()).IsEqualTo(6);
        // the archive's are later ones, from the same counter
        await Assert.That(program.Ask("select (select min(id) from archive) > (select max(id) from users)")).IsEqualTo("1");
        await Assert.That(program.Ask("select name from archive order by id")).IsEqualTo("a,b,c");
    }

    // ---- its values

    // 40,000 ids in `where id in %ids%`, more than the database takes of single values
    [Test] public async Task AListLongerThanTheDatabaseTakes_IsFound()
    {
        await using var program = await Program.With(Create(Users));
        await (await program.Run(Insert(AddUser, ("name", "a"), ("id", 1L)), Insert(AddUser, ("name", "b"), ("id", 39_999L)), Insert(AddUser, ("name", "c"), ("id", 50_000L)))).IsSuccess();
        await program.User.Variable.Set("ids", Enumerable.Range(1, 40_000).Select(i => (object?)(long)i).ToList());

        await (await program.Run(Select("some", "select * from users where id in (select value from json_each(@ids)) order by id", ("ids", "%ids%")))).IsSuccess();

        var some = (global::app.type.table.@this)(await program.User.Variable.Get("some")).Peek();
        await Assert.That(string.Join(",", some.Items(program.User).Select(row => ((global::app.type.item.dict.@this)row.Peek()).Stored("name")))).IsEqualTo("a,b");
    }

    // a secret given by itself is saved whole
    [Test] public async Task ASecretByItself_IsSavedWhole()
    {
        await using var program = await Program.With(Create(Users));
        await program.User.Variable.Set("key", new global::app.type.item.sensitive.@this("made-up-for-this-test", program.App.type.list["sensitive"]));

        await (await program.Run(Insert(AddUser, ("name", "%key%")))).IsSuccess();

        await Assert.That(program.Ask("select name from users")).IsEqualTo("made-up-for-this-test");
    }

    // a secret inside a dict: the step stops and names it
    [Test] public async Task ASecretInsideADict_Stops_AndNamesIt()
    {
        await using var program = await Program.With(Create(Users));
        await program.User.Variable.Set("settings", new Dictionary<string, object?>
            { ["key"] = new global::app.type.item.sensitive.@this("made-up-for-this-test", program.App.type.list["sensitive"]) });

        var stopped = await program.Run(Insert(AddUser, ("name", "%settings%")));

        await Assert.That(stopped.Error!.Key).IsEqualTo("SecretInside");
        await Assert.That(stopped.Error.Message).Contains("key");
        await Assert.That(stopped.Error.Message).DoesNotContain("made-up");
        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("0");
    }

    // a value written into the SQL would be SQL
    [Test] public async Task AVariableInTheSql_IsRefused()
    {
        await using var program = await Program.With(Create(Users));
        await program.User.Variable.Set("name", "x') or ('a'='a");

        foreach (var step in new[] { Select("some", "select * from users where name = '%name%'"), Insert("insert into users(id, name) values (@id, '%name%')") })
            await Assert.That((await program.Run(step)).Error!.Key).IsEqualTo("SqlVariable");
    }

    // ---- many at once

    // 200 steps writing to one database at once: all saved, and no thread stands waiting
    [Test] public async Task ManyWritersAtOnce_AreAllSaved_AndNoThreadStandsWaiting()
    {
        await using var program = await Program.With(Create(Users));
        var goal = await RealGoalLoad.ViaChannel(program.App, Make.Goal(program.Writer, "Asked", Insert(AddUser, ("name", "x"))(program)));
        // another program writes: every step waits, and all are started from this one thread, which a step that held it would stop
        SQLitePCL.raw.sqlite3_open_v2(program.Database, out var other, SQLitePCL.raw.SQLITE_OPEN_READWRITE, null);
        SQLitePCL.raw.sqlite3_exec(other, "begin immediate");
        var runs = Enumerable.Range(0, 200).Select(_ => program.User.Child(program.App.actor.list.User, default)).ToList();

        var began = System.Diagnostics.Stopwatch.StartNew();
        var waiting = runs.Select(run => goal.Start(run)).ToList();
        await Assert.That(began.ElapsedMilliseconds).IsLessThan(3000);
        await Assert.That(waiting.Any(run => run.IsCompleted)).IsFalse();

        SQLitePCL.raw.sqlite3_exec(other, "commit");
        SQLitePCL.raw.sqlite3_close_v2(other);
        foreach (var answer in await Task.WhenAll(waiting)) await answer.IsSuccess();
        await Assert.That(program.Ask("select count(*) from users")).IsEqualTo("200");
        foreach (var run in runs) run.Dispose();
    }

    // ---- how safely a save is written

    // a new connection says normal, and after the setting is changed the same one says full at its next save, and back
    [Test] public async Task TheSetting_HoldsFromTheNextSaveOn_OnAnOpenConnection()
    {
        await using var program = await Program.With(Create(Users));
        await (await program.Run(Insert(AddUser, ("name", "a")))).IsSuccess();
        var handle = await Handle(program);
        await Assert.That(Said(handle)).IsEqualTo(1);

        await Set("full");
        await Assert.That(Said(handle)).IsEqualTo(1);
        await (await program.Run(Insert(AddUser, ("name", "b")))).IsSuccess();
        await Assert.That(ReferenceEquals(await Handle(program), handle)).IsTrue();
        await Assert.That(Said(handle)).IsEqualTo(2);

        await Set("normal");
        await (await program.Run(Insert(AddUser, ("name", "c")))).IsSuccess();
        await Assert.That(Said(handle)).IsEqualTo(1);

        async Task Set(string how) => await (await program.Run(each => Make.Step($"set synchronous {how}", Make.Action(each.Writer, "variable", "set",
            Make.Param(each.Writer, "Name", "%!db.setting.synchronous%", "variable"), ("Value", how))))).IsSuccess();
    }

    // the pool's one connection, as SQLite knows it
    private static async Task<object> Handle(Program program)
    {
        using var connection = await Database(program).connection.Take(program.User);
        return Opened.Handle(connection);
    }

    internal static global::app.module.db.code.sqlite.@this Database(Program program)
    {
        var sqlite = program.App.Code.Get<global::app.module.db.code.IDatabase>("sqlite").Provider!;
        return ((System.Collections.Concurrent.ConcurrentDictionary<string, global::app.module.db.code.sqlite.@this>)Opened.Field(sqlite, "_database")!).Values.Single();
    }

    // what SQLite says it does at a save, asked past the list of what a statement may do
    private static int Said(object handle)
    {
        var sqlite = (SQLitePCL.sqlite3)Opened.Field(handle, "_handle")!;
        SQLitePCL.raw.sqlite3_set_authorizer(sqlite, (SQLitePCL.strdelegate_authorizer)null!, null);
        SQLitePCL.raw.sqlite3_prepare_v2(sqlite, "pragma synchronous", out var statement);
        SQLitePCL.raw.sqlite3_step(statement);
        var said = SQLitePCL.raw.sqlite3_column_int(statement, 0);
        SQLitePCL.raw.sqlite3_finalize(statement);
        SQLitePCL.raw.sqlite3_set_authorizer(sqlite, (SQLitePCL.strdelegate_authorizer)Opened.Field(handle, "_authorizer")!, null);
        return said;
    }

    // ---- where it is

    // a select makes no database, and finds no table in the one that isn't there
    [Test] public async Task ASelect_MakesNoDatabase()
    {
        await using var program = await Program.With();

        await (await program.Run(One("one", "select 1 as one"))).IsSuccess();
        await Assert.That((await program.Run(Select("all", "select * from users"))).Error!.Key).IsEqualTo("SqlInvalid");

        await Assert.That(await Held(program, "one")).IsEqualTo(1L);
        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db"))).IsFalse();
    }

    [Test] public async Task TheFile_IsInAFolderThatIsItsOwners()
    {
        await using var program = await Program.With(Create(Users));

        await Assert.That(System.IO.File.Exists(program.At(".data/.db/data/data.sqlite"))).IsTrue();
        if (!OperatingSystem.IsWindows())
            await Assert.That(System.IO.File.GetUnixFileMode(program.At(".data/.db/data"))).IsEqualTo((System.IO.UnixFileMode)0b111_000_000);
    }

    // the folder of the data source leads out of the app: nothing is written there
    [Test] public async Task AFolderThatIsALink_IsRefused()
    {
        await using var program = new Program();
        var outside = program.Folder + "-outside";
        System.IO.Directory.CreateDirectory(outside);
        System.IO.Directory.CreateDirectory(program.At(".data"));
        System.IO.Directory.CreateSymbolicLink(program.At(".data/.db"), outside);
        await program.Goal("/Setup.goal", Create(Users));
        await program.Goal("/Start.goal");
        try
        {
            await Assert.That((await program.Start()).Error!.Key).IsEqualTo("PermissionDenied");
            await Assert.That(System.IO.Directory.GetFileSystemEntries(outside).Length).IsEqualTo(0);
        }
        finally { System.IO.Directory.Delete(outside, true); }
    }
}
