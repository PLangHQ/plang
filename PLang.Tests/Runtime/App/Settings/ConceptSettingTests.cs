namespace PLang.Tests.App.Settings;

// A concept's own settings are answered by its type — test's by %!app.test.setting% (the class at
// app/test/setting: plang path = class path). A concept whose element names none has no .setting: goal's
// list settings stay %!app.goal.list.setting%, and %!app.goal.setting% is not a second path to them.
public class ConceptSettingTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Parent.App("/app").Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private async Task<global::app.data.@this> Read(string text, global::app.actor.context.@this ctx)
        => await new global::app.type.item.variable.parser.@this(text, ctx.App.type.list).Variable.Single().Start(ctx);

    [Test] public async Task TestsSettings_AreReadThroughTheConceptType()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var read = await Read("%!app.test.setting.timeout%", app.actor.list.User.Context);
        await read.IsSuccess();
        await Assert.That(await app.actor.list.User.Context.Written((await read.Value())!)).IsEqualTo("30s");
    }

    [Test] public async Task AWriteThroughTheConceptType_IsThisRunsSetting()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var context = app.actor.list.User.Context;
        var set = await global::PLang.Tests.Shared.Make.Action(context, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(context, "Name", "%!app.test.setting.parallel%", "variable"), ("value", 1)).Start(context);
        await set.IsSuccess();

        await Assert.That((await context.Setting.Get<global::app.test.setting.@this>()).Parallel.ToInt32()).IsEqualTo(1);
        await Assert.That((await (await Read("%!app.test.setting.parallel%", context)).Value())?.ToString()).IsEqualTo("1");
    }

    // A choice option takes its text through the one convert walk: `set %!app.test.setting.format% = 'junit'`.
    [Test] public async Task AChoiceOption_IsSetFromItsText()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var context = app.actor.list.User.Context;
        var set = await global::PLang.Tests.Shared.Make.Action(context, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(context, "Name", "%!app.test.setting.format%", "variable"), ("value", "junit")).Start(context);
        await set.IsSuccess();
        await Assert.That((await context.Setting.Get<global::app.test.setting.@this>()).Format.Value.ToString()).IsEqualTo("junit");
    }

    // A value the option can't take is refused, and this run holds nothing for it.
    [Test] public async Task AValueTheOptionCantTake_IsRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var context = app.actor.list.User.Context;
        var set = await global::PLang.Tests.Shared.Make.Action(context, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(context, "Name", "%!app.test.setting.format%", "variable"), ("value", "csv")).Start(context);
        await set.IsFailure();
        await Assert.That((await context.Setting.Get<global::app.test.setting.@this>()).Format.Value.ToString()).IsEqualTo("json");
    }

    // The goal concept names no settings: past its own members a dot is the running goal's member, which a goal
    // doesn't have. The goal list's settings are its list's.
    [Test] public async Task GoalsTypeNamesNoSettings_ItsListDoes()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var context = app.actor.list.User.Context;
        var goal = new global::app.goal.@this(app.type.list) { Name = "Checkout",
            Path = global::app.type.item.path.@this.Resolve("/Checkout.goal", context) };
        await using var frame = context.call.Push(goal, await context.call.Setting());
        var none = await Read("%!app.goal.setting%", context);
        await Assert.That(none.IsInitialized).IsFalse();
        await (await Read("%!app.goal.list.setting.os%", context)).IsSuccess();
    }
}
