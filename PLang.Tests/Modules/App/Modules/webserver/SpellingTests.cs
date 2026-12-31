using Disk = global::app.type.item.path.file.filesystem.@this;
using Place = global::app.type.item.path.file.place.@this;
using StatInfo = global::app.type.item.path.@this.StatInfo;
using File = global::app.module.webserver.type.route.@static.file.@this;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>A file is sent only by its name as the disk has it, in any case: a guard on its address reads the letters, and
/// some disks open it by other letters too. The disk here is one that does, whatever this machine's is.</summary>
public class SpellingTests : ServerFixture
{
    // Opens a name in any case, without the dots and spaces after it, by ss for ß, by one sign for two letters, and by a
    // short form: what Windows and macOS do between them.
    private sealed class Loose(Disk disk) : Disk(disk)
    {
        private static string Folded(string name)
            => name.TrimEnd('.', ' ').Replace("ß", "ss").Normalize(System.Text.NormalizationForm.FormKC).ToUpperInvariant();

        private static string? Real(string absolute)
        {
            var at = "/";
            foreach (var name in absolute.Split('/', System.StringSplitOptions.RemoveEmptyEntries))
            {
                if (!System.IO.Directory.Exists(at)) return null;
                var entry = System.IO.Directory.GetFileSystemEntries(at).FirstOrDefault(each => System.IO.Path.GetFileName(each) is var real
                    && (Folded(real) == Folded(name) || Folded(name) == Folded(real)[..System.Math.Min(6, Folded(real).Length)] + "~1"));
                if (entry == null) return null;
                at = entry;
            }
            return at;
        }

        protected internal override StatInfo Stat(Place p, global::app.actor.context.@this context)
        {
            if (Real(p.Absolute) is not { } real) return new(Exists: false);
            return System.IO.Directory.Exists(real) ? new(true, false)
                : new(true, true, global::app.type.item.size.@this.Create(new System.IO.FileInfo(real).Length, context), System.IO.File.GetLastWriteTimeUtc(real));
        }

        // each entry by the name the disk has it by, matched as this machine's .NET does: on Linux in the case it is written
        protected internal override IEnumerable<global::app.type.item.path.file.@this> List(Place folder, string pattern, bool recursive, global::app.type.item.path.Entry? entry = null)
            => (entry == global::app.type.item.path.Entry.folder ? System.IO.Directory.GetDirectories(Real(folder.Absolute)!, pattern)
                : System.IO.Directory.GetFiles(Real(folder.Absolute)!, pattern))
                .Select(each => new global::app.type.item.path.file.@this(System.IO.Path.Combine(folder.Absolute, System.IO.Path.GetFileName(each)), folder.Type)).ToList();
    }

    private async Task<global::app.data.@this> Found(global::app.actor.context.@this context, string address)
    {
        await using var server = new global::app.module.webserver.type.webserver.@this(null, 0, null, null, App.actor.list.User,
            new global::app.module.webserver.code.Kestrel());
        return await new File(server, new(address, App.type.list[typeof(global::app.module.webserver.type.path.@this)]), new Message("GET", address),
            context, "no-cache", false).Found();
    }

    private async Task<bool> IsSent(global::app.actor.context.@this context, string address) => (await Found(context, address)).Success;

    [Test]
    // as it is written, in any case, and an é that the disk has as two characters
    [Arguments("/videos-paid/film.mp4", true)]
    [Arguments("/VIDEOS-Paid/FILM.mp4", true)]
    [Arguments("/straße/2024/5", true)]
    [Arguments("/files/café.txt", true)]
    [Arguments("/FILES/CAFÉ.TXT", true)]
    [Arguments("/files/a [1] b*c.tar.GZ", true)]
    // by another spelling the disk opens it by
    [Arguments("/videos-paid./film.mp4", false)]
    [Arguments("/videos-paid /film.mp4", false)]
    [Arguments("/videos-paid/film.mp4.", false)]
    [Arguments("/VIDEOS~1/film.mp4", false)]
    [Arguments("/strasse/2024/5", false)]
    [Arguments("/straße/2024./5", false)]
    [Arguments("/straße/2024/5.", false)]
    [Arguments("/ﬁles/a.txt", false)]
    // what isn't there
    [Arguments("/videos-paid/nothing.mp4", false)]
    public async Task AFile_IsSentByItsNameAlone(string address, bool isSent)
    {
        foreach (var name in new[] { "videos-paid/film.mp4", "straße/2024/5", "files/a.txt", "files/cafe\u0301.txt", "files/A [1] b*c.tar.gz" }) Put(name, "x");
        using var context = new global::app.actor.context.@this(App, App.actor.list.User, parent: Ctx, filesystem: new Loose(App.filesystem));

        await Assert.That(await IsSent(context, address)).IsEqualTo(isSent);
    }

