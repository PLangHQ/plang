using PLang.Tests.App.Modules.permission;
using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.snapshot;

/// <summary>A run saved in the middle keeps the goal's <c>%!data%</c>: the step it waits in runs again, and may read it.</summary>
public class SavedDataTests : GateFixture
{
    // ── 57: a step that asks with %!data%, saved while it waits ──

    [Test]
    public async Task ARunSavedWhileItAsksWithData_ResumedInANewApp_ShowsWhatTheFileHeld()
    {
        await AsksLater();
        var user = User(_root);
        await OnDisk(_root, At("app"), "/Work.goal",
            Make.Step("read secret.txt", Read(_root, At("app", "secret.txt"))),
            Make.Step("ask %!data%, write to %answer%", Make.Action(user, "output", "ask", ("Question", "%!data%")),
                Set(_root, "answer", "%!data%")),
            Make.Step("save %answer% to b.txt", Make.Action(user, "file", "save", ("Path", "/b.txt"), ("Value", "%answer%"))));
        var goal = (global::app.goal.@this)(await (await _root.goal.Load("/Work.goal")).Value())!;

        var waits = await goal.Start(user);
        await Assert.That(waits.Exits).IsTrue().Because(waits.Error?.Message ?? "it went on");
        var saved = await waits.Snapshot!.Text(user);

        await using var other = global::PLang.Tests.Root.App(At("app"));
        var into = User(other);
        var channels = other.actor.list.User.Channel;
        var shown = new MemoryStream();
        channels.Register(new global::app.channel.type.stream.@this(channels, global::app.channel.list.@this.Output, shown,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        Input(channels, "typed-later");

        var resumed = await (await into.Snapshot(saved)).Resumed(into);

        await Assert.That(resumed.Success).IsTrue().Because(resumed.Error?.Message ?? "");
        await Assert.That(System.Text.Encoding.UTF8.GetString(shown.ToArray())).Contains(Held);
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "b.txt"))).IsEqualTo("typed-later");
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
