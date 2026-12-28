using Disk = global::app.type.item.path.file.filesystem.@this;
using DiskPlace = global::app.type.item.path.file.place.@this;
using FilePath = global::app.type.item.path.file.@this;
using Bool = global::app.type.item.@bool.@this;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate rows 85 to 87: a file that is being replaced is no moved link, a file named as the OS names a
/// replaced one is, and a place that moved is a verb's answer, never a throw.</summary>
[ExcludeOn(TUnit.Core.Enums.OS.Windows)]
public class GatePlaceAnswerTests : GateFixture
{
    private FilePath File(params string[] parts) => (FilePath)Place(_root, At(["app", .. parts]));

    private global::app.actor.context.@this On(Disk disk) => new(_root, _root.actor.list.User, parent: User(_root), filesystem: disk);

    // ── 85 ──

    // the file that was opened was there, though another has its name by the look. A file opened again would hide a look
    // that refused it, so the look is asked here of the handle alone
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task AFileReplacedSinceItWasOpened_IsStillAtItsPlace()
    {
        System.IO.File.WriteAllText(At("app", "a.txt"), "first");
        var context = User(_root);
        var place = (DiskPlace)(await File("a.txt").Authorize(Verb.read, context)).Peek();
        using var held = System.IO.File.OpenRead(At("app", "a.txt"));
        System.IO.File.WriteAllText(At("app", "new.txt"), "second");
        System.IO.File.Move(At("app", "new.txt"), At("app", "a.txt"), overwrite: true);

        var stopped = "";
        try { context.Filesystem.Look(place, held.SafeFileHandle.DangerousGetHandle()); }
        catch (global::app.error.AppException thrown) { stopped = thrown.Error.Key; }

        await Assert.That(stopped).IsEqualTo("");
    }

