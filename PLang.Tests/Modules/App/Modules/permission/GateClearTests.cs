using System.Formats.Tar;
using Make = global::PLang.Tests.Shared.Make;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md row 61: what makes room at a destination asks for <c>write</c> there itself, and its
/// no stops the one that asked for the room. <c>write</c> is given on the folder alone, so the caller's own ask passes
/// and only the entry's is left.</summary>
[ExcludeOn(TUnit.Core.Enums.OS.Windows)]
public class GateClearTests : GateFixture
{
    private void Tar(string file, params TarEntry[] entries)
    {
        using var stream = System.IO.File.Create(file);
        using var writer = new TarWriter(stream, TarEntryFormat.Pax);
        foreach (var entry in entries) writer.WriteEntry(entry);
    }

    private static PaxTarEntry Entry(string name, byte[] content)
        => new(TarEntryType.RegularFile, name) { DataStream = new MemoryStream(content) };

    private Task<global::app.data.@this> Unpack(string archive, string into)
        => Does(_root, Make.Action(User(_root), "archive", "unpack", ("Value", Place(_root, archive)), ("Into", Place(_root, into))));

    // there/into, outside the app, given for write as a folder: nothing under it is
    private async Task<string> Folder()
    {
        var folder = At("there", "into");
        System.IO.Directory.CreateDirectory(folder);
        await _root.Give(Place(_root, folder), Verb.write);
        return folder;
    }

    private int Questions => Shown.Split("Allow an app to").Length - 1;

    // a link is taken away by Clear itself, with no other gate on the way: only its own ask stands before that
    [Test]
    [Arguments("n")]
    [Arguments("y")]
    public async Task AFileUnpackedOverALink_AsksToWriteThereBeforeTheLinkIsTaken(string answer)
    {
        var into = await Folder();
        System.IO.File.WriteAllText(System.IO.Path.Combine(into, "real"), "old");
        System.IO.File.CreateSymbolicLink(System.IO.Path.Combine(into, "a"), "real");
        Tar(At("app", "a.tar"), Entry("a", [.. "new"u8]));
        Typed(answer, answer, answer, answer);

        var result = await Unpack(At("app", "a.tar"), into);

        var link = new System.IO.FileInfo(System.IO.Path.Combine(into, "a")).LinkTarget;
        await Assert.That(Questions).IsGreaterThan(0).Because(result.Error?.Message ?? "it went on");
        if (answer == "n")
        {
            await Assert.That(link).IsEqualTo("real").Because($"the link was taken: {result.Error?.Message}");
            await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied");
        }
        else
        {
            await result.IsSuccess();
            await Assert.That(link).IsNull();
            await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(into, "a"))).IsEqualTo("new");
            await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(into, "real"))).IsEqualTo("old");
        }
    }

    // app/tree holds a link "a"; there/into holds a file "a"
    [Test]
    [Arguments("n")]
    [Arguments("y")]
    public async Task ALinkCopiedOverAFile_StopsAtANo(string answer)
    {
        var into = await Folder();
        System.IO.File.WriteAllText(System.IO.Path.Combine(into, "a"), "old");
        System.IO.Directory.CreateDirectory(At("app", "tree"));
        System.IO.File.CreateSymbolicLink(At("app", "tree", "a"), "real");
        Typed(answer, answer, answer, answer);

        var result = await Does(_root, Make.Action(User(_root), "file", "copy",
            ("Source", Place(_root, At("app", "tree"))), ("Destination", Place(_root, into)), ("Overwrite", true)));

        var there = new System.IO.FileInfo(System.IO.Path.Combine(into, "a"));
        await Assert.That(Questions).IsGreaterThan(0).Because(result.Error?.Message ?? "it went on");
        if (answer == "n")
        {
            await Assert.That(there.LinkTarget).IsNull().Because($"the file was replaced: {result.Error?.Message}");
            await Assert.That(await System.IO.File.ReadAllTextAsync(there.FullName)).IsEqualTo("old");
            await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
        }
        else
        {
            await Assert.That(result.Success).IsTrue().Because($"{result.Error?.Message}\nshown: {Shown}");
            await Assert.That(there.LinkTarget).IsEqualTo("real");
        }
    }

    [Test]
    public async Task AHardLink_OverAFile_ReplacesIt()
    {
        var into = At("app", "into");
        System.IO.Directory.CreateDirectory(into);
        System.IO.File.WriteAllText(System.IO.Path.Combine(into, "b"), "something longer than what comes");
        Tar(At("app", "a.tar"), Entry("a", [.. "new"u8]), new PaxTarEntry(TarEntryType.HardLink, "b") { LinkName = "a" });

        await (await Unpack(At("app", "a.tar"), into)).IsSuccess();

        await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(into, "b"))).IsEqualTo("new");
    }
}
