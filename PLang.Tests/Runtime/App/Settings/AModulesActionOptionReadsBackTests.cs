namespace PLang.Tests.App.Settings;

/// <summary>
/// An option a module's actions take, written at the module's path (<c>%!http.setting.timeout%</c>), reads back what
/// this run wrote there — a write never lost. Unset it is not set: a module holds no default of its own, since each
/// action has its own, read at the action's own path.
/// </summary>
public class AModulesActionOptionReadsBackTests
{
    private readonly string _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_readback_" + System.Guid.NewGuid().ToString("N")[..8]);

    private global::app.@this App()
    {
        var app = global::PLang.Tests.Root.App(_dir);
        app.module.Register("twomod", "first", typeof(FirstAction));
        app.module.Register("twomod", "second", typeof(SecondAction));
        return app;
    }

    private static Task<global::app.data.@this> Read(global::app.@this app, string text)
        => new global::app.type.item.variable.parser.@this(text, app.type.list).Whole!.Start(app.actor.list.User.Context).AsTask();

    [Test] public async Task Written_ReadsBackInTheSameRun_AFreshRunReadsNotSet()
    {
        await using (var app = App())
        {
            var context = app.actor.list.User.Context;
            var set = await new global::app.type.item.variable.parser.@this("%!app.module.twomod.setting.mode%", app.type.list).Whole!
                .Set(new global::app.data.@this("mode", "written", context: context), context);
            await set.IsSuccess();

            var read = await Read(app, "%!app.module.twomod.setting.mode%");

            await read.IsSuccess();
            await Assert.That((await read.Value())?.ToString()).IsEqualTo("written");
        }

        await using var fresh = App();
        var unset = await Read(fresh, "%!app.module.twomod.setting.mode%");
        await unset.IsSuccess();
        await Assert.That(unset.IsInitialized).IsFalse();
    }

    // an actor's own module takes no run value: one held at its path (the command line, a C# write) never reads back
    [Test] public async Task AnOwnModule_ARunValueHeldAtItsPath_IsNotSet()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        context.Setting.Set("app.module.identity.setting.name", new global::app.data.@this("name", "someone-else", context: context));

        var read = await Read(app, "%!app.module.identity.setting.name%");

        await read.IsSuccess();
        await Assert.That(read.IsInitialized).IsFalse();
    }

    // two actions take one option with their own defaults: the module's path, unset, is not set — never one action's —
    // and each action at its own path reads its own
    [Test] public async Task Unset_TheModulesPathIsNotSet_EachActionReadsItsOwnDefault()
    {
        await using var app = App();

        var module = await Read(app, "%!app.module.twomod.setting.mode%");
        var first = await Read(app, "%!app.module.twomod.first.setting.mode%");
        var second = await Read(app, "%!app.module.twomod.second.setting.mode%");

        await module.IsSuccess();
        await Assert.That(module.IsInitialized).IsFalse();
        await Assert.That((await first.Value())?.ToString()).IsEqualTo("one");
        await Assert.That((await second.Value())?.ToString()).IsEqualTo("two");
    }
}

[global::app.module.Action("first")]
public record FirstAction : global::app.module.ICodeGenerated
{
    [global::app.module.Default("one")]
    public global::app.data.@this<global::app.type.item.text.@this> Mode { get; init; }

    Task<Data> global::app.module.ICodeGenerated.Start() => Task.FromResult(Mode.Context.Ok());
}

[global::app.module.Action("second")]
public record SecondAction : global::app.module.ICodeGenerated
{
    [global::app.module.Default("two")]
    public global::app.data.@this<global::app.type.item.text.@this> Mode { get; init; }

    Task<Data> global::app.module.ICodeGenerated.Start() => Task.FromResult(Mode.Context.Ok());
}
