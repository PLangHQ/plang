namespace PLang.Tests.App.Settings;

/// An app's in-memory store is its own: named by the store, not by the app's id (which a folder's app.pr may give two
/// apps alike), and, until something writes to it, it holds nothing — so a read answers empty without opening SQLite.
public class InMemoryStoreTests
{
    [Test]
    public async Task TwoAppsWithOneId_ShareNoStore()
    {
        await using var one = global::PLang.Tests.Parent.App("/inmemory/one").Testing();
        await using var two = global::PLang.Tests.Parent.App("/inmemory/two").Testing();
        // as a folder's app.pr gives two apps of it the same id
        two.Id = one.Id;
        var text = one.type.list[typeof(global::app.type.item.text.@this)];

        await (await one.store.Set("probe", "key", new global::app.data.@this("key", new global::app.type.item.text.@this("one's", text), context: one.actor.list.System.Context))).IsSuccess();
        var read = await two.store.Get<global::app.type.item.text.@this>("probe", "key");

        await Assert.That(await read.Value()).IsNull().Because("the second app's store is its own");
    }

    // In one test, apps on one folder share its stores, as they share .data on disk: what the first stored the second
    // reads, and it is the same identity — though the first has ended before the second opens them.
    [Test]
    public async Task TwoSubApps_OnOneFolder_InOneTest_ShareItsStores()
    {
        await using var test = await global::PLang.Tests.Parent.App("/inmemory/test").OneTest();
        var folder = test.filesystem.root.Absolute + "/b";
        string first;
        await using (var one = test.actor.list.User.Sub(folder))
        {
            var text = one.type.list[typeof(global::app.type.item.text.@this)];
            await (await one.store.Set("probe", "key", new global::app.data.@this("key", new global::app.type.item.text.@this("one's", text), context: one.actor.list.System.Context))).IsSuccess();
            first = (await one.Identity()).PublicKey;
        }
        await using var two = test.actor.list.User.Sub(folder);

        var read = await two.store.Get<global::app.type.item.text.@this>("probe", "key");

        await Assert.That((await read.Value())?.ToString()).IsEqualTo("one's");
        await Assert.That((await two.Identity()).PublicKey).IsEqualTo(first);
    }

    // Two tests on one folder share nothing: each test's stores are its own
    [Test]
    public async Task TwoTests_OnOneFolder_ShareNoStore()
    {
        await using var one = await global::PLang.Tests.Parent.App("/inmemory/same").OneTest();
        await using var two = await global::PLang.Tests.Parent.App("/inmemory/same").OneTest();
        var text = one.type.list[typeof(global::app.type.item.text.@this)];

        await (await one.store.Set("probe", "key", new global::app.data.@this("key", new global::app.type.item.text.@this("one's", text), context: one.actor.list.System.Context))).IsSuccess();
        var read = await two.store.Get<global::app.type.item.text.@this>("probe", "key");

        await Assert.That(await read.Value()).IsNull().Because("the second test's store is its own");
        await Assert.That((await two.Identity()).PublicKey).IsNotEqualTo((await one.Identity()).PublicKey);
    }

    // A testing that holds no one test (the C# fixture's, a run's root) is no test's: two apps made under it on one folder
    // keep a store each, as before
    [Test]
    public async Task TwoFixtureApps_OnOneFolder_ShareNoStore()
    {
        await using var one = global::PLang.Tests.Parent.App("/test");
        await using var two = global::PLang.Tests.Parent.App("/test");
        var text = one.type.list[typeof(global::app.type.item.text.@this)];

        await (await one.store.Set("probe", "key", new global::app.data.@this("key", new global::app.type.item.text.@this("one's", text), context: one.actor.list.System.Context))).IsSuccess();
        var read = await two.store.Get<global::app.type.item.text.@this>("probe", "key");

        await Assert.That(await read.Value()).IsNull().Because("a fixture's testing holds no test's stores");
    }

    [Test]
    public async Task ABlankStoresRead_OpensNoDatabase()
    {
        var context = global::PLang.Tests.Parent.Actor.Context;
        static long Bytes(System.Func<System.Threading.Tasks.Task> read)
        {
            read().GetAwaiter().GetResult();
            var from = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 20; i++) read().GetAwaiter().GetResult();
            return (System.GC.GetAllocatedBytesForCurrentThread() - from) / 20;
        }

        var born = Bytes(async () =>
        {
            using var store = new global::app.store.sqlite.@this(null, true, context);
            await store.Get<global::app.type.item.text.@this>("probe", "key");
        });

