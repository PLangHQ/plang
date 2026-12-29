using PLang.Tests.App.Types.PathTests.Contract;

namespace PLang.Tests.App.actions.terminal;

/// <summary>
/// <c>terminal.start(..., Read=[…], Write=[…], Delete=[…])</c> (decision 130): the kernel (Landlock) holds the program to
/// the folders the step gives it, each verb its own list — it touches only those, with their verbs, while plang itself,
/// and every program started with none named, stay free. Each folder is first the caller's to grant. A step that names
/// folders never runs the program free. Linux only; elsewhere refused (PermissionNotEnforced). Unix's: each test starts
/// //bin/sh.
/// </summary>
[ExcludeOn(TUnit.Core.Enums.OS.Windows)]
public class PermissionTests : IDisposable
{
    private readonly string _root;
    private readonly string _outside;
    private readonly global::app.@this _app;
    private bool _given;

    public PermissionTests()
    {
        _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "plang_permission_" + Guid.NewGuid().ToString("N"))).FullName;
        _outside = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "plang_permission_out_" + Guid.NewGuid().ToString("N"))).FullName;
        Directory.CreateDirectory(Path.Combine(_root, "granted"));
        _app = global::PLang.Tests.Parent.App(_root).Testing();
    }

    public void Dispose()
    {
        _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        Directory.Delete(_root, true);
        Directory.Delete(_outside, true);
    }

    private global::app.actor.context.@this Context => _app.actor.list.User.Context;

    /// <summary>Runs <c>sh -c script</c> through terminal.start, given the folders <paramref name="fence"/> names, each
    /// verb's list its own parameter — the goal as made (its values born typed), or <paramref name="wire"/>: written as a
    /// .pr and read back, as a built app runs it.</summary>
    private async Task<global::app.data.@this> Sh(string script, (string, object?)[]? fence, string sh = "//bin/sh",
        bool wire = false, Dictionary<string, object?>? environment = null, params (string, object?)[] more)
    {
        if (!_given) { await _app.GivePrograms(); _given = true; }
        var parameters = new List<(string, object?)> { ("App", sh), ("Parameter", new List<object?> { "-c", script }) };
        if (fence != null) parameters.AddRange(fence);
        if (environment != null) parameters.Add(("Environment", environment));
        parameters.AddRange(more);
        var goal = Make.Goal(Context, "Run" + Guid.NewGuid().ToString("N")[..6],
            Make.Step("run it", Make.Action(Context, "terminal", "start", parameters.ToArray())));
        return await (wire ? await RealGoalLoad.ViaChannel(_app, goal) : goal).Start(Context);
    }

    // A goal that ships with plang starts the program it names itself unasked. The same goal handed the program by its
    // caller, in a variable, is judged as its caller, as an app's own goal that names it is: nothing here gave it.
    [Test]
    [Arguments("/system/permission/Run.goal", "//bin/sh", true)]
    [Arguments("/system/permission/Run.goal", "%program%", false)]
    [Arguments("/Run.goal", "//bin/sh", false)]
    public async Task AProgramOutsideTheApp_StartsUnasked_OnlyWhereAnOsGoalNamesIt(string goal, string program, bool runs)
    {
        await Context.Variable.Set("program", "//bin/sh");
        var ran = Path.Combine(_root, "granted", "ran.txt");
        var made = Make.Goal(Context, "Run", goal, Make.Step("run it", Make.Action(Context, "terminal", "start",
            ("App", program), ("Parameter", new List<object?> { "-c", $"echo ran > {ran}" }))));

        // read back from its .pr, as a built goal is: whose goal asks is read from it
        var result = await (await RealGoalLoad.ViaChannel(_app, made)).Start(Context);

        await Assert.That(result.Error?.Key).IsEqualTo(runs ? null : "PermissionDenied");
        await Assert.That(File.Exists(ran)).IsEqualTo(runs);
    }

    // An option an os goal writes as null is one it leaves out: with the actor's setting behind it, the actor chooses what
    // runs, and the start is asked; with none it is the goal's own.
    [Test]
    [Arguments("WorkingDirectory", false, true)]
    [Arguments("WorkingDirectory", true, false)]
    [Arguments("Environment", false, true)]
    [Arguments("Environment", true, false)]
    public async Task AnOsGoalsNullOption_IsAsked_OnlyWhereASettingGivesIt(string option, bool isSet, bool runs)
    {
        object value = option == "Environment" ? new Dictionary<string, object?> { ["FROM"] = "setting" } : "/granted";
        if (isSet) Context.Setting.Set($"{_app.Module("terminal")["start"]!.Address}.{option.ToLowerInvariant()}", value);
        var ran = Path.Combine(_root, "granted", "ran.txt");
        // the null as the build writes it, in its option's type
        var slot = _app.Module("terminal")["start"]!.Property[option]!.Type;
        var made = Make.Goal(Context, "Run", "/system/permission/Run.goal", Make.Step("run it", Make.Action(Context, "terminal", "start",
            ("App", "//bin/sh"), ("Parameter", new List<object?> { "-c", $"echo ran > {ran}" }), (option, new global::app.data.@this(option, null, slot, context: Context)))));

        // read back from its .pr, as a built goal is, its null with it
        var goal = await RealGoalLoad.ViaChannel(_app, made);
        await Assert.That(goal.Step[0].Code[0].Property[option]).IsNotNull();
        var result = await goal.Start(Context);

        await Assert.That(result.Error?.Key).IsEqualTo(runs ? null : "PermissionDenied");
        await Assert.That(File.Exists(ran)).IsEqualTo(runs);
    }

    // one verb's folders, as its parameter
    private static (string, object?) Read(params string[] paths) => ("Read", paths.Cast<object?>().ToList());
    private static (string, object?) Write(params string[] paths) => ("Write", paths.Cast<object?>().ToList());
    private static (string, object?) Delete(params string[] paths) => ("Delete", paths.Cast<object?>().ToList());
    private static (string, object?)[] Fence(params (string, object?)[] lists) => lists;

    /// <summary>A test of the hold itself runs only where the kernel can hold a program (Linux, Landlock on); elsewhere
    /// it is skipped, saying why — a refusal there is PermissionNotEnforced, never the hold under test.</summary>
    private static void Kernel()
    {
        if (global::app.module.terminal.code.Sandbox.Unavailable() is { } why) Skip.Test(why);
    }

    [Test]
    public async Task WithFolders_WritesAndReadsOnlyWhereTheySay()
    {
        Kernel();
        File.WriteAllText(Path.Combine(_outside, "secret.txt"), "s");
        var result = await Sh(
            $"echo in > {_root}/granted/a.txt; cat {_root}/granted/a.txt; " +
            $"(echo out > {_outside}/b.txt) 2>/dev/null || echo refused-write; " +
            $"cat {_outside}/secret.txt >/dev/null 2>&1 || echo refused-read",
            Fence(Read("/granted"), Write("/granted")));

        await result.IsSuccess();
        var said = (await result.Value())?.ToString() ?? "";
        await Assert.That(File.Exists(Path.Combine(_root, "granted", "a.txt"))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(_outside, "b.txt"))).IsFalse();
        await Assert.That(said).Contains("in");
        await Assert.That(said).Contains("refused-write");
        await Assert.That(said).Contains("refused-read");
    }

    [Test]
    public async Task ReadOnly_ReadsButNeverWrites()
    {
        Kernel();
        File.WriteAllText(Path.Combine(_root, "granted", "kept.txt"), "kept");
        var result = await Sh(
            $"cat {_root}/granted/kept.txt; (echo x > {_root}/granted/new.txt) 2>/dev/null || echo refused-write",
            Fence(Read("/granted")));

        await result.IsSuccess();
        var said = (await result.Value())?.ToString() ?? "";
        await Assert.That(said).Contains("kept");
        await Assert.That(said).Contains("refused-write");
        await Assert.That(File.Exists(Path.Combine(_root, "granted", "new.txt"))).IsFalse();
    }

    [Test]
    public async Task AnEmptyList_HoldsTheProgramToItsBase()
    {
        Kernel();
        var result = await Sh($"(echo x > {_root}/granted/new.txt) 2>/dev/null || echo refused-write", Fence(Write()));
        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString() ?? "").Contains("refused-write");
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task WithNoFolders_TheProgramIsFree()
    {
        var result = await Sh($"echo free > {_outside}/free.txt", null);
        await result.IsSuccess();
        await Assert.That(File.Exists(Path.Combine(_outside, "free.txt"))).IsTrue();
    }

    [Test]
    public async Task UnderLoad_OnlyTheHeldProgramsAreHeld_PlangsOwnThreadsStayFree()
    {
        Kernel();
        // twenty held programs at once, each trying outside; meanwhile plang's own threads and a free program write there
        var programs = Enumerable.Range(0, 20).Select(n => Sh(
            $"echo {n} > {_root}/granted/n{n}.txt; (echo x > {_outside}/held{n}.txt) 2>/dev/null || echo refused",
            Fence(Write("/granted")))).ToList();
        var pool = Enumerable.Range(0, 200).Select(n => Task.Run(() => File.WriteAllText(Path.Combine(_outside, $"pool{n}.txt"), "x"))).ToList();
        var free = Sh($"echo free > {_outside}/free.txt", null);
        await Task.WhenAll(programs);
        await Task.WhenAll(pool);
        await (await free).IsSuccess();

        foreach (var run in programs) await Assert.That((await (await run).Value())?.ToString() ?? "").Contains("refused");
        await Assert.That(Enumerable.Range(0, 20).All(n => File.Exists(Path.Combine(_root, "granted", $"n{n}.txt")))).IsTrue();
        await Assert.That(Enumerable.Range(0, 20).Any(n => File.Exists(Path.Combine(_outside, $"held{n}.txt")))).IsFalse();
        await Assert.That(Enumerable.Range(0, 200).All(n => File.Exists(Path.Combine(_outside, $"pool{n}.txt")))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(_outside, "free.txt"))).IsTrue();
        // plang's own (test) thread still writes outside afterwards
        File.WriteAllText(Path.Combine(_outside, "after.txt"), "x");
    }

    [Test]
    public async Task AFolderTheAppMayNotGrant_IsRefused_AndTheProgramNeverStarts()
    {
        // the gate is asked only where the kernel can hold the program: no one is asked for one that can't be held
        Kernel();
        // the program lives in the app (it may run it), so the one permission at stake is the folder's: write outside the
        // app, which nothing gave it — the gate denies, asking no one
        var sh = Path.Combine(_root, "sh");
        File.Copy("/bin/sh", sh);
        File.SetUnixFileMode(sh, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        var result = await Sh($"echo ran > {_root}/granted/ran.txt",
            Fence(Write("/granted", "//" + _outside.TrimStart('/'))), sh: "/sh");

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("PermissionDenied");
        await Assert.That(File.Exists(Path.Combine(_root, "granted", "ran.txt"))).IsFalse();
    }

    // a list named but empty still holds the program: where the kernel can't hold it, the start is refused, never run free
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task AnEmptyList_WhereTheKernelCantHold_IsRefused_NeverRunFree()
    {
        if (global::app.module.terminal.code.Sandbox.Unavailable() == null) Skip.Test("the kernel holds programs here: AnEmptyList_HoldsTheProgramToItsBase pins it");
        var result = await Sh($"echo ran > {_outside}/ran.txt", Fence(Read()));
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("PermissionNotEnforced");
        await Assert.That(File.Exists(Path.Combine(_outside, "ran.txt"))).IsFalse();
    }

    // each list alone holds the program: where the kernel can't hold it, the start is refused, never run free
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("Read")]
    [Arguments("Write")]
    [Arguments("Delete")]
    public async Task EachListAlone_WhereTheKernelCantHold_IsRefused_NeverRunFree(string verb)
    {
        if (global::app.module.terminal.code.Sandbox.Unavailable() == null) Skip.Test("the kernel holds programs here: the hold's own pins cover each list");
        File.WriteAllText(Path.Combine(_root, "granted", "kept.txt"), "k");
        var result = await Sh($"echo ran > {_outside}/ran.txt; echo x > {_root}/granted/new.txt; rm {_root}/granted/kept.txt",
            Fence((verb, new List<object?> { "/granted" })));
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("PermissionNotEnforced");
        await Assert.That(File.Exists(Path.Combine(_outside, "ran.txt"))).IsFalse();
        await Assert.That(File.Exists(Path.Combine(_root, "granted", "new.txt"))).IsFalse();
        await Assert.That(File.Exists(Path.Combine(_root, "granted", "kept.txt"))).IsTrue();
    }

    [Test]
    public async Task Git_InitAddCommitFetchMoveLink_WorksWithItsFolders()
    {
        Kernel();
        if (!File.Exists("/usr/bin/git")) return;
        // an origin outside the app, made free (no folders) with one commit
        var origin = Path.Combine(_outside, "origin.git");
        foreach (var args in new[] { $"init -q --bare {origin}", $"-C {_outside} clone -q {origin} seed" })
            System.Diagnostics.Process.Start("/usr/bin/git", args)!.WaitForExit();
        var seed = Path.Combine(_outside, "seed");
        File.WriteAllText(Path.Combine(seed, "a.txt"), "a");
        foreach (var args in new[] { $"-C {seed} add a.txt", $"-C {seed} -c user.name=t -c user.email=t@t commit -qm seed", $"-C {seed} push -q origin HEAD" })
            System.Diagnostics.Process.Start("/usr/bin/git", args)!.WaitForExit();
        // the origin is outside the app: read on it is a permission given, as production gives it — by the app the
        // place is in (the root), kept by this app
        await _app.Give(Context.File("//" + origin.TrimStart('/')), global::app.type.item.path.verb.read);

        // held: it reads and writes /granted (its HOME too), and reads the origin
        var repo = $"{_root}/granted/repo";
        var result = await Sh(
            $"export HOME={_root}/granted; git init -q {repo} && cd {repo} && echo x > f.txt && git add f.txt && " +
            $"git -c user.name=t -c user.email=t@t commit -qm first && git remote add origin {origin} && git fetch -q origin && " +
            "git log --oneline FETCH_HEAD 2>&1 | head -1 && git log --oneline -1 && " +
            // a move across folders (refer) and a symlink (make-sym) — what everyday work does
            "mkdir d1 d2 && echo y > d1/y.txt && git add d1/y.txt && git mv d1/y.txt d2/y.txt 2>&1 && " +
            "ln -s f.txt link 2>&1 && git add link && git -c user.name=t -c user.email=t@t commit -qm second 2>&1 && " +
            "git fsck --strict 2>&1 && echo GIT-OK 2>&1",
            Fence(Read("//" + origin.TrimStart('/'), "/granted"), Write("/granted"), Delete("/granted")));

        await result.IsSuccess();
        var said = (await result.Value())?.ToString() ?? "";
        await Assert.That(said).Contains("seed");
        await Assert.That(said).Contains("first");
        await Assert.That(said).Contains("GIT-OK");
    }

    [Test]
    public async Task Write_NeverDeletes_DeleteDoes()
    {
        Kernel();
        File.WriteAllText(Path.Combine(_root, "granted", "kept.txt"), "k");
        var writeOnly = await Sh($"rm {_root}/granted/kept.txt 2>/dev/null || echo refused-delete; echo new > {_root}/granted/new.txt",
            Fence(Read("/granted"), Write("/granted")));
        await writeOnly.IsSuccess();
        await Assert.That((await writeOnly.Value())?.ToString() ?? "").Contains("refused-delete");
        await Assert.That(File.Exists(Path.Combine(_root, "granted", "kept.txt"))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(_root, "granted", "new.txt"))).IsTrue();

        var withDelete = await Sh($"rm {_root}/granted/kept.txt && echo deleted", Fence(Read("/granted"), Write("/granted"), Delete("/granted")));
        await withDelete.IsSuccess();
        await Assert.That(File.Exists(Path.Combine(_root, "granted", "kept.txt"))).IsFalse();
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task AFolderThroughALink_IsRefused()
    {
        // /door in the app is a link to a folder outside it: write on /door would hold the program to the outside
        File.CreateSymbolicLink(Path.Combine(_root, "door"), _outside);
        var result = await Sh($"echo x > {_outside}/through.txt", Fence(Write("/door")));
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("PermissionInvalid");
        await Assert.That(result.Error!.Message).Contains("link");
        await Assert.That(File.Exists(Path.Combine(_outside, "through.txt"))).IsFalse();
    }

    [Test]
    public async Task AHeldProgram_GetsNoneOfPlangsEnvironment_OnlyWhatTheStepGives()
    {
        Kernel();
        System.Environment.SetEnvironmentVariable("PLANG_TEST_SECRET", "s3cret");
        try
        {
            var ran = await Sh("echo \"secret=[$PLANG_TEST_SECRET] given=[$GIVEN] path=[$PATH]\"", Fence(Read("/granted")),
                environment: new Dictionary<string, object?> { ["GIVEN"] = "ok" });
            await ran.IsSuccess();
            var said = (await ran.Value())?.ToString() ?? "";
            await Assert.That(said).Contains("secret=[]");
            await Assert.That(said).Contains("given=[ok]");
            await Assert.That(said).Contains("/usr/bin");
            // with no folders the program is free, environment and all
            var free = await Sh("echo \"secret=[$PLANG_TEST_SECRET]\"", null);
            await Assert.That((await free.Value())?.ToString() ?? "").Contains("secret=[s3cret]");
        }
        finally { System.Environment.SetEnvironmentVariable("PLANG_TEST_SECRET", null); }
    }

    [Test]
    public async Task AsAdministrator_WhatUacCantPass_IsRefused_NotIgnored()
    {
        var result = await Sh("true", null, more: [("Administrator", true), ("Input", "typed")]);
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("AdministratorNotSupported");
        await Assert.That(result.Error!.Message).Contains("Input");
        // only what the step gave is named
        foreach (var left in new[] { "OnOutput", "OnError", "Environment" })
            await Assert.That(result.Error!.Message).DoesNotContain(left);
    }

    // with none of them given there is nothing to refuse: it goes on to the start, which only Windows has
    [Test]
    public async Task AsAdministrator_WithNothingUacCantPass_GoesOnToTheStart()
    {
        // there it would ask the person at the machine
        if (OperatingSystem.IsWindows()) return;

        var result = await Sh("true", null, more: [("Administrator", true)]);

        await Assert.That(result.Error?.Key).IsEqualTo("NotSupported").Because(result.Error?.Message ?? "it ran");
    }

    [Test]
    public async Task AGlob_IsRefused()
    {
        var result = await Sh($"echo ran > {_outside}/ran.txt", Fence(Read("/granted/*")));
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("PermissionInvalid");
        await Assert.That(File.Exists(Path.Combine(_outside, "ran.txt"))).IsFalse();
    }

    // execute is never given to a program: the step has no list for it
    [Test]
    public async Task Execute_IsNotGivenYet()
    {
        var start = _app.Module("terminal")["start"]!;
        await Assert.That(start["Read"]).IsNotNull();
        await Assert.That(start["Execute"]).IsNull();
    }

    [Test]
    public async Task AnEmptyFolder_IsRefused()
    {
        var result = await Sh($"echo ran > {_outside}/ran.txt", Fence(Write("")));
        await result.IsFailure();
        await Assert.That(File.Exists(Path.Combine(_outside, "ran.txt"))).IsFalse();
    }

    /// <summary>Runs <paramref name="formal"/> as a built app does: the formal line read by the formal reader (as the
    /// builder writes a step), written as a .pr and read back.</summary>
    private async Task<global::app.data.@this> Built(string formal)
    {
        if (!_given) { await _app.GivePrograms(); _given = true; }
        var made = Make.Goal(Context, "Run" + Guid.NewGuid().ToString("N")[..6], Make.Step("run it"));
        var step = new global::app.goal.step.@this(Context.App.type.list) { Goal = made };
        var read = await new global::app.goal.step.action.formal.Reader(step, Context.App.module).Read(formal, Context);
        await read.IsSuccess();
        var actions = ((global::app.goal.step.action.list.@this)read.Peek()!).Items().ToArray();
        var goal = Make.Goal(Context, made.Name, Make.Step(formal, actions));
        return await (await RealGoalLoad.ViaChannel(_app, goal)).Start(Context);
    }

    [Test]
    public async Task ReadOffAPr_TheFoldersKeepTheirPathsAndVerbs()
    {
        Kernel();
        var script = $"echo in > {_root}/granted/a.txt; (echo out > {_outside}/b.txt) 2>/dev/null || echo refused";
        var result = await Built($"terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"{script}\"], Write=[\"/granted\"])");
        await result.IsSuccess();
        await Assert.That(File.Exists(Path.Combine(_root, "granted", "a.txt"))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(_outside, "b.txt"))).IsFalse();
        await Assert.That((await result.Value())?.ToString() ?? "").Contains("refused");
    }

    [Test]
    public async Task FoldersThatComeBackEmpty_AreRefused_NeverRunFree()
    {
        // a .pr written from CLR values (each member a whole Data row), read back: held to it, or refused — as no good
        // folder, or as one the kernel can't hold — never a program run free
        var result = await Sh($"echo ran > {_outside}/ran.txt", Fence(Write("/granted")), wire: true);
        await Assert.That(File.Exists(Path.Combine(_outside, "ran.txt"))).IsFalse();
        if (!result.Success)
            await Assert.That(new[] { "PermissionInvalid", "PermissionNotEnforced" }).Contains(result.Error!.Key);
    }

    [Test]
    public async Task OneFolderNotInAList_IsAListOfOne()
    {
        Kernel();
        var result = await Sh($"echo ran > {_root}/granted/ran.txt; (echo out > {_outside}/out.txt) 2>/dev/null || echo refused",
            Fence(("Write", "/granted")));
        await result.IsSuccess();
        await Assert.That(File.Exists(Path.Combine(_root, "granted", "ran.txt"))).IsTrue();
        await Assert.That((await result.Value())?.ToString() ?? "").Contains("refused");
    }

    [Test]
    public async Task NamedFoldersHoldingNone_AreRefused_NeverRunFree()
    {
        // %given% is set, to nothing: the step gives the program folders, so it never runs free
        await Context.Variable.Set("given", null);
        var result = await Sh($"echo ran > {_outside}/ran.txt", Fence(("Write", "%given%")));
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("PermissionInvalid");
        await Assert.That(File.Exists(Path.Combine(_outside, "ran.txt"))).IsFalse();
    }

    [Test]
    public async Task UnsetFolders_AreRefused_NeverRunFree()
    {
        var result = await Sh($"echo ran > {_outside}/ran.txt", Fence(("Write", "%nothingSetHere%")));
        await result.IsFailure();
        await Assert.That(File.Exists(Path.Combine(_outside, "ran.txt"))).IsFalse();
    }
}
