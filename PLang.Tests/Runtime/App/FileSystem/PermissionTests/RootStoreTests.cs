using File = global::app.type.item.path.file.@this;
using Path = global::app.type.item.path.@this;
using StoreDenied = global::app.error.StoreDenied;

namespace PLang.Tests.App.FileSystem.PermissionTests;

/// <summary>
/// The root's stores, where its key is kept, lie in the user's app data folder, inside the folder of an app run from the
/// home folder: they are an app's stores as any other's, reached by no step, given by no permission, and no app under the
/// root holds them, whatever folder it is made at.
/// </summary>
public class RootStoreTests
{
    private string _home = null!;

    [Before(Test)]
    public void Setup()
    {
        _home = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_root_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(Plang);
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_home, true); } catch { /* best effort */ }
    }

    private string Plang => System.IO.Path.Combine(_home, ".local", "share", "plang");
    // the folder the root's stores' folder is in
    private string Parent => System.IO.Path.Combine(Plang, ".data", "root");
    private string Key => System.IO.Path.Combine(Parent, ".data", "setting", "data.sqlite");

    // the root as the command line makes it (ExecutorStoreTests pins where): at /, its stores' folder in the app data
    // folder's plang/.data/root
    private global::app.@this Root()
    {
        var type = new global::app.type.@this("path", typeof(File), "file");
        return new(new File("/", type), new global::app.origin.code(global::app.Wiring.none, new File(Parent, type),
            new global::app.module.line.@this([])));
    }

    // an app in the home folder makes one at the app data folder, or plang's in it, where it may write what runs: it has
    // a key and stores of its own, the root's as they were
    [Test]
    [Arguments(".local/share/plang")]
    [Arguments(".local/share")]
    public async Task AnAppAroundTheRootsStores_IsNotTheRoot(string folder)
    {
        await using var root = Root();
        var key = (await Identity(root)).PublicKey.ToString();
        await (await root.store.Set("t", "k", new global::app.data.@this("k", "v", context: root.actor.list.System.Context))).IsSuccess();
        var before = Held();
        await using var home = root.actor.list.User.Sub(_home);
        await using var made = home.actor.list.User.Sub(System.IO.Path.Combine(_home, folder));

        await Assert.That((await Identity(made)).PublicKey.ToString()).IsNotEqualTo(key);
        await (await made.store.Set("t", "k", new global::app.data.@this("k", "mine", context: made.actor.list.System.Context))).IsSuccess();

        await Assert.That(Held().SequenceEqual(before)).IsTrue();

        // the root's two databases, as they are on the disk
        List<string> Held() => new[] { Key, System.IO.Path.Combine(Parent, ".data", "data.sqlite") }
            .Select(file => Convert.ToHexString(System.IO.File.ReadAllBytes(file))).ToList();
    }

    // no app is made in any app's stores: a neighbour's or the root's, however the folder is named
    [Test]
    [Arguments("neighbour/.data")]
    [Arguments("neighbour/.data/setting")]
    [Arguments("neighbour/.DATA/setting")]
    [Arguments(".local/share/plang/.data")]
    [Arguments(".local/share/plang/.data/root")]
    public async Task AnAppInAnyStores_IsNeverMade(string stores)
    {
        var folder = System.IO.Path.Combine(_home, stores);
        System.IO.Directory.CreateDirectory(folder);
        System.IO.Directory.CreateSymbolicLink(System.IO.Path.Combine(_home, "way"), folder);
        await using var root = Root();
        await using var home = root.actor.list.User.Sub(_home);

        foreach (var named in new[] { folder, System.IO.Path.Combine(_home, "way") })
        {
            var refused = await Assert.That(() => { home.actor.list.User.Sub(named); }).Throws<global::app.error.AppException>();
            await Assert.That(refused!.Error.Key).IsEqualTo("OutsideItsMaker");
            await Assert.That(refused.Error.Message).Contains(".data");
        }
    }

    private static async Task<global::app.module.identity.Identity> Identity(global::app.@this app)
        => (global::app.module.identity.Identity)(await (await app.actor.list.System.Identity(app.actor.list.System.Context)).Value())!;

    // each file verb asked of the root's key in context, each refused as a place in an app's stores; the key as it was
    private async Task Refused(global::app.actor.context.@this context, string free)
    {
        var before = await System.IO.File.ReadAllBytesAsync(Key);
        var key = context.File(Key);
        var asked = new (string verb, global::app.data.@this answer)[]
        {
            ("read", await key.Bytes(context)),
            ("write", await key.WriteText("x", context)),
            ("delete", await key.Delete(false, context)),
            ("list", await context.File(System.IO.Path.GetDirectoryName(Key)!).List("*", true, context)),
            ("copy", await key.CopyTo(context.File(free), true, true, context)),
            ("move", await key.MoveTo(context.File(free), true, context)),
        };
        foreach (var (verb, answer) in asked)
            await Assert.That(answer.Error is StoreDenied).IsTrue().Because($"{verb}: {answer.Error?.GetType().Name} {answer.Error?.Message}");
        await Assert.That((await System.IO.File.ReadAllBytesAsync(Key)).SequenceEqual(before)).IsTrue();
        await Assert.That(System.IO.File.Exists(free)).IsFalse();
    }

    [Test]
    public async Task AnAppInTheHomeFolder_ReachesNothingOfTheRootsStores()
    {
        await using var root = Root();
        await Identity(root);
        await using var home = root.actor.list.User.Sub(_home);

        await Refused(home.actor.list.User.Context, System.IO.Path.Combine(_home, "stolen"));
        await Refused(home.actor.list.System.Context, System.IO.Path.Combine(_home, "stolen"));
    }

    // an app beside it, given the whole home folder: every place in it but the stores
    [Test]
    public async Task AnAppGivenTheHomeFolder_ReachesNothingOfTheRootsStores()
    {
        await using var root = Root();
        await Identity(root);
        var beside = _home + "_beside";
        System.IO.Directory.CreateDirectory(beside);
        try
        {
            await using var app = root.actor.list.User.Sub(beside);
            await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(_home, "mine.txt"), "mine");
            var giver = root.actor.list.System.Context;
            var context = app.actor.list.System.Context;
            await giver.Variable.Set("app", await Identity(app));
            await giver.Variable.Set("all", context.File(System.IO.Path.Combine(_home, "**")).Relative(context));
            await giver.Variable.Set("key", context.File(Key).Relative(context));
            var given = await (await giver.Action("permission.give(Identity=%app%, Path=%all%, Verbs=[\"read\",\"write\",\"delete\"])")).Start(giver);
            await given.IsSuccess();
            await (await new global::app.module.permission.code.Default().Keep(given.As<Path>(), context)).IsSuccess();
            await (await context.File(System.IO.Path.Combine(_home, "mine.txt")).Bytes(context)).IsSuccess();

            await Refused(context, System.IO.Path.Combine(beside, "stolen"));

            var key = await (await giver.Action("permission.give(Identity=%app%, Path=%key%, Verbs=[\"read\"])")).Start(giver);
            await Assert.That(key.Error is StoreDenied).IsTrue().Because(key.Error?.Message ?? "given");
        }
        finally { System.IO.Directory.Delete(beside, true); }
    }
}
