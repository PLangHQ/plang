using allow = global::app.module.db.code.sqlite.allow;
using connection = global::app.module.db.code.sqlite.connection.@this;
using database = global::app.module.db.code.sqlite.@this;
using raw = SQLitePCL.raw;

namespace PLang.Tests.App.Modules.db;

/// <summary>
/// A connection from the pool: one holder's until it's disposed, and dead to that holder after. Where its database lies,
/// how a statement on it is stopped, and whose turn it is to write.
/// </summary>
public class SqlConnectionTests
{
    // disposed twice, with somebody else taking it in between: the second dispose is nobody's, so the next one who takes
    // gets another, and the one who let it go can't run a thing on it
    [Test] public async Task AConnectionDisposedTwice_HasOneHolder()
    {
        await using var opened = await Opened.Memory();
        var database = opened.Database;

        var first = await database.connection.Take(opened.User);
        first.Dispose();
        var second = await database.connection.Take(opened.User);
        first.Dispose();
        var third = await database.connection.Take(opened.User);

        await Assert.That(ReferenceEquals(Opened.Handle(second), Opened.Handle(third))).IsFalse();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(async () => await opened.Run(first, "select 1 as one")).Throws<ObjectDisposedException>();
        await (await opened.Run(second, "select 1 as one")).IsSuccess();
        await (await opened.Run(third, "select 1 as one")).IsSuccess();
    }

    // from many threads, each disposing twice: SQLite's connection is never two holders' at once
    [Test] public async Task ManyThatTakeAndGiveBack_NeverShareOne()
    {
        await using var opened = await Opened.Memory();
        var held = new System.Collections.Concurrent.ConcurrentDictionary<object, int>(ReferenceEqualityComparer.Instance);
        var shared = 0;

        await Task.WhenAll(Enumerable.Range(0, 8).Select(who => Task.Run(async () =>
        {
            for (var i = 0; i < 300; i++)
            {
                var connection = await opened.Database.connection.Take(opened.User);
                var handle = Opened.Handle(connection);
                if (!held.TryAdd(handle, who)) Interlocked.Increment(ref shared);
                await (await opened.Run(connection, "select @who as who", ("who", (long)who))).IsSuccess();
                held.TryRemove(handle, out _);
                connection.Dispose();
                connection.Dispose();
            }
        })));

        await Assert.That(shared).IsEqualTo(0);
    }

    // ---- in a file

    [Test] public async Task ADatabaseThatIsntThere_IsAnError_AndIsntMade()
    {
        await using var opened = await Opened.Memory();
        // the folder is there, so nothing but the leave it opens with keeps SQLite from making the file
        System.IO.Directory.CreateDirectory(opened.At(""));
        using var database = new database(await opened.Asked("shop.sqlite"), false, opened.User, new global::app.module.db.code.sqlite.id.@this());

        var error = await Assert.That(async () => await database.connection.Take(opened.User)).Throws<global::app.error.AppException>();

        await Assert.That(error!.Error.Key).IsEqualTo("DatabaseMissing");
        await Assert.That(error.Error.Message).Contains("shop.sqlite");
        await Assert.That(System.IO.File.Exists(opened.At("shop.sqlite"))).IsFalse();
    }

    [Test] public async Task ADatabaseThatIsMade_IsInWal_InAFolderThatIsItsOwners()
    {
        await using var opened = await Opened.File();
        using (var connection = await opened.Database.connection.Take(opened.User))
        {
            await (await opened.Run(connection, "create table product(name text)")).IsSuccess();
            await (await opened.Run(connection, "insert into product values ('hat')")).IsSuccess();
            await Assert.That(await opened.Cell(connection, "pragma journal_mode")).IsEqualTo("wal");
        }
        await Assert.That(System.IO.File.Exists(opened.At("sub/shop.sqlite-wal"))).IsTrue();
        if (!OperatingSystem.IsWindows())
            await Assert.That(System.IO.File.GetUnixFileMode(opened.At("sub"))).IsEqualTo((System.IO.UnixFileMode)0b111_000_000);

        // made again it is left as it is, and another reads what is in it
        using var other = new database(await opened.Asked("sub/shop.sqlite"), false, opened.User, new global::app.module.db.code.sqlite.id.@this());
        await other.Make(opened.User);
        using var reader = await other.connection.Take(opened.User);
        await Assert.That(await opened.Cell(reader, "select name from product")).IsEqualTo("hat");
    }

