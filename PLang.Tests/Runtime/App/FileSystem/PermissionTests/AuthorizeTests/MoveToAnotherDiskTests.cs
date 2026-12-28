using Verb = global::app.type.item.path.verb;
using Bool = global::app.type.item.@bool.@this;

namespace PLang.Tests.App.FileSystem.PermissionTests.AuthorizeTests;

/// <summary>A move to another disk (/dev/shm) is a copy and a delete: a file goes with its content, who may read it and
/// when it was written; a link goes as the link, and what it leads to stays where it is.</summary>
[RunOn(TUnit.Core.Enums.OS.Linux)]
public class MoveToAnotherDiskTests
{
    private string _root = null!, _other = null!;
    private global::app.@this _app = null!;
    private global::app.actor.context.@this User => _app.actor.list.User.Context;

    [Before(Test)]
    public async Task Setup()
    {
        var name = "plang-disk-" + System.Guid.NewGuid().ToString("N")[..8];
        _root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), name)).FullName;
        _other = System.IO.Directory.CreateDirectory("/dev/shm/" + name).FullName;
        _app = global::PLang.Tests.Root.App(_root).Testing();
        await _app.Give(User.File("/" + _other + "/**"), Verb.write);
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _app.DisposeAsync();
        System.IO.Directory.Delete(_root, true);
        System.IO.Directory.Delete(_other, true);
    }

    private string At(string name) => System.IO.Path.Combine(_root, name);
    private string Other(string name) => System.IO.Path.Combine(_other, name);

    private Task<global::app.data.@this<global::app.type.item.path.@this>> Move(string from, string to, bool overwrite)
        => User.File(At(from)).MoveTo(User.File("/" + Other(to)), (Bool)overwrite, User);

    [Test]
    public async Task AFile_IsThereWhole_AndGoneFromWhereItWas()
    {
        const System.IO.UnixFileMode mode = System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserExecute;
        var written = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        System.IO.File.WriteAllText(At("a"), "held");
        System.IO.File.SetLastWriteTimeUtc(At("a"), written);
        System.IO.File.SetUnixFileMode(At("a"), mode);

        await (await Move("a", "b", overwrite: false)).IsSuccess();

        await Assert.That(System.IO.File.ReadAllText(Other("b"))).IsEqualTo("held");
        await Assert.That(System.IO.File.GetUnixFileMode(Other("b"))).IsEqualTo(mode);
        await Assert.That(System.IO.File.GetLastWriteTimeUtc(Other("b"))).IsEqualTo(written);
        await Assert.That(System.IO.File.Exists(At("a"))).IsFalse();
    }

    [Test]
    [Arguments("nothing")]
    [Arguments("a file")]
    [Arguments("a link")]
    public async Task ALink_GoesAsTheLink_OverWhatIsThere_AndNothingOfWhatItLeadsTo(string there)
    {
        System.IO.File.WriteAllText(At("private"), "private");
        System.IO.File.CreateSymbolicLink(At("a"), At("private"));
        if (there == "a file") System.IO.File.WriteAllText(Other("b"), "old");
        if (there == "a link") System.IO.File.CreateSymbolicLink(Other("b"), "elsewhere");

        await (await Move("a", "b", overwrite: true)).IsSuccess();

        await Assert.That(new System.IO.FileInfo(Other("b")).LinkTarget).IsEqualTo(At("private"));
        await Assert.That(new System.IO.FileInfo(At("a")).LinkTarget).IsNull();
        await Assert.That(System.IO.File.ReadAllText(At("private"))).IsEqualTo("private");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task WithoutOverwrite_WhatIsThereStays_AndSoDoesTheSource(bool isLink)
    {
        System.IO.File.WriteAllText(At("private"), "private");
        if (isLink) System.IO.File.CreateSymbolicLink(At("a"), "private"); else System.IO.File.WriteAllText(At("a"), "new");
        System.IO.File.WriteAllText(Other("b"), "old");

        await (await Move("a", "b", overwrite: false)).IsFailure();

        await Assert.That(System.IO.File.ReadAllText(Other("b"))).IsEqualTo("old");
        await Assert.That(System.IO.File.Exists(At("a"))).IsTrue();
    }

    private const System.IO.UnixFileMode Private = System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite | System.IO.UnixFileMode.UserExecute;

    // a folder with a file, a closed folder holding one, and a link; and leave to delete at the other end
    private async Task Folder()
    {
        System.IO.Directory.CreateDirectory(At("a/sub"));
        System.IO.File.WriteAllText(At("a/f"), "new");
        System.IO.File.WriteAllText(At("a/sub/g"), "deep");
        System.IO.File.CreateSymbolicLink(At("a/link"), "f");
        System.IO.File.SetUnixFileMode(At("a/sub"), Private);
        await _app.Give(User.File("/" + _other + "/**"), Verb.write, Verb.delete);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AFolder_GoesWhole_InPlaceOfTheOneThere(bool isThere)
    {
        await Folder();
        if (isThere)
        {
            System.IO.Directory.CreateDirectory(Other("b"));
            System.IO.File.WriteAllText(Other("b/old"), "old");
        }

        await (await Move("a", "b", overwrite: isThere)).IsSuccess();

        await Assert.That(System.IO.File.ReadAllText(Other("b/f"))).IsEqualTo("new");
        await Assert.That(System.IO.File.ReadAllText(Other("b/sub/g"))).IsEqualTo("deep");
        await Assert.That(System.IO.File.GetUnixFileMode(Other("b/sub"))).IsEqualTo(Private);
        await Assert.That(new System.IO.FileInfo(Other("b/link")).LinkTarget).IsEqualTo("f");
        await Assert.That(System.IO.File.Exists(Other("b/old"))).IsFalse();
        await Assert.That(System.IO.Directory.Exists(At("a"))).IsFalse();
        // nothing is left beside it
        await Assert.That(System.IO.Directory.GetFileSystemEntries(_other).Length).IsEqualTo(1);
    }

    // a disk that can't take one file
    private sealed class Full(global::app.type.item.path.file.filesystem.@this disk) : global::app.type.item.path.file.filesystem.@this(disk)
    {
        protected internal override Task Copy(global::app.type.item.path.file.place.@this from, global::app.type.item.path.file.place.@this to, bool overwrite)
            => from.Absolute.EndsWith("/g") ? throw new System.IO.IOException("No space left on device") : base.Copy(from, to, overwrite);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AFolderThatCantBeMoved_LeavesWhatWasThere_AndItself(bool isThere)
    {
        await Folder();
        if (isThere)
        {
            System.IO.Directory.CreateDirectory(Other("b/kept"));
            System.IO.File.WriteAllText(Other("b/kept/old"), "old");
        }
        var context = new global::app.actor.context.@this(_app, _app.actor.list.User, parent: User, filesystem: new Full(_app.filesystem));

        var moved = await context.File(At("a")).MoveTo(context.File("/" + Other("b")), (Bool)true, context);

        await moved.IsFailure();
        await Assert.That(moved.Error!.Message).Contains("No space left");
        if (isThere) await Assert.That(System.IO.File.ReadAllText(Other("b/kept/old"))).IsEqualTo("old");
        await Assert.That(System.IO.Directory.GetFileSystemEntries(_other).Length).IsEqualTo(isThere ? 1 : 0);
        await Assert.That(System.IO.File.Exists(Other("b/f"))).IsFalse();
        await Assert.That(System.IO.File.ReadAllText(At("a/sub/g"))).IsEqualTo("deep");
        await Assert.That(System.IO.File.ReadAllText(At("a/f"))).IsEqualTo("new");
    }

    // a disk where something happens once the whole folder is copied, before it is taken away where it was: another
    // program writes there, or the disk is full
    private sealed class Meanwhile(global::app.type.item.path.file.filesystem.@this disk, System.Action act) : global::app.type.item.path.file.filesystem.@this(disk)
    {
        private int _asked;

        // the new folder is opened for the copy, and closed as its source is when all is in it
        protected internal override void Mode(global::app.type.item.path.file.place.@this p, System.IO.UnixFileMode mode)
        {
            base.Mode(p, mode);
            if (p.Absolute.EndsWith("/b") && ++_asked == 2) act();
        }
    }

    private async Task<global::app.data.@this> MoveWhile(System.Action act)
    {
        var context = new global::app.actor.context.@this(_app, _app.actor.list.User, parent: User, filesystem: new Meanwhile(_app.filesystem, act));
        return await context.File(At("a")).Relative(context).MoveTo(context.File("/" + Other("b")), (Bool)true, context);
    }

    // the only one of its name below a folder, wherever it is by now
    private static string Held(string folder, string name)
        => System.IO.File.ReadAllText(System.IO.Directory.GetFiles(folder, name, System.IO.SearchOption.AllDirectories).Single());

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AFileAddedWhileItsFolderIsCopied_IsNeverTakenAway(bool isThere)
    {
        await Folder();
        if (isThere) System.IO.Directory.CreateDirectory(Other("b/old"));

        var moved = await MoveWhile(() => System.IO.File.WriteAllText(At("a/sub/late"), "late"));

        await moved.IsFailure();
        await Assert.That(Held(_root, "late")).IsEqualTo("late");
        // and it is all that stays
        await Assert.That(System.IO.Directory.GetFiles(_root, "*", System.IO.SearchOption.AllDirectories).Count(file => file.Contains(".part/"))).IsEqualTo(1);
        // the move is done, and the answer names where the rest is, as a step writes it
        await Assert.That(System.IO.Directory.Exists(Other("b/old"))).IsFalse();
        await Assert.That(System.IO.File.ReadAllText(Other("b/sub/g"))).IsEqualTo("deep");
        await Assert.That(System.IO.Directory.Exists(At("a"))).IsFalse();
        var rest = System.IO.Directory.GetDirectories(_root, "*.part").Single();
        await Assert.That(moved.Error!.Message).Contains("'/" + System.IO.Path.GetFileName(rest) + "'").And.DoesNotContain(_root);
    }

    [Test]
    public async Task AFileAddedToTheNewFolder_StaysWhenTheMoveFails_AndWhatWasThereIsBack()
    {
        await Folder();
        System.IO.Directory.CreateDirectory(Other("b"));
        System.IO.File.WriteAllText(Other("b/old"), "old");

        var moved = await MoveWhile(() =>
        {
            System.IO.File.WriteAllText(Other("b/sub/late"), "late");
            throw new System.IO.IOException("No space left on device");
        });

        await moved.IsFailure();
        await Assert.That(moved.Error!.Message).Contains(".part");
        await Assert.That(moved.Error.list.Single().Message).Contains("No space left");
        await Assert.That(Held(_other, "late")).IsEqualTo("late");
        await Assert.That(System.IO.File.ReadAllText(Other("b/old"))).IsEqualTo("old");
        await Assert.That(System.IO.File.ReadAllText(At("a/sub/g"))).IsEqualTo("deep");
    }

    // a folder that is a link by the time it is taken away: what it leads to is nobody's to take
    [Test]
    public async Task ACopiedFolderSwappedForALink_NothingWhereItLeadsIsTakenAway()
    {
        await Folder();
        System.IO.Directory.CreateDirectory(At("outside"));
        System.IO.File.WriteAllText(At("outside/g"), "outside");

        var moved = await MoveWhile(() =>
        {
            System.IO.Directory.Move(At("a/sub"), At("aside"));
            System.IO.File.CreateSymbolicLink(At("a/sub"), At("outside"));
        });

        await moved.IsSuccess();
        await Assert.That(System.IO.File.ReadAllText(At("outside/g"))).IsEqualTo("outside");
        await Assert.That(System.IO.File.ReadAllText(Other("b/sub/g"))).IsEqualTo("deep");
    }

    [Test]
    public async Task AnEmptyFolderSwappedForALink_GoesAsTheLink_AndNothingWhereItLeads()
    {
        await Folder();
        System.IO.Directory.CreateDirectory(At("a/empty"));
        System.IO.Directory.CreateDirectory(At("outside"));
        System.IO.File.WriteAllText(At("outside/g"), "outside");

        var moved = await MoveWhile(() =>
        {
            System.IO.Directory.Delete(At("a/empty"));
            System.IO.File.CreateSymbolicLink(At("a/empty"), At("outside"));
        });

        await moved.IsSuccess();
        await Assert.That(System.IO.File.ReadAllText(At("outside/g"))).IsEqualTo("outside");
        await Assert.That(System.IO.Directory.GetFileSystemEntries(_root, "*.part").Length).IsEqualTo(0);
    }

    [Test]
    public async Task AFolder_WithoutOverwrite_LeavesTheOneThere()
    {
        await Folder();
        System.IO.Directory.CreateDirectory(Other("b"));
        System.IO.File.WriteAllText(Other("b/old"), "old");

        await (await Move("a", "b", overwrite: false)).IsFailure();

        await Assert.That(System.IO.File.ReadAllText(Other("b/old"))).IsEqualTo("old");
        await Assert.That(System.IO.Directory.GetFileSystemEntries(Other("b")).Length).IsEqualTo(1);
        await Assert.That(System.IO.File.Exists(At("a/f"))).IsTrue();
    }
}
