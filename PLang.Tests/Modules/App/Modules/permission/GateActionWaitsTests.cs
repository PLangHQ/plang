using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.permission;

/// <summary>An action that reads or writes a place through its path hands on the question that waits, as it hands on a
/// refusal: an archive, and a read into a type.</summary>
public class GateActionWaitsTests : GateFixture
{
    // outside the root app, whose folder is app/
    private string Outside(string name) => At(name);

    private async Task Waits(global::app.goal.step.action.@this action)
    {
        var waits = await AsksLater();
        var goal = await Load(_root, "Work", waits, Make.Step("do it", action),
            Make.Step("set %after% = true", Set(_root, "after", true)));

        var result = await goal.Start(User(_root));

        await Assert.That(result.Exits).IsTrue().Because(result.Error?.Message ?? "it went on");
        await Assert.That((await User(_root).Variable.Get("after")).IsInitialized).IsFalse();
    }

    // a zip of one file, in the app
    private string Zipped()
    {
        using var file = System.IO.File.Create(At("app", "packed.zip"));
        using var zip = new System.IO.Compression.ZipArchive(file, System.IO.Compression.ZipArchiveMode.Create);
        using var into = new StreamWriter(zip.CreateEntry("a.txt").Open());
        into.Write("a");
        return At("app", "packed.zip");
    }

    [Test]
    public async Task APackToAPlaceOutside_WritesNothing_AndWaits()
    {
        await Waits(Make.Action(User(_root), "archive", "pack",
            ("Value", Place(_root, At("app", "secret.txt"))), ("To", Place(_root, Outside("packed.gz")))));

        await Assert.That(System.IO.File.Exists(Outside("packed.gz"))).IsFalse();
    }

    [Test]
    public async Task AnUnpackIntoAFolderOutside_WritesNothing_AndWaits()
    {
        await Waits(Make.Action(User(_root), "archive", "unpack",
            ("Value", Place(_root, Zipped())), ("Into", Place(_root, Outside("unpacked")))));

        await Assert.That(System.IO.Directory.Exists(Outside("unpacked"))).IsFalse();
    }

    [Test]
    public async Task AReadOfAFileOutside_AsAType_Waits()
    {
        System.IO.File.WriteAllText(Outside("outside.txt"), Held);

        await Waits(Make.Action(User(_root), "file", "read",
            ("Path", Place(_root, Outside("outside.txt"))), Make.Param(User(_root), "Type", "text", "type")));
    }
}
