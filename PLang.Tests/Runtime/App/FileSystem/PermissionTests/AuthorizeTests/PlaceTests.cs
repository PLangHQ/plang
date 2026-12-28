using Verb = global::app.type.item.path.verb;
using Bool = global::app.type.item.@bool.@this;
using Place = global::app.type.item.path.file.place.@this;

namespace PLang.Tests.App.FileSystem.PermissionTests.AuthorizeTests;

/// <summary>The place the gate answers, and what the disk does with it when nothing has moved: a touch goes through as it
/// always did, a copy keeps what a file is, and what the OS makes itself is read and written by its name.</summary>
[ExcludeOn(TUnit.Core.Enums.OS.Windows)]
public class PlaceTests
{
    private string _root = null!;
    private global::app.@this _app = null!;
    private global::app.actor.context.@this User => _app.actor.list.User.Context;

    [Before(Test)]
    public void Setup()
    {
        _root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-place-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        _app = global::PLang.Tests.Root.App(_root).Testing();
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _app.DisposeAsync();
        System.IO.Directory.Delete(_root, true);
    }

    private string At(params string[] parts) => System.IO.Path.Combine([_root, .. parts]);

    private async Task<Place> Asked(string at, Verb verb) => (Place)(await User.File(at).Authorize(verb, User)).Peek();

    [Test]
    public async Task TheGateAnswers_WhereALinkLeads_AndTheNameItWasAskedBy()
    {
        System.IO.File.WriteAllText(At("real.txt"), "x");
        System.IO.File.CreateSymbolicLink(At("link.txt"), "real.txt");

        var place = await Asked(At("link.txt"), Verb.read);

        await Assert.That(place.Absolute).IsEqualTo(At("real.txt"));
        await Assert.That(place.Written.Absolute).IsEqualTo(At("link.txt"));
        await Assert.That(place.Verb).IsEqualTo(Verb.read);
    }

    [Test]
    public async Task AFoldersPlace_MakesThePlaceOfWhatIsUnderIt_NeverOfWhatIsNot()
    {
        System.IO.Directory.CreateDirectory(At("tree", "in"));
        var tree = await Asked(At("tree"), Verb.write);

        var under = tree.Under(User.File(At("tree", "in", "a.txt")), User.Filesystem);
        await Assert.That(under!.Absolute).IsEqualTo(At("tree", "in", "a.txt"));
        await Assert.That(under.Verb).IsEqualTo(Verb.write);
        await Assert.That(tree.Under(User.File(At("treetop", "a.txt")), User.Filesystem)).IsNull();

        // the app's folder is its own, its stores are not
        var root = await Asked(_root, Verb.write);
        await Assert.That(root.Under(User.File(At(".data", "setting", "data.sqlite")), User.Filesystem)).IsNull();
    }

    [Test]
    public async Task ACopy_KeepsWhoMayRunIt_AndWhenItWasWritten_AndLeavesNothingOfALongerFile()
    {
        const System.IO.UnixFileMode mode = System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite | System.IO.UnixFileMode.UserExecute;
        var written = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        System.IO.File.WriteAllText(At("from"), "short");
        System.IO.File.SetUnixFileMode(At("from"), mode);
        System.IO.File.SetLastWriteTimeUtc(At("from"), written);
        System.IO.File.WriteAllText(At("over"), "something longer");

        foreach (var to in new[] { "new", "over" })
        {
            await (await User.File(At("from")).CopyTo(User.File(At(to)), (Bool)true, (Bool)true, User)).IsSuccess();
            await Assert.That(System.IO.File.ReadAllText(At(to))).IsEqualTo("short");
            await Assert.That(System.IO.File.GetUnixFileMode(At(to))).IsEqualTo(mode);
            await Assert.That(System.IO.File.GetLastWriteTimeUtc(At(to))).IsEqualTo(written);
        }
    }

    [Test]
    public async Task ACopyOverItself_IsRefused_AndTheFileStays()
    {
        System.IO.File.WriteAllText(At("a"), "held");
        await (await User.File(At("a")).CopyTo(User.File(At("a")), (Bool)true, (Bool)true, User)).IsFailure();
        await Assert.That(System.IO.File.ReadAllText(At("a"))).IsEqualTo("held");
    }

    [Test]
    public async Task AWriteOverALongerFile_LeavesOnlyWhatWasWritten()
    {
        System.IO.File.WriteAllText(At("a"), "something longer");
        await (await User.File(At("a")).WriteText("new", User)).IsSuccess();
        await Assert.That(System.IO.File.ReadAllText(At("a"))).IsEqualTo("new");
    }