    // counted, not timed: a slow machine does the same work
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task AFileReplacedByFourWriters_WhileFourRead_RefusesNobody_AndEachReadIsOneVersion()
    {
        const int Times = 200, Size = 4000;
        System.IO.File.WriteAllText(At("app", "shared.txt"), new string('a', Size));
        var refused = new System.Collections.Concurrent.ConcurrentBag<string>();

        async Task Attempt(string what, Func<Task<global::app.data.@this?>> run)
        {
            try
            {
                if (await run() is { Success: false } no) refused.Add($"{what}: {no.Error?.Key}");
            }
            catch (global::app.error.AppException thrown) { refused.Add($"{what}: threw {thrown.Error.Key}"); }
        }

        var writers = "abcd".Select(letter => Task.Run(async () =>
        {
            using var context = On(_root.filesystem);
            var version = System.Text.Encoding.UTF8.GetBytes(new string(letter, Size));
            for (var i = 0; i < Times; i++)
                await Attempt("write", async () => await File("shared.txt").Write(new MemoryStream(version), context));
        }));
        var readers = Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
        {
            using var context = On(_root.filesystem);
            for (var i = 0; i < Times; i++)
                await Attempt("read", async () =>
                {
                    var into = new MemoryStream();
                    var read = await File("shared.txt").Pour(into, context);
                    var text = System.Text.Encoding.UTF8.GetString(into.ToArray());
                    if (read.Success && (text.Length != Size || text.Distinct().Count() != 1))
                        refused.Add($"read: {text.Length} characters of {text.Distinct().Count()} versions");
                    return read;
                });
        }));

        await Task.WhenAll(writers.Concat(readers));

        var summary = string.Join("; ", refused.GroupBy(each => each).Select(group => $"{group.Count()} × {group.Key}"));
        await Assert.That(summary).IsEqualTo("");
    }

    // ── 88 ──

    // as a log is rotated: another program renames the file away and puts a new one there, for as long as the app works.
    // In between there is no file, so a read may find none
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task AFileRenamedAwayAndPutBack_WhileFourReadAndOneAppends_IsNeverAMovedPlace()
    {
        const int Times = 400;
        var shared = At("app", "shared.log");
        System.IO.File.WriteAllText(shared, "a line\n");
        var refused = new System.Collections.Concurrent.ConcurrentBag<string>();
        var working = true;

        async Task Attempt(string what, Func<Task<global::app.data.@this?>> run)
        {
            try
            {
                if (await run() is not { Success: false, Error: { } no }) return;
                var none = no.Key == "NotFound" || no.Message.Contains("Could not find", StringComparison.Ordinal);
                if (!none) refused.Add($"{what}: {no.Key}");
            }
            catch (global::app.error.AppException thrown) { refused.Add($"{what}: threw {thrown.Error.Key}"); }
            catch (System.IO.FileNotFoundException) { }
        }

        var rotating = Task.Run(() =>
        {
            while (Volatile.Read(ref working))
            {
                if (System.IO.File.Exists(shared)) System.IO.File.Move(shared, shared + ".1", overwrite: true);
                System.IO.File.WriteAllText(shared + ".new", "a line\n");
                System.IO.File.Move(shared + ".new", shared, overwrite: true);
            }
        });
        var readers = Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
        {
            using var context = On(_root.filesystem);
            for (var i = 0; i < Times; i++)
                await Attempt("read", async () => await File("shared.log").Pour(new MemoryStream(), context));
        }));
        var appender = Task.Run(async () =>
        {
            using var context = On(_root.filesystem);
            for (var i = 0; i < Times; i++)
                await Attempt("append", async () => await File("shared.log").Append(new(context) { Value = context.Ok("more\n") }, context));
        });

        try { await Task.WhenAll(readers.Append(appender)); }
        finally { Volatile.Write(ref working, false); }
        await rotating;

        var summary = string.Join("; ", refused.GroupBy(each => each).Select(group => $"{group.Count()} × {group.Key}"));
        await Assert.That(summary).IsEqualTo("");
    }

    // ── 86 ──

    // in/a.txt was judged; then it is a link to "a.txt (deleted)" beside it, the name the OS gives a replaced file
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("read")]
    [Arguments("write")]
    public async Task ALinkToAFileNamedAsADeletedOne_IsRefused(string verb)
    {
        System.IO.Directory.CreateDirectory(At("app", "in"));
        System.IO.File.WriteAllText(At("app", "in", "a.txt"), "mine");
        System.IO.File.WriteAllText(At("app", "in", "a.txt (deleted)"), Held);
        var context = User(_root);
        var place = (DiskPlace)(await File("in", "a.txt").Authorize(verb == "read" ? Verb.read : Verb.write, context)).Peek();
        System.IO.File.Delete(At("app", "in", "a.txt"));
        System.IO.File.CreateSymbolicLink(At("app", "in", "a.txt"), "a.txt (deleted)");

        Func<Task> touch = verb == "read"
            ? () => context.Filesystem.Read(place)
            : () => context.Filesystem.Write(place, [1], overwrite: true);

        var stopped = await Assert.That(touch).Throws<global::app.error.AppException>();
        await Assert.That(stopped!.Error.Key).IsEqualTo("PlaceMoved");
        await Assert.That(System.IO.File.ReadAllText(At("app", "in", "a.txt (deleted)"))).IsEqualTo(Held);
    }

    // ── 87 ──

    // a disk on which a folder becomes a link just before the touch: the disk's own look then finds the place moved
    private sealed class Moving(Disk disk, Action move) : Disk(disk)
    {
        private Action? _move = move;
        public bool Moved => _move == null;
        private void Move_() { var now = _move; _move = null; now?.Invoke(); }

        protected internal override void Delete(DiskPlace p, bool recursive) { Move_(); base.Delete(p, recursive); }
        protected internal override Task<Stream> Open(DiskPlace p) { Move_(); return base.Open(p); }
        protected internal override Task Write(DiskPlace p, System.IO.Stream content, CancellationToken ct = default)
        {
            Move_();
            return base.Write(p, content, ct);
        }
        protected internal override IEnumerable<FilePath> List(DiskPlace folder, string pattern, bool recursive, global::app.type.item.path.Entry? entry = null)
        {
            Move_();
            return base.List(folder, pattern, recursive, entry);
        }
        protected internal override Task Copy(DiskPlace from, DiskPlace to, bool overwrite) { Move_(); return base.Copy(from, to, overwrite); }
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("delete")]
    [Arguments("read")]
    [Arguments("write")]
    [Arguments("list")]
    [Arguments("copy")]
    public async Task APlaceThatMoved_IsTheVerbsAnswer_AndNothingIsThrown(string verb)
    {
        System.IO.Directory.CreateDirectory(At("app", "in"));
        System.IO.Directory.CreateDirectory(At("app", "other"));
        System.IO.File.WriteAllText(At("app", "in", "a.txt"), "mine");
        System.IO.File.WriteAllText(At("app", "other", "a.txt"), Held);
        var disk = new Moving(_root.filesystem, () =>
        {
            System.IO.Directory.Move(At("app", "in"), At("aside"));
            System.IO.Directory.CreateSymbolicLink(At("app", "in"), At("app", "other"));
        });
        using var context = On(disk);
        var read = new MemoryStream();

        global::app.data.@this? answer = null;
        var thrown = "";
        try
        {
            answer = verb switch
            {
                "delete" => await File("in", "a.txt").Delete((Bool)false, context),
                "read" => await File("in", "a.txt").Pour(read, context),
                "write" => await File("in", "a.txt").Write(new MemoryStream([1]), context),
                "list" => await File("in").List((global::app.type.item.text.@this)"*", (Bool)false, context),
                _ => await File("in", "a.txt").CopyTo(File("copied.txt"), (Bool)true, (Bool)false, context),
            };
        }
        catch (Exception ex) { thrown = ex.GetType().Name + ": " + ex.Message; }

        await Assert.That(disk.Moved).IsTrue();
        await Assert.That(thrown).IsEqualTo("");
        await Assert.That(answer!.Success).IsFalse();
        await Assert.That(answer.Error!.Key).IsEqualTo("PlaceMoved").Because(answer.Error.Message);
        await Assert.That(System.IO.File.ReadAllText(At("app", "other", "a.txt"))).IsEqualTo(Held);
        await Assert.That(System.Text.Encoding.UTF8.GetString(read.ToArray())).DoesNotContain(Held);
        await Assert.That(System.IO.File.Exists(At("app", "copied.txt"))).IsFalse();
    }
}
