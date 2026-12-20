namespace PLang.Tests.App.Settings;

/// <summary>
/// A settings row that can't be read reads loudly, never as a silent default: the user's row for
/// <c>app.module.llm.setting</c>, in the user's own table, holds bytes no reader takes. A fresh App over that store asks
/// for the class: the answer is <c>SettingsUnreadable</c>, naming the setting and how to fix it (set it again), its
/// cause the read's own error. A write through the setting's path needs nothing of the refused row: it saves a new row,
/// from the defaults and the option, in its place.
/// </summary>
public class AnUnreadableSettingRowIsNamedLoudlyTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_unreadable_" + System.Guid.NewGuid().ToString("N")[..8]);
        var settingDir = System.IO.Path.Combine(_dir, ".data", "setting");
        System.IO.Directory.CreateDirectory(settingDir);
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={System.IO.Path.Combine(settingDir, "data.sqlite")};Pooling=False"))
        {
            connection.Open();
            var write = connection.CreateCommand();
            write.CommandText = "CREATE TABLE \"setting.user\" (key TEXT PRIMARY KEY, data TEXT);"
                + "INSERT INTO \"setting.user\" VALUES ('app.module.llm.setting', '{not json');";
            write.ExecuteNonQuery();
        }
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch (System.IO.IOException) { }
    }

    // what the user's llm setting holds as its model, read through its path
    private static async Task<global::app.data.@this> Model(global::app.@this app)
        => await new global::app.type.item.variable.parser.@this("%!app.module.llm.setting.model%", app.type.list).Whole!
            .Start(app.actor.list.User.Context);

    [Test] public async Task AnUnreadableSettingRow_IsNamedLoudly()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        await app.actor.list.User.Setting.Load();

        var read = await Model(app);

        await read.IsFailure();
        var err = read.Error!;
        await Assert.That(err.Key).IsEqualTo("SettingsUnreadable");
        await Assert.That(err.Message).Contains("app.module.llm.setting");
        await Assert.That(err.Message).Contains("set it again: a step `set %!app.module.llm.setting.<option>% = …`");
        await Assert.That(err.Message).DoesNotContain("delete");
        await Assert.That(err.list.Count).IsEqualTo(1);
    }

    // whether a refused setting is on answers the refusal too, never its default; C# reads it loud
    [Test] public async Task AnUnreadableSettingRow_ReadThroughAnOption_OrFromCSharp_IsTheRefusal()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        var context = app.actor.list.User.Context;
        var setting = await new global::app.type.item.variable.parser.@this("%!app.module.llm.setting%", app.type.list).Whole!.Start(context);
        var on = await Assert.That(() => setting.Peek().IsTruthy()).Throws<global::app.error.AppException>();

        await Assert.That(on!.Error.Key).IsEqualTo("SettingsUnreadable");
        var thrown = await Assert.That(async () => await app.actor.list.User.Setting.Get<global::app.module.llm.setting.@this>())
            .Throws<global::app.error.AppException>();
        await Assert.That(thrown!.Error.Key).IsEqualTo("SettingsUnreadable");
    }

    // a set through the setting's path replaces the refused row: the row read next (a fresh app over the store) holds
    // the option written, every other option at its default
    [Test] public async Task AnUnreadableSettingRow_SetThroughItsPath_IsReplaced_TheRestAtTheirDefaults()
    {
        await using (var app = global::PLang.Tests.Root.App(_dir))
        {
            var context = app.actor.list.User.Context;
            var written = await new global::app.type.item.variable.parser.@this("%!app.module.llm.setting.model%", app.type.list).Whole!
                .Set(new global::app.data.@this("model", "a-new-model", context: context), context);
            await written.IsSuccess();
        }

        await using var next = global::PLang.Tests.Root.App(_dir);
        await (await Model(next)).IsSuccess();
        var setting = await next.actor.list.User.Setting.Get<global::app.module.llm.setting.@this>();
        var defaults = (global::app.module.llm.setting.@this)next.actor.list.User.Setting.Default("app.module.llm.setting")!;
        await Assert.That(setting.Model.ToString()).IsEqualTo("a-new-model");
        await Assert.That(setting.Endpoint?.ToString()).IsEqualTo(defaults.Endpoint?.ToString());
        await Assert.That(setting.Cache?.ToString()).IsEqualTo(defaults.Cache?.ToString());
    }

    // the replacement is said on the debug channel, naming the setting and why the old row was refused
    [Test] public async Task AnUnreadableSettingRow_Replaced_IsSaidOnTheDebugChannel()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        app.actor.list.System.Channel.Register(global::app.channel.type.stream.@this.Memory(app.actor.list.System.Channel,
            global::app.channel.list.@this.Error));
        var capture = (global::app.channel.type.stream.@this)app.actor.list.System.Channel.Get(global::app.channel.list.@this.Error)!;
        app.debug = new global::app.module.debug.@this(app.type.list[typeof(global::app.module.debug.@this)]);
        var context = app.actor.list.User.Context;

        var written = await new global::app.type.item.variable.parser.@this("%!app.module.llm.setting.model%", app.type.list).Whole!
            .Set(new global::app.data.@this("model", "a-new-model", context: context), context);
        await written.IsSuccess();

        capture.Stream.Position = 0;
        using var reader = new System.IO.StreamReader(capture.Stream, leaveOpen: true);
        var said = await reader.ReadToEndAsync();
        await Assert.That(said).Contains("'app.module.llm.setting' had a saved row that was refused");
        await Assert.That(said).Contains("replaced by a new row from its defaults and 'model'");
    }

    // a sub app's write lands in its own actor's row, never its maker's: the maker's refused row stays refused
    [Test] public async Task AnUnreadableSettingRow_OfAMaker_IsNeverReplacedByASubApp()
    {
        await using var maker = global::PLang.Tests.Root.App(_dir);
        await using var sub = maker.actor.list.User.Sub(System.IO.Path.Combine(_dir, "uploaded"));
        var context = sub.actor.list.User.Context;

        await new global::app.type.item.variable.parser.@this("%!app.module.llm.setting.model%", sub.type.list).Whole!
            .Set(new global::app.data.@this("model", "the-subs-model", context: context), context);

        await Assert.That((await Model(maker)).Error?.Key).IsEqualTo("SettingsUnreadable");
        await using var fresh = global::PLang.Tests.Root.App(_dir);
        await Assert.That((await Model(fresh)).Error?.Key).IsEqualTo("SettingsUnreadable");
    }

    // a step's remove of a refused setting reads nothing of it: the row goes, and the setting reads as its defaults
    [Test] public async Task AnUnreadableSettingRow_Removed_ReadsAsItsDefaults()
    {
        await using (var app = global::PLang.Tests.Root.App(_dir))
        {
            var context = app.actor.list.User.Context;
            var removed = await (await context.Action("setting.remove(Setting=%!app.module.llm.setting%)")).Start(context);
            await removed.IsSuccess();
        }

        await using var next = global::PLang.Tests.Root.App(_dir);
        var model = await Model(next);
        await model.IsSuccess();
        var defaults = (global::app.module.llm.setting.@this)next.actor.list.User.Setting.Default("app.module.llm.setting")!;
        await Assert.That((await model.Value())?.ToString()).IsEqualTo(defaults.Model.ToString());
    }

    // with debug on, the read says so on the debug channel as it goes: nothing it does asks a setting, so the read ends
    // (an ask from inside it would wait on the read it is part of)
    [Test] public async Task AnUnreadableSettingRow_WithDebugOn_IsNamedLoudly_AndTheReadEnds()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        app.debug = new global::app.module.debug.@this(app.type.list[typeof(global::app.module.debug.@this)]);
        var load = app.actor.list.User.Setting.Load();
        await Assert.That(await Task.WhenAny(load, Task.Delay(System.TimeSpan.FromSeconds(30)))).IsSameReferenceAs(load);

        await Assert.That((await Model(app)).Error!.Key).IsEqualTo("SettingsUnreadable");
    }

    // a settings store that can't open (its folder is a file), with debug on: the read answers why and ends
    [Test] public async Task ASettingsStoreThatCantOpen_WithDebugOn_IsTheLoadsAnswer_AndTheReadEnds()
    {
        System.IO.Directory.Delete(System.IO.Path.Combine(_dir, ".data", "setting"), true);
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(_dir, ".data", "setting"), "not a folder");
        await using var app = global::PLang.Tests.Root.App(_dir);
        app.debug = new global::app.module.debug.@this(app.type.list[typeof(global::app.module.debug.@this)]);
        var load = app.actor.list.User.Setting.Load();
        await Assert.That(await Task.WhenAny(load, Task.Delay(System.TimeSpan.FromSeconds(30)))).IsSameReferenceAs(load);

        await (await load).IsFailure();
    }
}
