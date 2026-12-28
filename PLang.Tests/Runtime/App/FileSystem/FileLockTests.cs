using Path = global::app.type.item.path.@this;
using Place = global::app.type.item.path.file.place.@this;
using Disk = global::app.type.item.path.file.filesystem.@this;
using Bool = global::app.type.item.@bool.@this;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.FileSystem;

/// <summary>One file is written by one step at a time, whichever app writes it and by whatever name; two files never wait
/// for each other. A lock is given back however the write ends, and none is kept that nobody holds or waits for.</summary>
public class FileLockTests
{
    private string _root = null!;
    private global::app.@this _app = null!, _sub = null!;
    private global::app.actor.context.@this User => _app.actor.list.User.Context;

    [Before(Test)]
    public void Setup()
    {
        _root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-lock-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        System.IO.Directory.CreateDirectory(At("sub"));
        _app = global::PLang.Tests.Root.App(_root).Testing();
        _sub = _app.actor.list.User.Sub(At("sub"));
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _sub.DisposeAsync();
        await _app.DisposeAsync();
        System.IO.Directory.Delete(_root, true);
    }

    private string At(string name) => System.IO.Path.Combine(_root, name);

    private static async Task<Place> Asked(global::app.actor.context.@this context, string at)
        => (Place)(await context.File(at).Authorize(Verb.write, context)).Peek();

