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
}
