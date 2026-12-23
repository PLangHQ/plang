namespace PLang.Tests.App.SnapshotTests;

// In a snapshot, a step and an action are written as what finds them: a step by its goal and its index, an action by
// its step, its index and what it is (module and name).
public class KeyTests
{
    private static async Task<(Goal, Step, global::app.goal.step.action.@this, global::app.actor.context.@this)> Holds(global::app.@this app)
    {
        var context = app.actor.list.User.Context;
        var goal = new Goal(app.type.list) { Name = "G", Path = global::app.type.item.path.@this.Resolve("/G.goal", context) };
        var step = new Step(app.type.list) { Goal = goal, List = goal.Step, Index = 0, Text = "set %x% = 1" };
        var action = (await context.Action("variable.set(Name=%x%, Value=1)")).In(step);
        step.Code.Add(action);
        goal.Step.Add(step);
        return (goal, step, action, context);
    }

    private static async Task<System.Text.Json.Nodes.JsonNode> Written(global::app.type.item.@this value, global::app.actor.context.@this context)
        => System.Text.Json.Nodes.JsonNode.Parse((string)(await global::app.type.item.wire.@this.Of(value, global::app.View.Snapshot, context)).Raw)!;

    [Test]
    public async Task AStep_IsWrittenAsItsGoalAndItsIndex()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();
        var (goal, step, _, context) = await Holds(app);

        var json = await Written(step, context);

        await Assert.That(json["index"]!.GetValue<int>()).IsEqualTo(0);
        await Assert.That(json["goal"]!["name"]!.GetValue<string>()).IsEqualTo("G");
        // no hash: a goal changed since the save is the goal as it is now
        await Assert.That(json["goal"]!.AsObject().ContainsKey("hash")).IsFalse();
        await Assert.That(json.ToJsonString()).DoesNotContain("set %x% = 1");
    }

    [Test]
    public async Task AnAction_IsWrittenAsItsStepItsIndexAndWhatItIs()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();
        var (_, _, action, context) = await Holds(app);

        var json = await Written(action, context);

        await Assert.That(json["index"]!.GetValue<int>()).IsEqualTo(0);
        await Assert.That(json["module"]!["name"]!.GetValue<string>()).IsEqualTo("variable");
        await Assert.That(json["name"]!.GetValue<string>()).IsEqualTo("set");
        await Assert.That(json["step"]!["index"]!.GetValue<int>()).IsEqualTo(0);
        await Assert.That(json["step"]!["goal"]!["name"]!.GetValue<string>()).IsEqualTo("G");
    }

    // an actor's key is one actor's name: two names, or a number, are no actor's
    [Test]
    [Arguments("system, user", false)]
    [Arguments("1", false)]
    [Arguments("User", true)]
    [Arguments("system", true)]
    public async Task AnActorsKey_IsOneActorsName(string name, bool found)
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();
        var context = app.actor.list.User.Context;
        var wire = new global::app.type.item.wire.@this($"\"{name}\"", app.type.list[typeof(global::app.actor.@this)],
            app.type.list.Plang, global::app.View.Snapshot);
        var read = new global::app.data.@this("", wire, context: context);

        var actor = await read.Value();

        await Assert.That(read.Error?.Key).IsEqualTo(found ? null : "ActorNotFound");
        if (found) await Assert.That(((global::app.actor.@this)actor!).Name.ToLowerInvariant()).IsEqualTo(name.ToLowerInvariant());
    }

    // What its key was written as, read back in the snapshot view as <typeparamref name="T"/>, the type a member holding
    // it declares (a frame's Action).
    private static async Task<global::app.data.@this> Read<T>(T value, global::app.actor.context.@this context) where T : global::app.type.item.@this
    {
        var written = await global::app.type.item.wire.@this.Of(value, global::app.View.Snapshot, context);
        var wire = new global::app.type.item.wire.@this((string)written.Raw, context.App.type.list[typeof(T)],
            context.App.type.list.Plang, global::app.View.Snapshot);
        var read = new global::app.data.@this("", wire, context: context);
        await read.Value();
        return read;
    }

    [Test]
    public async Task AStep_IsReadBackAsTheLiveStep_ThroughItsGoal()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();
        var (goal, step, _, context) = await Holds(app);
        app.goal.list.Add(goal);

        var read = await Read(step, context);

        await Assert.That(await read.Value()).IsSameReferenceAs(step);
    }

    [Test]
    public async Task AnAction_IsReadBackAsTheLiveAction_ThroughItsStep()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();
        var (goal, _, action, context) = await Holds(app);
        app.goal.list.Add(goal);

        var read = await Read(action, context);

        await Assert.That(await read.Value()).IsSameReferenceAs(action);
    }

    [Test]
    public async Task AKeyHoldingAMemberNoKeyHolds_IsRefused_NotReadShort()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();
        var (goal, step, _, context) = await Holds(app);
        app.goal.list.Add(goal);
        var json = await Written(step, context);
        json["extra"] = 1;
        var wire = new global::app.type.item.wire.@this(json.ToJsonString(), context.App.type.list[typeof(Step)],
            context.App.type.list.Plang, global::app.View.Snapshot);
        var read = new global::app.data.@this("", wire, context: context);

        await read.Value();

        await Assert.That(read.Error?.Key).IsEqualTo("SnapshotFormatOutdated");
        await Assert.That(read.Error!.Message).Contains("extra");
    }

    [Test]
    public async Task AnActionChangedAtItsPlace_IsRefused()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();
        var (goal, _, action, context) = await Holds(app);
        app.goal.list.Add(goal);
        var written = await global::app.type.item.wire.@this.Of(action, global::app.View.Snapshot, context);
        // the same step text, built into another action since the save
        action.Name = "get";
        var wire = new global::app.type.item.wire.@this((string)written.Raw, context.App.type.list[typeof(global::app.goal.step.action.@this)],
            context.App.type.list.Plang, global::app.View.Snapshot);
        var other = new global::app.data.@this("", wire, context: context);

        await other.Value();

        await Assert.That(other.Error?.Key).IsEqualTo("CallbackActionMismatch");
    }
}