        await Assert.That(born).IsLessThan(5_000L).Because("a read of a store nothing wrote opens no database");
    }

    // The store's database in a test, by the connection string it opened: its name and how it pools
    private static string Opened(global::app.@this app)
        => ((System.Threading.Tasks.Task<string>)typeof(global::app.store.sqlite.@this)
            .GetField("_opened", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(app.store)!).Result;

    // Whether the in-memory database called as opened still holds the table: a connection of its own, unpooled, reaches
    // it while anything holds it open
    private static bool Holds(string opened, string table)
    {
        var name = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(opened).DataSource;
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
        {
            DataSource = name, Mode = Microsoft.Data.Sqlite.SqliteOpenMode.Memory,
            Cache = Microsoft.Data.Sqlite.SqliteCacheMode.Shared, Pooling = false
        }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = $name";
        command.Parameters.AddWithValue("$name", table);
        return (long)command.ExecuteScalar()! > 0;
    }

    // A test's database is never pooled: a pooled connection closed goes back to its pool open, so the database would
    // outlive the test that held it
    [Test]
    public async Task ATestsDatabase_IsNeverPooled_SoItEndsWithItsTest()
    {
        var test = await global::PLang.Tests.Parent.App("/inmemory/pooled").OneTest();
        var text = test.type.list[typeof(global::app.type.item.text.@this)];
        await (await test.store.Set("probe", "key", new global::app.data.@this("key", new global::app.type.item.text.@this("held", text), context: test.actor.list.System.Context))).IsSuccess();
        var opened = Opened(test);

        await Assert.That(opened).Contains("Pooling=False");
        await test.DisposeAsync();
        await Assert.That(Holds(opened, "probe")).IsFalse().Because("the test ended, and no pooled connection keeps its database");
    }

    // A disposed app ends its testing: the databases its test's apps kept in memory are gone
    [Test]
    public async Task ADisposedApp_EndsItsTest_ItsDatabasesGo()
    {
        var test = await global::PLang.Tests.Parent.App("/inmemory/disposed").OneTest();
        var text = test.type.list[typeof(global::app.type.item.text.@this)];
        await (await test.store.Set("probe", "key", new global::app.data.@this("key", new global::app.type.item.text.@this("held", text), context: test.actor.list.System.Context))).IsSuccess();
        var opened = Opened(test);
        await Assert.That(Holds(opened, "probe")).IsTrue();

        await test.DisposeAsync();

        await Assert.That(Holds(opened, "probe")).IsFalse();
    }

    // An open that fails is not kept: the next asker opens again
    [Test]
    public async Task AFailedOpen_IsNotKept_TheNextAskerOpens()
    {
        await using var test = await global::PLang.Tests.Parent.App("/inmemory/failed").OneTest();
        var node = test.test!;
        var file = test.filesystem.root;

        await Assert.That(() => node.Database(file, _ => throw new InvalidOperationException("the open fails"))).Throws<InvalidOperationException>();
        var opens = 0;
        node.Database(file, _ => { opens++; return new System.IO.MemoryStream(); });

        await Assert.That(opens).IsEqualTo(1);
    }

    // An ended testing refuses: it opens no database nobody would close
    [Test]
    public async Task AnEndedTest_RefusesADatabase_AndOpensNone()
    {
        var test = await global::PLang.Tests.Parent.App("/inmemory/ended").OneTest();
        var node = test.test!;
        var file = test.filesystem.root;
        await test.DisposeAsync();
        var opens = 0;

        var refused = Assert.Throws<global::app.error.AppException>(() => node.Database(file, _ => { opens++; return new System.IO.MemoryStream(); }));

        await Assert.That(refused.Error.Key).IsEqualTo("TestEnded");
        await Assert.That(opens).IsEqualTo(0);
    }

    // A test that ends while an asker opens: the asker is refused, and what it opened is closed — no one else would. The
    // end and the asker may both close one database; what a test holds is a SqliteConnection, whose Dispose is harmless
    // twice.
    [Test]
    public async Task ATestEnding_WhileAnAskerOpens_RefusesIt_AndClosesWhatItOpened()
    {
        var test = await global::PLang.Tests.Parent.App("/inmemory/ending").OneTest();
        var node = test.test!;
        var opened = new Closing();

        var refused = Assert.Throws<global::app.error.AppException>(() => node.Database(test.filesystem.root, _ =>
        {
            node.Dispose();
            return opened;
        }));

        await Assert.That(refused.Error.Key).IsEqualTo("TestEnded");
        await Assert.That(refused.Error.Status.Code).IsEqualTo(410);
        await Assert.That(opened.Closed).IsTrue();
        await test.DisposeAsync();
    }

    // what an open hands the test to hold: whether it was closed
    private sealed class Closing : IDisposable
    {
        public bool Closed { get; private set; }
        public void Dispose() => Closed = true;
    }
}
