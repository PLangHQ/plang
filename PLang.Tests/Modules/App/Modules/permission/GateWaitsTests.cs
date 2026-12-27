using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md rows 24 to 27: a question that waits for its answer is no yes. The app may not yet, so
/// nothing is copied, moved or opened, and the goal waits.</summary>
public class GateWaitsTests : GateFixture
{
    // outside the root app, whose folder is app/
    private string Outside => At("outside.txt");

    private async Task<(global::app.data.@this result, bool after)> Waiting(global::app.goal.step.action.@this action)
    {
        var waits = await AsksLater();
        var goal = await Load(_root, "Work", waits, Make.Step("do it", action),
            Make.Step("set %after% = true", Set(_root, "after", true)));
        var result = await goal.Start(User(_root));
        return (result, (await User(_root).Variable.Get("after")).IsInitialized);
    }

    private global::app.goal.step.action.@this Transfer(string verb, string source, string destination, params (string, object?)[] more)
        => Make.Action(User(_root), "file", verb,
            [("Source", Place(_root, source)), ("Destination", Place(_root, destination)), .. more]);

    private static async Task Waits((global::app.data.@this result, bool after) ran)
    {
        await Assert.That(ran.result.Exits).IsTrue().Because(ran.result.Error?.Message ?? "it went on");
        await Assert.That(ran.after).IsFalse();
    }

    // ── 24, 25 ──

    // the end that is outside the app, the source or the destination
    [Test]
    [Arguments("copy", true)]
    [Arguments("copy", false)]
    [Arguments("move", true)]
    [Arguments("move", false)]
    public async Task ACopyOrAMove_WithAnEndOutside_TouchesNothing_AndWaits(string verb, bool sourceOutside)
    {
        var source = sourceOutside ? Outside : At("app", "mine.txt");
        var destination = sourceOutside ? At("app", "landed.txt") : At("landed.txt");
        await System.IO.File.WriteAllTextAsync(source, Held);

        var ran = await Waiting(Transfer(verb, source, destination));

        await Assert.That(System.IO.File.Exists(destination)).IsFalse();
        await Assert.That(System.IO.File.Exists(source)).IsTrue();
        await Waits(ran);
    }

    // ── 26 ──

    // app/tree holds a.txt and b.txt
    private void Tree()
    {
        System.IO.Directory.CreateDirectory(At("app", "tree"));
        System.IO.File.WriteAllText(At("app", "tree", "a.txt"), "a");
        System.IO.File.WriteAllText(At("app", "tree", "b.txt"), "b");
        System.IO.File.WriteAllText(Outside, Held);
    }

    // the link is where the copy writes: an entry of the folder copied would land outside through it
    [Test]
    public async Task ACopyOfAFolder_OntoALinkLeadingOutside_TouchesNothing_AndWaits()
    {
        Tree();
        System.IO.Directory.CreateDirectory(At("app", "copied"));
        System.IO.File.CreateSymbolicLink(At("app", "copied", "a.txt"), Outside);

        var ran = await Waiting(Transfer("copy", At("app", "tree"), At("app", "copied"), ("Overwrite", true)));

        await Assert.That(await System.IO.File.ReadAllTextAsync(Outside)).IsEqualTo(Held);
        await Assert.That(System.IO.File.Exists(At("app", "copied", "b.txt"))).IsFalse();
        await Waits(ran);
    }

    // ── a program held to folders ──

    // the program may be run; the folder it is to read is outside, and the question for it waits
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task AProgramGivenAFolderOutside_DoesntStart_AndTheGoalWaits()
    {
        if (global::app.module.terminal.code.Sandbox.Unavailable() is { } why) Skip.Test(why);
        System.IO.Directory.CreateDirectory(At("outside"));
        await _root.GivePrograms();
        var ran = At("app", "ran.txt");

        var waiting = await Waiting(Make.Action(User(_root), "terminal", "start", ("App", "//bin/sh"),
            ("Parameter", new List<object?> { "-c", "echo ran > ran.txt" }), ("Read", new List<object?> { "/" + At("outside") }),
            ("Write", new List<object?> { "/" })));

        await Assert.That(System.IO.File.Exists(ran)).IsFalse();
        await Waits(waiting);
    }

