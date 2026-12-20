namespace PLang.Tests.App.Settings;

/// <summary>
/// A settings row that can't be read reads loudly, never as a silent default: the user's row for
/// <c>app.module.llm.setting</c>, in the user's own table, holds bytes no reader takes. A fresh App over that store asks
/// for the class: the answer is <c>SettingsUnreadable</c>, naming the setting and how to fix it (delete it and set it
/// again), its cause the read's own error.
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
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={System.IO.Path.Combine(settingDir, "data.sqlite")}"))
        {
            connection.Open();
            var write = connection.CreateCommand();
            write.CommandText = "CREATE TABLE \"setting.user\" (key TEXT PRIMARY KEY, data TEXT);"
                + "INSERT INTO \"setting.user\" VALUES ('app.module.llm.setting', '{not json');";
            write.ExecuteNonQuery();
        }
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch (System.IO.IOException) { }
    }

    [Test] public async Task AnUnreadableSettingRow_IsNamedLoudly()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        await app.actor.list.User.Setting.Load();

        var read = await app.actor.list.User.Setting.Get("app.module.llm.setting");

        await read.IsFailure();
        var err = read.Error!;
        await Assert.That(err.Key).IsEqualTo("SettingsUnreadable");
        await Assert.That(err.Message).Contains("app.module.llm.setting");
        await Assert.That(err.Message).Contains("delete it and set it again");
        await Assert.That(err.list.Count).IsEqualTo(1);
    }

    // with debug on, the read says so on the debug channel as it goes: nothing it does asks a setting, so the read ends
    // (an ask from inside it would wait on the read it is part of)
    [Test] public async Task AnUnreadableSettingRow_WithDebugOn_IsNamedLoudly_AndTheReadEnds()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        app.debug = new global::app.module.debug.@this(app.type.list[typeof(global::app.module.debug.@this)]);
        var load = app.actor.list.User.Setting.Load();
        await Assert.That(await Task.WhenAny(load, Task.Delay(System.TimeSpan.FromSeconds(30)))).IsSameReferenceAs(load);

        var read = await app.actor.list.User.Setting.Get("app.module.llm.setting");
        await Assert.That(read.Error!.Key).IsEqualTo("SettingsUnreadable");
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
