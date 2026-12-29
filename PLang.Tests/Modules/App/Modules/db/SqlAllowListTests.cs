namespace PLang.Tests.App.Modules.db;

/// <summary>
/// An action holds what it says: the database is asked what a statement is about to do, before it runs, and everything
/// an action's list doesn't name is refused. Never a look at the SQL's text. Each refusal is paired with the fact that
/// nothing was made or changed: no file, no table, no row.
/// </summary>
public class SqlAllowListTests
{
    // ONE connection from the pool throughout: a create, then a select with a drop in it, then an attach. The list is
    // the statement's, set before every prepare, so neither of the last two gets the create's: both refused, the table
    // is still there, the attached file is not made.
    [Test] public void OneConnection_AfterACreate_ADropUnderSelectAndAnAttach_AreRefused()
        => Assert.Fail("Not implemented");

    // the same SQL text prepared under create and then asked for under query is refused: a statement prepared under one
    // action's list is never used under another's
    [Test] public void SqlPreparedUnderCreate_AskedForUnderQuery_IsRefused()
        => Assert.Fail("Not implemented");

    // a connection that goes back to the pool refuses everything until an action sets its own list
    [Test] public void AConnectionInThePool_RefusesEveryStatement()
        => Assert.Fail("Not implemented");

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
