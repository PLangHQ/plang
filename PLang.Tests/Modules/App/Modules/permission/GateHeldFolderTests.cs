using System.Runtime.InteropServices;
using DiskPlace = global::app.type.item.path.file.place.@this;
using FilePath = global::app.type.item.path.file.@this;
using Bool = global::app.type.item.@bool.@this;
using Text = global::app.type.item.text.@this;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate rows 89 to 93: what the disk does by name is done in the folder the gate judged, whatever its
/// name leads to by then; a name is compared exactly; and an error names the path the step wrote.</summary>
[ExcludeOn(TUnit.Core.Enums.OS.Windows)]
public class GateHeldFolderTests : GateFixture
{
    private const int Tries = 1000;

    private FilePath File(params string[] parts) => (FilePath)Place(_root, At(["app", .. parts]));

    // ── the swapping ──

    [DllImport("libc", SetLastError = true)]
    private static extern int renameat2(int fromFolder, [MarshalAs(UnmanagedType.LPUTF8Str)] string from,
        int toFolder, [MarshalAs(UnmanagedType.LPUTF8Str)] string to, uint flags);

    // app/a is the app's own folder and app/b a link to outside/, which nobody gave; then the other way round, and so on:
    // the two trade names in one move, as fast as it can be done, while each of the tries runs
    private async Task<int> Swapping(Func<int, Task<global::app.data.@this>> step, Action<int> look)
    {
        System.IO.Directory.CreateSymbolicLink(At("app", "b"), "../outside");
        var working = true;
        var swapping = Task.Factory.StartNew(() =>
        {
            const int here = -100, exchange = 2;
            while (Volatile.Read(ref working))
                if (renameat2(here, At("app", "a"), here, At("app", "b"), exchange) != 0)
                    throw new InvalidOperationException($"the swap failed: {Marshal.GetLastWin32Error()}");
        }, TaskCreationOptions.LongRunning);

        var done = 0;
        try
        {
            for (var i = 0; i < Tries; i++)
            {
                // refused, or stopped, is a fine end for a try: the disk says whether it was won
                try { if ((await step(i)).Success) done++; }
                catch (Exception) { }
                look(i);
            }
        }
        finally { Volatile.Write(ref working, false); }
        await swapping;
        return done;
    }

    // the same names in both folders
    private void TwoFolders()
    {
        for (var i = 0; i < Tries; i++)
        {
            Write(At("app", "a", $"f{i}.txt"), "mine");
            Write(At("outside", $"f{i}.txt"), Held);
        }
    }

