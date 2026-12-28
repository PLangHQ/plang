using FilePath = global::app.type.item.path.file.@this;

namespace PLang.Tests.App.Modules.permission;

/// <summary>A stream written to a place that is more than a plain new file: a link is written where it leads, a file that
/// was there keeps who may read it, a device is written to and never replaced, and a link that leads nowhere refuses.</summary>
[ExcludeOn(TUnit.Core.Enums.OS.Windows)]
public class GateStreamPlaceTests : GateFixture
{
    private async Task<global::app.data.@this> Stream(string absolute, string content)
        => await ((FilePath)Place(_root, absolute)).Write(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content)), User(_root));

    private string[] InApp() => System.IO.Directory.GetFileSystemEntries(At("app")).Select(each => System.IO.Path.GetFileName(each)!).Order().ToArray();

    [Test]
    public async Task ALink_StaysALink_AndTheFileItLeadsToIsWritten()
    {
        System.IO.Directory.CreateDirectory(At("app", "kept"));
        System.IO.File.WriteAllText(At("app", "kept", "real.txt"), "old");
        System.IO.File.CreateSymbolicLink(At("app", "link.txt"), "kept/real.txt");

        await (await Stream(At("app", "link.txt"), "new")).IsSuccess();

        await Assert.That(new System.IO.FileInfo(At("app", "link.txt")).LinkTarget).IsEqualTo("kept/real.txt");
        await Assert.That(System.IO.File.ReadAllText(At("app", "kept", "real.txt"))).IsEqualTo("new");
        await Assert.That(System.IO.Directory.GetFileSystemEntries(At("app", "kept")).Length).IsEqualTo(1);
    }

    [Test]
    [Arguments(UnixFileMode.UserRead | UnixFileMode.UserWrite)]
    [Arguments(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherWrite)]
    public async Task AFileThatWasThere_KeepsItsMode(UnixFileMode mode)
    {
        var file = At("app", "private.bin");
        System.IO.File.WriteAllText(file, "something longer than what comes");
        System.IO.File.SetUnixFileMode(file, mode);

        await (await Stream(file, "new")).IsSuccess();

        await Assert.That(System.IO.File.GetUnixFileMode(file)).IsEqualTo(mode);
        await Assert.That(System.IO.File.ReadAllText(file)).IsEqualTo("new");
    }

    [Test]
    public async Task ADevice_IsWrittenTo_AndNeverReplaced()
    {
        System.IO.File.CreateSymbolicLink(At("app", "nowhere"), "/dev/null");
        await _root.Give(Place(_root, "/dev/null"), global::app.type.item.path.verb.write);

        await (await Stream(At("app", "nowhere"), "gone")).IsSuccess();

        // what was written is gone, as a device's is: a file put in its place would hold it
        await Assert.That(System.IO.File.ReadAllText("/dev/null")).IsEqualTo("");
        await Assert.That(new System.IO.FileInfo(At("app", "nowhere")).LinkTarget).IsEqualTo("/dev/null");
        await Assert.That(System.IO.Directory.GetFiles("/dev", ".*.part")).IsEmpty();
    }

    [Test]
    public async Task ALinkLoop_Refuses_AndTheLinkIsThere()
    {
        System.IO.File.CreateSymbolicLink(At("app", "loop"), "loop");
        var before = InApp();

        var refused = false;
        try { refused = !(await Stream(At("app", "loop"), "new")).Success; }
        catch (System.IO.IOException) { refused = true; }

        await Assert.That(refused).IsTrue();
        await Assert.That(new System.IO.FileInfo(At("app", "loop")).LinkTarget).IsEqualTo("loop");
        await Assert.That(InApp()).IsEquivalentTo(before);
    }
}
