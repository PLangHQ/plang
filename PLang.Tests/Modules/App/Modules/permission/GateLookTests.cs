using System.Runtime.InteropServices;
using Disk = global::app.type.item.path.file.filesystem.@this;
using Place = global::app.type.item.path.file.place.@this;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.Modules.permission;

/// <summary>What opens by a name is looked at right before, whoever opens it: a link put on the way after the gate's
/// answer is <c>PlaceMoved</c>, and nothing outside is opened. Each case moves the link between the two by hand, with
/// nothing to race: a disk that moves it as the step before the opening runs, or the opener's own two halves.</summary>
[RunOn(TUnit.Core.Enums.OS.Linux)]
public class GateLookTests : GateFixture
{
    private sealed class Hooked(Disk disk) : Disk(disk)
    {
        public Action? AfterMode;
        public Action<Place>? AfterStat;
        public Action? Creating;

        protected internal override void Mode(Place p, System.IO.UnixFileMode mode)
        {
            base.Mode(p, mode);
            var now = AfterMode;
            AfterMode = null;
            now?.Invoke();
        }

        protected internal override global::app.type.item.path.@this.StatInfo Stat(Place p, global::app.actor.context.@this context)
        {
            var stat = base.Stat(p, context);
            AfterStat?.Invoke(p);
            return stat;
        }

        protected internal override void Create(Place p)
        {
            var now = Creating;
            Creating = null;
            now?.Invoke();
            base.Create(p);
        }
    }

    private global::app.actor.context.@this On(Disk disk) => new(_root, _root.actor.list.User, parent: User(_root), filesystem: disk);