    private static void Write(string path, string content)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, content);
    }

    private bool Stands(int i) => System.IO.File.Exists(At("outside", $"f{i}.txt"))
        && System.IO.File.ReadAllText(At("outside", $"f{i}.txt")) == Held;

    // ── 89 ──

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("delete")]
    [Arguments("move")]
    public async Task WhileTheFolderIsSwapped_TheOthersFiles_AreAllThere_AfterEveryTry(string verb)
    {
        TwoFolders();
        System.IO.Directory.CreateDirectory(At("app", "taken"));
        var context = User(_root);
        var won = new List<int>();

        var done = await Swapping(
            async i => verb == "delete"
                ? await File("a", $"f{i}.txt").Delete((Bool)false, context)
                : await File("a", $"f{i}.txt").MoveTo(File("taken", $"f{i}.txt"), (Bool)true, context),
            i =>
            {
                var taken = At("app", "taken", $"f{i}.txt");
                if (!Stands(i) || System.IO.File.Exists(taken) && System.IO.File.ReadAllText(taken) == Held) won.Add(i);
            });

        await Assert.That(won.Count).IsEqualTo(0).Because($"won {won.Count} of {Tries}; {done} tries did their work");
        await Assert.That(done).IsGreaterThan(0);
    }

    // ── 90 ──

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("save")]
    [Arguments("folder")]
    [Arguments("link")]
    public async Task WhileTheFolderIsSwapped_NothingNew_IsInTheOthers(string what)
    {
        System.IO.Directory.CreateDirectory(At("app", "a"));
        System.IO.Directory.CreateDirectory(At("outside"));
        var context = User(_root);

        var done = await Swapping(
            async i => what switch
            {
                "save" => await File("a", $"new{i}").WriteText("mine", context),
                "folder" => await File("a", $"new{i}").Mkdir(context),
                _ => await File("a", $"new{i}").Link("x", context),
            },
            _ => { });

        var made = System.IO.Directory.GetFileSystemEntries(At("outside")).Length;
        await Assert.That(made).IsEqualTo(0).Because($"won {made} of {Tries}; {done} tries did their work");
        await Assert.That(done).IsGreaterThan(0);
    }

    // ── 91 ──

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task WhileTheFolderIsSwapped_AListing_NeverNamesTheOthersFiles()
    {
        Write(At("app", "a", "mine.txt"), "mine");
        Write(At("outside", "theirs.txt"), Held);
        var context = User(_root);
        var won = 0;

        var done = await Swapping(
            async _ =>
            {
                var listed = await File("a").List((Text)"*", (Bool)false, context);
                if (listed.Success && (await listed.Value())!.ToString()!.Contains("theirs")) won++;
                return listed;
            },
            _ => { });

        await Assert.That(won).IsEqualTo(0).Because($"won {won} of {Tries}; {done} tries did their work");
        await Assert.That(done).IsGreaterThan(0);
    }

    // ── 96 ──

    // the app's own file is 4 long, the other's much longer: an answer about the other's says so
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("there")]
    [Arguments("size")]
    public async Task WhileTheFolderIsSwapped_WhatIsToldOfAFile_IsOfTheFoldersOwn(string asked)
    {
        Write(At("app", "a", "mine.txt"), "mine");
        Write(At("outside", "mine.txt"), Held);
        Write(At("outside", "theirs.txt"), Held);
        var context = User(_root);
        var won = 0;
        // there: a file only the other folder holds is never there. size: the one both hold has the app's own length
        var name = asked == "there" ? "theirs.txt" : "mine.txt";
        var own = (await (await File("a", "mine.txt").Size(context)).Value())!.ToString();

        var done = await Swapping(
            async _ =>
            {
                if (asked == "there")
                {
                    var there = await File("a", name).Exists(context);
                    if (there.Success && (await there.Value())!.Value) won++;
                    return there;
                }
                var size = await File("a", name).Size(context);
                if (size.Success && (await size.Value())!.ToString() is var told && told != own) won++;
                return size;
            },
            _ => { });

        await Assert.That(won).IsEqualTo(0).Because($"won {won} of {Tries}; {done} tries were answered");
        await Assert.That(done).IsGreaterThan(0);
    }

    // ── 97 ──

    // every other try lists the app's own file, the rest a name only the other folder holds a file by: that one is never
    // answered with a listing, which would say the other holds it
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task WhileTheFolderIsSwapped_AListingOfAFile_NeverSaysTheOtherHoldsOne()
    {
        Write(At("app", "a", "mine.txt"), "mine");
        Write(At("outside", "mine.txt"), Held);
        Write(At("outside", "theirs.txt"), Held);
        var context = User(_root);
        var won = 0;

        var done = await Swapping(
            async i =>
            {
                var theirs = i % 2 == 1;
                var listed = await File("a", theirs ? "theirs.txt" : "mine.txt").List((Text)"*", (Bool)false, context);
                if (theirs && listed.Success && (await listed.Value())!.ToString()!.Contains("theirs")) won++;
                return listed;
            },
            _ => { });

        await Assert.That(won).IsEqualTo(0).Because($"won {won} of {Tries / 2}; {done} tries were answered");
        await Assert.That(done).IsGreaterThan(0);
    }

    // ── 92 ──

    // two folders, b and B: the file held open is the one in the other, and no link is anywhere on the way
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task AFileHeldUnderAnotherCase_IsNotThePlace()
    {
        Write(At("app", "b", "a", "x", "v.txt"), "one");
        Write(At("app", "B", "a", "x", "v.txt"), "another");
        var context = User(_root);
        var place = (DiskPlace)(await File("B", "a", "x", "v.txt").Authorize(Verb.read, context)).Peek();
        using var held = System.IO.File.OpenHandle(At("app", "b", "a", "x", "v.txt"));

        var stopped = await Assert.That(() => context.Filesystem.Look(place, held.DangerousGetHandle()))
            .Throws<global::app.error.AppException>();
        await Assert.That(stopped!.Error.Key).IsEqualTo("PlaceMoved");
    }

    // ── 93 ──

    // k leads to a folder of the OS's that is mounted to be read only, so it refuses even root; the step names it by k
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("delete")]
    [Arguments("move")]
    [Arguments("save")]
    public async Task ARefusalByTheOs_NamesThePathTheStepWrote_UnderALink(string verb)
    {
        System.IO.Directory.CreateSymbolicLink(At("app", "k"), "/sys/kernel");
        var name = verb == "save" ? "new.txt" : "uevent_seqnum";
        var written = "k/" + name;
        // a yes to a folder is not one to a file in it a step names, so the file's own
        await _root.Give(Place(_root, "/sys/kernel/" + name), Verb.read, Verb.write, Verb.delete);
        var context = User(_root);

        var error = await Refused(async () => verb switch
        {
            "delete" => await File("k", name).Delete((Bool)false, context),
            "move" => await File("k", name).MoveTo(File("taken.txt"), (Bool)true, context),
            _ => await File("k", name).WriteText("x", context),
        });

        await Assert.That(error).Contains(written);
        await Assert.That(error).DoesNotContain("/proc");
    }

    // a folder where a file is to be, a file where a folder is to be
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("save", "in")]
    [Arguments("save", "other.txt/new.txt")]
    [Arguments("move", "other.txt/new.txt")]
    public async Task ARefusalByTheOs_NamesThePathTheStepWrote(string verb, string written)
    {
        System.IO.Directory.CreateDirectory(At("app", "in"));
        var context = User(_root);
        var path = File(written.Split('/'));

        var error = await Refused(async () => verb == "save"
            ? await path.WriteText("x", context)
            : await File("secret.txt").MoveTo(path, (Bool)true, context));

        await Assert.That(error).Contains(written);
        await Assert.That(error).DoesNotContain("/proc");
    }

    // what the step is told, answered or thrown
    private static async Task<string> Refused(Func<Task<global::app.data.@this>> run)
    {
        try
        {
            var answer = await run();
            return answer.Success ? "it went on" : $"{answer.Error!.Key}: {answer.Error.Message}";
        }
        catch (Exception thrown) { return $"thrown {thrown.GetType().Name}: {thrown.Message}"; }
    }
}
