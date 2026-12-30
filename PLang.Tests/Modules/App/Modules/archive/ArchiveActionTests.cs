using Archive = global::app.module.archive.type.archive.@this;
using Kind = global::app.module.archive.type.archive.kind.@this;

namespace PLang.Tests.App.Modules.archive;

/// <summary>
/// archive.pack and archive.unpack: the value decides what is packed (a Data whole, a file's contents and name, a folder
/// as a bundle), the archive says what it holds, and unpacking gives that back — a Data as the Data, a file or a folder
/// into a folder.
/// </summary>
public class ArchiveActionTests : IDisposable
{
    private readonly string _root;
    private readonly global::app.@this _app;

    public ArchiveActionTests()
    {
        _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "plang_archive_" + Guid.NewGuid().ToString("N"))).FullName;
        _app = global::PLang.Tests.Parent.App(_root).Testing();
    }

    public void Dispose()
    {
        _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        Directory.Delete(_root, true);
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    private string OnDisk(string plang) => Path.Combine(_root, plang.TrimStart('/'));

    private global::app.data.@this<global::app.type.item.choice.@this<Kind>> Format(string name)
        => new global::app.data.@this("", name, context: Ctx).As<global::app.type.item.choice.@this<Kind>>();

    private global::app.data.@this<global::app.type.item.path.@this> At(string plang)
        => Ctx.Ok<global::app.type.item.path.@this>(global::app.type.item.path.@this.Resolve(plang, Ctx));

    private async Task<global::app.data.@this> Pack(global::app.data.@this value, string? format = null, string? to = null)
    {
        // an option not given is as the action has it when it is left out
        var left = new global::app.module.archive.pack(Ctx);
        var action = new global::app.module.archive.pack(Ctx)
        {
            Value = value,
            Format = format == null ? left.Format : Format(format),
            To = to == null ? left.To : At(to),
        };
        await action.Attach(null, Ctx);
        return await action.Start();
    }

    private async Task<global::app.data.@this> Unpack(object archive, string? into = null, string? format = null, long? max = null)
    {
        var left = new global::app.module.archive.unpack(Ctx);
        var action = new global::app.module.archive.unpack(Ctx)
        {
            Value = global::app.data.@this<Archive>.From(new global::app.data.@this("archive", archive, context: Ctx)),
            Into = into == null ? left.Into : At(into),
            Format = format == null ? left.Format : Format(format),
            Max = max == null ? left.Max : global::app.type.item.size.@this.Create(max.Value, Ctx),
        };
        await action.Attach(null, Ctx);
        return await action.Start();
    }

    private global::app.data.@this Text(string name, string value)
        => new(name, value, _app.type.list.Stamp("text/plain", Ctx), context: Ctx);

    // ---- a value: packed as its Data whole, unpacked back to it ----

    [Test]
    [Arguments("gzip")]
    [Arguments("deflate")]
    [Arguments("brotli")]
    public async Task AValue_RoundTrips_InEachCompression(string format)
    {
        var packed = await Pack(Text("note", "The quick brown fox jumps over the lazy dog"), format);

        await packed.IsSuccess();
        var archive = (Archive)(await packed.Value())!;
        await Assert.That(archive.Format!.Name).IsEqualTo(format);
        await Assert.That(archive.Held!.IsData).IsTrue();
        var restored = await Unpack(archive);
        await restored.IsSuccess();
        await Assert.That((await restored.Value())?.ToString()).IsEqualTo("The quick brown fox jumps over the lazy dog");
    }

    // Packing writes the Data whole in plang's own format, signed as it leaves (sign-if-missing); unpacking reads it
    // back and verifies that signature — with real crypto, the hash read back is the hash signed.
    [Test]
    public async Task ASignedValue_RoundTrips_WithRealSigning()
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "plang_archive_signed_" + Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            await using var app = global::PLang.Tests.Parent.App(root);
            await app.Test().list.Open();
            app.TestIdentity();
            var ctx = app.actor.list.User.Context;
            await ctx.Variable.Set("original", new global::app.data.@this("original", "The quick brown fox jumps over the lazy dog.",
                app.type.list.Stamp("text/plain", ctx), context: ctx));

            // as a step runs them: the value read from %original%, the archive kept in %archived% and read from there
            var packed = await (await ctx.Action("archive.pack(Value=%original%)")).Start(ctx);
            await packed.IsSuccess();
            await ctx.Variable.Set("archived", packed);
            var restored = await (await ctx.Action("archive.unpack(Value=%archived%)")).Start(ctx);

            await restored.IsSuccess();
            await Assert.That((await restored.Value())?.ToString()).IsEqualTo("The quick brown fox jumps over the lazy dog.");
        }
        finally { Directory.Delete(root, true); }
    }

    [Test]
    public async Task NoFormatNamed_IsGzip()
    {
        var archive = (Archive)(await (await Pack(Text("note", "hi"))).Value())!;

        await Assert.That(archive.Format!.Name).IsEqualTo("gzip");
        await Assert.That(new global::app.data.@this("a", archive, context: Ctx).Type.kind.Name).IsEqualTo("gzip");
    }

    // The value and what is on it come back, nothing of what is about it; its name is the variable it is written to,
    // never the archive's.
    [Test]
    public async Task AValuesProperties_SurviveTheRoundTrip()
    {
        var value = Text("note", "Hello");
        value.Properties["metadata"] = "about it";
        value.Property.Add("lang", new global::app.data.@this("lang", "on it", context: Ctx));

        var restored = await Unpack((await (await Pack(value)).Value())!);

        await restored.IsSuccess();
        await Assert.That((await restored.Value())?.ToString()).IsEqualTo("Hello");
        await Assert.That(restored.Properties.Contains("metadata")).IsFalse();
        await Assert.That((await restored.Property["lang"]!.Value())?.ToString()).IsEqualTo("on it");
    }

    [Test]
    public async Task CorruptBytes_AreRefused()
    {
        var gzipKind = (Kind)_app.type.list["archive"].kind["gzip"]!;
        var archive = new Archive([0xFF, 0xFE, 0x00, 0x42],
            new global::app.module.archive.type.archive.held.@this(_app.type.list[typeof(global::app.module.archive.type.archive.held.@this)], "data"),
            Ctx.App.type.list[new global::app.type.@this("archive", gzipKind.Name), Ctx]);

        var restored = await Unpack(archive);

        await restored.IsFailure();
        await Assert.That(restored.Error!.Key).IsEqualTo("UnpackFailed");
    }

    [Test]
    public async Task MoreThanItsMax_IsRefused_AsItPassesIt()
    {
        var archive = (Archive)(await (await Pack(Text("big", new string('x', 10_000)))).Value())!;

        var restored = await Unpack(archive, max: 1000);

        await restored.IsFailure();
        await Assert.That(restored.Error!.Key).IsEqualTo("ArchiveTooLarge");
    }

    [Test]
    public async Task AnArchive_RidesTheWire_AsWhatItHolds()
    {
        var archive = (await (await Pack(Text("note", "wired"))).Value())!;
        var data = new global::app.data.@this("archived", archive, context: Ctx);
        using var wire = new MemoryStream();
        await (await _app.type.list.Plang.Encode(wire, data, Ctx)).IsSuccess();

        var back = await _app.type.list.Plang.Decode(wire.ToArray(), Ctx);

        await Assert.That(System.Text.Encoding.UTF8.GetString(wire.ToArray())).Contains("\"held\":{\"type\":\"data\"");
        await back.IsSuccess();
        var read = (Archive)(await back.Value())!;
        await Assert.That(read.Format!.Name).IsEqualTo("gzip");
        await Assert.That(read.Held!.IsData).IsTrue();
        await Assert.That((await (await Unpack(read)).Value())?.ToString()).IsEqualTo("wired");
    }

    // ---- a file: its contents and its name, unpacked into a folder ----

    [Test]
    public async Task AFile_PacksItsContentsAndName_AndUnpacksIntoAFolder()
    {
        File.WriteAllText(OnDisk("/a.txt"), "file content");
        var file = new global::app.data.@this("f", global::app.type.item.path.@this.Resolve("/a.txt", Ctx), context: Ctx);

        var archive = (Archive)(await (await Pack(file)).Value())!;
        var unpacked = await Unpack(archive, into: "/out");

        await Assert.That(archive.Held!.Of.ToString()).IsEqualTo("file");
        await Assert.That(archive.Held.Name!.ToString()).IsEqualTo("a.txt");
        await unpacked.IsSuccess();
        await Assert.That(File.ReadAllText(OnDisk("/out/a.txt"))).IsEqualTo("file content");
    }

    // What an archive says it holds is the archive's word, never trusted: a file named ../escape.txt lands inside.
    [Test]
    public async Task AHeldFilesName_ClimbingOut_StaysInside()
    {
        var gz = new MemoryStream();
        using (var zip = new System.IO.Compression.GZipStream(gz, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
            zip.Write("escaped?"u8);
        var gzipKind = (Kind)_app.type.list["archive"].kind["gzip"]!;
        var archive = new Archive(gz.ToArray(),
            new global::app.module.archive.type.archive.held.@this(_app.type.list[typeof(global::app.module.archive.type.archive.held.@this)], "file", "../../escape.txt"),
            Ctx.App.type.list[new global::app.type.@this("archive", gzipKind.Name), Ctx]);

        var unpacked = await Unpack(archive, into: "/out/deep");

        await unpacked.IsSuccess();
        await Assert.That(File.Exists(OnDisk("/escape.txt"))).IsFalse();
        await Assert.That(File.Exists(OnDisk("/out/escape.txt"))).IsFalse();
        await Assert.That(File.ReadAllText(OnDisk("/out/deep/escape.txt"))).IsEqualTo("escaped?");
    }

    [Test]
    public async Task AnArchivedFile_WithNoFolder_IsRefused()
    {
        File.WriteAllText(OnDisk("/a.txt"), "file content");
        var archive = (await (await Pack(new global::app.data.@this("f", global::app.type.item.path.@this.Resolve("/a.txt", Ctx), context: Ctx))).Value())!;

        var unpacked = await Unpack(archive);

        await unpacked.IsFailure();
        await Assert.That(unpacked.Error!.Key).IsEqualTo("UnpackNeedsFolder");
    }

    [Test]
    public async Task AGzFileAtRest_UnpacksAsTheFileItHolds()
    {
        using (var gz = new System.IO.Compression.GZipStream(File.Create(OnDisk("/notes.txt.gz")), System.IO.Compression.CompressionLevel.Optimal))
            gz.Write("from elsewhere"u8);

        var unpacked = await Unpack(global::app.type.item.path.@this.Resolve("/notes.txt.gz", Ctx), into: "/out");

        await unpacked.IsSuccess();
        await Assert.That(File.ReadAllText(OnDisk("/out/notes.txt"))).IsEqualTo("from elsewhere");
    }

    // ---- a folder: a bundle, its format named or by To's name ----

    private void Photos()
    {
        Directory.CreateDirectory(OnDisk("/photos/2024"));
        File.WriteAllText(OnDisk("/photos/a.jpg"), "a");
        File.WriteAllText(OnDisk("/photos/2024/b.jpg"), "b");
    }

    private global::app.data.@this Folder(string plang) => new("folder", global::app.type.item.path.@this.Resolve(plang, Ctx), context: Ctx);

    [Test]
    [Arguments("/backup/photos.tar.gz")]
    [Arguments("/backup/photos.tar")]
    [Arguments("/backup/photos.zip")]
    public async Task AFolder_PacksToAPath_InTheFormatItsNameEndsIn_AndUnpacksBack(string to)
    {
        Photos();

        var packed = await Pack(Folder("/photos"), to: to);
        var unpacked = await Unpack(global::app.type.item.path.@this.Resolve(to, Ctx), into: "/restored");

        await packed.IsSuccess();
        await unpacked.IsSuccess();
        await Assert.That(File.ReadAllText(OnDisk("/restored/a.jpg"))).IsEqualTo("a");
        await Assert.That(File.ReadAllText(OnDisk("/restored/2024/b.jpg"))).IsEqualTo("b");
    }

    // `pack /photos to …`: the step writes the folder as text; a bundle reads it as the path it names.
    [Test]
    public async Task AFolderWrittenAsText_IsTheFolderItNames()
    {
        Photos();

        var packed = await Pack(Text("folder", "/photos"), to: "/backup/photos.zip");
        var unpacked = await Unpack(global::app.type.item.path.@this.Resolve("/backup/photos.zip", Ctx), into: "/restored");

        await packed.IsSuccess();
        await unpacked.IsSuccess();
        await Assert.That(File.ReadAllText(OnDisk("/restored/2024/b.jpg"))).IsEqualTo("b");
    }

    [Test]
    public async Task AFolder_WithNoBundleNamed_IsRefused()
    {
        Photos();

        var packed = await Pack(Folder("/photos"));

        await packed.IsFailure();
        await Assert.That(packed.Error!.Key).IsEqualTo("PackNeedsBundle");
        await Assert.That(packed.Error.Message).Contains("name a bundle");
    }

    [Test]
    public async Task AFolder_PackedInMemory_UnpacksIntoAFolder()
    {
        Photos();

        var archive = (Archive)(await (await Pack(Folder("/photos"), "zip")).Value())!;
        var unpacked = await Unpack(archive, into: "/restored");

        await Assert.That(archive.Held!.Of.ToString()).IsEqualTo("folder");
        await unpacked.IsSuccess();
        await Assert.That(File.ReadAllText(OnDisk("/restored/2024/b.jpg"))).IsEqualTo("b");
    }

    // ---- a folder packs whole, or not at all ----

    // a disk one folder of which can't be read
    private sealed class Closed(global::app.type.item.path.file.filesystem.@this disk, string closed)
        : global::app.type.item.path.file.filesystem.@this(disk)
    {
        protected internal override IEnumerable<global::app.type.item.path.file.@this> List(global::app.type.item.path.file.place.@this at, string pattern, bool recursive, global::app.type.item.path.Entry? entry = null)
            => at.Absolute == closed ? throw new UnauthorizedAccessException($"Access to the path '{closed}' is denied.")
                : base.List(at, pattern, recursive, entry);
    }

    [Test]
    public async Task AFolderHoldingOneThatCantBeRead_IsNotPacked_NamingIt()
    {
        Directory.CreateDirectory(OnDisk("/album/closed"));
        File.WriteAllText(OnDisk("/album/a.txt"), "a");
        File.WriteAllText(OnDisk("/album/closed/b.txt"), "b");
        using var context = new global::app.actor.context.@this(_app, _app.actor.list.User, parent: Ctx,
            filesystem: new Closed(_app.filesystem, OnDisk("/album/closed")));
        var action = new global::app.module.archive.pack(context)
        {
            Value = context.Ok(global::app.type.item.path.@this.Resolve("/album", context)),
            Format = Format("tar"),
        };
        await action.Attach(null, context);

        var packed = await action.Start();

        await packed.IsFailure();
        await Assert.That(packed.Error!.Message).Contains("/album/closed");
    }

    [Test]
    [Arguments("tar")]
    [Arguments("zip")]
    public async Task ALinkToAFolder_IsPackedAsTheLink(string format)
    {
        Directory.CreateDirectory(OnDisk("/album/real"));
        File.WriteAllText(OnDisk("/album/real/a.txt"), "a");
        File.CreateSymbolicLink(OnDisk("/album/linked"), "real");

        var packed = await Pack(Ctx.Ok(global::app.type.item.path.@this.Resolve("/album", Ctx)), format);
        await packed.IsSuccess();
        await (await Unpack((await packed.Value())!, into: "/out")).IsSuccess();

        await Assert.That(new FileInfo(OnDisk("/out/linked")).LinkTarget).IsEqualTo("real");
        await Assert.That(File.ReadAllText(OnDisk("/out/real/a.txt"))).IsEqualTo("a");
    }

    [Test]
    public async Task AFormatNoOneReads_IsRefused_NamingItsFirstBytes()
    {
        File.WriteAllBytes(OnDisk("/layer.bin"), [0x28, 0xb5, 0x2f, 0xfd, 0, 0, 0, 0]);

        var unpacked = await Unpack(global::app.type.item.path.@this.Resolve("/layer.bin", Ctx), into: "/out");

        await unpacked.IsFailure();
        await Assert.That(unpacked.Error!.Key).IsEqualTo("UnpackNotSupported");
        await Assert.That(unpacked.Error.Message).Contains("28B52FFD");
    }

    [Test]
    public async Task TheSettingsMax_AppliesWhenTheStepSaysNone()
    {
        var archive = (Archive)(await (await Pack(Text("big", new string('x', 10_000)))).Value())!;
        await (await new global::app.type.item.variable.parser.@this("%!archive.setting.max%", Ctx.App.type.list).Variable.Single()
            .Set(Ctx.Ok(Ctx.Text("1 kB")), Ctx)).IsSuccess();

        var restored = await Unpack(archive);

        await restored.IsFailure();
        await Assert.That(restored.Error!.Key).IsEqualTo("ArchiveTooLarge");
        await Assert.That(restored.Error.Message).Contains("1 kB");
    }
}
