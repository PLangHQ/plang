using File = global::app.type.item.path.file.@this;
using Path = global::app.type.item.path.@this;

namespace PLang.Tests.App.Types.PathTests;

/// <summary>
/// The top of a drive is the machine, not an app's folder: for an app there (the command line's root, or one started in
/// it) /system/ is the os's alone and /shortcut/ is none, so nothing another user or a USB stick puts there runs as
/// plang's own. Nothing is written at the top of the drive: the lookup is pinned.
/// </summary>
public class TopOfDriveTests : System.IAsyncDisposable
{
    private readonly string _home = System.IO.Directory.CreateTempSubdirectory("plang_top_").FullName;
    private readonly global::app.@this _root;

    public TopOfDriveTests()
    {
        var type = new global::app.type.@this("path", typeof(File), "file");
        _root = new(new File("/", type), new global::app.origin.code(global::app.Wiring.none, new File(_home, type),
            new global::app.module.line.@this([])));
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await _root.DisposeAsync();
        System.IO.Directory.Delete(_home, recursive: true);
    }

    private string Os(string relative) => System.IO.Path.Combine(_root.filesystem.os.Absolute, relative);

    // a file the os has, one it hasn't, one in a folder neither has, and the way there with a ..
    private async Task OnlyTheOss(global::app.@this app)
    {
        var context = app.actor.list.System.Context;
        foreach (var (written, place) in new[]
                 {
                     ("/system/permission/HandlePermissionDenied.goal", "system/permission/HandlePermissionDenied.goal"),
                     ("/system/permission/none.goal", "system/permission/none.goal"),
                     ("/system/none/none.goal", "system/none/none.goal"),
                     ("/x/../system/none/none.goal", "system/none/none.goal"),
                     ("/system", "system"),
                 })
        {
            var at = Path.Resolve(written, context);
            await Assert.That(at.Absolute).IsEqualTo(Os(place)).Because(written);
            await Assert.That(at.Place(context).Select(each => each.Absolute).SequenceEqual([Os(place)])).IsTrue().Because(written);
        }
    }

    [Test]
    public async Task TheRoot_ReadsSystemFromTheOsAlone() => await OnlyTheOss(_root);

    [Test]
    public async Task AnAppStartedThere_ReadsSystemFromTheOsAlone()
    {
        await using var app = _root.actor.list.User.Sub("/");
        await OnlyTheOss(app);
        await Assert.That(app.filesystem.IsTop).IsTrue();
    }

    // it is on its maker's folder, whose events came with it: no folder of the machine's is asked
    [Test]
    public async Task AnAppStartedThere_HasNoEventFolderOfItsOwn()
    {
        await using var app = _root.actor.list.User.Sub("/");
        await Assert.That(app.origin.Events(app).Any()).IsFalse();
    }

    [Test]
    public async Task TheRoot_ReadsItsEventsFromTheOsAlone()
        => await Assert.That(_root.origin.Events(_root).Select(each => each.Absolute).SequenceEqual([Os("system/event")])).IsTrue();

    // the shortcuts ask this before they look in /shortcut/
    [Test]
    public async Task TheRoot_HasNoShortcutsOfItsOwn_AndReadsTheOss()
    {
        await Assert.That(_root.filesystem.IsTop).IsTrue();
        await (await _root.shortcut.list.Read()).IsSuccess();
        await Assert.That(_root.shortcut.list.Items().Count()).IsGreaterThan(0);
        await Assert.That(_root.shortcut.list.Items().All(shortcut => shortcut.IsSystem)).IsTrue();
    }

    // the machine's own folder of that name is still a place, named by its location and never as plang's
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task AFolderNamedSystemThere_IsNamedByItsLocation()
    {
        var context = _root.actor.list.System.Context;
        var at = new File("/system/x.txt", _root.type.list["path"].Kinded("file"));

        var written = at.Relative(context).Raw;

        await Assert.That(written).IsEqualTo("//system/x.txt");
        await Assert.That(Path.Resolve(written, context).Absolute.TrimStart('/')).IsEqualTo("system/x.txt");
    }

    // a relative path with no goal in scope is under the app's folder, never the folder the process runs in
    [Test]
    public async Task ARelativePath_IsUnderTheAppsFolder()
    {
        await using var app = _root.actor.list.User.Sub(_home);

        await Assert.That(Path.Resolve("none/x.txt", _root.actor.list.System.Context).Absolute)
            .IsEqualTo(System.IO.Path.Combine(_root.filesystem.root.Absolute, "none", "x.txt"));
        await Assert.That(Path.Resolve("none/x.txt", app.actor.list.System.Context).Absolute)
            .IsEqualTo(System.IO.Path.Combine(app.filesystem.root.Absolute, "none", "x.txt"));
    }

    [Test]
    public async Task AnAppInAFolder_HasItsOwnFirst()
    {
        await using var app = _root.actor.list.User.Sub(_home);
        var context = app.actor.list.System.Context;

        await Assert.That(app.filesystem.IsTop).IsFalse();
        await Assert.That(Path.Resolve("/system/none/none.goal", context).Place(context).Select(each => each.Absolute)
            .SequenceEqual([System.IO.Path.Combine(app.filesystem.root.Absolute, "system/none/none.goal"), Os("system/none/none.goal")])).IsTrue();
    }
}
