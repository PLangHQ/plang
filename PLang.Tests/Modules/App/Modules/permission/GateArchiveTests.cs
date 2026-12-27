using System.Formats.Tar;
using Make = global::PLang.Tests.Shared.Make;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md rows 47, 48 and 50: what an unpack takes away is asked as a delete, an unpack that
/// only writes asks for no more than write, and a program outside the app is asked about before anyone looks for it.</summary>
public class GateArchiveTests : GateFixture
{
    private static void Write(string file, string content)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
        System.IO.File.WriteAllText(file, content);
    }

    private static void Tar(string file, params TarEntry[] entries)
    {
        using var stream = System.IO.File.Create(file);
        using var writer = new TarWriter(stream, TarEntryFormat.Pax);
        foreach (var entry in entries) writer.WriteEntry(entry);
    }

    private static PaxTarEntry File(string name, string content)
        => new(TarEntryType.RegularFile, name) { DataStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content)) };

    private static PaxTarEntry Link(string name, string target) => new(TarEntryType.SymbolicLink, name) { LinkName = target };

    private global::app.goal.step.action.@this Unpack(global::app.@this app, string archive, string into)
        => Make.Action(User(app), "archive", "unpack", ("Value", Place(app, archive)), ("Into", Place(app, into)));

    // the entry the archive holds at B: a link, or a file
    private static PaxTarEntry B(string kind) => kind == "link" ? Link("B", "elsewhere") : File("B", "new");

    // ── 47 ──

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    [Arguments("link")]
    [Arguments("file")]
    public async Task AnUnpackOverAFolderHoldingAStore_IsRefused_AndNothingIsDeleted(string kind)
    {
        Write(At("app", "B", "kept.txt"), "kept");
        Write(At("app", "B", ".data", "identity.key"), "the key");
        Tar(At("app", "a.tar"), B(kind));

        var result = await Does(_root, Unpack(_root, At("app", "a.tar"), At("app")));

        await Assert.That(System.IO.File.Exists(At("app", "B", ".data", "identity.key"))).IsTrue()
            .Because(result.Error?.Message ?? "it went on");
        await Assert.That(System.IO.File.Exists(At("app", "B", "kept.txt"))).IsTrue();
        await Assert.That(result.Error is global::app.error.StoreDenied).IsTrue().Because(result.Error?.Message ?? "it went on");
    }

    // the sub app unpacks into app/theirs/, which is its maker's and given to it for verbs
    private async Task<global::app.data.@this> IntoTheMakers(TarEntry[] entries, params Verb[] verbs)
    {
        System.IO.Directory.CreateDirectory(At("app", "theirs"));
        Tar(At("app", "sub", "a.tar"), entries);
        await Given(_root, _sub, At("app", "theirs"), verbs);
        await Given(_root, _sub, At("app", "theirs", "**"), verbs);
        return await Does(_sub, Unpack(_sub, At("app", "sub", "a.tar"), At("app", "theirs")));
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    [Arguments("link")]
    [Arguments("file")]
    public async Task AnUnpackOverAFolderOutside_GivenWriteAndNotDelete_IsRefused_AndNothingIsTouched(string kind)
    {
        Write(At("app", "theirs", "B", "kept.txt"), "kept");

        // read is given too, so the refusal can only be for the delete: what write alone does is row 48
        var result = await IntoTheMakers([B(kind)], Verb.read, Verb.write);

        await Assert.That(System.IO.File.Exists(At("app", "theirs", "B", "kept.txt"))).IsTrue()
            .Because(result.Error?.Message ?? "it went on");
        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
    }

    // ── 48 ──

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task AnUnpackIntoAnEmptyFolderOutside_GivenWriteAlone_GoesThrough_AndAsksNobody()
    {
        var result = await IntoTheMakers(
            [new PaxTarEntry(TarEntryType.Directory, "sub/"), File("sub/a.txt", "new"), Link("link", "sub/a.txt")], Verb.write);

        await Assert.That(result.Success).IsTrue().Because($"{result.Error?.Message}\nshown: {Shown}");
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "theirs", "sub", "a.txt"))).IsEqualTo("new");
        await Assert.That(new System.IO.FileInfo(At("app", "theirs", "link")).LinkTarget).IsEqualTo("sub/a.txt");
        await Assert.That(Shown).DoesNotContain("Allow an app to");
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task AnUnpackOverAFileOutside_GivenWriteAlone_ReplacesIt_AndAsksNobody()
    {
        Write(At("app", "theirs", "a.txt"), "old");

        var result = await IntoTheMakers([File("a.txt", "new")], Verb.write);

        await Assert.That(result.Success).IsTrue().Because($"{result.Error?.Message}\nshown: {Shown}");
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "theirs", "a.txt"))).IsEqualTo("new");
        await Assert.That(Shown).DoesNotContain("Allow an app to");
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    [Arguments("link")]
    [Arguments("file")]
    public async Task AnUnpackOverAFolderOutside_GivenDeleteToo_GoesThrough(string kind)
    {
        Write(At("app", "theirs", "B", "kept.txt"), "kept");

        var result = await IntoTheMakers([B(kind)], Verb.write, Verb.delete);

        await Assert.That(result.Success).IsTrue().Because($"{result.Error?.Message}\nshown: {Shown}");
        await Assert.That(System.IO.Directory.Exists(At("app", "theirs", "B"))).IsFalse();
    }

    // ── 51 ──

    // nothing is given on the folder: the pack asks about it
    [Test]
    [Arguments("tar")]
    [Arguments("zip")]
    public async Task APackWhoseFoldersQuestionWaits_AnswersTheQuestion_AndLeavesNoArchive(string format)
    {
        Write(At("outside", "a.txt"), Held);

        var ran = await Waiting(Make.Action(User(_root), "archive", "pack",
            ("Value", Place(_root, At("outside"))), ("Format", format), ("To", Place(_root, At("app", "out." + format)))));

        await Waits(ran);
        await Assert.That(System.IO.File.Exists(At("app", "out." + format))).IsFalse();
    }

    // ── 52 ──

    // the entries the archive holds, by name as written
    private static List<string> Entries(string archive, string format)
    {
        var names = new List<string>();
        using var stream = System.IO.File.OpenRead(archive);
        if (format == "zip")
        {
            using var zip = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Read);
            names.AddRange(zip.Entries.Select(entry => entry.FullName));
        }
        else
        {
            using var tar = new TarReader(stream);
            while (tar.GetNextEntry() is { } entry) names.Add(entry.Name);
        }
        return names;
    }

    [Test]
    [Arguments("tar")]
    [Arguments("zip")]
    public async Task APack_KeepsAnEmptyFolder_AndWritesEachFolderOnce(string format)
    {
        System.IO.Directory.CreateDirectory(At("app", "photos", "empty"));
        Write(At("app", "photos", "full", "a.txt"), "a");
        var archive = At("app", "out." + format);

        var packed = await Does(_root, Make.Action(User(_root), "archive", "pack",
            ("Value", Place(_root, At("app", "photos"))), ("Format", format), ("To", Place(_root, archive))));
        await packed.IsSuccess();
        var unpacked = await Does(_root, Unpack(_root, archive, At("app", "elsewhere")));
        await unpacked.IsSuccess();

        var names = Entries(archive, format).Select(name => name.TrimEnd('/')).ToList();
        await Assert.That(names.Count).IsEqualTo(names.Distinct().Count()).Because(string.Join(", ", names));
        await Assert.That(System.IO.Directory.GetFiles(At("app", "elsewhere"), "a.txt", SearchOption.AllDirectories).Length).IsEqualTo(1);
        var empty = System.IO.Directory.GetDirectories(At("app", "elsewhere"), "empty", SearchOption.AllDirectories);
        await Assert.That(empty.Length).IsEqualTo(1).Because(string.Join(", ", names));
        await Assert.That(System.IO.Directory.GetFileSystemEntries(empty[0])).IsEmpty();
    }

    // ── 58: a pack and a copy take a link as the link ──

    // app/tree holds a.txt and a link to outside/, which the app may not read
    private void TreeWithALinkOut()
    {
        Write(At("outside", "not-yours.txt"), Held);
        Write(At("app", "tree", "a.txt"), "a");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "link"), At("outside"));
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    [Arguments("tar")]
    [Arguments("zip")]
    public async Task APackOfAFolderWithALinkOutside_TakesTheLink_AndNothingUnderIt(string format)
    {
        TreeWithALinkOut();
        var archive = At("app", "out." + format);

        var result = await Does(_root, Make.Action(User(_root), "archive", "pack",
            ("Value", Place(_root, At("app", "tree"))), ("Format", format), ("To", Place(_root, archive))));

        await result.IsSuccess();
        var names = Entries(archive, format).Select(name => name.TrimEnd('/')).ToList();
        await Assert.That(names).Contains("link");
        await Assert.That(names.Where(name => name.StartsWith("link/")).ToList()).IsEmpty();
        await Assert.That(Shown).DoesNotContain("Allow an app to");
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ACopyOfAFolderWithALinkOutside_CopiesTheLink_AndNothingUnderIt()
    {
        TreeWithALinkOut();

        var result = await Does(_root, Make.Action(User(_root), "file", "copy",
            ("Source", Place(_root, At("app", "tree"))), ("Destination", Place(_root, At("app", "copied")))));

        await Assert.That(result.Success).IsTrue().Because($"{result.Error?.Message}\nshown: {Shown}");
        await Assert.That(new System.IO.DirectoryInfo(At("app", "copied", "link")).LinkTarget).IsEqualTo(At("outside"));
        await Assert.That(System.IO.File.Exists(At("app", "copied", "a.txt"))).IsTrue();
        await Assert.That(Shown).DoesNotContain("Allow an app to");
    }

    // ── 60: what an unpack would replace stays when the entry can't be read ──

    [Test]
    public async Task ATarCutShortInTheEntryThatWouldReplaceAFile_LeavesTheFileAsItWas()
    {
        Write(At("app", "into", "a.txt"), "mine");
        var whole = At("app", "whole.tar");
        Tar(whole, File("a.txt", new string('x', 8192)));
        // the entry's header and the first of its content, then nothing
        System.IO.File.WriteAllBytes(At("app", "cut.tar"), System.IO.File.ReadAllBytes(whole)[..3072]);

        var result = await Does(_root, Unpack(_root, At("app", "cut.tar"), At("app", "into")));

        await result.IsFailure();
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "into", "a.txt"))).IsEqualTo("mine");
        await Assert.That(System.IO.Directory.GetFileSystemEntries(At("app", "into")).Select(System.IO.Path.GetFileName))
            .IsEquivalentTo(new[] { "a.txt" });
    }

    // a gzip header over bytes that aren't deflate; what it holds is named unpacked, a file that is there
    [Test]
    public async Task ABadGzipUnpackedOverAFile_LeavesTheFileAsItWas()
    {
        Write(At("app", "out", "unpacked"), "the old file");
        var context = User(_root);
        var bad = new MemoryStream([0x1f, 0x8b, 8, 0, 0, 0, 0, 0, 0, 3, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff]);
        var held = new global::app.module.archive.type.archive.held.@this(
            _root.type.list[typeof(global::app.module.archive.type.archive.held.@this)], "file", "unpacked");
        var gzip = (global::app.module.archive.type.archive.kind.@this)_root.type.list[typeof(global::app.module.archive.type.archive.@this)].kind["gzip"]!;

        var result = await gzip.Unpack(bad, held, (global::app.type.item.path.file.@this)Place(_root, At("app", "out")),
            global::app.type.item.size.@this.Create(1000000, context), context);

        await Assert.That(result.Error?.Key).IsEqualTo("UnpackFailed").Because(result.Error?.Message ?? "it went on");
        await Assert.That(System.IO.File.Exists(At("app", "out", "unpacked"))).IsTrue().Because("the file is gone");
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "out", "unpacked"))).IsEqualTo("the old file");
        await Assert.That(System.IO.Directory.GetFileSystemEntries(At("app", "out")).Select(System.IO.Path.GetFileName))
            .IsEquivalentTo(new[] { "unpacked" });
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkUnpackedOverAFile_ReplacesTheFile()
    {
        Write(At("app", "into", "a.txt"), "mine");
        Write(At("app", "into", "other.txt"), "other");
        Tar(At("app", "a.tar"), Link("a.txt", "other.txt"));

        var result = await Does(_root, Unpack(_root, At("app", "a.tar"), At("app", "into")));

        await result.IsSuccess();
        await Assert.That(new System.IO.FileInfo(At("app", "into", "a.txt")).LinkTarget).IsEqualTo("other.txt");
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "into", "other.txt"))).IsEqualTo("other");
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task AFileUnpackedOverALink_ReplacesTheLink_AndNeverWritesThroughIt()
    {
        Write(At("app", "into", "other.txt"), "other");
        System.IO.File.CreateSymbolicLink(At("app", "into", "a.txt"), "other.txt");
        Tar(At("app", "a.tar"), File("a.txt", "new"));

        var result = await Does(_root, Unpack(_root, At("app", "a.tar"), At("app", "into")));

        await result.IsSuccess();
        await Assert.That(new System.IO.FileInfo(At("app", "into", "a.txt")).LinkTarget).IsNull();
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "into", "a.txt"))).IsEqualTo("new");
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "into", "other.txt"))).IsEqualTo("other");
    }

    // ── 81 to 83: a pack walks a folder as a copy does (61) ──

    private async Task<(global::app.data.@this result, List<string> names)> Packed(string folder, string archive, string format)
    {
        var result = await Does(_root, Make.Action(User(_root), "archive", "pack",
            ("Value", Place(_root, folder)), ("Format", format), ("To", Place(_root, archive))));
        return (result, System.IO.File.Exists(archive) ? Entries(archive, format).Select(name => name.TrimEnd('/')).ToList() : []);
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    [Arguments("tar")]
    [Arguments("zip")]
    public async Task APackOfAFolderHoldingALinkThatLeadsNowhere_TakesTheLink(string format)
    {
        Write(At("app", "tree", "a.txt"), "a");
        System.IO.File.CreateSymbolicLink(At("app", "tree", "nowhere"), "not-there");

        var (result, names) = await Packed(At("app", "tree"), At("app", "out." + format), format);

        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        await Assert.That(names).Contains("nowhere");
        await Assert.That(names).Contains("a.txt");
    }

    [Test]
    [Arguments("tar")]
    [Arguments("zip")]
    public async Task APackOfAFolderOutside_AsksOnceAboutIt(string format)
    {
        Write(At("outside", "a.txt"), "a");
        Write(At("outside", "one", "b.txt"), "b");
        Write(At("outside", "one", "two", "c.txt"), "c");
        Typed("y", "y", "y", "y", "y", "y", "y", "y");

        var (result, names) = await Packed(At("outside"), At("app", "out." + format), format);

        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        await Assert.That(names).Contains("one/two/c.txt");
        await Assert.That(Shown.Split("Allow an app to").Length - 1).IsEqualTo(1).Because(Shown);
    }

    // the app's own folder, with its stores and a sub app's, packed to a place outside it
    [Test]
    [Arguments("tar")]
    [Arguments("zip")]
    public async Task APackOfTheAppsOwnFolder_HoldsNoStore(string format)
    {
        Write(At("app", ".data", "key.txt"), "the app's key");
        Write(At("app", "sub", ".data", "key.txt"), "the sub app's key");
        Write(At("app", "sub", "kept.txt"), "kept");
        System.IO.Directory.CreateDirectory(At("there"));
        await _root.Give(Place(_root, At("there", "app." + format)), Verb.write);

        var (result, names) = await Packed(At("app"), At("there", "app." + format), format);

        await Assert.That(result.Success).IsTrue().Because($"{result.Error?.Message}\nshown: {Shown}");
        await Assert.That(names).Contains("secret.txt");
        await Assert.That(names).Contains("sub/kept.txt");
        await Assert.That(names.Where(name => name.Split('/').Contains(".data")).ToList()).IsEmpty();
    }

    // a link into the stores goes in as the link's text: nothing of what it leads to
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    [Arguments("tar")]
    [Arguments("zip")]
    public async Task APackOfAFolderHoldingALinkIntoTheStores_TakesNothingFromThem(string format)
    {
        Write(At("app", ".data", "kept", "key.txt"), Held);
        Write(At("app", "tree", "a.txt"), "a");
        System.IO.File.CreateSymbolicLink(At("app", "tree", "tofile"), "../.data/kept/key.txt");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "tofolder"), "../.data/kept");

        var (result, names) = await Packed(At("app", "tree"), At("app", "out." + format), format);

        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        await Assert.That(names.Order().ToList()).IsEquivalentTo(new[] { "a.txt", "tofile", "tofolder" });
        await Assert.That(LinkIn(At("app", "out." + format), format, "tofile")).IsEqualTo("../.data/kept/key.txt");
        await Assert.That(LinkIn(At("app", "out." + format), format, "tofolder")).IsEqualTo("../.data/kept");
    }

    // what the archive itself holds for a link: a tar's link name, a zip entry's content
    private static string LinkIn(string archive, string format, string name)
    {
        using var stream = System.IO.File.OpenRead(archive);
        if (format == "zip")
        {
            using var zip = new System.IO.Compression.ZipArchive(stream);
            using var reader = new StreamReader(zip.GetEntry(name)!.Open());
            return reader.ReadToEnd();
        }
        using var tar = new TarReader(stream);
        while (tar.GetNextEntry() is { } entry)
            if (entry.Name == name) return entry.LinkName;
        return "";
    }

    // ── 98 ──

    // packed as one file, a folder needs a bundle; but what is there outside is told only to who may read it
    [Test]
    public async Task APackAsOneFile_OfAFolderOutsideNobodyGave_IsRefused_BeforeItIsCalledAFolder()
    {
        Write(At("outside", "a.txt"), Held);
        var archive = At("app", "out.gz");

        var result = await Does(_root, Make.Action(User(_root), "archive", "pack",
            ("Value", Place(_root, At("outside"))), ("Format", "gzip"), ("To", Place(_root, archive))));

        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
        await Assert.That(result.Error!.Message).DoesNotContain("is a folder");
        await Assert.That(System.IO.File.Exists(archive)).IsFalse();
    }

    // ── 76: a link that can't be made takes nothing with it ──

    // a link entry over a file, its target longer than the OS takes for a link
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkThatCantBeMadeOverAFile_LeavesTheFileAsItWas()
    {
        Write(At("app", "into", "a.txt"), "mine");
        Tar(At("app", "a.tar"), Link("a.txt", string.Join("/", Enumerable.Repeat("abcdefgh", 700))));

        var result = await Does(_root, Unpack(_root, At("app", "a.tar"), At("app", "into")));

        await result.IsFailure();
        await Assert.That(System.IO.File.Exists(At("app", "into", "a.txt"))).IsTrue().Because($"the file is gone: {result.Error?.Message}");
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "into", "a.txt"))).IsEqualTo("mine");
    }

    // ── 50 ──

    // a program named by its path outside the root app: one that is there, and one that isn't
    private string Program(bool there)
    {
        if (there) Write(At("outside", "program"), "#!/bin/sh\n");
        return Place(_root, At("outside", "program")).Raw;
    }

    private Task<global::app.data.@this> Started(string program)
        => Does(_root, Make.Action(User(_root), "terminal", "start", ("App", program)));

    private int Asked(string verb) => Shown.Split("Allow an app to " + verb + " ").Length - 1;

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AProgramOutside_WithoutPermission_AnswersTheSame_WhetherItIsThereOrNot(bool there)
    {
        var result = await Started(Program(there));

        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
        await Assert.That(Asked("execute")).IsEqualTo(1).Because(Shown);
        await Assert.That(Asked("read")).IsEqualTo(0).Because(Shown);
    }

    [Test]
    public async Task AProgramThatIsNotThere_AllowedToRun_IsNotFound_AndReadIsNeverAsked()
    {
        var program = Program(there: false);
        Typed("y", "n");

        var result = await Started(program);

        await Assert.That(result.Error?.Key).IsEqualTo("ProgramNotFound").Because(result.Error?.Message ?? "it went on");
        await Assert.That(Asked("execute")).IsEqualTo(1).Because(Shown);
        await Assert.That(Asked("read")).IsEqualTo(0).Because(Shown);
    }
}
