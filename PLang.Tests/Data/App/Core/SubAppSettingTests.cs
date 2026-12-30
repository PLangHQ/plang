namespace PLang.Tests.App.Core;

/// <summary>A setting a sub app hasn't got is its maker's; what the sub app sets is its own.</summary>
public class SubAppSettingTests
{
    private const string Setting = "!llm.setting.model";

    private static async Task Set(global::app.@this app, string value)
    {
        var context = app.actor.list.User.Context;
        var set = await global::PLang.Tests.Shared.Make.Action(context, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(context, "Name", $"%{Setting}%", "variable"), ("Value", value)).Start(context);
        await set.IsSuccess();
    }

    private static async Task<string?> Read(global::app.@this app)
        => (await (await new global::app.type.item.variable.parser.@this($"%{Setting}%", app.type.list).Whole!
            .Start(app.actor.list.User.Context)).Value())?.ToString();

    [Test]
    public async Task ASettingTheSubAppHasNot_IsItsMakers_AndItsOwnStaysItsOwn()
    {
        await using var maker = global::PLang.Tests.Parent.App("/app").Testing();
        await using var sub = maker.actor.list.User.Sub(maker.filesystem.root.Absolute).Testing();

        await Set(maker, "made-up-makers");
        await Assert.That(await Read(sub)).IsEqualTo("made-up-makers");

        await Set(sub, "made-up-its-own");
        await Assert.That(await Read(sub)).IsEqualTo("made-up-its-own");
        await Assert.That(await Read(maker)).IsEqualTo("made-up-makers");
    }
}