    // a folder that is there may be the app's own, with more in it than the database
    [Test] public async Task AFolderThatIsThere_IsLeftAsItIs()
    {
        if (OperatingSystem.IsWindows()) return;
        await using var opened = await Opened.Memory();
        const System.IO.UnixFileMode mode = (System.IO.UnixFileMode)0b111_101_101;
        System.IO.Directory.CreateDirectory(opened.At("sub"), mode);
        System.IO.File.SetUnixFileMode(opened.At("sub"), mode);
        using var database = new database(await opened.Asked("sub/shop.sqlite"), false, opened.User, new global::app.module.db.code.sqlite.id.@this());

        await database.Make(opened.User);

        await Assert.That(System.IO.File.Exists(opened.At("sub/shop.sqlite"))).IsTrue();
        await Assert.That(System.IO.File.GetUnixFileMode(opened.At("sub"))).IsEqualTo(mode);
    }

    // SQLite takes its journal away when the last connection closes: one that comes back to a pool that is gone does
    [Test] public async Task AConnectionThatComesBackToAPoolThatIsGone_IsClosed()
    {
        await using var opened = await Opened.File();
        var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table product(name text)")).IsSuccess();

        opened.Database.Dispose();
        await Assert.That(System.IO.File.Exists(opened.At("sub/shop.sqlite-wal"))).IsTrue();
        await Assert.That(Asked()).IsNotNull();
        connection.Dispose();

        await Assert.That(System.IO.File.Exists(opened.At("sub/shop.sqlite-wal"))).IsFalse();
        // and with the last of them the one that is only asked about the file
        await Assert.That(Asked()).IsNull();

        object? Asked() => Opened.Field(Opened.Field(opened.Database, "_medium")!, "_connection");
    }

    // what the connection shuts out it shuts out of a file too
    [Test] public async Task ADatabaseInAFile_ShutsOutWhatOneInMemoryDoes()
    {
        await using var opened = await Opened.File();
        using var connection = await opened.Database.connection.Take(opened.User);
        var handle = (SQLitePCL.sqlite3)Opened.Field(Opened.Handle(connection), "_handle")!;

        await (await opened.Run(connection, $"attach database '{opened.At("other.sqlite")}' as other")).IsFailure();
        await Assert.That(System.IO.File.Exists(opened.At("other.sqlite"))).IsFalse();
        await Assert.That($"extensions {Setting(raw.SQLITE_DBCONFIG_ENABLE_LOAD_EXTENSION)}, defensive {Setting(raw.SQLITE_DBCONFIG_DEFENSIVE)}, "
            + $"trusted {Setting(raw.SQLITE_DBCONFIG_TRUSTED_SCHEMA)}, foreign keys {Setting(raw.SQLITE_DBCONFIG_ENABLE_FKEY)}")
            .IsEqualTo("extensions 0, defensive 1, trusted 0, foreign keys 1");
        await Assert.That((await connection.Run("create table product(name text)", null, new allow.select(), opened.User)).Error!.Key).IsEqualTo("SqlRefused");

        int Setting(int code) => raw.sqlite3_db_config(handle, code, -1, out int now) == raw.SQLITE_OK ? now : -1;
    }

