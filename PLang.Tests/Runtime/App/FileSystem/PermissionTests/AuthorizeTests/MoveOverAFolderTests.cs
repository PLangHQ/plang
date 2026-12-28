using Place = global::app.type.item.path.file.place.@this;
using Disk = global::app.type.item.path.file.filesystem.@this;
using Bool = global::app.type.item.@bool.@this;

namespace PLang.Tests.App.FileSystem.PermissionTests.AuthorizeTests;

/// <summary>A folder moved over another: the one there is taken away entry by entry, only what was listed right before it
/// gave way, each in its own folder. What comes there meanwhile stays, and what a link leads to is nobody's to take.</summary>
[RunOn(TUnit.Core.Enums.OS.Linux)]
public class MoveOverAFolderTests
{
    private string _root = null!;
    private global::app.@this _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-over-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        _app = global::PLang.Tests.Root.App(_root).Testing();
        System.IO.Directory.CreateDirectory(At("src"));
        System.IO.File.WriteAllText(At("src/new"), "new");
        System.IO.Directory.CreateDirectory(At("dst/empty"));
        System.IO.Directory.CreateDirectory(At("dst/sub"));
        System.IO.File.WriteAllText(At("dst/sub/old"), "old");
        System.IO.Directory.CreateDirectory(At("private"));
        System.IO.File.WriteAllText(At("private/old"), "private");
        System.IO.File.WriteAllText(At("private/other"), "private");
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _app.DisposeAsync();
        System.IO.Directory.Delete(_root, true);
    }

    private string At(string name) => System.IO.Path.Combine(_root, name);

    // a disk where something happens right after a folder is listed (asked: which of its listings), as another program would
    private sealed class Meanwhile(Disk disk, string listed, int asked, System.Action act) : Disk(disk)
    {
        private int _asked;

        protected internal override IEnumerable<global::app.type.item.path.file.@this> List(Place at, string pattern, bool recursive, global::app.type.item.path.Entry? entry = null)
        {
            var entries = base.List(at, pattern, recursive, entry).ToList();
            if (at.Absolute == listed && ++_asked == asked) act();
            return entries;
        }
    }

    // the target's folder is listed once by the ask, and once more by the move: the last is right before it gives way
    private async Task<global::app.data.@this> Move(string folder, System.Action act, int asked = 2)
    {
        var user = _app.actor.list.User;
        var isDone = false;
        var context = new global::app.actor.context.@this(_app, user, parent: user.Context,
            filesystem: new Meanwhile(_app.filesystem, At(folder), asked, () => { act(); isDone = true; }));
        var moved = await context.File(At("src")).Relative(context).MoveTo(context.File(At("dst")).Relative(context), (Bool)true, context);
        await Assert.That(isDone).IsTrue().Because($"{folder} should be listed {asked} times: {moved.Error?.Message}");
        return moved;
    }

    private void Swap(string folder)
    {
        System.IO.Directory.Move(At(folder), At("aside"));
        System.IO.File.CreateSymbolicLink(At(folder), At("private"));
    }

    private async Task NothingPrivateIsGone()
    {
        await Assert.That(System.IO.File.ReadAllText(At("private/old"))).IsEqualTo("private");
        await Assert.That(System.IO.File.ReadAllText(At("private/other"))).IsEqualTo("private");
    }

    private string[] Left => System.IO.Directory.GetFileSystemEntries(_root, "*.part");

    [Test]
    public async Task AFileThatComesAfterTheList_Stays_AndTheAnswerNamesWhere()
    {
        var moved = await Move("dst/sub", () => System.IO.File.WriteAllText(At("dst/sub/late"), "late"));

        await moved.IsFailure();
        await Assert.That(System.IO.File.ReadAllText(At("dst/new"))).IsEqualTo("new");
        // and it is all that stays
        await Assert.That(System.IO.Directory.GetFiles(Left.Single(), "*", System.IO.SearchOption.AllDirectories).Single()).EndsWith("/sub/late");
        await Assert.That(System.IO.Directory.Exists(System.IO.Path.Combine(Left.Single(), "empty"))).IsFalse();
        await Assert.That(moved.Error!.Message).Contains("'/" + System.IO.Path.GetFileName(Left.Single()) + "'").And.DoesNotContain(_root);
    }

    // its own folder is a link by the time its file is taken away
    [Test]
    public async Task ASubFolderSwappedForALink_NothingWhereItLeadsIsTakenAway()
    {
        await (await Move("dst/sub", () => Swap("dst/sub"))).IsSuccess();

        await NothingPrivateIsGone();
        // the link went at the folder's own turn, so nothing is left
        await Assert.That(Left.Length).IsEqualTo(0);
        await Assert.That(System.IO.File.ReadAllText(At("dst/new"))).IsEqualTo("new");
    }

    // before the list is made: after the ask, and between the target's own listing and its sub folder's
    [Test]
    [Arguments("dst/sub", 1)]
    [Arguments("dst", 2)]
    public async Task ASubFolderSwappedBeforeTheListIsMade_NothingWhereItLeadsIsTakenAway(string listed, int asked)
    {
        await Move(listed, () => Swap("dst/sub"), asked);

        await NothingPrivateIsGone();
    }

    [Test]
    public async Task AStoreInTheTarget_StopsTheMove_AndEverythingIsAsItWas()
    {
        var moved = await Move("dst/sub", () =>
        {
            System.IO.Directory.CreateDirectory(At("dst/sub/.data"));
            System.IO.File.WriteAllText(At("dst/sub/.data/data.sqlite"), "held");
        }, asked: 1);

        await moved.IsFailure();
        await Assert.That(System.IO.File.ReadAllText(At("dst/sub/.data/data.sqlite"))).IsEqualTo("held");
        await Assert.That(System.IO.File.ReadAllText(At("dst/sub/old"))).IsEqualTo("old");
        await Assert.That(System.IO.Directory.Exists(At("dst/empty"))).IsTrue();
        await Assert.That(System.IO.File.Exists(At("dst/new"))).IsFalse();
        await Assert.That(System.IO.File.ReadAllText(At("src/new"))).IsEqualTo("new");
        await Assert.That(Left.Length).IsEqualTo(0);
    }

    // the link is all that goes at the folder's own turn
    [Test]
    public async Task AnEmptyFolderSwappedForALink_GoesAsTheLink()
    {
        await (await Move("dst/empty", () => Swap("dst/empty"))).IsSuccess();

        await NothingPrivateIsGone();
        await Assert.That(Left.Length).IsEqualTo(0);
    }

    // what gives way is a link by now, and nothing goes by it: it is not where it was put aside
    [Test]
    public async Task TheTargetItselfSwappedForALink_NothingWhereItLeadsIsTakenAway()
    {
        // with one folder in it, whose listing is the last thing the list needs; one of its name is where the link leads
        System.IO.Directory.Delete(At("dst/sub"), true);
        System.IO.Directory.CreateDirectory(At("private/empty"));

        await (await Move("dst/empty", () => Swap("dst"))).IsSuccess();

        await NothingPrivateIsGone();
        await Assert.That(System.IO.Directory.Exists(At("private/empty"))).IsTrue();
        await Assert.That(System.IO.Directory.Exists(At("aside/empty"))).IsTrue();
        await Assert.That(System.IO.File.ReadAllText(At("dst/new"))).IsEqualTo("new");
    }

    // gone already is as it should be: the rest goes too
    [Test]
    public async Task AFolderThatIsGoneBeforeItsTurn_StopsNothing()
    {
        await (await Move("dst/empty", () => System.IO.Directory.Delete(At("dst/empty")))).IsSuccess();

        await Assert.That(System.IO.File.ReadAllText(At("dst/new"))).IsEqualTo("new");
        await Assert.That(System.IO.Directory.Exists(At("dst/sub"))).IsFalse();
        await Assert.That(Left.Length).IsEqualTo(0);
    }

    // a link at the target gives way as the link
    [Test]
    public async Task OverALinkToAFolder_OnlyTheLinkGoes()
    {
        System.IO.Directory.Delete(At("dst"), true);
        System.IO.File.CreateSymbolicLink(At("dst"), At("private"));

        await (await Move("src", () => { }, asked: 1)).IsSuccess();

        await NothingPrivateIsGone();
        await Assert.That(System.IO.File.ReadAllText(At("dst/new"))).IsEqualTo("new");
        await Assert.That(Left.Length).IsEqualTo(0);
    }
}
