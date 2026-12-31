using System.Diagnostics;
using SQLitePCL;

namespace PLang.Tests.App.Modules.db;

/// <summary>What SQLite's preupdate hook does, in the library plang ships. No code of plang's is run here. What SQLite doesn't give
/// is pinned as it is, so a new version that answers otherwise turns the test red.</summary>
public class PreupdateTests
{
    private const int Unique = 2067, ForeignKey = 787, CommitHook = 531, OutOfRange = 25;

    private static string Table(Told db, string table = "t") => string.Join(" | ", db.Select($"select * from {table}").Select(Told.Said));

    [Test]
    public async Task TheLibraryPlangShips_HasTheHook()
    {
        using var db = new Told();
        await Assert.That(db.Select("pragma compile_options").Select(row => (string)row[0]!)).Contains("ENABLE_PREUPDATE_HOOK");
    }

    // ---- a row that goes with another

    private const string Family = """
        create table users(id integer primary key, name text);
        create table orders(id integer primary key, user integer references users(id) on delete cascade on update cascade);
        create table line(id integer primary key, ord integer references orders(id) on delete set null);
        insert into users values(1,'Ada'),(2,'Bo');
        insert into orders values(10,1),(11,1),(12,2);
        insert into line values(100,10);
        """;

    [Test]
    public async Task ARowThatGoesWithAnother_IsToldOf_WithHowDeepItIs()
    {
        using var db = new Told();
        db.Do(Family);
        using var kept = db.Prepared("delete from users where id=1");
        db.Listen();

        await Assert.That(db.Run(kept)).IsEqualTo(raw.SQLITE_DONE);
        await Assert.That(db.All).IsEqualTo("""
            delete users: 1 'Ada' => -
            delete orders (1): 10 1 => -
            update line (2): 100 10 => 100 empty
            delete orders (1): 11 1 => -
            """);
    }

    [Test]
    public async Task ARowThatChangesWithAnother_IsToldOf()
    {
        using var db = new Told();
        db.Do(Family);
        db.Listen();

        db.Run("update users set id=5 where id=2");
        await Assert.That(db.All).IsEqualTo("update users: 2 'Bo' => 5 'Bo'\nupdate orders (1): 12 2 => 12 5");
    }

    // ---- delete with no where

    /// <summary>SQLite chooses its short way (the table emptied at once) when it prepares, by whether a hook is set then.</summary>
    [Test]
    [Arguments("")]
    [Arguments(" without rowid")]
    public async Task ADeleteOfEveryRow_PreparedBeforeTheHook_TellsOfNothing_AndPreparedWithIt_TellsOfEach(string kind)
    {
        using var db = new Told();
        db.Do($"create table t(id integer primary key, name text){kind}; insert into t values(1,'a'),(2,'b')");
        using var before = db.Prepared("delete from t");
        db.Listen();
        using var with = db.Prepared("delete from t");

        db.Do("begin");
        db.Run(before);
        await Assert.That(db.All).IsEqualTo("");
        await Assert.That(Table(db)).IsEqualTo("");
        db.Do("rollback");

        db.Run(with);
        await Assert.That(db.All).IsEqualTo("delete t: 1 'a' => -\ndelete t: 2 'b' => -");
    }

    [Test]
    public async Task ADeleteOfEveryRow_PreparedWithTheHook_WorksWithoutIt_AndTellsAgainWhenItIsBack()
    {
        using var db = new Told();
        db.Do("create table t(id integer primary key); insert into t values(1),(2)");
        db.Listen();
        using var kept = db.Prepared("delete from t");

        db.Stop();
        db.Do("begin");
        db.Run(kept);
        await Assert.That(Table(db)).IsEqualTo("");
        await Assert.That(db.Row).IsEmpty();
        db.Do("rollback");

        db.Listen();
        db.Run(kept);
        await Assert.That(db.Row.Count).IsEqualTo(2);
    }

    /// <summary>Only the short way is chosen at the prepare: any other statement kept from before the hook tells.</summary>
    [Test]
    [Arguments("delete from t where true", "delete t: 1 'a' => -")]
    [Arguments("delete from t returning id", "delete t: 1 'a' => -")]
    [Arguments("insert into t values(2,'b')", "insert t: - => 2 'b'")]
    [Arguments("update t set name='c'", "update t: 1 'a' => 1 'c'")]
    [Arguments("insert or replace into t values(1,'r')", "delete t: 1 'a' => -\ninsert t: - => 1 'r'")]
    [Arguments("insert into t values(1,'u') on conflict(id) do update set name=excluded.name", "update t: 1 'a' => 1 'u'")]
    [Arguments("insert or ignore into t values(1,'z')", "")]
    public async Task AnyOtherStatement_PreparedBeforeTheHook_Tells(string sql, string told)
    {
        using var db = new Told();
        db.Do("create table t(id integer primary key, name text); insert into t values(1,'a')");
        using var kept = db.Prepared(sql);
        db.Listen();
        await Assert.That(db.Run(kept)).IsEqualTo(raw.SQLITE_DONE);
        await Assert.That(db.All).IsEqualTo(told);
    }