    [Test]
    [Arguments("folder")]
    [Arguments("file")]
    [Arguments("gone")]
    public async Task ALinkMadeOverAFile_ReplacesIt_AndLeavesNothingBeside(string target)
    {
        System.IO.Directory.CreateDirectory(At("folder"));
        System.IO.File.WriteAllText(At("file"), "x");
        System.IO.File.WriteAllText(At("a"), "held");

        User.Filesystem.Link(await Asked(At("a"), Verb.write), target);

        await Assert.That(new System.IO.FileInfo(At("a")).LinkTarget).IsEqualTo(target);
        await Assert.That(System.IO.Directory.GetFileSystemEntries(_root, "*.part").Length).IsEqualTo(0);
    }

    // what the OS makes as it is read has no length, and what it keeps by name is written by that name
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task WhatTheOsMakes_IsReadAndWrittenByItsName()
    {
        await _app.Give(User.File("//proc/version"), Verb.read);
        await _app.Give(User.File("//dev/null"), Verb.write);

        var read = await User.File("//proc/version").Bytes(User);
        await read.IsSuccess();
        await Assert.That(System.Text.Encoding.UTF8.GetString((await read.Value())!.Value)).Contains("Linux");
        await (await User.File("//dev/null").WriteText("gone", User)).IsSuccess();
    }

    [Test]
    [Arguments("in/none")]
    [Arguments("none/none")]
    [Arguments("file/none")]
    [Arguments("in/long")]
    public async Task WhatIsntThere_IsSaidNotToBe(string at)
    {
        System.IO.Directory.CreateDirectory(At("in"));
        System.IO.File.WriteAllText(At("file"), "x");
        // no disk takes a name this long
        var file = User.File(At(at.Replace("long", new string('x', 300)).Split('/')));

        var exists = await file.Exists(User);

        await exists.IsSuccess();
        await Assert.That((await exists.Value())!.Value).IsFalse();
    }

    // whichever came first, another program's file put there whole is what is there after: ours was refused, or replaced
    [Test]
    [Arguments("write")]
    [Arguments("copy")]
    [Arguments("move")]
    public async Task WithoutOverwrite_AFilePutThereMeanwhile_IsNeverWrittenOver(string verb)
    {
        for (var tried = 0; tried < 1000; tried++)
        {
            System.IO.File.WriteAllText(At("theirs"), "theirs");
            System.IO.File.WriteAllText(At("ours"), "ours");
            System.IO.File.Delete(At("x"));
            using var ready = new Barrier(2);
            var other = Task.Run(() => { ready.SignalAndWait(); Thread.SpinWait(tried % 50 * 200); System.IO.File.Move(At("theirs"), At("x"), overwrite: true); });
            ready.SignalAndWait();
            _ = verb switch
            {
                "write" => await User.File(At("x")).WriteBytes("ours"u8.ToArray(), (Bool)false, User),
                "copy" => await User.File(At("ours")).CopyTo(User.File(At("x")), (Bool)false, (Bool)true, User),
                _ => await User.File(At("ours")).MoveTo(User.File(At("x")), (Bool)false, User),
            };
            await other;
            await Assert.That(System.IO.File.ReadAllText(At("x"))).IsEqualTo("theirs").Because($"try {tried}");
        }
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task APlaceWhoseFolderBecameALink_IsTouchedByNothing()
    {
        System.IO.Directory.CreateDirectory(At("in"));
        System.IO.Directory.CreateDirectory(At("other"));
        System.IO.File.WriteAllText(At("in", "a.txt"), "mine");
        System.IO.File.WriteAllText(At("other", "a.txt"), "other");
        var place = await Asked(At("in", "a.txt"), Verb.write);
        System.IO.Directory.Move(At("in"), At("aside"));
        System.IO.Directory.CreateSymbolicLink(At("in"), At("other"));

        var disk = User.Filesystem;
        foreach (var touch in new Func<Task>[]
        {
            () => disk.Read(place), () => disk.Open(place), () => disk.Write(place, [1], overwrite: true),
            () => disk.Write(place, new System.IO.MemoryStream([1])), () => disk.Append(place, [1]), () => disk.Append(place, [1], from: 0),
            () => { disk.Delete(place, recursive: false); return Task.CompletedTask; },
            () => { disk.Link(place, "x"); return Task.CompletedTask; },
            () => { disk.Mode(place, System.IO.UnixFileMode.UserRead); return Task.CompletedTask; },
            () => { disk.Stat(place, User); return Task.CompletedTask; },
        })
        {
            var stopped = await Assert.That(touch).Throws<global::app.error.AppException>();
            await Assert.That(stopped!.Error.Key).IsEqualTo("PlaceMoved");
        }
        await Assert.That(System.IO.File.ReadAllText(At("other", "a.txt"))).IsEqualTo("other");
        await Assert.That(System.IO.Directory.GetFileSystemEntries(At("other")).Length).IsEqualTo(1);
    }
}