    // a disk with one name for a file is asked for no list of its folder, however many are in it; nor is a link out of the
    // app, which has the name in the other case, asked about
    [Test]
    public async Task ADiskWithOneNameForAFile_ReadsNoFolder()
    {
        if (!System.OperatingSystem.IsLinux()) return;
        Put("img/logo.png", "x");
        var disk = new Counting(App.filesystem);
        using var context = new global::app.actor.context.@this(App, App.actor.list.User, parent: Ctx, filesystem: disk);

        await Assert.That(await IsSent(context, "/img/logo.png")).IsTrue();

        await Assert.That(disk.Lists).IsEqualTo(0);
        System.IO.Directory.CreateSymbolicLink(System.IO.Path.Combine(Dir, "IMG"), "/usr");
        await Assert.That(await IsSent(context, "/img/logo.png")).IsTrue();
    }

    // what isn't there makes nobody read a folder, whatever its name is; what is there and has no plain letter in its name
    // has its folder read once, and only what may be it comes out of it
    [Test]
    [Arguments("/big/99", false)]
    [Arguments("/big/é", false)]
    [Arguments("/é", false)]
    [Arguments("/big", false)]
    [Arguments("/big/5", true)]
    [Arguments("/big/þú", true)]
    public async Task AFolderIsRead_OnlyForAFileThatIsThere(string address, bool isSent)
    {
        for (var i = 0; i < 100; i++) Put($"big/{i}.png", "x");
        Put("big/5", "x");
        Put("big/þú", "x");
        var disk = new Counting(App.filesystem);
        using var context = new global::app.actor.context.@this(App, App.actor.list.User, parent: Ctx, filesystem: disk);

        await Assert.That(await IsSent(context, address)).IsEqualTo(isSent);

        await Assert.That(disk.Lists).IsEqualTo(isSent ? 1 : 0);
        if (address == "/big/5") await Assert.That(disk.Entries).IsEqualTo(1);
    }

    // a folder that may be gone through and not read: its file isn't sent, and the refusal says why
    [Test]
    public async Task AFolderThatCantBeRead_IsSaid()
    {
        Put("closed/5", "x");
        using var context = new global::app.actor.context.@this(App, App.actor.list.User, parent: Ctx, filesystem: new Closed(App.filesystem));

        var found = await Found(context, "/closed/5");

        await Assert.That(found.Success).IsFalse();
        await Assert.That(found.Error!.Key).IsNotEqualTo("NotFound");
        await Assert.That(found.Error.Message).Contains("denied");
    }

    private sealed class Closed(Disk disk) : Disk(disk)
    {
        protected internal override IEnumerable<global::app.type.item.path.file.@this> List(Place folder, string pattern, bool recursive, global::app.type.item.path.Entry? entry = null)
            => throw new System.UnauthorizedAccessException($"Access to the path '{folder.Absolute}' is denied.");
    }

    private sealed class Counting(Disk disk) : Disk(disk)
    {
        public int Lists { get; private set; }

        public int Entries { get; private set; }

        protected internal override IEnumerable<global::app.type.item.path.file.@this> List(Place folder, string pattern, bool recursive, global::app.type.item.path.Entry? entry = null)
        {
            Lists++;
            var entries = base.List(folder, pattern, recursive, entry).ToList();
            Entries += entries.Count;
            return entries;
        }
    }
}
