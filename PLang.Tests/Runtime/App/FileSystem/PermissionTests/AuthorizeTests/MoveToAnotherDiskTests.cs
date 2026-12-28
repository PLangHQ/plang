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
}
