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

        // each entry by the name the disk has it by
        protected internal override IEnumerable<global::app.type.item.path.file.@this> List(Place folder, string pattern, bool recursive, global::app.type.item.path.Entry? entry = null)
            => System.IO.Directory.GetFileSystemEntries(Real(folder.Absolute)!)
                .Where(each => System.IO.Directory.Exists(each) == (entry == global::app.type.item.path.Entry.folder))
                .Select(each => System.IO.Path.GetFileName(each)!)
                .Where(name => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, name))
                .Select(name => new global::app.type.item.path.file.@this(System.IO.Path.Combine(folder.Absolute, name), folder.Type)).ToList();
    }

    private async Task<bool> IsSent(global::app.actor.context.@this context, string address)
        => (await new File(new(address, App.type.list[typeof(global::app.module.webserver.type.path.@this)]), new Message("GET", address), context, "no-cache", false)
            .Found()).Success;

    [Test]
    // as it is written, in any case, and an é that the disk has as two characters
    [Arguments("/videos-paid/film.mp4", true)]
    [Arguments("/VIDEOS-Paid/FILM.mp4", true)]
    [Arguments("/straße/2024/5", true)]
    [Arguments("/files/café.txt", true)]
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
        foreach (var name in new[] { "videos-paid/film.mp4", "straße/2024/5", "files/a.txt", "files/cafe\u0301.txt" }) Put(name, "x");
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

    private sealed class Counting(Disk disk) : Disk(disk)
    {
        public int Lists { get; private set; }

        protected internal override IEnumerable<global::app.type.item.path.file.@this> List(Place folder, string pattern, bool recursive, global::app.type.item.path.Entry? entry = null)
        {
            Lists++;
            return base.List(folder, pattern, recursive, entry);
        }
    }
}