    // the gate said yes to the file, and what stands there when SQLite is to open it is a link out of the app: each of
    // the four names SQLite opens
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("")]
    [Arguments("-wal")]
    [Arguments("-shm")]
    [Arguments("-journal")]
    public async Task AFileThatBecameALink_IsNotOpened(string suffix)
    {
        await using var opened = await Opened.File();
        using (var connection = await opened.Database.connection.Take(opened.User))
            await (await opened.Run(connection, "create table product(name text)")).IsSuccess();
        var place = await opened.Asked("sub/shop.sqlite");
        using var database = new database(place, false, opened.User, new global::app.module.db.code.sqlite.id.@this());
        // asked about, and opened once; the file itself isn't, since one that has it open says that it isn't there any more
        if (suffix != "") (await database.connection.Take(opened.User)).Dispose();
        using var held = suffix != "" ? await database.connection.Take(opened.User) : null;
        var file = opened.At("sub/shop.sqlite" + suffix);
        var outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-db-outside-" + System.Guid.NewGuid().ToString("N")[..8]);
        await System.IO.File.WriteAllTextAsync(outside, "outside");
        System.IO.File.Delete(file);
        System.IO.File.CreateSymbolicLink(file, outside);

        // the look's own answer, not SQLite's: it is never handed the name
        var stopped = await Assert.That(async () => await database.connection.Take(opened.User)).Throws<global::app.error.AppException>();
        await Assert.That(stopped!.Error.Key).IsEqualTo(place.Moved.Key);

        await Assert.That(await System.IO.File.ReadAllTextAsync(outside)).IsEqualTo("outside");
        System.IO.File.Delete(outside);
    }

    // the name became a link since the gate judged it, to one in the app where nothing is, which the gate has nothing against:
    // SQLite would make the database there
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)] public async Task ANameThatBecameALink_IsNotMadeWhereItLeads()
    {
        await using var opened = await Opened.Memory();
        System.IO.Directory.CreateDirectory(opened.At("sub"));
        var place = await opened.Asked("sub/shop.sqlite");
        using var database = new database(place, false, opened.User, new global::app.module.db.code.sqlite.id.@this());
        var other = opened.At("sub/other.sqlite");
        System.IO.File.CreateSymbolicLink(opened.At("sub/shop.sqlite"), other);

        var stopped = await Assert.That(async () => await database.Make(opened.User)).Throws<global::app.error.AppException>();

        await Assert.That(stopped!.Error.Key).IsEqualTo(place.Moved.Key);
        await Assert.That(System.IO.File.Exists(other)).IsFalse();
    }

    // a link the gate has nothing against, since it leads to a file of the app's: the database would write in that file
    [Test]
    [Arguments("-wal")]
    [Arguments("-shm")]
    [Arguments("-journal")]
    public async Task AFileBesideIt_ThatIsALinkInsideTheApp_StopsTheOpen(string suffix)
    {
        await using var opened = await Opened.File();
        var other = opened.At("note.txt");
        await System.IO.File.WriteAllTextAsync(other, "a note");
        var file = opened.At("sub/shop.sqlite" + suffix);
        System.IO.File.Delete(file);
        System.IO.File.CreateSymbolicLink(file, other);
        using var database = new database(await opened.Asked("sub/shop.sqlite"), false, opened.User, new global::app.module.db.code.sqlite.id.@this());

        var stopped = await Assert.That(async () => await database.connection.Take(opened.User)).Throws<global::app.error.AppException>();

        await Assert.That(stopped!.Error.Key).IsEqualTo("DatabaseLinked");
        await Assert.That(await System.IO.File.ReadAllTextAsync(other)).IsEqualTo("a note");
    }

    // ---- a statement that is stopped

    // numbers that take SQLite seconds, but end: a statement nothing stops makes its test red, and never hangs it
    private static string Long(int count) => $"with recursive n(x) as (select 1 union all select x + 1 from n limit {count})";
    private const int Seconds = 50_000_000;

    [Test]
    [Arguments("select count(*) as many from n")]
    [Arguments("select max(x) as most from n")]
    public async Task AStatementThatRunsOn_IsStopped_AndTheNextOneWorks(string sql)
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        using var limit = new CancellationTokenSource(100);
        using var run = opened.User.Child(opened.App.actor.list.User, limit.Token);

        var began = System.Diagnostics.Stopwatch.StartNew();
        var stopped = await connection.Run($"{Long(Seconds)} {sql}", null, new allow.select(), run);

        await Assert.That(stopped.Error?.Key).IsEqualTo("Cancelled");
        await Assert.That(began.ElapsedMilliseconds).IsLessThan(5000);
        await Assert.That(await opened.Cell(connection, "select 1 as one")).IsEqualTo(1L);
    }

    // only what the run asked for is stopped: a select half read on the same connection goes on
    [Test] public async Task AStatementThatIsStopped_LeavesTheHalfReadOneBesideItWhole()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        var rows = await opened.Rows(connection, $"{Opened.Numbers} select x from n limit 1000");
        await Assert.That(rows.At(2, opened.User)).IsNotNull();
        using var limit = new CancellationTokenSource(100);
        using var run = opened.User.Child(opened.App.actor.list.User, limit.Token);

        var stopped = await connection.Run($"{Long(Seconds)} select count(*) as many from n", null, new allow.select(), run);

        await Assert.That(stopped.Error?.Key).IsEqualTo("Cancelled");
        await Assert.That(rows.CountRaw).IsEqualTo(1000);
    }

    // a change that is stopped has changed nothing
    [Test] public async Task AChangeThatIsStopped_ChangedNothing()
    {
        await using var opened = await Opened.File();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table product(id integer primary key)")).IsSuccess();
        using var limit = new CancellationTokenSource(100);
        using var run = opened.User.Child(opened.App.actor.list.User, limit.Token);

        var stopped = await connection.Run($"insert into product {Long(5_000_000)} select x from n", null, new Opened.everything(), run);

        await Assert.That(stopped.Error?.Key).IsEqualTo("Cancelled");
        await Assert.That(await opened.Cell(connection, "select count(*) as many from product")).IsEqualTo(0L);
    }

    // rows asked for after the run was stopped: the ones that were read are there, and then its error, every time
    [Test] public async Task RowsAskedForAfterTheRunIsStopped_GiveItsError()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        using var limit = new CancellationTokenSource();
        using var run = opened.User.Child(opened.App.actor.list.User, limit.Token);
        var rows = await Opened.Table(await connection.Run($"{Opened.Numbers} select x from n", null, new allow.select(), run));
        await Assert.That(rows.At(2, opened.User)).IsNotNull();

        limit.Cancel();

        for (var i = 0; i < 2; i++)
            await Assert.That((await Assert.That(() => rows.At(3, opened.User)).Throws<global::app.error.AppException>())!.Error.Key).IsEqualTo("Cancelled");
        await Assert.That(rows.At(2, opened.User)).IsNotNull();
        await Assert.That(await opened.Cell(connection, "select 1 as one")).IsEqualTo(1L);
    }

    // ---- one writes at a time

    // who writes waits for its turn, however long the one before it takes; who only reads doesn't
    [Test] public async Task AWriter_WaitsForItsTurn()
    {
        await using var opened = await Opened.Memory();
        using var connection = await opened.Database.connection.Take(opened.User);
        using var reader = await opened.Database.connection.Take(opened.User);
        var turn = (SemaphoreSlim)Opened.Field(opened.Database.connection, "_turn")!;
        await turn.WaitAsync();

        var write = opened.Run(connection, "create table product(id integer)");
        await Assert.That(write.IsCompleted).IsFalse();
        await Assert.That(await opened.Cell(reader, "select 1 as one")).IsEqualTo(1L);
        await Assert.That(write.IsCompleted).IsFalse();

        turn.Release();
        await (await write).IsSuccess();
    }

    [Test]
    [Arguments("memory")]
    [Arguments("file")]
    public async Task ManyThatWriteAtOnce_AllDo(string medium)
    {
        await using var opened = await Opened.In(medium);
        using var first = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(first, "create table product(id integer primary key)")).IsSuccess();

        var answers = await Task.WhenAll(Enumerable.Range(0, 200).Select(_ => Task.Run(async () =>
        {
            using var connection = await opened.Database.connection.Take(opened.User);
            return await opened.Run(connection, "insert into product default values");
        })));

        await Assert.That(string.Join(" | ", answers.Where(answer => !answer.Success).Select(answer => answer.Error!.Key))).IsEqualTo("");
        await Assert.That(await opened.Cell(first, "select count(*) as many from product")).IsEqualTo(200L);
    }

    // another program is writing: every one that waits hands its thread back at once, and they all go on when it's done
    [Test] public async Task ThoseWhoWaitToWrite_HoldNoThread()
    {
        await using var opened = await Opened.File();
        using var first = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(first, "create table product(id integer primary key)")).IsSuccess();
        using var other = new Other(opened.At("sub/shop.sqlite"));
        other.Do("begin immediate");
        var connections = new List<connection>();
        for (var i = 0; i < 15; i++) connections.Add(await opened.Database.connection.Take(opened.User));

        // all from this one thread: one that held it would stop here
        var began = System.Diagnostics.Stopwatch.StartNew();
        var waiting = connections.Select(connection => opened.Run(connection, "insert into product default values")).ToList();
        await Assert.That(began.ElapsedMilliseconds).IsLessThan(1000);
        await Assert.That(waiting.Any(answer => answer.IsCompleted)).IsFalse();

        // who only reads doesn't wait
        await Assert.That(await opened.Cell(first, "select count(*) as many from product")).IsEqualTo(0L);
        other.Do("commit");
        foreach (var answer in await Task.WhenAll(waiting)) await answer.IsSuccess();
        await Assert.That(await opened.Cell(first, "select count(*) as many from product")).IsEqualTo(15L);
        foreach (var connection in connections) connection.Dispose();
    }

    // one that waits stops waiting when its run is stopped, and one nobody lets in gives up in the end
    [Test] public async Task WhoWaitsToWrite_StopsWithItsRun_AndGivesUpInTheEnd()
    {
        await using var opened = await Opened.File();
        using var connection = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(connection, "create table product(id integer primary key)")).IsSuccess();
        using var other = new Other(opened.At("sub/shop.sqlite"));
        other.Do("begin immediate");
        using var limit = new CancellationTokenSource(100);
        using var run = opened.User.Child(opened.App.actor.list.User, limit.Token);

        var stopped = await connection.Run("insert into product default values", null, new Opened.everything(), run);
        await Assert.That(stopped.Error!.Key).IsEqualTo("Cancelled");

        var busy = await opened.Run(connection, "insert into product default values");
        await Assert.That(busy.Error!.Key).IsEqualTo("DatabaseBusy");

        other.Do("rollback");
        await (await opened.Run(connection, "insert into product default values")).IsSuccess();
    }

    // in memory a reader has no view of its own: one connection's half read answer is read to its end when another writes
    [Test]
    [Arguments("memory")]
    [Arguments("file")]
    public async Task ARowThatIsWrittenBesideAnOpenAnswer_IsntInIt(string medium)
    {
        await using var opened = await Opened.In(medium);
        using var reader = await opened.Database.connection.Take(opened.User);
        using var writer = await opened.Database.connection.Take(opened.User);
        await (await opened.Run(reader, $"create table product as {Opened.Numbers} select x as id, 1 as price from n limit 1000")).IsSuccess();
        var rows = await opened.Rows(reader, "select id, price from product");

        await (await opened.Run(writer, "update product set price = 2")).IsSuccess();

        await Assert.That(rows.CountRaw).IsEqualTo(1000);
        await Assert.That(rows.Items(opened.User).All(row => ((global::app.type.item.dict.@this)row.Peek()).Stored("price") is 1L)).IsTrue();
        await Assert.That(await opened.Cell(reader, "select sum(price) as all_of_it from product")).IsEqualTo(2000L);
    }

    // another program with the same file open, as SQLite knows it
    private sealed class Other : IDisposable
    {
        private readonly SQLitePCL.sqlite3 _handle;
        internal Other(string file) => raw.sqlite3_open_v2(file, out _handle, raw.SQLITE_OPEN_READWRITE, null);

        internal void Do(string sql)
        {
            if (raw.sqlite3_exec(_handle, sql) != raw.SQLITE_OK) throw new InvalidOperationException(raw.sqlite3_errmsg(_handle).utf8_to_string());
        }

        public void Dispose() => raw.sqlite3_close_v2(_handle);
    }
}
