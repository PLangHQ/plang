using System.Formats.Tar;
using System.IO.Compression;
using Make = global::PLang.Tests.Shared.Make;
using HttpTestServer = global::PLang.Tests.App.Types.PathTests.Http.HttpTestServer;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md rows 62 and 63: compressed content cut short fails and takes nothing with it, and a
/// pack to a url is refused before anyone is asked.</summary>
public class GateCompressedTests : GateFixture
{
    // bytes a compression can't shrink much, so half an archive still holds much of them
    private static byte[] Content()
    {
        var content = new byte[64 * 1024];
        new Random(7).NextBytes(content);
        return content;
    }

    private static byte[] Compressed(Func<Stream, Stream> writer)
    {
        using var bytes = new MemoryStream();
        using (var into = writer(bytes)) into.Write(Content());
        return bytes.ToArray();
    }

    private static byte[] Archive(string format)
    {
        if (format == "gz") return Compressed(into => new GZipStream(into, CompressionLevel.Optimal, leaveOpen: true));
        if (format == "br") return Compressed(into => new BrotliStream(into, CompressionLevel.Fastest, leaveOpen: true));
        using var bytes = new MemoryStream();
        if (format == "zip")
        {
            using var zip = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true);
            using var entry = zip.CreateEntry("a.bin").Open();
            entry.Write(Content());
        }
        else
        {
            using var gzip = new GZipStream(bytes, CompressionLevel.Optimal, leaveOpen: true);
            using var tar = new TarWriter(gzip, TarEntryFormat.Pax);
            tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, "a.bin") { DataStream = new MemoryStream(Content()) });
        }
        return bytes.ToArray();
    }

    private async Task<global::app.data.@this> Unpack(byte[] archive, string name, string into)
    {
        System.IO.Directory.CreateDirectory(At("app", into));
        await System.IO.File.WriteAllBytesAsync(At("app", name), archive);
        return await Does(_root, Make.Action(User(_root), "archive", "unpack",
            ("Value", Place(_root, At("app", name))), ("Into", Place(_root, At("app", into)))));
    }

    // ── 62 ──

    [Test]
    [Arguments("gz")]
    [Arguments("br")]
    [Arguments("zip")]
    [Arguments("tar.gz")]
    public async Task AnArchiveCutInHalf_FailsItsUnpack_AndTheFileItWouldReplaceStays(string format)
    {
        var whole = Archive(format);
        // the whole one, to learn the name of the file it writes
        var control = await Unpack(whole, "whole." + format, "control");
        await Assert.That(control.Success).IsTrue().Because(control.Error?.Message ?? "");
        var written = System.IO.Path.GetFileName(System.IO.Directory.GetFiles(At("app", "control")).Single());

        // the same name in out/, taken by a file of the app's own
        System.IO.Directory.CreateDirectory(At("app", "out"));
        var there = At("app", "out", written == "whole" ? "cut" : written);
        await System.IO.File.WriteAllTextAsync(there, "mine");

        var result = await Unpack(whole[..(whole.Length / 2)], "cut." + format, "out");

        var left = System.IO.File.Exists(there) ? $"{new System.IO.FileInfo(there).Length} bytes" : "no file";
        await Assert.That(result.Success).IsFalse().Because($"it answered success, and there is {left}");
        await Assert.That(System.IO.File.Exists(there)).IsTrue().Because($"the file is gone ({result.Error?.Key})");
        await Assert.That(await System.IO.File.ReadAllTextAsync(there)).IsEqualTo("mine").Because(result.Error?.Key ?? "");
        await Assert.That(System.IO.Directory.GetFileSystemEntries(At("app", "out")).Length).IsEqualTo(1);
    }

    // ── 63 ──

    [Test]
    public async Task APackOfAFolderToAUrl_IsRefused_AndNobodyIsAsked()
    {
        using var server = new HttpTestServer();
        System.IO.Directory.CreateDirectory(At("outside"));
        await System.IO.File.WriteAllTextAsync(At("outside", "a.txt"), Held);
        Typed("y", "y", "y", "y");

        var result = await Does(_root, Make.Action(User(_root), "archive", "pack",
            ("Value", Place(_root, At("outside"))), ("Format", "tar"), ("To", server.NewResourceUrl())));

        await Assert.That(result.Success).IsFalse();
        await Assert.That(Shown).DoesNotContain("Allow an app to")
            .Because($"the answer was {result.Error?.Key}: {result.Error?.Message}, the url got {server.Requests.Count} requests");
        await Assert.That(server.Requests).IsEmpty();
    }
}
