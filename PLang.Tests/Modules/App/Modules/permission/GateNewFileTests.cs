using FilePath = global::app.type.item.path.file.@this;
using Bool = global::app.type.item.@bool.@this;
using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate rows 94 and 95: what is written "without overwrite" never replaces a file that came in between,
/// and a plang held to a folder moves a file in it.</summary>
[ExcludeOn(TUnit.Core.Enums.OS.Windows)]
public class GateNewFileTests : GateFixture
{
    private FilePath File(params string[] parts) => (FilePath)Place(_root, At(["app", .. parts]));

    private static void Write(string path, string content)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, content);
    }

    // ── 94 ──

    // for each new name, another program puts its own file there by a rename, at some moment while plang makes one. If
    // plang made it first, the other's takes its place; if the other's was first, plang is refused: either way the other's
    // file is what is there after
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("save")]
    [Arguments("copy")]
    [Arguments("move")]
    public async Task WithoutOverwrite_AFileAnotherProgramPutsThere_IsNeverReplaced(string verb)
    {
        const int Times = 3000;
        System.IO.Directory.CreateDirectory(At("app", "new"));
        System.IO.Directory.CreateDirectory(At("theirs"));
        for (var i = 0; i < Times; i++)
        {
            Write(At("theirs", $"f{i}"), "theirs");
            Write(At("app", "from", $"f{i}"), "mine");
        }
        var context = User(_root);
        var random = new Random(94);
        var done = 0;
        var refused = 0;
        var replaced = 0;
        // how long plang's own step last took: the other's rename falls somewhere in that
        long took = System.Diagnostics.Stopwatch.Frequency / 2000;

        for (var i = 0; i < Times; i++)
        {
            var at = i;
            var wait = (long)(random.NextDouble() * took);
            using var go = new Barrier(2);
            var other = new Thread(() =>
            {
                go.SignalAndWait();
                var until = System.Diagnostics.Stopwatch.GetTimestamp() + wait;
                while (System.Diagnostics.Stopwatch.GetTimestamp() < until) Thread.SpinWait(10);
                System.IO.File.Move(At("theirs", $"f{at}"), At("app", "new", $"f{at}"), overwrite: true);
            });
            other.Start();
            go.SignalAndWait();

            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                var answer = verb switch
                {
                    "save" => (global::app.data.@this)await File("new", $"f{i}").WriteBytes("mine"u8.ToArray(), (Bool)false, context),
                    "copy" => await File("from", $"f{i}").CopyTo(File("new", $"f{i}"), (Bool)false, (Bool)false, context),
                    _ => await File("from", $"f{i}").MoveTo(File("new", $"f{i}"), (Bool)false, context),
                };
                if (answer.Success) done++;
                else refused++;
            }
            catch (global::app.error.AppException) { refused++; }
            took = System.Diagnostics.Stopwatch.GetTimestamp() - started;
            other.Join();

            if (System.IO.File.ReadAllText(At("app", "new", $"f{i}")) != "theirs") replaced++;
        }

        await Assert.That(replaced).IsEqualTo(0).Because($"replaced {replaced} of {Times}; made {done}, refused {refused}");
        // the other's rename fell on both sides of plang's own
        await Assert.That(done).IsGreaterThan(0);
        await Assert.That(refused).IsGreaterThan(0);
    }

    // ── 95 ──

    // what terminal.start tells beside what the program wrote
    private static async Task<string> Told(global::app.data.@this result, string name)
        => result.Properties[name] is { } told ? told.ToString() ?? "" : "";

    // the plang of this build, started on a folder of the app's: free, to show the set-up is right, and held to the folder
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments(false)]
    [Arguments(true)]
    public async Task APlangStartedOnAFolder_MovesAFileInIt(bool held)
    {
        if (held && global::app.module.terminal.code.Sandbox.Unavailable() is { } why) Skip.Test(why);
        // PLang.Tests/Modules/bin/<configuration>/net10.0/ is five folders under the repository
        var built = new DirectoryInfo(AppContext.BaseDirectory);
        var repository = built.Parent!.Parent!.Parent!.Parent!.Parent!.FullName;
        var bin = System.IO.Path.Combine(repository, "PlangConsole", "bin", built.Parent!.Name, "net10.0");
        var plang = System.IO.Path.Combine(bin, "plang");
        if (!System.IO.File.Exists(plang)) Skip.Test($"no plang at {plang}: ./dev.sh build makes it");

        var work = At("app", "work");
        Write(At("app", "work", "a.txt"), "moved");
        await OnDisk(_root, work, "/Start.goal", Make.Step("move a.txt to b.txt",
            Make.Action(User(_root), "file", "move", ("Source", "a.txt"), ("Destination", "b.txt"))));
        await _root.Give(Place(_root, plang), global::app.type.item.path.verb.execute, global::app.type.item.path.verb.read);
        var folders = new List<object?> { Place(_root, work).Raw };
        var read = new List<object?> { Place(_root, work).Raw };
        // /proc too: without it .NET itself doesn't start in a held program (it reads /proc/self/maps)
        foreach (var folder in new[] { bin, System.IO.Path.Combine(repository, "os"), "/proc" })
        {
            await _root.Give(Place(_root, folder), global::app.type.item.path.verb.read);
            read.Add(Place(_root, folder).Raw);
        }

        // a held program starts with a clean environment: .NET needs its limit where a container's memory is bounded
        var environment = new Dictionary<string, object?> { ["HOME"] = work, ["DOTNET_GCHeapHardLimit"] = "0x80000000" };
        var parameters = new List<(string, object?)>
        {
            ("App", Place(_root, plang).Raw),
            ("WorkingDirectory", Place(_root, work)),
            ("Environment", environment),
        };
        if (held) parameters.AddRange([("Read", read), ("Write", folders), ("Delete", folders)]);

        var result = await Does(_root, Make.Action(User(_root), "terminal", "start", parameters.ToArray()));

        var said = $"{result.Error?.Message}\nit wrote: {(result.Success ? (await result.Value())?.ToString() : "")}"
            + $"\nexit: {await Told(result, "exitCode")}, stderr: {await Told(result, "error")}\nshown: {Shown}";
        await Assert.That(System.IO.File.Exists(At("app", "work", "b.txt"))).IsTrue().Because(said);
        await Assert.That(System.IO.File.Exists(At("app", "work", "a.txt"))).IsFalse().Because(said);
    }
}
