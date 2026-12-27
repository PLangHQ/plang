using System.Formats.Tar;
using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md row 60: a bad archive unpacked over a file leaves the file as it was, a link over a
/// file replaces it, and a file over a link replaces the link and never writes through it.</summary>
[ExcludeOn(TUnit.Core.Enums.OS.Windows)]
public class GateClearTests : GateFixture
{
    private Task<global::app.data.@this> Unpack(string archive, string into)
        => Does(_root, Make.Action(User(_root), "archive", "unpack", ("Value", Place(_root, archive)), ("Into", Place(_root, into))));

    // noise, which no compression makes shorter, so a cut lands inside it
    private static byte[] Noise()
    {
        var bytes = new byte[100_000];
        new Random(11).NextBytes(bytes);
        return bytes;
    }

    private string Into(string name, string content)
    {
        System.IO.Directory.CreateDirectory(At("app", "into"));
        System.IO.File.WriteAllText(At("app", "into", name), content);
        return At("app", "into");
    }

    private void Tar(string file, params TarEntry[] entries)
    {
        using var stream = System.IO.File.Create(file);
        using var writer = new TarWriter(stream, TarEntryFormat.Pax);
        foreach (var entry in entries) writer.WriteEntry(entry);
    }

    private static void Cut(string file, int length)
    {
        using var stream = System.IO.File.OpenWrite(file);
        stream.SetLength(length);
    }

    private static PaxTarEntry Entry(string name, byte[] content)
        => new(TarEntryType.RegularFile, name) { DataStream = new MemoryStream(content) };

    [Test]
    [Arguments("gz")]
    [Arguments("tar")]
    public async Task ACutArchive_OverAFile_LeavesTheFile_AndNothingBeside(string format)
    {
        // a gzip unpacks to its own name without .gz, a tar to its entries
        var into = Into("unpacked", "old");
        var archive = At("app", "unpacked." + format);
        if (format == "tar") Tar(archive, Entry("unpacked", Noise()));
        else
        {
            using var file = System.IO.File.Create(archive);
            using var gzip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Compress);
            gzip.Write(Noise());
        }
        Cut(archive, 50_000);

        var result = await Unpack(archive, into);

        await result.IsFailure();
        var left = System.IO.Directory.GetFiles(into).Where(each => System.IO.Path.GetFileName(each) != "unpacked");
        await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(into, "unpacked"))).IsEqualTo("old").Because(result.Error!.Message);
        await Assert.That(left).IsEmpty();
    }

    [Test]
    public async Task ALink_OverAFile_ReplacesIt()
    {
        var into = Into("a", "old");
        Tar(At("app", "a.tar"), new PaxTarEntry(TarEntryType.SymbolicLink, "a") { LinkName = "b" });

        await (await Unpack(At("app", "a.tar"), into)).IsSuccess();

        await Assert.That(new System.IO.FileInfo(System.IO.Path.Combine(into, "a")).LinkTarget).IsEqualTo("b");
    }

    [Test]
    public async Task AFile_OverALink_ReplacesTheLink_AndNeverWritesThroughIt()
    {
        var into = Into("real", "old");
        System.IO.File.CreateSymbolicLink(System.IO.Path.Combine(into, "a"), "real");
        Tar(At("app", "a.tar"), Entry("a", [.. "new"u8]));

        await (await Unpack(At("app", "a.tar"), into)).IsSuccess();

        await Assert.That(new System.IO.FileInfo(System.IO.Path.Combine(into, "a")).LinkTarget).IsNull();
        await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(into, "a"))).IsEqualTo("new");
        await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(into, "real"))).IsEqualTo("old");
    }

    [Test]
    public async Task AHardLink_OverAFile_ReplacesIt()
    {
        var into = Into("b", "something longer than what comes");
        Tar(At("app", "a.tar"), Entry("a", [.. "new"u8]), new PaxTarEntry(TarEntryType.HardLink, "b") { LinkName = "a" });

        await (await Unpack(At("app", "a.tar"), into)).IsSuccess();

        await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(into, "b"))).IsEqualTo("new");
    }
}
