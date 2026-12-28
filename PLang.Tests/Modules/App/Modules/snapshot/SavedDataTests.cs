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