    // every lock there is, by the file it is for: the root's
    private int Locks => ((System.Collections.ICollection)typeof(global::app.type.item.path.file.filesystem.@lock.list.@this)
        .GetField("_locks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
        .GetValue(_app.filesystem.@lock)!).Count;

    // whether a write to the file waits while the lock is held, and lands once it is given back
    private async Task Waits(System.IDisposable held, System.Func<Task<global::app.data.@this<Path>>> write, string file)
    {
        var writing = write();
        await Task.Delay(100);
        await Assert.That(writing.IsCompleted).IsFalse().Because("the file is being written by another");
        held.Dispose();
        await (await writing.WaitAsync(System.TimeSpan.FromSeconds(20))).IsSuccess();
        await Assert.That(System.IO.File.Exists(file)).IsTrue();
        await Assert.That(Locks).IsEqualTo(0);
    }

    private Task<global::app.data.@this<Path>> Append(string name)
        => User.File(At(name)).Append(new global::app.module.file.Append(User) { Value = User.Ok("x") }, User);

    [Test]
    [Arguments("save")]
    [Arguments("append")]
    [Arguments("stream")]
    [Arguments("copy")]
    [Arguments("move")]
    [Arguments("copy a folder")]
    public async Task EveryWriteOntoAFile_WaitsForTheOneBeforeIt(string write)
    {
        System.IO.Directory.CreateDirectory(At("from"));
        System.IO.File.WriteAllText(At("from/a.txt"), "x");
        System.IO.Directory.CreateDirectory(At("to"));
        var held = await _app.filesystem.@lock.Wait(await Asked(User, At("to/a.txt")), default);

        await Waits(held, write switch
        {
            "save" => () => User.File(At("to/a.txt")).WriteBytes([1], (Bool)true, User),
            "append" => () => Append("to/a.txt"),
            "stream" => () => User.File(At("to/a.txt")).Write(new System.IO.MemoryStream([1]), User),
            "copy" => () => User.File(At("from/a.txt")).CopyTo(User.File(At("to/a.txt")), (Bool)true, (Bool)false, User),
            "move" => () => User.File(At("from/a.txt")).MoveTo(User.File(At("to/a.txt")), (Bool)true, User),
            _ => () => User.File(At("from")).CopyTo(User.File(At("to")), (Bool)true, (Bool)true, User),
        }, At("to/a.txt"));
    }

    [Test]
    public async Task AnotherFile_IsNeverWaitedFor()
    {
        using var held = await _app.filesystem.@lock.Wait(await Asked(User, At("a.txt")), default);

        await (await Append("b.txt").WaitAsync(System.TimeSpan.FromSeconds(20))).IsSuccess();
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task ALinkAndWhatItLeadsTo_AreOneFile()
    {
        System.IO.File.WriteAllText(At("a.txt"), "x");
        System.IO.File.CreateSymbolicLink(At("link.txt"), At("a.txt"));

        await Waits(await _app.filesystem.@lock.Wait(await Asked(User, At("a.txt")), default), () => Append("link.txt"), At("a.txt"));
    }

    [Test]
    public async Task ASubAppAndItsMaker_WaitForEachOther()
    {
        var sub = _sub.actor.list.User.Context;

        await Waits(await _sub.filesystem.@lock.Wait(await Asked(sub, At("sub/a.txt")), default), () => Append("sub/a.txt"), At("sub/a.txt"));
    }

    [Test]
    public async Task AppendsFromBothAppsAtOnce_AllLand()
    {
        var sub = _sub.actor.list.User.Context;
        await Task.WhenAll(Enumerable.Range(0, 200).Select(i => Task.Run(async () =>
        {
            var context = i % 2 == 0 ? User : sub;
            await (await context.File(At("sub/a.txt")).Append(new global::app.module.file.Append(context) { Value = context.Ok("x") }, context)).IsSuccess();
        })));

        await Assert.That(System.IO.File.ReadAllText(At("sub/a.txt")).Length).IsEqualTo(200);
        await Assert.That(Locks).IsEqualTo(0);
    }

    // every read of a list that is added to, or saved, is a whole list
    [Test]
    [Arguments("append")]
    [Arguments("save")]
    public async Task AReadWhileTheFileIsWritten_IsNeverHalfAFile(string write)
    {
        // long enough that a write takes a while
        var rows = System.Text.Encoding.UTF8.GetBytes("[" + string.Join(",", Enumerable.Repeat("\"" + new string('a', 100) + "\"", 5_000)) + "]");
        System.IO.File.WriteAllBytes(At("a.json"), rows);
        var isWriting = true;
        var writing = Task.Run(async () =>
        {
            for (var i = 0; i < 300; i++)
                await (write == "save"
                    ? await User.File(At("a.json")).WriteBytes(rows, (Bool)true, User)
                    : await User.File(At("a.json")).Append(new global::app.module.file.Append(User) { Value = User.Ok("x") }, User)).IsSuccess();
        }).ContinueWith(done => { System.Threading.Volatile.Write(ref isWriting, false); return done; }).Unwrap();

        var half = 0;
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
        {
            while (System.Threading.Volatile.Read(ref isWriting))
            {
                var read = (await (await User.File(At("a.json")).Bytes(User)).Value())!.Value;
                try { using var json = System.Text.Json.JsonDocument.Parse(read); }
                catch (System.Text.Json.JsonException) { System.Threading.Interlocked.Increment(ref half); }
            }
        })));
        await writing;

