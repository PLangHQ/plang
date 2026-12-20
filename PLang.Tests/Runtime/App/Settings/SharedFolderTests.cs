namespace PLang.Tests.App.Settings;

/// <summary>
/// Apps over one folder at once (a resumed snapshot beside the app that runs it, two starts of one folder): each opens
/// the folder's store files as its own, with a pool of its own, and letting one go releases only what it opened.
/// </summary>
public class SharedFolderTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_shared_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_dir);
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch (System.IO.IOException) { }
    }

    private string Store(string folder) => System.IO.Path.Combine(folder, ".data", "data.sqlite");

    // The process's open handles on a file: what a pool holds open (on Windows, what keeps the file from a move).
    private static int Handles(string file)
    {
        var count = 0;
        foreach (var fd in System.IO.Directory.GetFiles("/proc/self/fd"))
        {
            try { if (new System.IO.FileInfo(fd).LinkTarget == file) count++; }
            catch (System.IO.IOException) { }
            catch (System.UnauthorizedAccessException) { }
        }
        return count;
    }

    private static async Task Write(global::app.@this app, string key, string value)
        => await (await app.store.Set("shared", key, new Data(key, value, context: app.actor.list.System.Context))).IsSuccess();

    private static async Task<string?> Read(global::app.@this app, string key)
        => (await (await app.store.Get<global::app.type.item.@this>("shared", key)).Value())?.ToString();

    // One app lives through every round, writing and reading its store and saving its settings; beside it other apps over
    // the same folder are made, write, read and are let go, round after round. None ever fails.
    [Test]
    public async Task TwoAppsOverOneFolder_WorkAtOnce()
    {
        const int rounds = 50;
        await using var steady = global::PLang.Tests.Root.App(_dir);
        var context = steady.actor.list.System.Context;
        var failures = new System.Collections.Concurrent.ConcurrentQueue<string>();

        async Task Steady()
        {
            for (int i = 0; i < rounds * 5; i++)
            {
                var set = await steady.store.Set("steady", "k" + (i % 7), new Data("k", "v" + i, context: context));
                if (!set.Success) failures.Enqueue($"steady set {i}: {set.Error!.Key}: {set.Error.Message}");
                var got = await steady.store.Get<global::app.type.item.@this>("steady", "k" + (i % 7));
                if (!got.Success) failures.Enqueue($"steady get {i}: {got.Error!.Key}: {got.Error.Message}");
                var setting = await steady.actor.list.User.Setting.Get<global::app.goal.list.setting.@this>();
                setting.Os = i % 2 == 0;
                var saved = await steady.actor.list.User.Setting.Save(setting);
                if (!saved.Success) failures.Enqueue($"steady save {i}: {saved.Error!.Key}: {saved.Error.Message}");
            }
        }

        async Task Passing()
        {
            for (int i = 0; i < rounds; i++)
            {
                await using var passing = global::PLang.Tests.Root.App(_dir);
                var system = passing.actor.list.System.Context;
                var set = await passing.store.Set("passing", "k", new Data("k", "v" + i, context: system));
                if (!set.Success) failures.Enqueue($"passing set {i}: {set.Error!.Key}: {set.Error.Message}");
                var got = await passing.store.Get<global::app.type.item.@this>("steady", "k0");
                if (!got.Success) failures.Enqueue($"passing get {i}: {got.Error!.Key}: {got.Error.Message}");
                await passing.actor.list.User.Setting.Load();
            }
        }

        await Task.WhenAll(new[] { Task.Run(Steady) }.Concat(Enumerable.Range(0, 4).Select(_ => Task.Run(Passing))));

        await Assert.That(System.IO.File.Exists(Store(_dir))).IsTrue().Because("the apps run, so their store is the folder's file");
        await Assert.That(failures.Count).IsEqualTo(0).Because(string.Join("\n", failures.Take(5)));
    }

    // A folder whose name holds a space, a non-ASCII letter and a '#' is the store's folder as written: the store opens
    // there, writes and reads back.
    [Test]
    public async Task AStoreInAFolderOfAnyName_OpensThere()
    {
        var folder = System.IO.Path.Combine(_dir, "my app ð #1");
        System.IO.Directory.CreateDirectory(folder);
        await using (var app = global::PLang.Tests.Root.App(folder))
        {
            await Write(app, "k", "held");
            await Assert.That(await Read(app, "k")).IsEqualTo("held");
        }
        await Assert.That(System.IO.File.Exists(Store(folder))).IsTrue();
        await Assert.That(System.IO.Directory.GetFiles(_dir, "*", System.IO.SearchOption.AllDirectories)
            .All(f => f.StartsWith(folder))).IsTrue().Because("nothing opened beside the folder");

        await using var again = global::PLang.Tests.Root.App(folder);
        await Assert.That(await Read(again, "k")).IsEqualTo("held");
    }

    // An app let go closes only its own connections: another app on the same file goes on working. With every app let go
    // no handle on the file is left, so the folder can be moved (on Windows a held handle refuses the move). The stores on
    // one file share SQLite's cache, which holds one handle for them all, so the handles are counted only once all are
    // gone; they are counted through /proc, so this runs on Linux.
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task AnAppLetGo_ReleasesItsOwnHandles_AnotherOnTheFileGoesOn()
    {
        var file = Store(_dir);
        var other = global::PLang.Tests.Root.App(_dir);
        await Write(other, "other", "1");
        await Assert.That(Handles(file)).IsGreaterThan(0).Because("the other app's pool holds its connections open");

        await using (var app = global::PLang.Tests.Root.App(_dir))
            await Write(app, "k", "held");

        await Write(other, "other", "2");
        await Assert.That(await Read(other, "other")).IsEqualTo("2");
        await Assert.That(await Read(other, "k")).IsEqualTo("held");

        await other.DisposeAsync();
        await Assert.That(Handles(file)).IsEqualTo(0);
        var moved = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_moved_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.Move(_dir, moved);
        _dir = moved;
    }
}