    // ── 37 ──

    // outside/ holds one goal the app may not look for until the question is answered
    private string Folder(string name)
    {
        System.IO.Directory.CreateDirectory(At("outside"));
        System.IO.File.WriteAllText(At("outside", name), "Away\n- write out 'hi'\n");
        return At("outside");
    }

    private System.IO.MemoryStream Output()
    {
        var written = new System.IO.MemoryStream();
        var channels = _root.actor.list.User.Channel;
        var name = global::app.channel.list.@this.Output;
        channels.Register(new global::app.channel.type.stream.@this(channels, name, written,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
        return written;
    }

    private static string Written(System.IO.MemoryStream output) => System.Text.Encoding.UTF8.GetString(output.ToArray());

    [Test]
    public async Task ABuildOfAFolderOutside_Waits_AndIsNoEmptyFolder()
    {
        var folder = Folder("Away.goal");

        var ran = await Waiting(Make.Action(User(_root), "build", "goals", ("Path", Place(_root, folder))));

        await Waits(ran);
    }

    // the run as a program makes it: find the tests, run them, report
    private async Task<(global::app.data.@this result, bool after)> TestRun(string folder, params Make.StepDef[] before)
    {
        var goal = await Load(_root, "Testing",
        [
            .. before,
            Make.Step("discover tests, write to %tests%", Make.Action(User(_root), "test", "discover", ("Path", Place(_root, folder))),
                Set(_root, "tests", "%!data%")),
            Make.Step("run %tests%", Make.Action(User(_root), "test", "start", ("Tests", "%tests%"))),
            Make.Step("report", Make.Action(User(_root), "test", "report")),
            Make.Step("set %after% = true", Set(_root, "after", true)),
        ]);
        var result = await goal.Start(User(_root));
        return (result, (await User(_root).Variable.Get("after")).IsInitialized);
    }

    [Test]
    public async Task ATestRunOverAFolderOutside_Waits_AndReportsNothing()
    {
        _root.Testing();
        var folder = Folder("Away.test.goal");
        var output = Output();

        var ran = await TestRun(folder, await AsksLater());

        await Assert.That(Written(output)).DoesNotContain("Test summary");
        await Waits(ran);
    }

    // the control for the one above: the same run, given the folder, does report on the channel read there
    [Test]
    public async Task ATestRunOverAFolderOutside_ThatWasGiven_Reports()
    {
        _root.Testing();
        var folder = Folder("Away.test.goal");
        var output = Output();
        await _root.Give(Place(_root, folder));
        await _root.Give(Place(_root, folder + "/**"));

        var ran = await TestRun(folder);

        await Assert.That(Written(output)).Contains("Test summary: 1 total")
            .Because($"{ran.result.Error?.Key}: {ran.result.Error?.Message}");
    }

    // ── 27 ──

    // a store's verb has no way to wait: the step it serves fails, saying it may not open the file and that a question
    // waits
    [Test]
    public async Task ADatabaseFileOutside_IsNotOpened_AndSaysWhy()
    {
        var file = At("outside.sqlite");
        var waits = await AsksLater();
        await (await (await Load(_root, "Work", waits)).Start(User(_root))).IsSuccess();
        using var store = new global::app.store.sqlite.@this(User(_root).File(file), false, User(_root));

        var written = await store.Set("t", "k", User(_root).Ok("v"));

        await Assert.That(System.IO.File.Exists(file)).IsFalse();
        await written.IsFailure();
        await Assert.That(written.Error!.Message).Contains("outside.sqlite");
    }
}
