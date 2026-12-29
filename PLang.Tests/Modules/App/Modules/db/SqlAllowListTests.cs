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
        => (SQLitePCL.sqlite3)typeof(connection)
            .GetField("_handle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(connection)!;

    // a list for a test's own clearing up: whatever it says is done
    private sealed class everything : allow.@this
    {
        public override string Name => "everything";
        public override bool Allows(allow.act.@this act) => true;
    }

    // ONE connection from the pool throughout: a create, then a select with a drop in it, then an attach. The list is
    // the statement's, set before every prepare, so neither of the last two gets the create's: both refused, the table
    // is still there, the attached file is not made.
    [Test] public async Task OneConnection_AfterACreate_ADropUnderSelectAndAnAttach_AreRefused()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context);
        var file = System.IO.Path.Combine(app.filesystem.root.Absolute, "other.sqlite");
        connection first;

        using (var connection = database.connection.Take())
        {
            first = connection;
            await (await connection.Run("create table users(id integer primary key, name text)", new allow.create())).IsSuccess();
        }
        using (var connection = database.connection.Take())
        {
            await Assert.That(ReferenceEquals(connection, first)).IsTrue();
            await Refused(await connection.Run("drop table users", new allow.select()), "drop a table");
        }
        using (var connection = database.connection.Take())
        {
            await Assert.That(ReferenceEquals(connection, first)).IsTrue();
            await Refused(await connection.Run($"attach database '{file}' as other", new allow.select()), "open another database");
            await (await connection.Run("select id, name from users", new allow.select())).IsSuccess();
        }
        await Assert.That(System.IO.File.Exists(file)).IsFalse();
    }

    // the same SQL text prepared under create and then asked for under query is refused: a statement prepared under one
    // action's list is never used under another's
    [Test] public async Task SqlPreparedUnderCreate_AskedForUnderQuery_IsRefused()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context);
        using var connection = database.connection.Take();
        const string sql = "create table if not exists users(name text)";

        await (await connection.Run(sql, new allow.create())).IsSuccess();
        await (await connection.Run("drop table users", new everything())).IsSuccess();

        await Refused(await connection.Run(sql, new allow.query()), "make a table");
        // refused before it made anything
        await (await connection.Run("select * from users", new allow.query())).IsFailure();
    }

    // a connection that goes back to the pool refuses everything until an action sets its own list
    [Test] public async Task AConnectionInThePool_RefusesEveryStatement()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context);
        var connection = database.connection.Take();
        await (await connection.Run("create table users(name text)", new allow.create())).IsSuccess();
        connection.Dispose();

        // straight at SQLite, past everything plang does before a statement
        var handle = Handle(connection);
        foreach (var sql in new[] { "select 1", "select * from users", "insert into users values ('x')", "drop table users",
            "create table t(a)", "pragma table_info(users)", "begin", "attach database ':memory:' as other" })
        {
            await Assert.That(raw.sqlite3_prepare_v2(handle, sql, out var statement) & 0xff).IsEqualTo(raw.SQLITE_AUTH).Because(sql);
            if (statement != null) raw.sqlite3_finalize(statement);
        }

        // the next action's own list opens it again
        using var next = database.connection.Take();
        await Assert.That(ReferenceEquals(next, connection)).IsTrue();
        await (await next.Run("select * from users", new allow.select())).IsSuccess();
    }

    // SQLite asks about some things only while the statement runs, so its list holds then too: a copy of the database
    // into a file, and a pragma read as a table
    [Test] public async Task WhatIsAskedOnlyWhileAStatementRuns_IsRefused()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context);
        using var connection = database.connection.Take();
        var file = System.IO.Path.Combine(app.filesystem.root.Absolute, "copy.sqlite");

        await (await connection.Run($"vacuum into '{file}'", new allow.query())).IsFailure();
        await Refused(await connection.Run("select * from pragma_database_list", new allow.query()), "database_list");

        await Assert.That(System.IO.File.Exists(file)).IsFalse();
    }

    // what the connection itself shuts out holds whatever a list says: no attached database, no write in SQLite's own
    // tables, foreign keys on, and no SQL longer than its limit
    [Test] public async Task WhatTheConnectionShutsOut_IsShutUnderAnyList()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context);
        using var connection = database.connection.Take();
        var file = System.IO.Path.Combine(app.filesystem.root.Absolute, "other.sqlite");
        var all = new everything();

        await (await connection.Run("create table users(id integer primary key, name text unique not null)", all)).IsSuccess();
        await (await connection.Run("create table orders(user integer references users(id))", all)).IsSuccess();
        await (await connection.Run("insert into users values (1, 'Ada')", all)).IsSuccess();

        await (await connection.Run($"attach database '{file}' as other", all)).IsFailure();
        await Assert.That(System.IO.File.Exists(file)).IsFalse();
        await connection.Run("pragma writable_schema=1", all);
        await (await connection.Run("delete from sqlite_master", all)).IsFailure();
        await (await connection.Run("select load_extension('x')", all)).IsFailure();
        await Assert.That((await connection.Run("insert into orders values (2)", all)).Error!.Key).IsEqualTo("RowMissing");
        await Assert.That((await connection.Run($"select '{new string('x', 1_000_001)}'", all)).Error!.Key).IsEqualTo("SqlTooLong");

        // a database's error is plang's own, and never holds the row's values
        var taken = await connection.Run("insert into users values (2, 'Ada')", all);
        await Assert.That(taken.Error!.Key).IsEqualTo("ValueExists");
        await Assert.That(taken.Error!.Message).DoesNotContain("Ada");
        await Assert.That((await connection.Run("insert into users(id) values (3)", all)).Error!.Key).IsEqualTo("ValueMissing");
    }

    // what the connection says it set is what SQLite has: no extensions, no write in its own tables, no trust in what a
    // file brings, foreign keys on, no attached database, and the limits. A statement can't show them all: an extension
    // that isn't there fails whatever the setting is.
    [Test] public async Task TheConnectionsSettings_AreTheOnesSqliteHas()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context);
        using var connection = database.connection.Take();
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
        _ => new allow.create(),
    };

    // a connection to a database with something in it: a row, an index, a temporary table
    private static async Task<connection> Filled(database database)
    {
        var connection = database.connection.Take();
        foreach (var sql in new[] { "create table users(id integer primary key, name text unique)",
            "insert into users values (1, 'Ada')", "create index names on users(name)",
            "create temp table hidden(a)", "insert into hidden values (1)" })
            await (await connection.Run(sql, new everything())).IsSuccess();
        return connection;
    }

    // what each action is for, its own list lets it do
    [Test]
    [Arguments("select", "select upper(name), count(*) from users group by name")]
    [Arguments("select", "with recursive n(x) as (select 1 union all select x + 1 from n where x < 3) select x from n")]
    [Arguments("query", "select upper(name), count(*) from users group by name")]
    [Arguments("query", "pragma table_info(users)")]
    [Arguments("query", "pragma table_xinfo(users)")]
    [Arguments("query", "pragma table_list")]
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
        using var database = new database(app.actor.list.User.Context);
        using var connection = await Filled(database);

        await (await connection.Run(sql, List(action))).IsSuccess();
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
        using var database = new database(app.actor.list.User.Context);
        using var connection = await Filled(database);

        await Refused(await connection.Run(sql, List(action)), act);

        // a name is taken once: Ada is still there, and Eve never came
        var all = new everything();
        await Assert.That((await connection.Run("insert into users(name) values ('Ada')", all)).Error?.Key).IsEqualTo("ValueExists");
        await (await connection.Run("insert into users(name) values ('Eve')", all)).IsSuccess();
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
    [Arguments("nothing", "main", "users", "")]
    public async Task AList_AllowsWhatItNames_AndNothingElse(string action, string? database, string name, string acts)
    {
        allow.@this list = action == "nothing" ? new allow.nothing() : List(action);

        var allowed = Enumerable.Range(0, 64).Select(code => new allow.act.@this(code, name, "upper", database)).Where(list.Allows);

        await Assert.That(string.Join(" | ", allowed.Select(act => $"{act.Code} {act}"))).IsEqualTo(acts);
    }

    // what follows the first statement is read by SQLite: a second one is refused and neither has run, a comment is fine
    [Test] public async Task ASecondStatement_IsRefused_AndACommentIsNot()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context);
        using var connection = database.connection.Take();

        var many = await connection.Run("create table users(name text); ; create table orders(name text)", new allow.create());

        await many.IsFailure();
        await Assert.That(many.Error!.Key).IsEqualTo("SqlManyStatements");
        await (await connection.Run("select * from users", new allow.select())).IsFailure();
        await (await connection.Run("select 1; -- one", new allow.select())).IsSuccess();
        await (await connection.Run(" -- none", new allow.select())).IsFailure();
    }

    // the callback SQLite holds is the connection's for its life: collected, the process would die
    [Test] public async Task TheListHolds_AfterACollection()
    {
        await using var app = NewApp();
        using var database = new database(app.actor.list.User.Context);
        using var connection = database.connection.Take();

        for (int i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }

        await Refused(await connection.Run("create table t(a)", new allow.select()), "make a table");
    }

    // in query, in execute, in a Setup step and in the build's own check: refused in all four, and no file is made
    [Test]
    [Arguments("attach database 'other.sqlite' as other")]
    [Arguments("detach database other")]
    [Arguments("vacuum into 'copy.sqlite'")]
    [Arguments("select load_extension('x')")]
    [Arguments("pragma foreign_keys=off")]
    [Arguments("pragma writable_schema=1")]
    [Arguments("pragma database_list")]
    [Arguments("select 1; attach database 'other.sqlite' as other")]
    public void SqlThatReachesPastTheDatabase_IsRefused_AndNoFileIsMade(string sql)
        => Assert.Fail("Not implemented: " + sql);

    [Test]
    [Arguments("create temp table t(a)")]
    [Arguments("create virtual table t using fts5(a)")]
    [Arguments("create view v as select 1")]
    [Arguments("create trigger t after insert on users begin select 1; end")]
    public void QueryAndExecute_MakeNothing(string sql)
        => Assert.Fail("Not implemented: " + sql);

    // the llm's answer is checked before the step is taken: a variable written in Sql, a drop under db.select, an
    // insert under db.query, a create outside Setup. Each refused, and the next question to the llm says which and why.
    [Test]
    [Arguments("db.select", "select * from users where name='%name%'")]
    [Arguments("db.select", "drop table users")]
    [Arguments("db.query", "insert into users(name) values ('x')")]
    [Arguments("db.create", "create table t(a)")]
    public void AnAnswerTheActionCannotHold_IsRefused_AndTheNextQuestionSaysWhy(string action, string sql)
        => Assert.Fail($"Not implemented: {action} {sql}");

    // the table of which setup steps have run is refused to every statement of a program, by the name the database has
    // worked out: {0} stands for that table's name
    [Test]
    [Arguments("select * from {0}")]
    [Arguments("insert into {0} default values")]
    [Arguments("drop table {0}")]
    [Arguments("alter table {0} rename to t")]
    [Arguments("create view v as select * from {0}")]
    [Arguments("create trigger t after insert on users begin delete from {0}; end")]
    [Arguments("select * from \"{0}\"")]
    [Arguments("select * from main.{0}")]
    public void TheTableOfWhatSetupHasRun_IsRefused(string sql)
        => Assert.Fail("Not implemented: " + sql);
}
