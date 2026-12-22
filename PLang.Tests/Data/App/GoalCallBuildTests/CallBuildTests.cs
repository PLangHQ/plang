using System.Linq;
using System.Collections.Generic;

namespace PLang.Tests.App.GoalCallBuildTests;

/// <summary>
/// goal.call keeps what its step wrote: the goal's name, joined with the caller's folder at run, and the arguments —
/// <c>path=%path%</c> gives the callee its own <c>%path%</c>, starting as the caller's, so a write to it inside the
/// callee stays the callee's.
/// </summary>
public class CallBuildTests
{
    // a goal at path in app, its one step doing code (a set, when none is given), read into the app's goals
    private static Goal At(global::app.@this app, string path, params PrAction[] code)
    {
        var context = app.actor.list.User.Context;
        var goal = new Goal(app.type.list) { Name = System.IO.Path.GetFileNameWithoutExtension(path), Path = global::app.type.item.path.@this.Resolve(path, context) };
        var step = new Step(app.type.list) { Goal = goal, List = goal.Step, Index = 0, Text = $"{path} step 0" };
        foreach (var action in code.Length > 0 ? code : [Make.Action(context, "variable", "set", Make.Param(context, "Name", "x", "variable"), ("Value", "1"))])
            step.Code.Add(action.In(step));
        goal.Step.Add(step);
        app.goal.list.Add(goal);
        return goal;
    }

    // A call keeps the name its step wrote: the caller's folder joined with it is the goal, whatever root the app has,
    // so a goal built at one root runs from a folder under it made the root.
    [Test]
    public async Task ACallBuiltAtOneRoot_RunsFromASubRoot()
    {
        await using var built = global::PLang.Tests.Parent.App("/t").Testing();
        var context = built.actor.list.User.Context;
        At(built, "/sub/Callee.goal");
        // the call as its step holds it, in the caller's goal
        var call = At(built, "/sub/Caller.goal", Make.Action(context, "goal", "call", ("Name", "Callee"))).Step[0].Code[0];
        var (handler, err) = await new global::app.module.goal.Call(context).Resolve(call, context);
        await Assert.That(err).IsNull();
        await ((global::app.module.IClass)handler!).Build();
        var written = call["Name"]!.Value!.RawText;
        await Assert.That(written).IsEqualTo("Callee");

        await using var sub = global::PLang.Tests.Parent.App("/t/sub").Testing();
        var callee = At(sub, "/Callee.goal");
        var caller = At(sub, "/Caller.goal");
        var found = await sub.goal.list.Find(written!, caller);
        await found.IsSuccess();
        await Assert.That(await found.Value()).IsSameReferenceAs(callee);
    }

    [Test]
    public async Task ASelfPassedName_WrittenInTheCallee_StaysTheCallees()
    {
        await using var app = global::PLang.Tests.Parent.App("/t2").Testing();
        var ctx = app.actor.list.User.Context;
        app.goal.list.Add(await RealGoalLoad.ViaChannel(app, Make.Goal(ctx, "Rename",
            Make.Step("set %path% = \"inner\"",
                Make.Action(ctx, "variable", "set", Make.Param(ctx, "Name", "path", "variable"), ("Value", "inner"))))));
        await ctx.Variable.Set("path", "outer");

        await (await Make.Call(ctx, "Rename", ("path", "%path%")).Start(ctx)).IsSuccess();

        await Assert.That((await ctx.Variable.GetValue("path"))?.ToString()).IsEqualTo("outer");
    }
}
