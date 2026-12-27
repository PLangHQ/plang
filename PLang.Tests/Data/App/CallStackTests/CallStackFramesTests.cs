using ActionEntity = app.goal.step.action.@this;

namespace PLang.Tests.App.CallStackTests;

// A call stack in a snapshot is its frames, from the root to the frame the run stopped in, each written as what it keeps;
// through text they come back in order, each under the one before it.
public class CallStackFramesTests
{
    private static (Goal goal, Step step, ActionEntity action) MakeFrame(global::app.@this app, string goalName, string stepText = "step")
    {
        var goal = new Goal(app.type.list) { Name = goalName, Path = global::app.type.item.path.@this.Resolve($"/{goalName}.goal", app.actor.list.User.Context) };
        var step = new Step(app.type.list) { Index = 0, Text = stepText, Goal = goal };
        var action = new ActionEntity(app.type.list) { Module = app.Module("test"), Name = "test", Step = step };
        step.Code.Add(action);
        goal.Step.Add(step);
        app.goal.list.Add(goal);
        return (goal, step, action);
    }

    private static global::app.@this App() => global::PLang.Tests.Parent.App("/test").Testing();

    [Test]
    public async Task TheStack_IsWrittenAsTheFrameItStoppedIn_WithItsCallers_NoTreeNoIds()
    {
        await using var src = App();
        var (_, _, a1) = MakeFrame(src, "Outer");
        var (_, _, a2) = MakeFrame(src, "Inner");
        var context = src.actor.list.User.Context;

        await using var outer = context.call.Push(a1, await context.call.Setting());
        await using var inner = context.call.Push(a2, await context.call.Setting());
        var text = await src.Snapshot(context).Saved().Text(context);

        await Assert.That(text).Contains("\"current\"");
        await Assert.That(text).Contains("\"caller\"");
        foreach (var gone in new[] { "\"root\"", "\"children\"", "\"frames\"", outer.Id.ToString()!, inner.Id.ToString()! })
            await Assert.That(text).DoesNotContain(gone);
    }

    [Test]
    public async Task TheFrames_ComeBackInOrder_EachUnderTheOneBeforeIt()
    {
        await using var src = App();
        var (_, s1, a1) = MakeFrame(src, "Outer");
        var (_, s2, a2) = MakeFrame(src, "Inner");
        var context = src.actor.list.User.Context;
        string text;
        // as a run stands: each action under its step's frame
        await using (context.call.Push(s1.Goal!, await context.call.Setting()))
        await using (context.call.Push(s1, await context.call.Setting()))
        await using (context.call.Push(a1, await context.call.Setting()))
        await using (context.call.Push(s2.Goal!, await context.call.Setting()))
        await using (context.call.Push(s2, await context.call.Setting()))
        await using (context.call.Push(a2, await context.call.Setting()))
            text = await src.Snapshot(context).Saved().Text(context);

        await using var dst = App();
        var (_, ds1, da1) = MakeFrame(dst, "Outer");
        var (_, ds2, da2) = MakeFrame(dst, "Inner");
        var into = dst.actor.list.User.Context;
        await dst.Restore(await into.Snapshot(text), into);

        // goal, step, action, then the goal it called, its step, its action
        var frames = new List<global::app.call.@this> { into.call.Root! };
        while (frames[^1].Children.SingleOrDefault() is { } child) frames.Add(child);
        await Assert.That(frames.Count).IsEqualTo(6);
        for (var at = 1; at < frames.Count; at++) await Assert.That(frames[at].Caller).IsSameReferenceAs(frames[at - 1]);
        await Assert.That(frames[1].Step).IsSameReferenceAs(ds1);
        await Assert.That(frames[2].Action).IsSameReferenceAs(da1);
        await Assert.That(frames[4].Step).IsSameReferenceAs(ds2);
        await Assert.That(frames[5].Action).IsSameReferenceAs(da2);
    }

    [Test]
    public async Task ACompletedChild_IsHistory_NotAmongTheFrames()
    {
        await using var src = App();
        var (_, s1, a1) = MakeFrame(src, "Parent");
        var (_, s2, a2) = MakeFrame(src, "CompletedChild");
        var context = src.actor.list.User.Context;
        // history keeps the completed child among its caller's children; the snapshot keeps only the live chain
        context.Setting.Set("app.call.setting.history", true);

        await using var running1 = context.call.Push(s1.Goal!, await context.call.Setting());
        await using var step = context.call.Push(s1, await context.call.Setting());
        await using var parent = context.call.Push(a1, await context.call.Setting());
        await using (context.call.Push(s2.Goal!, await context.call.Setting()))
        await using (context.call.Push(s2, await context.call.Setting()))
        await using (context.call.Push(a2, await context.call.Setting())) { }
        var text = await src.Snapshot(context).Saved().Text(context);

        await Assert.That(text).Contains("Parent");
        await Assert.That(text).DoesNotContain("CompletedChild");
    }

