using allow = global::app.module.db.code.sqlite.allow;
using connection = global::app.module.db.code.sqlite.connection.@this;
using database = global::app.module.db.code.sqlite.@this;
using raw = SQLitePCL.raw;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// An action holds what it says: the database is asked what a statement is about to do, before it runs, and everything
/// an action's list doesn't name is refused. Never a look at the SQL's text. Each refusal is paired with the fact that
/// nothing was made or changed: no file, no table, no row.
/// </summary>
public class SqlAllowListTests
{
    private static global::app.@this NewApp()
        => global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-db-" + System.Guid.NewGuid().ToString("N")[..8]));

    // refused by the list, and the refusal names what the SQL would have done
    private static async Task Refused(global::app.data.@this result, string act)
    {
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("SqlRefused");
        await Assert.That(result.Error!.Message).Contains(act);
    }

    // the connection as SQLite knows it
    private static SQLitePCL.sqlite3 Handle(connection connection)
        => (SQLitePCL.sqlite3)Field(Field(connection, "_handle"), "_handle");

    private static object Field(object holder, string name)
        => holder.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(holder)!;

    // a statement with no values
    private static Task<global::app.data.@this> Run(global::app.@this app, connection connection, string sql, allow.@this allow)
        => connection.Run(sql, null, allow, app.actor.list.User.Context);

    // a list for a test's own clearing up: whatever it says is done
    private sealed record everything : allow.@this
    {
        public override string Name => "everything";
        protected override bool Names(allow.act.@this act, allow.act.@this? first) => true;
    }

    // ONE connection from the pool throughout: a create, then a select with a drop in it, then an attach. The list is
    // the statement's, set before every prepare, so neither of the last two gets the create's: both refused, the table
    // is still there, the attached file is not made.
    [Test] public async Task OneConnection_AfterACreate_ADropUnderSelectAndAnAttach_AreRefused()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        var file = System.IO.Path.Combine(app.filesystem.root.Absolute, "other.sqlite");
        SQLitePCL.sqlite3 first;

