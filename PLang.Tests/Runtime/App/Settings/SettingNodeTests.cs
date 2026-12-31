namespace PLang.Tests.App.Settings;

/// <summary>
/// A setting node is both a switch and a record: read as a bool it is whether it is on, it answers enabled and
/// disabled like every setting node, a bool written onto it turns it on or off, and its members are set beside it.
/// </summary>
public class SettingNodeTests
{
    private static string Path => new global::app.call.setting.@this(new global::app.type.@this(typeof(global::app.call.setting.@this))).Path;

    private static async Task<global::app.data.@this> Read(string text, global::app.actor.context.@this ctx)
        => await new global::app.type.item.variable.parser.@this(text, ctx.App.type.list).Variable.Single().Start(ctx);

    // set %!…diff% = true, then set %!…diff.deep% = true: the node is on, and so is its member.
    [Test] public async Task ANodeSetWholeAndByItsMembers_KeepsBoth()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var ctx = app.actor.list.System.Context;
        ctx.Setting.Set(Path + ".diff", ctx.Ok(true));
        ctx.Setting.Set(Path + ".diff.deep", ctx.Ok(true));

        var setting = (await ctx.Setting.Get<global::app.call.setting.@this>());
        await Assert.That(setting.Diff.Enabled.Value).IsTrue();
        await Assert.That(setting.Diff.Deep.Value).IsTrue();
    }

    // %!…diff.enabled% and %!…diff.disabled% answer, whatever the node holds.
    [Test] public async Task ANode_AnswersEnabledAndDisabled()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var ctx = app.actor.list.System.Context;

        await Assert.That((await (await Read("%!app.call.setting.diff.enabled%", ctx)).Value())?.ToString()).IsEqualTo("false");
        await Assert.That((await (await Read("%!app.call.setting.diff.disabled%", ctx)).Value())?.ToString()).IsEqualTo("true");
        await Assert.That((await (await Read("%!app.call.setting.frame.enabled%", ctx)).Value())?.ToString()).IsEqualTo("true");
    }

    // A node read as a bool is whether it is on.
    [Test] public async Task ANode_ReadAsABool_IsWhetherItIsOn()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var ctx = app.actor.list.System.Context;
        await Assert.That(await (await Read("%!app.call.setting.diff%", ctx)).ToBooleanAsync()).IsFalse();

        ctx.Setting.Set(Path + ".diff", ctx.Ok(true));
        await Assert.That(await (await Read("%!app.call.setting.diff%", ctx)).ToBooleanAsync()).IsTrue();
    }

    // A node takes a bool or its members — a number written onto it is refused.
    [Test] public async Task ANode_RefusesAValueThatIsNoBool()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var applied = new global::app.call.setting.@this(new global::app.type.@this(typeof(global::app.call.setting.@this))).Apply(
            new Dictionary<string, object?> { ["diff"] = 5 }, app.actor.list.System.Context);

        await Assert.That(applied.Success).IsFalse();
        await Assert.That(applied.Error!.Message).Contains("switch");
    }

    // A setting nobody has set, inside another: it holds the defaults its class declares, as the outer one does.
    [Test] public async Task ANodeNobodySet_HoldsTheDefaultsItsClassDeclares()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var outer = new Outer(new global::app.type.@this(typeof(Outer)));

        await outer.Apply(new Dictionary<string, object?>(), app.actor.list.System.Context).IsSuccess();

        await Assert.That(outer.Size?.Value).IsEqualTo(2048);
        await Assert.That(outer.Inner.Size?.Value).IsEqualTo(1024);
    }

    // One of its members set leaves the others at their defaults.
    [Test] public async Task ANodeWithOneMemberSet_HoldsTheDefaultsOfTheOthers()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var outer = new Outer(new global::app.type.@this(typeof(Outer)));

        await outer.Apply(new Dictionary<string, object?> { ["inner"] = new Dictionary<string, object?> { ["count"] = 5 } },
            app.actor.list.System.Context).IsSuccess();

        await Assert.That(outer.Inner.Count.ToInt32()).IsEqualTo(5);
        await Assert.That(outer.Inner.Size?.Value).IsEqualTo(1024);
    }

    // Every app reads what its settings classes declare, once. Whether a member may be null is dear to read, and says
    // nothing about one that holds a value from birth, so it isn't read for those: over 8 KB of diff's, for its two switches.
    [Test, NotInParallel] public async Task WhatAClassDeclares_DoesNotReadWhetherAMemberMayBeNull()
    {
        var diff = typeof(global::app.call.setting.diff.@this);
        for (var i = 0; i < 3; i++) _ = new global::app.type.list.@this.Class(diff).Defaults;
        var declared = new global::app.type.list.@this.Class(diff);

        var before = System.GC.GetAllocatedBytesForCurrentThread();
        var defaults = declared.Defaults;
        var bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(defaults.Count).IsGreaterThan(0);
        await Assert.That(bytes).IsLessThan(4500);
    }

    public sealed class Outer(global::app.type.@this type) : global::app.type.item.setting.@this(type)
    {
        [global::app.module.Default("2 KiB")] public global::app.type.item.size.@this Size { get; set; } = null!;
        public Inner Inner { get; set; } = null!;
    }

    public sealed class Inner(global::app.type.@this type) : global::app.type.item.setting.@this(type)
    {
        [global::app.module.Default("1 KiB")] public global::app.type.item.size.@this Size { get; set; } = null!;
        public global::app.type.item.number.@this Count { get; set; } = 3;
    }
}