    // ---- the values

    // twice is computed and stored; city and rank came later, so the first row doesn't hold them
    private static Told Valued(string kind)
    {
        var db = new Told();
        db.Do($"""
            create table t(id integer primary key, name text, price real, n integer, twice integer as (n*2) stored, tag blob){kind};
            insert into t(id,name,price,n,tag) values(1,'a',5,'7',x'01');
            alter table t add column city text default 'RVK';
            alter table t add column rank integer default 3;
            """);
        db.Listen();
        return db;
    }

    [Test]
    [Arguments("", "update t set name='b'")]
    [Arguments(" without rowid", "update t set name='b'")]
    [Arguments("", "update t set price=6, n='8'")]
    [Arguments(" without rowid", "update t set price=6, n='8'")]
    [Arguments("", "update t set price='abc', n='abc'")]
    [Arguments("", "update t set id=9")]
    [Arguments(" without rowid", "update t set id=9")]
    [Arguments("", "delete from t")]
    [Arguments(" without rowid", "delete from t")]
    public async Task ARowThatChangesOrGoes_HasTheValuesASelectGives_BeforeAndAfter(string kind, string sql)
    {
        using var db = Valued(kind);
        var before = Table(db);
        await Assert.That(before).IsEqualTo("1 'a' 5.0 7 14 '01' 'RVK' 3");

        await Assert.That(db.Run(sql)).IsEqualTo(raw.SQLITE_DONE);
        await Assert.That(Told.Said(db.Row.Single().Old)).IsEqualTo(before);
        await Assert.That(Told.Said(db.Row.Single().New)).IsEqualTo(sql.StartsWith("delete") ? "-" : Table(db));
    }

    /// <summary>DOESN'T HOLD: a whole number put into a <c>real</c> column is told as a whole number by the insert, where a select gives
    /// 5.0. The rest of the row is as the select gives it.</summary>
    [Test]
    [Arguments("")]
    [Arguments(" without rowid")]
    public async Task ANewRow_HasTheValuesASelectGives_ButAWholeNumberInARealColumnIsAnInteger(string kind)
    {
        using var db = Valued(kind);
        db.Do("delete from t");
        db.Row.Clear();

        db.Run("insert into t(id,name,price,n) values(2,'x',5,'12')");
        await Assert.That(Table(db)).IsEqualTo("2 'x' 5.0 12 24 empty 'RVK' 3");
        await Assert.That(Told.Said(db.Row.Single().New)).IsEqualTo("2 'x' 5 12 24 empty 'RVK' 3");

        db.Row.Clear();
        db.Run("insert into t(id,name,price,n) values(3,'x',5.5,'abc')");
        await Assert.That(Told.Said(db.Row.Single().New)).IsEqualTo("3 'x' 5.5 'abc' 0 empty 'RVK' 3");
    }

    /// <summary>DOESN'T HOLD: the same for a <c>real</c> column added later, whose default is a whole number, in a row that was there
    /// before it: an integer until the row is written again.</summary>
    [Test]
    [Arguments("")]
    [Arguments(" without rowid")]
    public async Task ARealColumnAddedLater_WithAWholeNumberAsItsDefault_IsAnIntegerInARowFromBefore(string kind)
    {
        using var db = new Told();
        db.Do($"create table t(id integer primary key, name text){kind}; insert into t values(1,'a'); alter table t add column weight real default 5");
        db.Listen();
        await Assert.That(Table(db)).IsEqualTo("1 'a' 5.0");

        db.Run("update t set name='b'");
        db.Run("update t set name='c'");
        await Assert.That(db.All).IsEqualTo("update t: 1 'a' 5 => 1 'b' 5.0\nupdate t: 1 'b' 5.0 => 1 'c' 5.0");
    }

    /// <summary>DOESN'T HOLD: a computed column that isn't stored has no value, only the code for "out of range", before and after.
    /// The columns behind it keep their place.</summary>
    [Test]
    [Arguments("")]
    [Arguments(" without rowid")]
    public async Task AComputedColumnThatIsNotStored_HasNoValue(string kind)
    {
        using var db = new Told();
        db.Do($"create table t(id integer primary key, half real as (n/2.0) virtual, n integer, name text){kind}; insert into t values(1,7,'a')");
        db.Listen();

        db.Run("update t set n=8");
        await Assert.That(Table(db)).IsEqualTo("1 4.0 8 'a'");
        await Assert.That(db.Row.Single().Old![1]).IsEqualTo(new NotGiven(OutOfRange));
        await Assert.That(db.Row.Single().New![1]).IsEqualTo(new NotGiven(OutOfRange));
        await Assert.That(db.All).IsEqualTo("update t: 1 <25> 7 'a' => 1 <25> 8 'a'");
    }