    [Test]
    public async Task WhatAProgramAddedToItsCall_ComesBack()
    {
        // %!call.scope.retries%: kept on the goal's frame as long as the call lives, and through a restore
        await using var src = App();
        var (g1, _, _) = MakeFrame(src, "ScopeGoal");
        var context = src.actor.list.User.Context;
        string text;
        await using (var frame = context.call.Push(g1, await context.call.Setting()))
        {
            frame.property.Add("retries", new global::app.data.@this("retries", 3L, context: context));
            text = await src.Snapshot(context).Saved().Text(context);
        }

        await using var dst = App();
        MakeFrame(dst, "ScopeGoal");
        var into = dst.actor.list.User.Context;
        await dst.Restore(await into.Snapshot(text), into);

        var retries = into.call.Root!.property["retries"];
        await Assert.That(retries).IsNotNull();
        await Assert.That((await retries!.Value())?.ToString()).IsEqualTo("3");
    }

    [Test]
    public async Task AFramesVariables_ComeBackByTheirNames()
    {
        await using var src = App();
        var (g1, _, _) = MakeFrame(src, "VarGoal");
        var context = src.actor.list.User.Context;
        string text;
        await using (context.call.Push(g1, await context.call.Setting(), [new global::app.data.@this("who", "ingi", context: context)]))
            text = await src.Snapshot(context).Saved().Text(context);

        await using var dst = App();
        MakeFrame(dst, "VarGoal");
        var into = dst.actor.list.User.Context;
        await dst.Restore(await into.Snapshot(text), into);

        var root = into.call.Root!;
        await Assert.That(root.TryGet("who", out var who)).IsTrue();
        await Assert.That((await who.Value())?.ToString()).IsEqualTo("ingi");
        await Assert.That(root.Arguments.Contains("who")).IsTrue();
    }

