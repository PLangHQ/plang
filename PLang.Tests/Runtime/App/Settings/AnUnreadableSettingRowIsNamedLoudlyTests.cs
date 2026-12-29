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
        await Assert.That(err.Message).Contains("Set it again: a step `set %!app.module.llm.setting.<option>% = …`");
        await Assert.That(err.Message).DoesNotContain("delete");
        await Assert.That(err.list.Count).IsEqualTo(1);
    }

    // a row of a type the app doesn't hold (its module went, an older plang wrote it) is unreadable as any other: the
    // settings load, and only a read of that setting answers why, naming the type
    [Test]
    [Arguments("{\"name\":\"gone\"}", "{\"model\":\"x\"}")]
    [Arguments("{\"name\":\"gone\",\"kind\":\"old\"}", "{\"model\":\"x\"}")]
    [Arguments("{\"name\":\"list\",\"kind\":\"gone\"}", "[{\"model\":\"x\"}]")]
    [Arguments("{\"name\":\"choice\",\"kind\":\"gone\"}", "\"x\"")]
    [Arguments("{\"name\":\"gone\",\"kind\":{\"name\":\"text\"}}", "[\"x\"]")]
    public async Task ARowOfATypeTheAppDoesntHold_NeverStopsTheLoad(string type, string value)
    {
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={System.IO.Path.Combine(_dir, ".data", "setting", "data.sqlite")};Pooling=False"))
        {
            connection.Open();
            var write = connection.CreateCommand();
            write.CommandText = "UPDATE \"setting.user\" SET data = @data";
            write.Parameters.AddWithValue("@data", $$"""{"@schema":"data","type":{{type}},"value":{{value}}}""");
            write.ExecuteNonQuery();
        }
        await using var app = global::PLang.Tests.Root.App(_dir);

        await (await app.actor.list.User.Setting.Load()).IsSuccess();

        var read = await Model(app);
        await Assert.That(read.Error?.Key).IsEqualTo("SettingsUnreadable");
        await Assert.That(read.Error!.list.Single().Key).IsEqualTo("UnknownType");
        await Assert.That(read.Error.list.Single().Message).Contains("'gone'");
    }

    // a dict of what no dict may be of is refused where it is read, and that never stops the settings either
    [Test]
    public async Task ARowOfADictOfPaths_NeverStopsTheLoad()
    {
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={System.IO.Path.Combine(_dir, ".data", "setting", "data.sqlite")};Pooling=False"))
        {
            connection.Open();
            var write = connection.CreateCommand();
            write.CommandText = "UPDATE \"setting.user\" SET data = @data";
            write.Parameters.AddWithValue("@data", """{"@schema":"data","type":{"name":"dict","kind":{"name":"path"}},"value":{"a":"/etc/passwd"}}""");
            write.ExecuteNonQuery();
        }
        await using var app = global::PLang.Tests.Root.App(_dir);

        await (await app.actor.list.User.Setting.Load()).IsSuccess();

        var read = await Model(app);
        await Assert.That(read.Error?.Key).IsEqualTo("SettingsUnreadable");
        await Assert.That(read.Error!.list.Single().Message).Contains("path");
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

    // the variable a step reads a setting by
    private static global::app.type.item.variable.@this Variable(global::app.@this app, string text)
        => new global::app.type.item.variable.parser.@this(text, app.type.list).Whole!;

    // an option that holds nothing is its setting, and a refused one is its refusal: the request never goes without it
    [Test]
    [Arguments("")]
    [Arguments(", Header=%n%")]
    public async Task AnUnreadableSettingRow_OfAnOptionLeftOutOrEmpty_StopsTheStep(string header)
    {
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={System.IO.Path.Combine(_dir, ".data", "setting", "data.sqlite")};Pooling=False"))
        {
            connection.Open();
            var write = connection.CreateCommand();
            write.CommandText = "UPDATE \"setting.user\" SET key = 'app.module.http.request.setting'";
            write.ExecuteNonQuery();
        }
        await using var app = global::PLang.Tests.Root.App(_dir);
        var context = app.actor.list.User.Context;
        await (await (await context.Action("variable.set(Name=%n%, Value=null)")).Start(context)).IsSuccess();

        // every other option is written, so only this one asks the row
        var result = await (await context.Action("http.request(Url=\"http://127.0.0.1:1/a\", Method=\"GET\", Body=\"a\", "
            + "Content={\"mime\": \"text/plain\"}, Timeout=\"5s\", Unsigned=true, OnStream=output.write(Data=\"a\"), StreamAs=\"Line\", "
            + "BaseUrl=\"http://127.0.0.1:1\", DefaultHeaders={\"a\": \"b\"}, Redirect={\"max\": 1}, MaxResponseSize=9, "
            + $"MaxSSEBufferSize=9{header})")).Start(context);

        await Assert.That(result.Error?.Key).IsEqualTo("SettingsUnreadable").Because(result.Error?.Message ?? "it went");
    }

    // a whole save, and a remove, open the refused setting as a setting: each answers why
    [Test] public async Task AnUnreadableSettingRow_SavedWholeOrRemoved_IsTheRefusal()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        var context = app.actor.list.User.Context;

        var saved = await (await context.Action("setting.save(Setting=%!app.module.llm.setting%)")).Start(context);
        var removed = await (await context.Action("setting.remove(Setting=%!app.module.llm.setting%)")).Start(context);

        await Assert.That(saved.Error?.Key).IsEqualTo("SettingsUnreadable");
        await Assert.That(removed.Error?.Key).IsEqualTo("SettingsUnreadable");
        await using var fresh = global::PLang.Tests.Root.App(_dir);
        await Assert.That((await Model(fresh)).Error?.Key).IsEqualTo("SettingsUnreadable");
    }

    // the whole written out answers why — directly, and through a variable it was passed on to
    [Test] public async Task AnUnreadableSettingRow_WrittenOutWhole_OrPassedOn_IsTheRefusal()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        var context = app.actor.list.User.Context;
        await (await Variable(app, "%y%").Set(await Variable(app, "%!app.module.llm.setting%").Start(context), context)).IsSuccess();

        foreach (var text in new[] { "%!app.module.llm.setting%", "%y%" })
        {
            var read = await Variable(app, text).Start(context);
            using var stream = new System.IO.MemoryStream();
            var writer = new global::app.type.item.text.Writer(stream, System.Text.Encoding.UTF8,
                global::app.type.item.culture.@this.Create("en-US", app.type.list[typeof(global::app.type.item.culture.@this)])!, global::app.View.Out, context);
            var thrown = await Assert.That(async () => await read.Output(writer)).Throws<global::app.error.AppException>();
            await Assert.That(thrown!.Error.Key).IsEqualTo("SettingsUnreadable");
        }
        await Assert.That((await Variable(app, "%y.model%").Start(context)).Error?.Key).IsEqualTo("SettingsUnreadable");
    }

    // its rows are a read: why
    [Test] public async Task AnUnreadableSettingRow_Rows_IsTheRefusal()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);

        var rows = await Variable(app, "%!app.module.llm.setting.rows%").Start(app.actor.list.User.Context);

        await Assert.That(rows.Error?.Key).IsEqualTo("SettingsUnreadable");
    }

    // a C# reader that holds it as a setting reads loud: whether it is on and its rows answer why, never "on" and no rows
    [Test] public async Task AnUnreadableSettingRow_HeldAsASetting_ItsEnabledAndRows_AreTheRefusal()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        var context = app.actor.list.User.Context;
        var read = await Variable(app, "%!app.module.llm.setting%").Start(context);
        var setting = (global::app.type.item.setting.@this)read.Peek()!;

        var enabled = await Assert.That(() => setting.Enabled).Throws<global::app.error.AppException>();
        await Assert.That(enabled!.Error.Key).IsEqualTo("SettingsUnreadable");
        var rows = await Assert.That(() => setting.Rows(context)).Throws<global::app.error.AppException>();
        await Assert.That(rows!.Error.Key).IsEqualTo("SettingsUnreadable");
    }

    // opened as its class off the settings' answer, it answers why, never the class at its defaults
    [Test] public async Task AnUnreadableSettingRow_OpenedAsItsClass_IsTheRefusal()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        var read = await app.actor.list.User.Setting.Get("app.module.llm.setting");

        var setting = await read.Value<global::app.type.item.setting.@this>();

        await Assert.That(setting).IsNull();
        await Assert.That(read.Error?.Key).IsEqualTo("SettingsUnreadable");
    }

    // an action's option read from a refused row answers why, never the default beneath it — read, and as the slot
    [Test] public async Task AnUnreadableSettingRow_AnActionsOption_IsTheRefusal()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        var context = app.actor.list.User.Context;
        var action = await context.Action("llm.query(Message=\"hi\")");

        var model = await context.Setting.Get(action, "model");

        await Assert.That(model.Error?.Key).IsEqualTo("SettingsUnreadable");
        // the action's slot takes it as the step's error, before anything is asked
        var started = await action.Start(context);
        await Assert.That(started.Error?.Key).IsEqualTo("SettingsUnreadable");
    }

    // an action's own saved row, refused: the option its slot would read from it is the step's error, never the
    // default beneath it (list.split's Empty reads only through its slot)
    [Test] public async Task AnUnreadableActionRow_ItsSlot_IsTheRefusal()
    {
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={System.IO.Path.Combine(_dir, ".data", "setting", "data.sqlite")};Pooling=False"))
        {
            connection.Open();
            var write = connection.CreateCommand();
            write.CommandText = "INSERT INTO \"setting.user\" VALUES ('app.module.list.split.setting', '{not json');";
            write.ExecuteNonQuery();
        }
        await using var app = global::PLang.Tests.Root.App(_dir);
        var context = app.actor.list.User.Context;

        var split = await (await context.Action("list.split(Value=\"a,b\", Separator=\",\")")).Start(context);

        await Assert.That(split.Error?.Key).IsEqualTo("SettingsUnreadable");
    }

    // the replacement is the defaults and the option, nothing else: a value this run was given (the command line's)
    // never lands in the row
    [Test] public async Task AnUnreadableSettingRow_Replaced_TakesNoRunValue()
    {
        await using (var app = global::PLang.Tests.Root.App(_dir))
        {
            var context = app.actor.list.User.Context;
            context.Setting.Set("app.module.llm.setting.endpoint", "https://run.example/v1");
            await (await Variable(app, "%!app.module.llm.setting.model%")
                .Set(new global::app.data.@this("model", "a-new-model", context: context), context)).IsSuccess();
        }

        await using var next = global::PLang.Tests.Root.App(_dir);
        var setting = await next.actor.list.User.Setting.Get<global::app.module.llm.setting.@this>();
        var defaults = (global::app.module.llm.setting.@this)next.actor.list.User.Setting.Default("app.module.llm.setting")!;
        await Assert.That(setting.Model.ToString()).IsEqualTo("a-new-model");
        await Assert.That(setting.Endpoint?.ToString()).IsEqualTo(defaults.Endpoint?.ToString());
    }

    // a refused signing setting is set again: its new row is signed with the hash it saves, never through the refused one
    [Test] public async Task AnUnreadableSigningRow_SetThroughItsPath_IsReplaced()
    {
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={System.IO.Path.Combine(_dir, ".data", "setting", "data.sqlite")};Pooling=False"))
        {
            connection.Open();
            var write = connection.CreateCommand();
            write.CommandText = "INSERT INTO \"setting.user\" VALUES ('app.module.signing.setting', '{not json');";
            write.ExecuteNonQuery();
        }
        await using (var app = global::PLang.Tests.Root.App(_dir))
        {
            var context = app.actor.list.User.Context;
            await (await Variable(app, "%!app.module.signing.setting.expiry%")
                .Set(new global::app.data.@this("expiry", "7m", context: context), context)).IsSuccess();
        }

        await using var next = global::PLang.Tests.Root.App(_dir);
        var signing = await next.actor.list.User.Setting.Get<global::app.module.signing.setting.@this>();
        await Assert.That(signing.Expiry.Value).IsEqualTo(System.TimeSpan.FromMinutes(7));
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
