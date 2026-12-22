using StoreDenied = global::app.error.StoreDenied;

namespace PLang.Tests.App.FileSystem.PermissionTests;

/// <summary>
/// plang's stores open only where they are written, in the app folder's <c>.data</c>: a link anywhere from <c>.data</c>
/// down is refused, so an app folder that arrives with one never is the app it points to, nor writes what it points to.
/// A link above the app's folder is followed.
/// </summary>
public class LinkedStoresTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_linked_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(At("app"));
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    private string At(params string[] parts) => System.IO.Path.Combine([_dir, .. parts]);

    private static Task<global::app.data.@this<global::app.module.identity.Identity>> Identity(global::app.@this app)
        => app.actor.list.System.Identity(app.actor.list.System.Context);

    // every file under folder, with what it holds
    private static Dictionary<string, string> Held(string folder)
        => System.IO.Directory.EnumerateFiles(folder, "*", System.IO.SearchOption.AllDirectories)
            .ToDictionary(file => file, file => Convert.ToHexString(System.IO.File.ReadAllBytes(file)));

    // an app at folder has no identity, no setting and no row of its own: each refused as a place in an app's stores,
    // and target, what its link leads to, as it was
    private async Task Refused(string folder, string target)
    {
        var before = Held(target);
        await using (var root = global::PLang.Tests.Root.App(_dir))
        await using (var app = root.actor.list.User.Sub(folder))
        {
            var context = app.actor.list.System.Context;
            var identity = await Identity(app);
            await Assert.That(identity.Error is StoreDenied).IsTrue().Because($"identity: {identity.Error?.GetType().Name} {identity.Error?.Message}");
            var setting = await app.actor.list.User.Setting.Load();
            await Assert.That(setting.Success).IsFalse().Because("setting");
        }
        var after = Held(target);
        await Assert.That(after.Keys.Order().SequenceEqual(before.Keys.Order())).IsTrue().Because(string.Join(", ", after.Keys));
        foreach (var (file, content) in before) await Assert.That(after[file]).IsEqualTo(content).Because(file);
    }

    [Test]
    public async Task DataLinkingToASiblingsStores_IsRefused()
    {
        System.IO.Directory.CreateDirectory(At("other"));
        await using (var root = global::PLang.Tests.Root.App(_dir))
        await using (var other = root.actor.list.User.Sub(At("other")))
            await (await Identity(other)).IsSuccess();
        System.IO.Directory.CreateSymbolicLink(At("app", ".data"), "../other/.data");

        await Refused(At("app"), At("other"));
    }

    [Test]
    public async Task DataLinkingToTheRootsStores_IsRefused()
    {
        await using (var root = global::PLang.Tests.Root.App(_dir)) await (await Identity(root)).IsSuccess();
        System.IO.Directory.CreateSymbolicLink(At("app", ".data"), At(".data"));

        await Refused(At("app"), At(".data"));
    }

    // another folder where the disk counts case, however alike the names
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task DataLinkingToAFolderNamedInAnotherCase_IsRefused()
    {
        System.IO.Directory.CreateDirectory(At("APP", ".data"));
        System.IO.Directory.CreateSymbolicLink(At("app", ".data"), At("APP", ".data"));

        await Refused(At("app"), At("APP"));
    }

    [Test]
    public async Task DataLinkingToAFolderInsideTheApp_IsRefused()
    {
        System.IO.Directory.CreateDirectory(At("app", "plain"));
        await System.IO.File.WriteAllTextAsync(At("app", "plain", "a.txt"), "mine");
        System.IO.Directory.CreateSymbolicLink(At("app", ".data"), "plain");

        await Refused(At("app"), At("app", "plain"));
    }

    [Test]
    public async Task TheSettingFolderALink_IsRefused()
    {
        System.IO.Directory.CreateDirectory(At("target"));
        System.IO.Directory.CreateDirectory(At("app", ".data"));
        System.IO.Directory.CreateSymbolicLink(At("app", ".data", "setting"), At("target"));

        await Refused(At("app"), At("target"));
    }

    // the database, or a file sqlite opens beside it by name
    [Test]
    [Arguments("data.sqlite")]
    [Arguments("data.sqlite-wal")]
    [Arguments("data.sqlite-shm")]
    [Arguments("data.sqlite-journal")]
    public async Task AFileOfTheDatabaseALink_IsRefused(string file)
    {
        System.IO.Directory.CreateDirectory(At("target"));
        await System.IO.File.WriteAllTextAsync(At("target", "precious"), "precious");
        System.IO.Directory.CreateDirectory(At("app", ".data", "setting"));
        System.IO.File.CreateSymbolicLink(At("app", ".data", "setting", file), At("target", "precious"));

        await Refused(At("app"), At("target"));
    }

    // the app's own data store, beside its settings'
    [Test]
    public async Task TheAppsDatabaseALink_IsRefused()
    {
        System.IO.Directory.CreateDirectory(At("target"));
        await System.IO.File.WriteAllTextAsync(At("target", "precious"), "precious");
        System.IO.Directory.CreateDirectory(At("app", ".data"));
        System.IO.File.CreateSymbolicLink(At("app", ".data", "data.sqlite"), At("target", "precious"));
        await using var app = global::PLang.Tests.Root.App(At("app"));

        // a store not refused as one is asked a permission for, which is read from the store itself, and waits for good:
        // the test fails instead
        var set = await Task.Run(() => app.store.Set("t", "k", new global::app.data.@this("k", "v", context: app.actor.list.System.Context)))
            .WaitAsync(TimeSpan.FromSeconds(30));

        await Assert.That(set.Error is StoreDenied).IsTrue().Because($"{set.Error?.GetType().Name} {set.Error?.Message}");
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("target", "precious"))).IsEqualTo("precious");
    }

    // a link above the app's folder is the way to it (a home folder on another disk)
    [Test]
    public async Task AnAppReachedThroughALink_OpensItsStores()
    {
        System.IO.Directory.CreateSymbolicLink(At("way"), At("app"));
        await using var app = global::PLang.Tests.Root.App(At("way"));

        await (await Identity(app)).IsSuccess();

        await Assert.That(System.IO.File.Exists(At("app", ".data", "setting", "data.sqlite"))).IsTrue();
    }
}