    // ---- a statement that fails on its third row

    /// <summary>What was told is undone when the statement's transaction isn't asked to be saved: the commit hook tells the two apart,
    /// where the code alone doesn't (<c>or fail</c> keeps its first two rows and ends with the same code).</summary>
    [Test]
    [Arguments("", Unique, 0, "100 'taken'")]
    [Arguments(" or rollback", Unique, 0, "100 'taken'")]
    [Arguments(" or fail", Unique, 1, "1 'a' | 2 'b' | 100 'taken'")]
    public async Task AStatementThatFailsOnItsThirdRow_ToldOfTheFirstTwo(string how, int code, int asked, string left)
    {
        using var db = new Told();
        db.Do("""
            create table s(id integer primary key, name text); insert into s values(1,'a'),(2,'b'),(3,'taken'),(4,'d');
            create table t(id integer primary key, name text unique); insert into t values(100,'taken');
            """);
        db.Listen();
        var commits = 0;
        delegate_commit commit = _ => { commits++; return 0; };
        raw.sqlite3_commit_hook(db.Handle, commit, null);

        await Assert.That(db.Run($"insert{how} into t select id,name from s order by id")).IsEqualTo(code);
        await Assert.That(db.All).IsEqualTo("insert t: - => 1 'a'\ninsert t: - => 2 'b'");
        await Assert.That(Table(db)).IsEqualTo(left);
        await Assert.That(commits).IsEqualTo(asked);
        GC.KeepAlive(commit);
    }

    /// <summary>In a transaction no commit is asked for at the statement's end; how many rows it says it changed tells the two apart.</summary>
    [Test]
    [Arguments("", 0, "100 'taken'")]
    [Arguments(" or fail", 2, "1 'a' | 2 'b' | 100 'taken'")]
    public async Task InATransaction_TheCountOfChangedRowsTellsWhatIsUndone(string how, int changed, string left)
    {
        using var db = new Told();
        db.Do("create table t(id integer primary key, name text unique); insert into t values(100,'taken')");
        db.Listen();
        db.Do("begin");
        await Assert.That(db.Run($"insert{how} into t values(1,'a'),(2,'b'),(3,'taken')")).IsEqualTo(Unique);
        await Assert.That(raw.sqlite3_changes(db.Handle)).IsEqualTo(changed);
        await Assert.That(db.Row.Count).IsEqualTo(2);
        db.Do("commit");
        await Assert.That(Table(db)).IsEqualTo(left);
    }

    /// <summary>A foreign key is judged at the statement's end, so every row was told of, and none is kept.</summary>
    [Test]
    public async Task AStatementThatFailsAtItsEnd_ToldOfEveryRow()
    {
        using var db = new Told();
        db.Do("create table u(id integer primary key); create table t(id integer primary key, u integer references u(id)); insert into u values(1)");
        db.Listen();
        await Assert.That(db.Run("insert into t values(1,1),(2,1),(3,9)")).IsEqualTo(ForeignKey);
        await Assert.That(db.Row.Count).IsEqualTo(3);
        await Assert.That(Table(db)).IsEqualTo("");
    }

    // ---- a commit hook that says no

    [Test]
    [Arguments("update t set name='z'", false)]
    [Arguments("insert into t values(3,'c')", false)]
    [Arguments("delete from t", false)]
    [Arguments("update t set name='z' returning id", false)]
    [Arguments("update t set name='z' where id=77", false)]
    [Arguments("update t set name='z'", true)]
    [Arguments("delete from t", true)]
    public async Task ACommitHookThatSaysNo_SavesNothing_AndTheStatementEndsWithItsCode(string sql, bool onDisk)
    {
        var folder = System.IO.Directory.CreateTempSubdirectory("preupdate");
        try
        {
            using var db = new Told(onDisk ? System.IO.Path.Combine(folder.FullName, "t.sqlite") : ":memory:");
            db.Do("create table t(id integer primary key, name text); insert into t values(1,'a'),(2,'b')");
            db.Listen();
            var no = 1;
            delegate_commit commit = _ => no;
            raw.sqlite3_commit_hook(db.Handle, commit, null);

            await Assert.That(db.Run(sql)).IsEqualTo(CommitHook);
            await Assert.That(raw.sqlite3_get_autocommit(db.Handle)).IsEqualTo(1);
            await Assert.That(Table(db)).IsEqualTo("1 'a' | 2 'b'");

            no = 0;
            await Assert.That(db.Run("update t set name='y' where id=1")).IsEqualTo(raw.SQLITE_DONE);
            await Assert.That(Table(db)).IsEqualTo("1 'y' | 2 'b'");
            GC.KeepAlive(commit);
        }
        finally { folder.Delete(recursive: true); }
    }