        using (var connection = await database.connection.Take(app.actor.list.User.Context))
        {
            first = Handle(connection);
            await (await Run(app, connection, "create table users(id integer primary key, name text)", new allow.create())).IsSuccess();
        }
        using (var connection = await database.connection.Take(app.actor.list.User.Context))
        {
            await Assert.That(ReferenceEquals(Handle(connection), first)).IsTrue();
            await Refused(await Run(app, connection, "drop table users", new allow.select()), "drop a table");
        }
        using (var connection = await database.connection.Take(app.actor.list.User.Context))
        {
            await Assert.That(ReferenceEquals(Handle(connection), first)).IsTrue();
            await Refused(await Run(app, connection, $"attach database '{file}' as other", new allow.select()), "open another database");
            await (await Run(app, connection, "select id, name from users", new allow.select())).IsSuccess();
        }
        await Assert.That(System.IO.File.Exists(file)).IsFalse();
    }

    // the same SQL text prepared under create and then asked for under query is refused: a statement prepared under one
    // action's list is never used under another's
    [Test] public async Task SqlPreparedUnderCreate_AskedForUnderQuery_IsRefused()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await database.connection.Take(app.actor.list.User.Context);
        const string sql = "create table if not exists users(name text)";

        await (await Run(app, connection, sql, new allow.create())).IsSuccess();
        await (await Run(app, connection, "drop table users", new everything())).IsSuccess();

        await Refused(await Run(app, connection, sql, new allow.query()), "make a table");
        // refused before it made anything
        await (await Run(app, connection, "select * from users", new allow.query())).IsFailure();
    }

    // a connection that goes back to the pool refuses everything until an action sets its own list
    [Test] public async Task AConnectionInThePool_RefusesEveryStatement()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        var connection = await database.connection.Take(app.actor.list.User.Context);
        await (await Run(app, connection, "create table users(name text)", new allow.create())).IsSuccess();
        var handle = Handle(connection);
        connection.Dispose();

        // straight at SQLite, past everything plang does before a statement
        foreach (var sql in new[] { "select 1", "select * from users", "insert into users values ('x')", "drop table users",
            "create table t(a)", "pragma table_info(users)", "begin", "attach database ':memory:' as other" })
        {
            await Assert.That(raw.sqlite3_prepare_v2(handle, sql, out var statement) & 0xff).IsEqualTo(raw.SQLITE_AUTH).Because(sql);
            if (statement != null) raw.sqlite3_finalize(statement);
        }

        // the next action's own list opens it again
        using var next = await database.connection.Take(app.actor.list.User.Context);
        await Assert.That(ReferenceEquals(Handle(next), handle)).IsTrue();
        await (await Run(app, next, "select * from users", new allow.select())).IsSuccess();
    }

    // SQLite asks about some things only while the statement runs, so its list holds then too: a copy of the database
    // into a file, and a pragma read as a table
    [Test] public async Task WhatIsAskedOnlyWhileAStatementRuns_IsRefused()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await database.connection.Take(app.actor.list.User.Context);
        var file = System.IO.Path.Combine(app.filesystem.root.Absolute, "copy.sqlite");

        await (await Run(app, connection, $"vacuum into '{file}'", new allow.query())).IsFailure();
        await Refused(await Run(app, connection, "select * from pragma_database_list", new allow.query()), "database_list");

        await Assert.That(System.IO.File.Exists(file)).IsFalse();
    }

    // what the connection itself shuts out holds whatever a list says: no attached database, no write in SQLite's own
    // tables, foreign keys on, and no SQL longer than its limit
    [Test] public async Task WhatTheConnectionShutsOut_IsShutUnderAnyList()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await database.connection.Take(app.actor.list.User.Context);
        var file = System.IO.Path.Combine(app.filesystem.root.Absolute, "other.sqlite");
        var all = new everything();

        await (await Run(app, connection, "create table users(id integer primary key, name text unique not null)", all)).IsSuccess();
        await (await Run(app, connection, "create table orders(user integer references users(id))", all)).IsSuccess();
        await (await Run(app, connection, "insert into users values (1, 'Ada')", all)).IsSuccess();

        await (await Run(app, connection, $"attach database '{file}' as other", all)).IsFailure();
        await Assert.That(System.IO.File.Exists(file)).IsFalse();
        await Run(app, connection, "pragma writable_schema=1", all);
        await (await Run(app, connection, "delete from sqlite_master", all)).IsFailure();
        await (await Run(app, connection, "select load_extension('x')", all)).IsFailure();
        await Assert.That((await Run(app, connection, "insert into orders values (2)", all)).Error!.Key).IsEqualTo("RowMissing");
        await Assert.That((await Run(app, connection, $"select '{new string('x', 1_000_001)}'", all)).Error!.Key).IsEqualTo("SqlTooLong");

        // a database's error is plang's own, and never holds the row's values
        var taken = await Run(app, connection, "insert into users values (2, 'Ada')", all);
        await Assert.That(taken.Error!.Key).IsEqualTo("ValueExists");
        await Assert.That(taken.Error!.Message).DoesNotContain("Ada");
        await Assert.That((await Run(app, connection, "insert into users(id) values (3)", all)).Error!.Key).IsEqualTo("ValueMissing");
    }

    // what the connection says it set is what SQLite has: no extensions, no write in its own tables, no trust in what a
    // file brings, foreign keys on, no attached database, and the limits. A statement can't show them all: an extension
    // that isn't there fails whatever the setting is.
    [Test] public async Task TheConnectionsSettings_AreTheOnesSqliteHas()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await database.connection.Take(app.actor.list.User.Context);
        var handle = Handle(connection);

        // all in one, so a failure shows each that is off
        await Assert.That($"extensions {Setting(raw.SQLITE_DBCONFIG_ENABLE_LOAD_EXTENSION)}, defensive {Setting(raw.SQLITE_DBCONFIG_DEFENSIVE)}, "
            + $"trusted {Setting(raw.SQLITE_DBCONFIG_TRUSTED_SCHEMA)}, foreign keys {Setting(raw.SQLITE_DBCONFIG_ENABLE_FKEY)}, "
            + $"attached {Limit(raw.SQLITE_LIMIT_ATTACHED)}, value {Limit(raw.SQLITE_LIMIT_LENGTH)}, sql {Limit(raw.SQLITE_LIMIT_SQL_LENGTH)}")
            .IsEqualTo("extensions 0, defensive 1, trusted 0, foreign keys 1, attached 0, value 100000000, sql 1000000");

        // -1 asks what it is and changes nothing
        int Setting(int code) => raw.sqlite3_db_config(handle, code, -1, out int now) == raw.SQLITE_OK ? now : -1;
        int Limit(int code) => raw.sqlite3_limit(handle, code, -1);
    }

    private static allow.@this List(string action) => action switch
    {
        "select" => new allow.select(),
        "query" => new allow.query(),
        "insert" => new allow.insert(),
        "update" => new allow.update(),
        "delete" => new allow.delete(),
        "upsert" => new allow.upsert(),
        "execute" => new allow.execute(),
        "alter" => new allow.alter(),
        "drop" => new allow.drop(),
        _ => new allow.create(),
    };

    // a connection to a database with something in it: a row, an index, a temporary table
    private static async Task<connection> Filled(global::app.@this app, database database)
    {
        var connection = await database.connection.Take(app.actor.list.User.Context);
        foreach (var sql in new[] { "create table users(id integer primary key, name text unique)",
            "insert into users values (1, 'Ada')", "create index names on users(name)",
            "create temp table hidden(a)", "insert into hidden values (1)" })
            await (await Run(app, connection, sql, new everything())).IsSuccess();
        return connection;
    }

    // what each action is for, its own list lets it do
    [Test]
    [Arguments("select", "select upper(name), count(*) from users group by name")]
    [Arguments("select", "with recursive n(x) as (select 1 union all select x + 1 from n where x < 3) select x from n")]
    [Arguments("query", "select upper(name), count(*) from users group by name")]
    [Arguments("query", "pragma table_info(users)")]
    [Arguments("query", "pragma table_xinfo(users)")]
    [Arguments("query", "pragma index_list(users)")]
    [Arguments("query", "pragma index_info(names)")]
    [Arguments("query", "pragma index_xinfo(names)")]
    [Arguments("query", "pragma foreign_key_list(users)")]
    [Arguments("create", "create table orders(id integer primary key, user integer references users(id))")]
    [Arguments("create", "create unique index others on users(id, name)")]
    [Arguments("create", "create view adults as select name from users")]
    public async Task WhatAnActionIsFor_ItsListLetsItDo(string action, string sql)
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await Filled(app, database);

        await (await Run(app, connection, sql, List(action))).IsSuccess();
    }

    // and nothing more: a temporary table isn't the program's own database, a row is never written, and a function that
    // reaches past the database isn't called. The rows are as they were.
    [Test]
    [Arguments("select", "select a from hidden", "read hidden")]
    [Arguments("select", "select name from sqlite_temp_master", "read sqlite_temp_master")]
    [Arguments("select", "select load_extension('x')", "call the function load_extension")]
    [Arguments("select", "select fts3_tokenizer('simple')", "call the function fts3_tokenizer")]
    [Arguments("select", "pragma table_info(users)", "use the pragma table_info")]
    [Arguments("select", "insert into users(name) values ('Eve')", "insert into users")]
    [Arguments("select", "update users set name = 'Eve'", "update users")]
    [Arguments("select", "delete from users", "delete from users")]
    [Arguments("query", "select a from hidden", "read hidden")]
    [Arguments("query", "select load_extension('x')", "call the function load_extension")]
    [Arguments("query", "select fts3_tokenizer('simple')", "call the function fts3_tokenizer")]
    [Arguments("query", "pragma foreign_keys=off", "use the pragma foreign_keys")]
    [Arguments("query", "insert into users(name) values ('Eve')", "insert into users")]
    [Arguments("query", "update users set name = 'Eve'", "update users")]
    [Arguments("query", "delete from users", "delete from users")]
    [Arguments("create", "insert into users(name) values ('Eve')", "insert into users")]
    [Arguments("create", "update users set name = 'Eve'", "update users")]
    [Arguments("create", "delete from users", "delete from users")]
    [Arguments("create", "drop table users", "drop a table")]
    [Arguments("create", "create temp table t(a)", "sqlite_temp_master")]
    [Arguments("create", "create index temp.i on hidden(a)", "sqlite_temp_master")]
    [Arguments("create", "pragma table_info(users)", "use the pragma table_info")]
    [Arguments("create", "create trigger t after insert on users begin select 1; end", "create the trigger t")]
    // the rows of another table would be copied out under an action that may not read them
    [Arguments("create", "create table copy as select name from users", "select")]
    // a read of no column: SQLite says no database for it, so its name tells
    [Arguments("select", "select count(*) from sqlite_temp_master", "read sqlite_temp_master")]
    public async Task WhatAnActionIsNotFor_ItsListRefuses(string action, string sql, string act)
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await Filled(app, database);

        await Refused(await Run(app, connection, sql, List(action)), act);

        // a name is taken once: Ada is still there, and Eve never came
        var all = new everything();
        await Assert.That((await Run(app, connection, "insert into users(name) values ('Ada')", all)).Error?.Key).IsEqualTo("ValueExists");
        await (await Run(app, connection, "insert into users(name) values ('Eve')", all)).IsSuccess();
    }

    // each list asked about everything SQLite asks about (its codes are 0 to 33), and codes it hasn't yet: what is here is
    // allowed, in that database and to that name, and all the rest is refused
    [Test]
    [Arguments("select", "main", "users", "20 read users | 21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("select", null, "users", "20 read users | 21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("select", "temp", "users", "21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("select", null, "sqlite_temp_master", "21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("query", "main", "users", "20 read users | 21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("query", "temp", "users", "21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("query", null, "sqlite_temp_master", "21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("create", "main", "users", "1 create the index users | 2 create the table users | 8 create the view users | "
        + "20 read users | 27 build the index users again | 31 call the function upper")]
    [Arguments("create", "main", "sqlite_master", "1 create the index sqlite_master | 2 create the table sqlite_master | "
        + "8 create the view sqlite_master | 18 make a table, an index, a view or a trigger | 20 read sqlite_master | "
        + "23 change a table, an index, a view or a trigger | 27 build the index sqlite_master again | 31 call the function upper")]
    [Arguments("create", "temp", "sqlite_master", "31 call the function upper")]
    [Arguments("create", null, "sqlite_temp_master", "31 call the function upper")]
    [Arguments("insert", "main", "users", "18 insert into users | 20 read users | 21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("insert", "main", "sqlite_sequence", "20 read sqlite_sequence | 21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("insert", "temp", "users", "21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("update", "main", "users", "20 read users | 21 select | 23 update users | 31 call the function upper | 33 select recursively")]
    [Arguments("update", "main", "sqlite_master", "20 read sqlite_master | 21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("update", "temp", "users", "21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("delete", "main", "users", "9 delete from users | 20 read users | 21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("delete", "main", "sqlite_master", "20 read sqlite_master | 21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("delete", "temp", "users", "21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("upsert", "main", "users", "18 insert into users | 20 read users | 21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("upsert", "temp", "users", "21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("execute", "main", "users", "9 delete from users | 18 insert into users | 20 read users | 21 select | 23 update users | "
        + "31 call the function upper | 33 select recursively")]
    [Arguments("execute", "main", "sqlite_master", "20 read sqlite_master | 21 select | 31 call the function upper | 33 select recursively")]
    [Arguments("execute", "temp", "users", "21 select | 31 call the function upper | 33 select recursively")]
    // SQLite says the database first when a table is altered
    [Arguments("alter", null, "main", "26 alter the table upper")]
    [Arguments("alter", null, "temp", "")]
    [Arguments("alter", "main", "users", "")]
    [Arguments("drop", "main", "users", "10 drop the index users | 11 drop the table users | 17 drop the view users | 20 read users | 31 call the function upper")]
    [Arguments("drop", "main", "sqlite_master", "9 drop a table, an index, a view or a trigger | 10 drop the index sqlite_master | "
        + "11 drop the table sqlite_master | 17 drop the view sqlite_master | 20 read sqlite_master | "
        + "23 change a table, an index, a view or a trigger | 31 call the function upper")]
    [Arguments("drop", "temp", "users", "31 call the function upper")]
    [Arguments("nothing", "main", "users", "")]
    public async Task AList_AllowsWhatItNames_AndNothingElse(string action, string? database, string name, string acts)
    {
        allow.@this list = action == "nothing" ? new allow.nothing() : List(action);

        var allowed = Enumerable.Range(0, 64).Select(code => new allow.act.@this(code, name, "upper", database))
            .Where(act => list.Allows(act, act.IsReading ? null : act));

        await Assert.That(string.Join(" | ", allowed.Select(act => $"{act.Code} {act}"))).IsEqualTo(acts);
    }

    // what a foreign key does along with a delete is the delete's, and only in one: the first thing a statement writes says
    // what it is. A trigger's or a view's own update isn't a foreign key's.
    [Test]
    [Arguments("delete", raw.SQLITE_DELETE, raw.SQLITE_UPDATE, null, true)]
    [Arguments("delete", raw.SQLITE_DELETE, raw.SQLITE_UPDATE, "t", false)]
    [Arguments("delete", raw.SQLITE_UPDATE, raw.SQLITE_DELETE, null, true)]
    [Arguments("delete", raw.SQLITE_DELETE, raw.SQLITE_INSERT, null, false)]
    [Arguments("upsert", raw.SQLITE_INSERT, raw.SQLITE_UPDATE, null, true)]
    [Arguments("upsert", raw.SQLITE_INSERT, raw.SQLITE_UPDATE, "t", false)]
    [Arguments("upsert", raw.SQLITE_INSERT, raw.SQLITE_DELETE, null, false)]
    [Arguments("insert", raw.SQLITE_INSERT, raw.SQLITE_UPDATE, null, false)]
    [Arguments("insert", raw.SQLITE_INSERT, raw.SQLITE_DELETE, null, false)]
    [Arguments("update", raw.SQLITE_UPDATE, raw.SQLITE_INSERT, null, false)]
    [Arguments("update", raw.SQLITE_UPDATE, raw.SQLITE_DELETE, null, false)]
    [Arguments("drop", raw.SQLITE_DELETE, raw.SQLITE_DELETE, null, false)]
    public async Task WhatComesAfterTheFirst_IsAllowed_WhenItIsTheActionsOwn(string action, int first, int code, string? trigger, bool isAllowed)
        => await Assert.That(List(action).Allows(new allow.act.@this(code, "orders", "name", "main", trigger), new allow.act.@this(first, "users", null, "main")))
            .IsEqualTo(isAllowed);

    // what follows the first statement is read by SQLite: a second one is refused and neither has run, a comment is fine
    [Test] public async Task ASecondStatement_IsRefused_AndACommentIsNot()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await database.connection.Take(app.actor.list.User.Context);

        var many = await Run(app, connection, "create table users(name text); ; create table orders(name text)", new allow.create());

        await many.IsFailure();
        await Assert.That(many.Error!.Key).IsEqualTo("SqlManyStatements");
        await (await Run(app, connection, "select * from users", new allow.select())).IsFailure();
        await (await Run(app, connection, "select 1; -- one", new allow.select())).IsSuccess();
        await (await Run(app, connection, " -- none", new allow.select())).IsFailure();
    }

    // each thing that stops a statement has a key of its own, which a step's on error asks for
    [Test]
    [Arguments("selec 1", "SqlInvalid")]
    [Arguments("select * from nobody", "SqlInvalid")]
    [Arguments("", "SqlEmpty")]
    [Arguments(" -- none", "SqlEmpty")]
    [Arguments("insert into product values (-1)", "ValueRefused")]
    public async Task WhatStopsAStatement_HasItsKey(string sql, string key)
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await database.connection.Take(app.actor.list.User.Context);
        await (await Run(app, connection, "create table product(price integer check (price > 0))", new everything())).IsSuccess();

        await Assert.That((await Run(app, connection, sql, new everything())).Error!.Key).IsEqualTo(key);
    }

    // every pragma SQLite has, asked of query's list: the ones that say what a table is, and no other
    [Test] public async Task Query_ReadsThePragmasThatSayWhatATableIs_AndNoOther()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await database.connection.Take(app.actor.list.User.Context);
        var list = new allow.query();
        var answer = await Run(app, connection, "pragma pragma_list", new everything());
        await answer.IsSuccess();
        var pragmas = ((global::app.type.table.@this)answer.Peek()).Items(app.actor.list.User.Context)
            .Select(row => (string)((global::app.type.item.dict.@this)row.Peek()).Stored("name")!).ToList();
        await Assert.That(pragmas.Count).IsGreaterThan(40);

        // what SQLite names, and what some of its builds have besides
        var read = pragmas.Concat(["database_list", "wal_checkpoint", "key", "rekey"]).Distinct().Order(StringComparer.Ordinal)
            .Where(name => list.Allows(new allow.act.@this(raw.SQLITE_PRAGMA, name, null, null), null));

        await Assert.That(string.Join(" ", read)).IsEqualTo("foreign_key_list index_info index_list index_xinfo table_info table_xinfo");
    }

    // the callback SQLite holds is the connection's for its life: collected, the process would die
    [Test] public async Task TheListHolds_AfterACollection()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await database.connection.Take(app.actor.list.User.Context);

        for (int i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }

        await Refused(await Run(app, connection, "create table t(a)", new allow.select()), "make a table");
    }

    // in query, in execute and in a step of Setup: refused in all three, and no file is made
    [Test]
    [Arguments("attach database 'other.sqlite' as other")]
    [Arguments("detach database other")]
    [Arguments("vacuum into 'copy.sqlite'")]
    [Arguments("select load_extension('x')")]
    [Arguments("pragma foreign_keys=off")]
    [Arguments("pragma writable_schema=1")]
    [Arguments("pragma database_list")]
    [Arguments("select 1; attach database 'other.sqlite' as other")]
    public async Task SqlThatReachesPastTheDatabase_IsRefused_AndNoFileIsMade(string sql)
    {
        await using var program = await Program.With(Program.Create("create table users(id integer primary key, name text)"));
        // what a refused statement could leave: a file beside the program's, or beside whoever runs it
        string[] files = [program.At("other.sqlite"), program.At("copy.sqlite"), "other.sqlite", "copy.sqlite"];

        foreach (var action in new[] { "query", "execute" })
            await (await program.Run(Program.Do("db", action, ("Sql", sql)))).IsFailure();
        foreach (var action in new[] { "create", "alter", "drop" })
        {
            await program.Goal("/Setup.goal", Program.Do("db", action, ("Sql", sql)));
            await (await program.Start()).IsFailure();
        }

        foreach (var file in files) await Assert.That(System.IO.File.Exists(file)).IsFalse();
        // and what the database was told holds: a foreign key is still held to, and its own tables aren't written
        await Assert.That(program.Ask("select name from sqlite_master where name not like 'plang%' and name not like 'sqlite%'")).IsEqualTo("users");
    }

    // the build asks the same lists before it takes a step
    [Test]
    [Arguments("select", "attach database 'other.sqlite' as other")]
    [Arguments("query", "pragma writable_schema = 1")]
    [Arguments("select", "select load_extension('x')")]
    [Arguments("execute", "vacuum into 'copy.sqlite'")]
    public async Task SqlThatReachesPastTheDatabase_IsRefusedByTheBuild(string action, string sql)
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users).Goal("/Start.goal", $"ask it => {Built.Db(action, sql)}").Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Why("/Start.goal")).Contains($"db.{action}");
        // the app's settings are its own, and the one file there is
        await Assert.That(built.Files.Where(file => file.EndsWith(".sqlite") && !file.EndsWith("/.data/setting/data.sqlite"))).IsEmpty();
    }

    [Test]
    [Arguments("create temp table t(a)")]
    [Arguments("create virtual table t using fts5(a)")]
    [Arguments("create view v as select 1")]
    [Arguments("create trigger t after insert on users begin select 1; end")]
    public async Task QueryAndExecute_MakeNothing(string sql)
    {
        await using var program = await Program.With(Program.Create("create table users(id integer primary key, name text)"));
        var before = program.Ask("select name from sqlite_master order by name");

        foreach (var action in new[] { "query", "execute" })
        {
            var refused = await program.Run(Program.Do("db", action, ("Sql", sql)));
            await Assert.That(refused.Error!.Key).IsEqualTo("SqlRefused");
            await Assert.That(refused.Error.Message).Contains($"{action} may not do that");
        }

        await Assert.That(program.Ask("select name from sqlite_master order by name")).IsEqualTo(before);
    }

    // the llm's answer is checked before the step is taken: a variable written in Sql, a drop under db.select, an
    // insert under db.query, a create outside Setup. Each refused, and the next question to the llm says which and why.
    [Test]
    [Arguments("db.select", "select * from users where name='%name%'", "variable")]
    [Arguments("db.select", "drop table users", "select may not do that")]
    [Arguments("db.query", "insert into users(name) values ('x')", "query may not do that")]
    [Arguments("db.create", "create table t(a)", "in Setup")]
    public async Task AnAnswerTheActionCannotHold_IsRefused_AndTheNextQuestionSaysWhy(string action, string sql, string why)
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users)
            .Goal("/Start.goal", "set %name% = \"a\" => variable.set(Name=%name%, Value=\"a\")", $"ask for %name% => {Built.Db(action[3..], sql)}").Build();

        // the error is what the writer is asked with the second time
        await Assert.That(built.Why("/Start.goal")).Contains("ask for %name%");
        await Assert.That(built.Why("/Start.goal")).Contains(why);
    }

    // the table of which setup steps have run is refused to every statement of a program, by the name the database has
    // worked out: {0} stands for that table's name
    [Test]
    [Arguments("select * from {0}")]
    [Arguments("select count(*) from {0}")]
    [Arguments("select 1 where exists (select 1 from {0})")]
    [Arguments("select * from marks")]
    [Arguments("insert into {0} default values")]
    [Arguments("insert into users(name) select key from {0}")]
    [Arguments("update {0} set key = 'x'")]
    [Arguments("delete from {0}")]
    [Arguments("drop table {0}")]
    [Arguments("alter table {0} rename to t")]
    [Arguments("create view {0} as select 1 as id")]
    [Arguments("create table if not exists {0}(id integer primary key)")]
    [Arguments("create index i on {0}(key)")]
    [Arguments("create trigger t after insert on {0} begin select 1; end")]
    [Arguments("pragma table_info({0})")]
    [Arguments("select * from pragma_table_info('{0}')")]
    [Arguments("select * from \"{0}\"")]
    [Arguments("select * from main.{0}")]
    public async Task TheTableOfWhatSetupHasRun_IsRefused(string sql)
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await Marked(app, database);
        sql = sql.Replace("{0}", Marks);

        // to every list an action has, and to one that allows all there is
        foreach (allow.@this list in new allow.@this[] { new allow.select(), new allow.query(), new allow.insert(), new allow.create(), new allow.update(),
                     new allow.delete(), new allow.upsert(), new allow.execute(), new allow.alter(), new allow.drop(), new everything() })
            await (await Run(app, connection, sql, list)).IsFailure();
        await Assert.That((await Run(app, connection, sql, new everything())).Error!.Key).IsEqualTo("SqlRefused");

        await Assert.That(await Count(app, connection)).IsEqualTo("1");
    }

    // a view or a trigger that reads it may be made, since SQLite doesn't ask what is in one then; it can't be used
    [Test] public async Task AViewOrATriggerThatReadsTheMarks_CantBeUsed()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context, new global::app.module.db.code.sqlite.id.@this());
        using var connection = await Marked(app, database);
        await Run(app, connection, $"create view v as select * from {Marks}", new allow.create());
        await Run(app, connection, $"create trigger t after insert on users begin delete from {Marks}; end", new everything());

        await (await Run(app, connection, "select * from v", new allow.select())).IsFailure();
        await (await Run(app, connection, "select count(*) from v", new allow.select())).IsFailure();
        await (await Run(app, connection, "insert into users(name) values ('Eve')", new allow.insert())).IsFailure();

        await Assert.That(await Count(app, connection)).IsEqualTo("1");
    }

    private const string Marks = global::app.module.db.code.sqlite.mark.list.@this.Table;

    // a connection to a database whose Setup has run a step, and which has a view of that from before
    private static async Task<connection> Marked(global::app.@this app, database database)
    {
        var connection = await Filled(app, database);
        var schema = new global::app.module.db.code.sqlite.schema.@this(connection, app.actor.list.User.Context);
        await new global::app.module.db.code.sqlite.mark.list.@this().Add(schema, "a:1");
        await Run(app, connection, $"create view marks as select * from {Marks}", new allow.create());
        return connection;
    }

    private static async Task<string> Count(global::app.@this app, connection connection)
        => (await new global::app.module.db.code.sqlite.schema.@this(connection, app.actor.list.User.Context).Ask($"select count(*) from {Marks}"))[0];
}
