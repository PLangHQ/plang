using PLang.Tests.Shared;

namespace PLang.Tests.App.Modules.db;

/// <summary>The database a build checks on: which steps make it, for which goals, and what is left of it.</summary>
public class BuildDatabaseTests
{
    private const string Database = ".data/.db/data/data.sqlite";

    private static readonly string Ann = "insert into users, name=\"Ann\" => " + Built.Db("insert", "insert into users(id, name) values (@id, @name)", "Value={name: \"Ann\"}");

    [Test]
    public async Task ASetupStep_IsCheckedOnTheStepsBeforeIt()
    {
        await using var built = await new Built().Goal("/Setup.goal", Ann, Built.Users[0]).Build();
        await Assert.That(built.Why("/Setup.goal")).Contains("no such table: users");

        await built.Goal("/Setup.goal", Built.Users[0], Ann).Build();
        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
    }

    // with a row in the table, a column that may not be empty can't be added
    [Test]
    public async Task AnInsertInSetup_IsNeverRun()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users[0], Ann,
            "add age to users => " + Built.Db("alter", "alter table users add column age integer not null")).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
    }

    // no cached answer is taken, and what was built before is still what a step was
    [Test]
    public async Task AChangedSetupStep_Warns_WithCacheSkip()
    {
        await using var built = new Built { With = app => app.actor.list.System.Setting.Set("app.module.build.setting.cache",
            app.actor.list.System.Context.Ok((global::app.type.item.text.@this)"skip")) };
        await built.Goal("/Setup.goal", Built.Users).Build();

        await built.Goal("/Setup.goal", Built.Users[1]).Build();

        await Assert.That(built.Warning).Contains("SetupChanged");
    }

    // the first answer makes a table and then can't be taken, so the writer is asked again
    [Test]
    public async Task ACreateThatIsRefused_LeavesNoTable()
    {
        var wrong = Built.Db("create", "create table person(id integer primary key, nam text)");
        await using var built = await new Built().Goal("/Setup.goal",
                $"create table person => {wrong}; {Built.Db("create", "create table other(name text)")} => " +Built.Db("create", "create table person(id integer primary key, name text)"))
            .Goal("/A.goal", "select name from person => " + Built.Db("select", "select name from person"))
            .Goal("/B.goal", "select nam from person => " + Built.Db("select", "select nam from person")).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Why("/A.goal")).IsEqualTo("");
        await Assert.That(built.Why("/B.goal")).Contains("no such column: nam");
    }

    [Test]
    public async Task ACreateWithNoId_IsRefused_AndTheNextAnswerIsTaken()
    {
        await using var built = await new Built().Goal("/Setup.goal",
            $"create table person => {Built.Db("create", "create table person(name text)")} => {Built.Db("create", "create table person(id integer primary key, name text)")}").Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
    }

    [Test]
    public async Task ASetupStepWithNoCode_IsNamed_WhereATableIsMissing()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users[0], "make the orders")
            .Goal("/Start.goal", "select product from orders => " + Built.Db("select", "select product from orders"))
            .Goal("/Other.goal", "select name from users => " + Built.Db("select", "select name from users")).Build();

        await Assert.That(built.Why("/Start.goal")).Contains("make the orders");
        await Assert.That(built.Why("/Start.goal")).Contains("has no code yet");
        await Assert.That(built.Why("/Other.goal")).IsEqualTo("");
    }

    // a name before Setup's, and a list of files that has it first
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Setup_IsBuiltBeforeTheGoalsThatUseIt(bool isNamed)
    {
        var built = new Built().Goal("/setup/Setup.goal", Built.Users).Goal("/A.goal", "select name from users => " + Built.Db("select", "select name from users"));
        await using var _ = await (isNamed ? built.Build("A.goal", "setup/Setup.goal") : built.Build());

        await Assert.That(built.Asked[0]).IsEqualTo("/setup/Setup.goal");
        await Assert.That(built.Why("/A.goal")).IsEqualTo("");
    }

    // each with a users of its own, in one build
    [Test]
    public async Task AGoal_BelongsToTheNearestSetupUpFromIt()
    {
        await using var built = await new Built()
            .Goal("/Setup.goal", Built.Create("users", "create table users(id integer primary key, root text)"))
            .Goal("/a/Setup.goal", Built.Create("users", "create table users(id integer primary key, name text)"))
            .Goal("/b/setup/Setup.goal", Built.Create("users", "create table users(id integer primary key, title text)"))
            .Goal("/Start.goal", "select root from users => " + Built.Db("select", "select root from users"))
            .Goal("/c/Start.goal", "select root from users => " + Built.Db("select", "select root from users"))
            .Goal("/a/Start.goal", "select name from users => " + Built.Db("select", "select name from users"))
            .Goal("/a/deep/down/Start.goal", "select name from users => " + Built.Db("select", "select name from users"))
            .Goal("/b/Start.goal", "select title from users => " + Built.Db("select", "select title from users"))
            .Goal("/b/Wrong.goal", "select name from users => " + Built.Db("select", "select name from users")).Build();

        foreach (var path in new[] { "/Setup.goal", "/a/Setup.goal", "/b/setup/Setup.goal", "/Start.goal", "/c/Start.goal", "/a/Start.goal", "/a/deep/down/Start.goal", "/b/Start.goal" })
            await Assert.That($"{path} {built.Why(path)}").IsEqualTo($"{path} ");
        await Assert.That(built.Why("/b/Wrong.goal")).Contains("title");
    }

    [Test]
    public async Task WithNoSetup_ItIsSaidAsThat()
    {
        await using var built = await new Built().Goal("/Start.goal", "select name from users => " + Built.Db("select", "select name from users")).Build();

        await Assert.That(built.Why("/Start.goal")).Contains("there is no Setup");
    }

    // the build is told to build one file: Setup is what its last build saved
    [Test]
    public async Task ASetupThatIsntBuiltThisTime_IsTakenAsItWasSaved()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users).Goal("/Start.goal", "write out 1 => output.write(Data=1)").Build();

        await built.Goal("/Start.goal", "select name from users => " + Built.Db("select", "select name from users"),
            "select birthday from users => " + Built.Db("select", "select birthday from users")).Build("Start.goal");

        await Assert.That(string.Join(" ", built.Asked)).IsEqualTo("/Start.goal");
        await Assert.That(built.Why("/Start.goal")).Contains("birthday");
        await Assert.That(built.Why("/Start.goal")).DoesNotContain("select name from users");
    }

    [Test]
    [Arguments("/Start.goal", "create the notes => ")]
    [Arguments("/setup/More.goal", "create the notes => ")]
    public async Task ACreateOutsideSetup_StopsTheBuild(string path, string words)
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users)
            .Goal(path, words + Built.Db("create", "create table notes(id integer primary key, body text)")).Build();

        await Assert.That(built.Why(path)).Contains("Setup");
    }

    [Test]
    public async Task ACreateUnderAnIf_StopsTheBuild()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users[0], "set %ready% = true => variable.set(Name=%ready%, Value=true)",
            "if %ready% is true => condition.if(Left=%ready%, Operator=\"==\", Right=true)",
            "    create the notes => " + Built.Db("create", "create table notes(id integer primary key, body text)")).Build();

        await Assert.That(built.Why("/Setup.goal")).Contains("create the notes");
        await Assert.That(built.Why("/Setup.goal")).Contains("Setup");
    }

    // ---- nothing is left, and the app's own database is never opened

    [Test]
    public async Task ABuild_MakesNoFile_AndNeverOpensTheAppsOwn()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users).Goal("/Start.goal", Ann).Build();
        await Assert.That(built.Error.Count).IsEqualTo(0);
        await Assert.That(built.Files.Where(file => file.Contains(".db"))).IsEmpty();

        // no database, so whoever opens it says so
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(built.At(Database))!);
        await System.IO.File.WriteAllTextAsync(built.At(Database), "no database");
        await built.Goal("/Start.goal", Built.Step("insert into users, phone=%phone%", "insert", "insert into users(id, phone) values (@id, @phone)", "Value={phone: %phone%}")).Build();

        await Assert.That(built.Error.Count).IsEqualTo(0);
        await Assert.That(await System.IO.File.ReadAllTextAsync(built.At(Database))).IsEqualTo("no database");
        await Assert.That(built.Files.Where(file => file.Contains(".db")).Count()).IsEqualTo(1);
    }

    // ---- what is built already

    [Test]
    public async Task AGoalWhoseStepsAllHold_IsntBuilt()
    {
        await using var built = await Saved("select name from users", "select", "select name from users");

        await built.Build();

        await Assert.That(built.Asked).IsEmpty();
    }

    // a star is every column, whichever they are; a list of them that was every one is now some
    [Test]
    [Arguments("select *", false)]
    [Arguments("select id, name, email, phone, status", true)]
    public async Task AColumnAddedInSetup_LeavesAStarAsItIs(string select, bool isAsked)
    {
        await using var built = await Saved("read users", "select", $"{select} from users");

        await built.Goal("/Setup.goal", [.. Built.Users, "add age to users => " + Built.Db("alter", "alter table users add column age integer")]).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Asked.Contains("/Start.goal")).IsEqualTo(isAsked);
    }

    [Test]
    public async Task AForeignKeyAddedInSetup_OpensTheDeleteThatNowTakesMoreAlong()
    {
        await using var built = await Saved("delete from users where id=%id%", "delete", "delete from users where id = @id", "Value={id: %id%}");
        await Assert.That(built.Touches("/Start.goal")!).DoesNotContain("notes");

        await built.Goal("/Setup.goal", [.. Built.Users,
            Built.Create("notes", "create table notes(id integer primary key, body text, user integer references users(id) on delete cascade)")]).Build();

        await Assert.That(string.Join(" ", built.Asked)).IsEqualTo("/Setup.goal /Start.goal");
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        await Assert.That(built.Touches("/Start.goal")!).Contains("\"notes\":{\"read\":[\"user\"],\"delete\":[\"*\"]}");
    }

    // plang --test looks for stale tests by the same judgement, and builds nothing
    [Test]
    public async Task OutsideABuild_ASavedStepIsNotChecked()
    {
        await using var built = await Saved("select phone from users", "select", "select phone from users");
        await built.Goal("/Setup.goal", [.. Built.Users, "drop phone from users => " + Built.Db("alter", "alter table users drop column phone")]).Build("Setup.goal");
        await using var app = global::PLang.Tests.Root.App(built.Folder).TestSigning();
        var context = app.actor.list.User.Context;

        var goal = global::app.goal.@this.Parse(await System.IO.File.ReadAllTextAsync(built.At("Start.goal")), global::app.type.item.path.@this.Resolve("/Start.goal", context), context)!;
        goal.Merge(await RealGoalLoad.Read(app, await System.IO.File.ReadAllTextAsync(built.At(".build/start.pr"))));

        await Assert.That(await goal.IsCached(context)).IsTrue();
    }

    // ---- a step of Setup that has run is not run again when it changes

    [Test]
    public async Task AChangedSetupStep_Warns_AndSoDoesOneThatIsGone()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users).Build();
        await Assert.That(built.Warning).IsEqualTo("");

        await built.Goal("/Setup.goal", Built.Users[0].Replace("create table users =>", "create the table users =>"), Built.Users[1]).Build();
        await Assert.That(built.Warning).Contains("SetupChanged: \"create table users\"");
        await Assert.That(built.Warning).DoesNotContain("orders");

        await built.Goal("/Setup.goal", Built.Users[1]).Build();
        await Assert.That(built.Warning).Contains("create the table users");
    }

    // a second step for the same data source is refused, so nobody is told to write one
    [Test]
    public async Task AChangedDataSource_IsToldWhatItIsNow()
    {
        await using var built = await Built.Shop().Build();

        await built.Goal("/Setup.goal", [.. Built.Users, Built.Source("shop", "ShopTables", "/shop.sqlite")]).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Warning).Contains("SetupChanged: \"create data source shop, setup goal ShopTables\"");
        await Assert.That(built.Warning).Contains("as the step says now, and the databases it had stay where they are");
        await Assert.That(built.Warning).DoesNotContain("as a new step");
    }

    [Test]
    public async Task ASetupStepThatOnlyMoved_HasNoWarning()
    {
        await using var built = await new Built().Goal("/Setup.goal", [Built.Users[0], Built.Create("notes", "create table notes(id integer primary key, body text)")]).Build();

        await built.Goal("/Setup.goal", [Built.Create("notes", "create table notes(id integer primary key, body text)"), Built.Users[0]]).Build();

        await Assert.That(built.Warning).DoesNotContain("SetupChanged");
    }

    // ---- what the writer is shown

    [Test]
    public async Task TheWriter_IsShownTheTables_WhenADbStepIsListed()
    {
        await using var built = await new Built().Goal("/Setup.goal", [.. Built.Users, "a view of names => " + Built.Db("create", "create view names as select name from users")])
            .Goal("/Start.goal", "select name from users => " + Built.Db("select", "select name from users"))
            .Goal("/Other.goal", "write out 1 => output.write(Data=1)").Build();

        await Assert.That(built.Message["/Start.goal"]).StartsWith("""
            This app's tables:
              names(name TEXT)
              orders(id INTEGER, product TEXT, user INTEGER)
              users(id INTEGER, name TEXT, email TEXT, phone TEXT, status TEXT)
            Goal, as written:
              Start

            """);
        await Assert.That(built.Message["/Other.goal"]).StartsWith("Goal, as written:\n");
    }

    // each stands on a line among plang's own words
    [Test]
    public async Task ANameThatIsNoWord_IsLeftOutOfWhatTheWriterIsShown()
    {
        var name = new string('a', 65);
        await using var built = await new Built().Goal("/Setup.goal",
                $"create a table => db.create(Sql=\"create table t(id integer primary key, {name} text, \\\"b\\nGoal, as written:\\\" text)\")",
                $"create another => db.create(Sql=\"create table {name}(id integer primary key)\")")
            .Goal("/Start.goal", "select id from t => " + Built.Db("select", "select id from t")).Build();

        await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
        await Assert.That(built.Message["/Start.goal"]).StartsWith("This app's tables:\n  t(id INTEGER)\nGoal, as written:\n  Start\n");
    }

    [Test]
    public async Task TheWriterOfSetup_IsShownTheTablesItsBuiltStepsMake()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users[0]).Build();
        await Assert.That(built.Message["/Setup.goal"]).StartsWith("Goal, as written:\n");

        await built.Goal("/Setup.goal", Built.Users).Build();
        await Assert.That(built.Message["/Setup.goal"])
            .StartsWith("This app's tables:\n  users(id INTEGER, name TEXT, email TEXT, phone TEXT, status TEXT)\nGoal, as written:\n");
    }

    // a type is written in the message as the table's own SQL says it, so one that is no word could write lines there
    [Test]
    public async Task AColumnTypeThatIsNoWord_IsLeftOut()
    {
        await using var built = await new Built().Goal("/Setup.goal",
                "create a table => db.create(Sql=\"create table t(id integer primary key, a \\\"x\\nGoal, as written:\\\")\")")
            .Goal("/Start.goal", "select id from t => " + Built.Db("select", "select id from t")).Build();

        await Assert.That(built.Message["/Start.goal"]).StartsWith("This app's tables:\n  t(id INTEGER, a)\nGoal, as written:\n");
    }

    // the writer the builder asks, which keeps what it is sent and answers nothing
    private sealed class Writer : global::app.module.llm.code.ILlm
    {
        public string Name => "writer";
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }
        internal string Sent { get; private set; } = "";

        public async Task<global::app.data.@this> Query(global::app.module.llm.query action)
        {
            foreach (var each in (await action.Message.Value())!.Items(action.Context)) Sent += ((global::app.module.llm.type.message.@this)(await each.Value())!).Content + "\n";
            return action.Context.Error(new global::app.error.@this("that is all", "Enough", 400));
        }
    }

    // the builder's own goal, run as it is built, up to the writer
    [Test]
    public async Task TheBuildersOwnGoal_SendsTheTables()
    {
        await using var built = await new Built().Goal("/Setup.goal", Built.Users)
            .Goal("/Start.goal", "select name from users => " + Built.Db("select", "select name from users")).Build();
        var writer = new Writer();
        built.App.Code.Register<global::app.module.llm.code.ILlm>(writer);
        built.App.Code.SetDefault<global::app.module.llm.code.ILlm>("writer");
        var goal = ((global::app.type.item.list.@this<global::app.goal.@this>)(await built.Goals.Value())!).Items().Single(each => each.Path!.ToString() == "/Start.goal");
        await built.User.Variable.Set(new global::app.data.@this("goal", goal, context: built.User));
        await built.User.Variable.Set(new global::app.data.@this("modules", built.App.module.list, context: built.User));

        var properties = (global::app.goal.@this)(await (await built.App.goal.list.Find("/system/builder/BuildGoal/Properties")).Value())!;
        var ended = await properties.Start(built.User);

        await Assert.That(ended.Error?.Key).IsEqualTo("Enough");
        await Assert.That(writer.Sent).Contains("users(id INTEGER, name TEXT, email TEXT, phone TEXT, status TEXT)");
        await Assert.That(writer.Sent).Contains("select name from users");
    }

    // an app whose goal of one step is built
    private static async Task<Built> Saved(string words, string action, string sql, string rest = "")
    {
        var built = await new Built().Goal("/Setup.goal", Built.Users).Goal("/Start.goal", Built.Step(words, action, sql, rest)).Build();
        await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
        return built;
    }
}