        await Assert.That(half).IsEqualTo(0);
        await Assert.That(Locks).IsEqualTo(0);
    }

    // a copy onto a file that is read: neither stops the other, and every read is one of the lists copied, whole
    [Test]
    public async Task AReadWhileTheFileIsCopiedOnto_IsWhole_AndNeitherFails()
    {
        string[] lists = [.. new[] { 5_000, 2_000 }.Select(count => "[" + string.Join(",", Enumerable.Repeat("\"" + new string('a', 100) + "\"", count)) + "]")];
        for (var i = 0; i < lists.Length; i++) System.IO.File.WriteAllText(At($"a{i}.json"), lists[i]);
        System.IO.File.WriteAllText(At("b.json"), lists[0]);
        var errors = new System.Collections.Concurrent.ConcurrentBag<string>();
        var isCopying = true;
        var copying = Task.Run(async () =>
        {
            for (var i = 0; i < 300; i++)
                if (await User.File(At($"a{i % 2}.json")).CopyTo(User.File(At("b.json")), (Bool)true, (Bool)false, User) is { Success: false } copy)
                    errors.Add($"copy: {copy.Error!.Message}");
        }).ContinueWith(done => { System.Threading.Volatile.Write(ref isCopying, false); return done; }).Unwrap();

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
        {
            while (System.Threading.Volatile.Read(ref isCopying))
            {
                var read = await User.File(At("b.json")).Bytes(User);
                if (!read.Success) errors.Add($"read: {read.Error!.Message}");
                else if (System.Array.IndexOf(lists, System.Text.Encoding.UTF8.GetString((await read.Value())!.Value)) < 0) errors.Add("read: half a file");
            }
        })));
        await copying;

        await Assert.That(errors.Count).IsEqualTo(0).Because(string.Join("; ", errors.GroupBy(error => error).Select(one => $"{one.Count()} x {one.Key}")));
        await Assert.That(Locks).IsEqualTo(0);
    }

    // a file copied onto itself, by its own name or another of the same file's, holds what it held
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("a.txt")]
    [Arguments("link.txt")]
    [Arguments("hard.txt")]
    public async Task AFileCopiedOntoItself_LosesNothing(string name)
    {
        var text = new string('a', 300_000) + "z";
        System.IO.File.WriteAllText(At("a.txt"), text);
        System.IO.File.CreateSymbolicLink(At("link.txt"), At("a.txt"));
        using (var made = System.Diagnostics.Process.Start("ln", [At("a.txt"), At("hard.txt")])) await made.WaitForExitAsync();

        await User.File(At("a.txt")).CopyTo(User.File(At(name)), (Bool)true, (Bool)false, User);

        await Assert.That(System.IO.File.ReadAllText(At("a.txt")) == text).IsTrue();
    }

    // whoever writes into a pipe holds its lock until somebody reads it
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task APipe_IsReadWhileItIsWrittenTo()
    {
        using (var made = System.Diagnostics.Process.Start("mkfifo", [At("pipe.txt")])) await made.WaitForExitAsync();
        var writing = Task.Run(() => Append("pipe.txt"));
        await Task.Delay(100);

        var read = await Task.Run(() => User.File(At("pipe.txt")).Bytes(User)).WaitAsync(System.TimeSpan.FromSeconds(20));

        await Assert.That((await read.Value())!.Value).IsEquivalentTo("x"u8.ToArray());
        await (await writing).IsSuccess();
    }

    // a file over another (a build's) is added to and copied under one lock, its disk's
    [Test]
    public async Task AnOverlay_AddsToAFileOfItsDisk_AndCopiesIt()
    {
        System.IO.File.WriteAllText(At("a.json"), "[1]");
        var overlay = new global::app.type.item.path.file.filesystem.overlay.@this(_app.filesystem);
        var place = await Asked(User, At("a.json"));
        using (await overlay.@lock.Wait(place, default))
        {
            await overlay.Append(place, ",2]"u8.ToArray(), 2).WaitAsync(System.TimeSpan.FromSeconds(20));
            await overlay.Copy(place, await Asked(User, At("b.json")), true).WaitAsync(System.TimeSpan.FromSeconds(20));
        }

        await Assert.That(System.Text.Encoding.UTF8.GetString(await overlay.Read(await Asked(User, At("b.json"))))).IsEqualTo("[1,2]");
        await Assert.That(System.IO.File.ReadAllText(At("a.json"))).IsEqualTo("[1]");
    }

    [Test]
    public async Task AWriteThatFails_GivesItBack()
    {
        System.IO.Directory.CreateDirectory(At("folder.txt"));

        await (await User.File(At("folder.txt")).WriteBytes([1], (Bool)true, User)).IsFailure();

        await Assert.That(Locks).IsEqualTo(0);
    }

    [Test]
    public async Task AStepThatIsCancelled_StopsWaiting_AndTheFileIsStillWritten()
    {
        var place = await Asked(User, At("a.txt"));
        var held = await _app.filesystem.@lock.Wait(place, default);
        using var cancel = new System.Threading.CancellationTokenSource();
        var waiting = _app.filesystem.@lock.Wait(place, cancel.Token);

        cancel.Cancel();

        await Assert.That(async () => await waiting).Throws<System.OperationCanceledException>();
        await Waits(held, () => Append("a.txt"), At("a.txt"));
    }
}