    // ---- both hooks at once

    [Test]
    [Arguments("update t set name='x' where id=1", "update t: 1 'a' => 1 'x'", "23 t 1")]
    [Arguments("insert or replace into t values(5,'b')", "delete t: 2 'b' => -\ninsert t: - => 5 'b'", "18 t 5")]
    [Arguments("insert into w values(1,'a')", "insert w: - => 1 'a'", "")]
    [Arguments("delete from t", "delete t: 1 'a' => -\ndelete t: 2 'b' => -", "9 t 1, 9 t 2")]
    public async Task WithTheUpdateHookToo_BothAreTold_AndTheUpdateHookOfLess(string sql, string told, string updated)
    {
        using var db = new Told();
        db.Do("create table t(id integer primary key, name text unique); create table w(id integer primary key, name text) without rowid; insert into t values(1,'a'),(2,'b')");
        var update = new List<string>();
        strdelegate_update each = (_, act, _, table, id) => update.Add($"{act} {table} {id}");
        raw.sqlite3_update_hook(db.Handle, each, null);
        db.Listen();

        db.Run(sql);
        await Assert.That(db.All).IsEqualTo(told);
        await Assert.That(string.Join(", ", update)).IsEqualTo(updated);
        GC.KeepAlive(each);
    }

    // ---- what it costs

    /// <summary>Prints the time and the bytes .NET allocates of one update, with no hook, with one that does nothing, and with one that
    /// reads each value before and after. Only the bytes are held: a hook that does nothing allocates none for its rows.</summary>
    [Test, NotInParallel]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WhatAnUpdateCosts(bool onDisk)
    {
        var folder = System.IO.Directory.CreateTempSubdirectory("preupdate");
        try
        {
            using var db = new Told(onDisk ? System.IO.Path.Combine(folder.FullName, "t.sqlite") : ":memory:");
            db.Do("""
                create table t(id integer primary key, name text, price real, n integer, city text);
                with recursive i(x) as (select 1 union all select x+1 from i where x<10000) insert into t select x,'name '||x,x/2.0,x,'Reykjavik' from i;
                """);
            using var one = db.Prepared("update t set n=n+1 where id=5000");
            using var all = db.Prepared("update t set n=n+1");
            var (oneBytes, allBytes) = (new long[3], new long[3]);
            var ways = new (string Name, Action Set)[] { ("no hook", db.Stop), ("does nothing", db.Hear), ("reads all", db.Listen) };
            var times = ways.Select(_ => (One: new List<double>(), All: new List<double>())).ToArray();

            for (var round = 0; round < 22; round++)
                for (var way = 0; way < ways.Length; way++)
                {
                    ways[way].Set();
                    var (ms, bytes) = Cost(one, 200);
                    var (allMs, allB) = Cost(all, 1);
                    if (round < 2) continue; // the first ones compile
                    times[way].One.Add(ms * 1000 / 200);
                    times[way].All.Add(allMs);
                    (oneBytes[way], allBytes[way]) = (bytes / 200, allB);
                }

            for (var way = 0; way < ways.Length; way++)
                Console.WriteLine($"{(onDisk ? "file" : "memory")}, {ways[way].Name}: 1 row {Middle(times[way].One):0.0} us, {oneBytes[way]:N0} bytes; 10,000 rows {Middle(times[way].All):0.0} ms, {allBytes[way]:N0} bytes");

            await Assert.That(allBytes[0]).IsLessThan(1_000);
            await Assert.That(allBytes[1]).IsLessThan(1_000);
            await Assert.That(allBytes[2]).IsGreaterThan(1_000_000);

            (double Ms, long Bytes) Cost(sqlite3_stmt statement, int times)
            {
                db.Row.Clear();
                var before = GC.GetAllocatedBytesForCurrentThread();
                var start = Stopwatch.GetTimestamp();
                for (var i = 0; i < times; i++) db.Run(statement);
                return (Stopwatch.GetElapsedTime(start).TotalMilliseconds, GC.GetAllocatedBytesForCurrentThread() - before);
            }
        }
        finally { folder.Delete(recursive: true); }

        static double Middle(List<double> each) => each.Order().ElementAt(each.Count / 2);
    }
}