    private void Put(string content, params string[] file)
    {
        var at = At(file);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(at)!);
        System.IO.File.WriteAllText(at, content);
    }

    // app/spot becomes a link to private/, outside the app, what it held set aside
    private void SpotBecomesALink()
    {
        System.IO.Directory.Move(At("app", "spot"), At("aside"));
        System.IO.Directory.CreateSymbolicLink(At("app", "spot"), At("private"));
    }

    private async Task<Place> Asked(string absolute, Verb verb)
    {
        var allowed = await Place(_root, absolute).Authorize(verb, User(_root));
        await Assert.That(allowed.Success && !allowed.Exits).IsTrue().Because(allowed.Error?.Message ?? "it waits");
        return (Place)allowed.Peek();
    }

    // the key of what stopped it, answered or thrown; null when nothing did
    private static async Task<string?> Stopped(Func<Task<global::app.data.@this?>> work)
    {
        try { return (await work())?.Error?.Key; }
        catch (global::app.error.AppException ex) { return ex.Error.Key; }
    }

    // ── 35: one case each thing that opens by a name ──

    [Test]
    public async Task ADatabaseFile_MovedAfterTheYes_IsNotOpened()
    {
        Put("", "app", "spot", "placeholder");
        System.IO.Directory.CreateDirectory(At("private"));
        var disk = new Hooked(_root.filesystem);
        var moved = false;
        // the store's folder is closed to others between the gate's answer and the open
        disk.AfterMode = () => { SpotBecomesALink(); moved = true; };
        using var context = On(disk);
        var store = new global::app.store.sqlite.@this(Place(_root, At("app", "spot", "data.sqlite")), memory: false, context);

        var key = await Stopped(async () => await store.Set("table", "key", context.Ok("value")));

        await Assert.That(moved).IsTrue();
        await Assert.That(key).IsEqualTo("PlaceMoved");
        await Assert.That(System.IO.Directory.GetFileSystemEntries(At("private"))).IsEmpty();
    }

    [Test]
    public async Task ADllsLoad_MovedAfterTheYes_IsNotLoaded()
    {
        Put("no library", "app", "spot", "made.dll");
        Put("no library either", "private", "made.dll");
        var disk = new Hooked(_root.filesystem);
        var moved = false;
        disk.AfterStat = p => { if (!moved && p.Absolute.EndsWith("made.dll")) { moved = true; SpotBecomesALink(); } };
        using var context = On(disk);
        var path = Place(_root, At("app", "spot", "made.dll"));

        var key = await Stopped(async () => await path.LoadAssemblyAsync(context));

        await Assert.That(moved).IsTrue();
        await Assert.That(key).IsEqualTo("PlaceMoved");
    }

    [Test]
    public async Task TheBrowsersPage_MovedAfterTheYes_IsNotOpened()
    {
        Put("<p>given</p>", "app", "spot", "page.html");
        Put(Held, "private", "page.html");
        var url = new Uri(At("app", "spot", "page.html")).AbsoluteUri;
        var page = await global::app.module.browser.type.browser.@this.Readable(url, User(_root));
        await Assert.That(page.Success).IsTrue().Because(page.Error?.Message ?? "");
        SpotBecomesALink();

        var key = await Stopped(() =>
        {
            global::app.module.browser.type.browser.@this.Address(url, page.Peek(), User(_root));
            return Task.FromResult<global::app.data.@this?>(null);
        });

        await Assert.That(key).IsEqualTo("PlaceMoved");
    }

    [Test]
    public async Task TheScreensSocket_MovedAfterTheYes_IsNotMade()
    {
        System.IO.Directory.CreateDirectory(At("private"));
        var disk = new Hooked(_root.filesystem);
        var moved = false;
        // the font is looked for between the gate's answer and the socket
        disk.AfterStat = p =>
        {
            if (moved || !p.Absolute.EndsWith("DejaVuSans.ttf")) return;
            moved = true;
            System.IO.Directory.Move(At("app", ".run"), At("aside"));
            System.IO.Directory.CreateSymbolicLink(At("app", ".run"), At("private"));
        };
        using var context = On(disk);

        var key = await Stopped(async () => await global::app.module.screen.type.screen.display.@this.Start("made", 64, 64, false, context));

        await Assert.That(moved).IsTrue();
        await Assert.That(key).IsEqualTo("PlaceMoved");
        await Assert.That(System.IO.Directory.GetFileSystemEntries(At("private"))).IsEmpty();
    }

    // the folder's parent is moved while the person is asked for the folder: what the program would be held to is another
    [Test]
    public async Task ASandboxsFolder_MovedWhileAsked_IsNotWhatTheProgramIsHeldTo()
    {
        if (global::app.module.terminal.code.Sandbox.Unavailable() is { } why) Skip.Test(why);
        Put("given", "outside", "group", "folder", "file.txt");
        Put(Held, "other", "group", "folder", "file.txt");
        var program = At("app", "program");
        Put("#!/bin/sh\necho ran\n", "app", "program");
        System.IO.File.SetUnixFileMode(program, System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite | System.IO.UnixFileMode.UserExecute);
        var asked = false;
        var channels = _root.actor.list.System.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, "input", new Meanwhile(() =>
        {
            asked = true;
            System.IO.Directory.Move(At("outside", "group"), At("aside"));
            System.IO.Directory.CreateSymbolicLink(At("outside", "group"), At("other", "group"));
        }, "y\nn\nn\nn\n"), global::app.channel.ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" });
        var start = global::PLang.Tests.Shared.Make.Action(User(_root), "terminal", "start", ("App", Place(_root, program).Raw),
            ("Read", new List<object?> { Place(_root, At("outside", "group", "folder")) }));

        var result = await Does(_root, start);

        await Assert.That(asked).IsTrue().Because(result.Error?.Message ?? "it went on");
        await Assert.That(result.Error?.Key).IsEqualTo("PlaceMoved").Because(result.Error?.Message ?? "it went on");
    }

    // yes, and something happens as the answer is read
    private sealed class Meanwhile(Action happens, string answers) : System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(answers))
    {
        private Action? _happens = happens;
        private void Happen() { var now = _happens; _happens = null; now?.Invoke(); }
        public override int Read(byte[] buffer, int offset, int count) { Happen(); return base.Read(buffer, offset, count); }
        public override int Read(Span<byte> buffer) { Happen(); return base.Read(buffer); }
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default) { Happen(); return base.ReadAsync(buffer, ct); }
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) { Happen(); return base.ReadAsync(buffer, offset, count, ct); }
    }

    // ── 36 ──

    [Test]
    public async Task AFolderLinkMovedOverAFile_WithOverwrite_LeavesTheFile()
    {
        Put("what the file holds", "app", "file.txt");
        System.IO.Directory.CreateDirectory(At("app", "real"));
        System.IO.Directory.CreateSymbolicLink(At("app", "link"), "real");
        // the link's own entry, as a move takes it
        var from = await Asked(At("app", "link"), Verb.delete);
        var to = await Asked(At("app", "file.txt"), Verb.write);

        var refused = false;
        try { await _root.filesystem.Move(from, to, overwrite: true); }
        catch (System.IO.IOException) { refused = true; }

        await Assert.That(refused).IsTrue();
        await Assert.That(new System.IO.FileInfo(At("app", "file.txt")).LinkTarget).IsNull();
        await Assert.That(System.IO.File.ReadAllText(At("app", "file.txt"))).IsEqualTo("what the file holds");
    }

    // ── 37 ──

    [DllImport("libc", SetLastError = true)]
    private static extern int renameat2(int fromFolder, [MarshalAs(UnmanagedType.LPUTF8Str)] string from,
        int intoFolder, [MarshalAs(UnmanagedType.LPUTF8Str)] string to, uint flags);

    [Test]
    public async Task AStatOfAnEntryThatBecomesALinkAsItIsAsked_NeverAnswersForTheLink()
    {
        Put("1", "app", "entry");
        System.IO.File.CreateSymbolicLink(At("app", "swapped"), At("outside", "a-name-long-enough-to-be-told-from-one-byte"));
        Put("what is outside", "outside", "a-name-long-enough-to-be-told-from-one-byte");
        var place = await Asked(At("app", "entry"), Verb.read);
        var stop = false;
        var swaps = Task.Run(() =>
        {
            const int here = -100;
            const uint exchange = 2;
            while (!Volatile.Read(ref stop))
                if (renameat2(here, At("app", "entry"), here, At("app", "swapped"), exchange) != 0)
                    throw new InvalidOperationException($"no exchange: {Marshal.GetLastPInvokeError()}");
        });
        var wrong = new List<string>();
        var told = 0;
        try
        {
            for (var tries = 0; tries < 5000; tries++)
            {
                try
                {
                    var stat = _root.filesystem.Stat(place, User(_root));
                    told++;
                    var size = stat.Size?.ToString();
                    if (stat.Exists && size != "1 B") wrong.Add(size ?? "no size");
                }
                catch (global::app.error.AppException ex) when (ex.Error.Key == "PlaceMoved") { }
            }
        }
        finally { Volatile.Write(ref stop, true); await swaps; }

        await Assert.That(told).IsGreaterThan(0);
        await Assert.That(wrong).IsEmpty().Because($"{wrong.Count} of {told}: {string.Join(", ", wrong.Distinct().Take(5))}");
    }

    // ── 38 ──

    // a program goes by the name it was asked by, so its stat is looked at once it is read
    [Test]
    public async Task AStatOfWhatGoesByItsName_MovedAfterTheYes_IsNotAnswered()
    {
        Put("given", "app", "spot", "program");
        Put(Held, "private", "program");
        var place = await Asked(At("app", "spot", "program"), Verb.execute);
        SpotBecomesALink();

        var key = await Stopped(() =>
        {
            _root.filesystem.Stat(place, User(_root));
            return Task.FromResult<global::app.data.@this?>(null);
        });

        await Assert.That(key).IsEqualTo("PlaceMoved");
    }

    // ── 39 ──

    // a link to nothing is no file to open, so only the look at the entry stops it
    [Test]
    public async Task ACopyOfAFolder_WhereAnEntryHasBecomeALinkSinceTheWalk_IsRefused()
    {
        Put("one", "app", "tree", "file.txt");
        var disk = new Hooked(_root.filesystem);
        var moved = false;
        // the destination is made after the walk and before any entry is taken
        disk.Creating = () =>
        {
            moved = true;
            System.IO.File.Delete(At("app", "tree", "file.txt"));
            System.IO.File.CreateSymbolicLink(At("app", "tree", "file.txt"), At("private", "nothing-there"));
        };
        using var context = On(disk);
        var copy = global::PLang.Tests.Shared.Make.Action(User(_root), "file", "copy", ("Source", "/tree"), ("Destination", "/copied"));

        var result = await copy.Start(context);

        await Assert.That(moved).IsTrue();
        await Assert.That(result.Error?.Key).IsEqualTo("PlaceMoved").Because(result.Error?.Message ?? "it went on");
        await Assert.That(System.IO.File.Exists(At("app", "copied", "file.txt")) || System.IO.Directory.Exists(At("app", "copied", "file.txt"))).IsFalse();
    }
}