    // A goal kept in what a program added to its call, in an app that must load that goal from its .pr: the frame's
    // own goal is held, so only the kept one needs the load. Red while the snapshot view's load reaches only a frame's
    // found members (goal, step, action), not a value kept inside another member.
    [Test]
    public async Task AGoalKeptInWhatAProgramAdded_IsLoaded_InAnAppThatMustLoadIt()
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-kept-" + System.Guid.NewGuid().ToString("N")[..8]);
        await using var src = global::PLang.Tests.Parent.App(folder).Testing();
        var (frameGoal, _, _) = MakeFrame(src, "FrameGoal");
        var (kept, _, _) = MakeFrame(src, "KeptGoal");
        var context = src.actor.list.User.Context;
        string text;
        await using (var frame = context.call.Push(frameGoal, await context.call.Setting()))
        {
            frame.property.Add("place", new global::app.data.@this("place", kept, context: context));
            text = await src.Snapshot(context).Saved().Text(context);
        }
        // only the kept goal is on disk, built
        var pr = System.IO.Path.Combine(folder, kept.Pr!.Raw.TrimStart('/'));
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(pr)!);
        System.IO.File.WriteAllText(pr, await context.Pr(kept));

        await using var dst = global::PLang.Tests.Parent.App(folder).Testing();
        MakeFrame(dst, "FrameGoal");
        var into = dst.actor.list.User.Context;
        await dst.Restore(await into.Snapshot(text), into);

        var place = into.call.Root!.property["place"];
        await Assert.That(place).IsNotNull();
        await Assert.That((await place!.Value<Goal>())?.Name).IsEqualTo("KeptGoal");
    }

    // Which goals a restore loads before it reads anything: one kept where the snapshot's own json names it, however deep.
    // What a type of its own reads at once (an error, a snapshot), and a text or json somebody sent, name none here.
    [Test]
    [Arguments("a variable", true)]
    [Arguments("in a list", true)]
    [Arguments("in a dict in a list", true)]
    [Arguments("beside names a row has", true)]
    [Arguments("a step", true)]
    [Arguments("of an error", false)]
    [Arguments("in a snapshot", false)]
    [Arguments("a text of it", false)]
    [Arguments("json nobody has read", false)]
    public async Task AGoalKeptInAVariable_IsLoadedByTheRestore_WhereTheSnapshotNamesIt(string where, bool isLoaded)
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-named-" + System.Guid.NewGuid().ToString("N")[..8]);
        await using var src = global::PLang.Tests.Parent.App(folder).Testing();
        var (frameGoal, _, _) = MakeFrame(src, "FrameGoal");
        var (kept, step, action) = MakeFrame(src, "KeptGoal");
        var context = src.actor.list.User.Context;
        var types = context.App.type.list;
        // the goal as a snapshot writes it, somebody else's data here
        var written = (string)(await global::app.type.item.wire.@this.Of(new global::app.type.item.dict.@this(types["dict"]).Set("goal", kept),
            global::app.View.Snapshot, context)).Raw;
        global::app.type.item.dict.@this Dict(string name) => new global::app.type.item.dict.@this(types["dict"]).Set(name, kept);
        object value = where switch
        {
            "a variable" => kept,
            "in a list" => new global::app.type.item.list.@this(types["list"]).Add(kept),
            "in a dict in a list" => new global::app.type.item.list.@this(types["list"]).Add(Dict("goal")),
            "beside names a row has" => Dict("value").Set("type", "a type"),
            "a step" => step,
            "of an error" => await ErrorIn(context, action),
            "in a snapshot" => await SnapshotIn(src, context, kept),
            "a text of it" => written,
            _ => new global::app.type.item.source(written, types["item"].Kinded("json")),
        };
        await (await context.Variable.Set("kept", value)).IsSuccess();
        string text;
        await using (context.call.Push(frameGoal, await context.call.Setting()))
            text = await src.Snapshot(context).Saved().Text(context);
        // an error writes what it says of itself, and not its goal
        await Assert.That(text.Contains("KeptGoal")).IsEqualTo(where != "of an error").Because(text);
        var pr = System.IO.Path.Combine(folder, kept.Pr!.Raw.TrimStart('/'));
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(pr)!);
        System.IO.File.WriteAllText(pr, await context.Pr(kept));

        await using var dst = global::PLang.Tests.Parent.App(folder).Testing();
        MakeFrame(dst, "FrameGoal");
        var into = dst.actor.list.User.Context;
        await dst.Restore(await into.Snapshot(text), into);

        await Assert.That(dst.goal.list.Items(into).Any(goal => (goal.Peek() as Goal)?.Name == "KeptGoal")).IsEqualTo(isLoaded);
    }

    private static async Task<object> ErrorIn(global::app.actor.context.@this context, global::app.goal.step.action.@this action)
    {
        await using var frame = context.call.Push(action, await context.call.Setting());
        var error = new global::app.error.@this("it broke", "Broke");
        frame.Record(error, context);
        return error;
    }

    private static async Task<object> SnapshotIn(global::app.@this app, global::app.actor.context.@this context, Goal goal)
    {
        await using var frame = context.call.Push(goal, await context.call.Setting());
        return await app.Snapshot(context).Saved();
    }

    // A frame's parameters are its own variables, not a copy of them: a goal called with order=… that sets %order% reads
    // the new value through %!call.scope.parameter.order%.
    [Test]
    public async Task AParameterSetInItsGoal_IsWhatTheFramesParameterReads()
    {
        await using var app = App();
        var (goal, _, _) = MakeFrame(app, "ParamGoal");
        var context = app.actor.list.User.Context;
        await using var frame = context.call.Push(goal, await context.call.Setting(), [new global::app.data.@this("order", "first", context: context)]);

        await (await context.Variable.Set("order", "second")).IsSuccess();

        var parameter = new global::app.type.item.variable.parser.@this("%!call.scope.parameter.order%", app.type.list).Whole!;
        var order = await parameter.Start(context);
        await Assert.That((await order.Value())?.ToString()).IsEqualTo("second");
    }

    // An error first placed where a frame observed it (Record) is in that frame's step, so in its goal: %!error.goal%.
    [Test]
    public async Task AnErrorPlacedByAFrame_IsInItsStepsGoal()
    {
        await using var app = App();
        var (goal, _, action) = MakeFrame(app, "ErrGoal");
        var context = app.actor.list.User.Context;
        await using var frame = context.call.Push(action, await context.call.Setting());
        var error = new global::app.error.@this("it broke", "Broke");

        frame.Record(error, context);

        await Assert.That(error.Goal).IsSameReferenceAs(goal);
    }

    [Test]
    public async Task ARestoreThatFails_LeavesNothingEnteredBehind()
    {
        await using var src = App();
        var (_, s1, a1) = MakeFrame(src, "Kept");
        var (_, s2, a2) = MakeFrame(src, "Changed");
        var context = src.actor.list.User.Context;
        string text;
        await using (context.call.Push(s1.Goal!, await context.call.Setting()))
        await using (context.call.Push(s1, await context.call.Setting()))
        await using (context.call.Push(a1, await context.call.Setting()))
        await using (context.call.Push(s2.Goal!, await context.call.Setting()))
        await using (context.call.Push(s2, await context.call.Setting()))
        await using (context.call.Push(a2, await context.call.Setting()))
            text = await src.Snapshot(context).Saved().Text(context);

        // the last frame's step holds no action now: the frames before it are made, then the restore fails on it
        await using var dst = App();
        MakeFrame(dst, "Kept");
        var changed = new Goal(dst.type.list) { Name = "Changed", Path = global::app.type.item.path.@this.Resolve("/Changed.goal", dst.actor.list.User.Context) };
        changed.Step.Add(new Step(dst.type.list) { Index = 0, Text = "step", Goal = changed });
        dst.goal.list.Add(changed);
        var into = dst.actor.list.User.Context;
        var started = await (await into.Snapshot(text)).Start(dst, into);

        await Assert.That(started.Error?.Key).IsEqualTo("ActionNotFound");
        await Assert.That(into.call.Current).IsNull();
        await Assert.That(into.call.Root?.Children.Count ?? 0).IsEqualTo(0);
    }
}
