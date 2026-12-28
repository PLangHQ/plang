using PLang.Tests.App.Modules.permission;
using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.snapshot;

/// <summary>A saved run can leave the machine, so a goal's <c>%!data%</c> is never in it.</summary>
public class SavedDataTests : GateFixture
{
    // ── 57: a goal's last answer is never saved ──

    // read secret.txt, then save the run: in the same goal, or in a goal it calls
    private async Task<global::app.goal.@this> ReadsThen(bool isCalled, params Make.StepDef[] then)
    {
        var user = User(_root);
        var read = Make.Step("read secret.txt", Read(_root, At("app", "secret.txt")));
        if (!isCalled) return await Load(_root, "Work", [read, .. then]);
        await Load(_root, "Inner", then);
        return await Load(_root, "Work", read,
            Make.Step("call Inner", Make.Call(user, "Inner", ("item", "an item"))));
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ARunSavedAfterARead_HoldsNothingOfWhatWasRead(bool isCalled)
    {
        var user = User(_root);
        // the split opens the file, and its answer holds the content, in no variable of the program's
        var goal = await ReadsThen(isCalled,
            Make.Step("split %!data%", Make.Action(user, "list", "split", ("Value", "%!data%"), ("Separator", "|"))),
            Make.Step("save the run, write to %snap%", Make.Action(user, "snapshot", "save"), Set(_root, "snap", "%!data%")));

        var result = await goal.Start(user);

        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        var saved = await (await user.Variable.Get("snap")).Value() as global::app.snapshot.@this;
        await Assert.That(await saved!.Text(user)).DoesNotContain(Held);
    }

    [Test]
    public async Task ACalledGoalsOwnVariables_AreItsParameters_NotItsData()
    {
        var goal = await ReadsThen(isCalled: true,
            Make.Step("set %listed% = %!call.scope.parameter%", Set(_root, "listed", "%!call.scope.parameter%")));

        var result = await goal.Start(User(_root));

        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        var listed = (global::app.type.item.property.list.@this)(await (await User(_root).Variable.Get("listed")).Value())!;
        var names = listed.Members.Select(member => member.Key).ToList();
        await Assert.That(names).Contains("item");
        await Assert.That(names).DoesNotContain("!data");
    }

    // ── 61: nor what a goal is handed ──

    // the split opens the file, and its answer holds the content, in no variable of the program's
    private Make.StepDef Split()
        => Make.Step("split %!data%", Make.Action(User(_root), "list", "split", ("Value", "%!data%"), ("Separator", "|")));

    private global::app.goal.step.action.@this[] SavesTheRun() =>
    [
        Make.Action(User(_root), "snapshot", "save"),
        Set(_root, "snap", "%!data%"),
    ];

    private async Task<string> Saved(global::app.data.@this result)
    {
        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        var user = User(_root);
        var saved = await (await user.Variable.Get("snap")).Value() as global::app.snapshot.@this;
        await Assert.That(saved).IsNotNull().Because("the run was never saved");
        return await saved!.Text(user);
    }

    [Test]
    public async Task ARunSavedInARecovery_HoldsNothingOfWhatTheFailedActionFound()
    {
        var user = User(_root);
        var goal = await Load(_root, "Work", Make.Step("read secret.txt", Read(_root, At("app", "secret.txt"))), Split(),
            Make.Step("fail, on error save the run", Make.Action(user, "error", "throw", ("Message", "no")),
                Make.Action(user, "on", "error", Make.Recovery(user, SavesTheRun()))));

        await Assert.That(await Saved(await goal.Start(user))).DoesNotContain(Held);
    }

    [Test]
    public async Task ARunSavedInAnEventsGoalBeforeASave_HoldsNothingOfWhatIsToBeSaved()
    {
        var user = User(_root);
        await Load(_root, "Check", Make.Step("save the run", SavesTheRun()));
        var goal = await Load(_root, "Work",
            Make.Step("before a save, call Check", Before(_root, "%!app.module.file.save.on.start%", Make.Call(user, "Check"))),
            Make.Step("read secret.txt", Read(_root, At("app", "secret.txt"))), Split(),
            Make.Step("save %!data% to b.txt", Make.Action(user, "file", "save", ("Path", "/b.txt"), ("Value", "%!data%"))));

        await Assert.That(await Saved(await goal.Start(user))).DoesNotContain(Held);
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task ARunSavedInTheGoalForAProgramsLine_HoldsNothingOfTheLine()
    {
        await _root.GivePrograms();
        var user = User(_root);
        await Load(_root, "Heard", Make.Step("save the run", SavesTheRun()));
        // the program puts the line together: its two halves are in the step, the line isn't
        var goal = await Load(_root, "Work", Make.Step("run it, on output call Heard",
            Make.Action(user, "terminal", "start", ("App", "//bin/sh"),
                ("Parameter", new List<object?> { "-c", "a=made; b=up-line; echo \"$a-$b\"" }),
                ("OnOutput", Make.Call(user, "Heard")))));

        await Assert.That(await Saved(await goal.Start(user))).DoesNotContain("made-up-line");
    }

    // ── 22: gone on in a new app, what was kept is there and %!data% is not ──

    [Test]
    public async Task ARunSavedInAnEventsGoal_GoneOnInANewApp_HasWhatWasKept_AndNoData()
    {
        var user = User(_root);
        await OnDisk(_root, At("app"), "/Check.goal",
            Make.Step("set %in% = %!data%", Set(_root, "in", "%!data%")),
            Make.Step("save the run", SavesTheRun()),
            Make.Step("write %in.path% to out.txt", Make.Action(user, "file", "save", ("Path", "/out.txt"), ("Value", "%in.path%"))));
        await OnDisk(_root, At("app"), "/Work.goal",
            Make.Step("before a read, call Check", Before(_root, "%!app.module.file.read.on.start%", Make.Call(user, "Check"))),
            Make.Step("read secret.txt", Read(_root, At("app", "secret.txt"))));
        await _root.goal.Load("/Check.goal");
        var goal = (global::app.goal.@this)(await (await _root.goal.Load("/Work.goal")).Value())!;

        var saved = await Saved(await goal.Start(user));

        // the frame of Check is in the save, and no %!data% in it
        await Assert.That(saved).DoesNotContain("\"!data\"");

        System.IO.File.Delete(At("app", "out.txt"));

        await using var other = global::PLang.Tests.Root.App(At("app"));
        var into = User(other);
        var resumed = await (await into.Snapshot(saved)).Resumed(into);

        // a resumed run has its own memory, so what was kept is seen in what the step after the save writes
        await Assert.That(resumed.Success).IsTrue().Because(resumed.Error?.Message ?? "");
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "out.txt"))).Contains("secret.txt");
    }

    // ── 58: a run saved while the last answer is a running program ──

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ARunSavedWhileItsLastAnswerIsARunningProgram_GoesThrough(bool isKept)
    {
        await _root.GivePrograms();
        var user = User(_root);
        var open = Make.Action(user, "terminal", "open", ("App", "//bin/sh"), ("Parameter", new List<object?> { "-c", "sleep 3" }));
        var goal = await Load(_root, "Work",
            isKept ? Make.Step("open it, write to %program%", open, Set(_root, "program", "%!data%")) : Make.Step("open it", open),
            Make.Step("save the run, write to %snap%", Make.Action(user, "snapshot", "save"), Set(_root, "snap", "%!data%")));

        var result = await goal.Start(user);

        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        await Assert.That(await (await user.Variable.Get("snap")).Value() is global::app.snapshot.@this).IsTrue();
    }
}
