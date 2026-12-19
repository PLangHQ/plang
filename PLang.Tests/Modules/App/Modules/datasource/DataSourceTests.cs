using app.actor.context;
using app.module.setting;
using app.error;
using app.type.item.variable;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.datasource;

public class DataSourceTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_ds_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Root.App(_tempDir).TestSigning();
    }

    [After(Test)]
    public void Cleanup()
    {
        try
        {
            _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
            if (System.IO.Directory.Exists(_tempDir))
                System.IO.Directory.Delete(_tempDir, true);
        }
        catch { /* best effort cleanup */ }
    }

    // Disposing the app disposes its store: the in-memory database a test App opens is let go, so a
    // row written before is gone after (a store held open would still answer it).
    [Test]
    public async Task AppDispose_DisposesItsStore()
    {
        var app = global::PLang.Tests.Root.App(_tempDir).Testing();
        var store = app.store;
        await store.Set("probe", "k", new Data("k", "held", context: app.actor.list.System.Context));
        await Assert.That((await (await store.Get<global::app.type.item.@this>("probe", "k")).Value())?.ToString()).IsEqualTo("held");

        await app.DisposeAsync();

        var after = await store.Get<global::app.type.item.@this>("probe", "k");
        await Assert.That((await after.Value())?.ToString() ?? "").IsNotEqualTo("held");
    }

    private System.Threading.Tasks.Task<global::app.store.sqlite.@this> CreateDataSource()
    {
        var dbPath = global::app.type.item.path.@this.Resolve("/.db/test.sqlite", _app.actor.list.System.Context!);
        return System.Threading.Tasks.Task.FromResult(new global::app.store.sqlite.@this(dbPath, false, _app.actor.list.System.Context!));
    }

    [Test]
    public async Task Set_ThenGet_ReturnsValue()
    {
        using var ds = await CreateDataSource();
        var setResult = await ds.Set("settings", "ApiKey", new Data("ApiKey", "sk-123", context: _app.actor.list.System.Context!));
        await setResult.IsSuccess();

        var getResult = await ds.Get<global::app.type.item.@this>("settings", "ApiKey");
        await getResult.IsSuccess();
        await Assert.That((await getResult.Value())?.ToString()).IsEqualTo("sk-123");
    }

    [Test]
    public async Task Get_NonExistentKey_ReturnsNullValue()
    {
        using var ds = await CreateDataSource();
        var result = await ds.Get<global::app.type.item.@this>("settings", "NonExistent");
        await result.IsSuccess();
        await Assert.That((await result.Value())!.IsTruthy()).IsFalse();
    }

    [Test]
    public async Task Set_OverwritesExistingValue()
    {
        using var ds = await CreateDataSource();
        await ds.Set("settings", "ApiKey", new Data("ApiKey", "old-value", context: _app.actor.list.System.Context!));
        await ds.Set("settings", "ApiKey", new Data("ApiKey", "new-value", context: _app.actor.list.System.Context!));

        var result = await ds.Get<global::app.type.item.@this>("settings", "ApiKey");
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("new-value");
    }

    [Test]
    public async Task Remove_DeletesKey()
    {
        using var ds = await CreateDataSource();
        await ds.Set("settings", "ApiKey", new Data("ApiKey", "sk-123", context: _app.actor.list.System.Context!));
        var removeResult = await ds.Remove("settings", "ApiKey");
        await removeResult.IsSuccess();

        var result = await ds.Get<global::app.type.item.@this>("settings", "ApiKey");
        await Assert.That((await result.Value())!.IsTruthy()).IsFalse();
    }

    [Test]
    public async Task Remove_NonExistentKey_Succeeds()
    {
        using var ds = await CreateDataSource();
        var result = await ds.Remove("settings", "NonExistent");
        await result.IsSuccess();
    }

    [Test]
    public async Task Exists_ReturnsTrueWhenKeyExists()
    {
        using var ds = await CreateDataSource();
        await ds.Set("settings", "ApiKey", new Data("ApiKey", "sk-123", context: _app.actor.list.System.Context!));
        var result = await ds.Exists("settings", "ApiKey");
        await result.IsSuccess();
        await Assert.That((await result.Value())!.Value).IsTrue();
    }

    [Test]
    public async Task Exists_ReturnsFalseWhenKeyDoesNotExist()
    {
        using var ds = await CreateDataSource();
        var result = await ds.Exists("settings", "NonExistent");
        await result.IsSuccess();
        await Assert.That((await result.Value())!.Value).IsFalse();
    }

    [Test]
    public async Task GetAll_ReturnsAllKeyValuePairs()
    {
        using var ds = await CreateDataSource();
        await ds.Set("settings", "Key1", new Data("Key1", "Value1", context: _app.actor.list.System.Context!));
        await ds.Set("settings", "Key2", new Data("Key2", "Value2", context: _app.actor.list.System.Context!));

        var result = await ds.GetAll<global::app.type.item.@this>("settings");
        await result.IsSuccess();
        var items = (await result.Value<global::app.type.item.list.@this>())!.Items(_app.actor.list.User.Context).ToList();
        await Assert.That(items.Count).IsEqualTo(2);
    }

    // A row that doesn't read is one of the table's rows still: answered under its key holding why, never dropped, so
    // whoever reads it (a setting) says so instead of reading a default.
    [Test]
    public async Task GetAll_ARowThatDoesNotRead_IsAnsweredWithWhy()
    {
        using var ds = await CreateDataSource();
        await ds.Set("settings", "Key1", new Data("Key1", "Value1", context: _app.actor.list.System.Context!));
        await ds.Set("settings", "Key2", new Data("Key2", "Value2", context: _app.actor.list.System.Context!));
        var file = global::app.type.item.path.@this.Resolve("/.db/test.sqlite", _app.actor.list.System.Context!).Absolute;
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={file}"))
        {
            connection.Open();
            using var write = connection.CreateCommand();
            write.CommandText = "UPDATE [settings] SET data = '{not json' WHERE key = 'Key2'";
            write.ExecuteNonQuery();
        }
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        var result = await ds.GetAll<global::app.type.item.@this>("settings");

        await result.IsSuccess();
        var rows = (await result.Value<global::app.type.item.list.@this>())!.Items(_app.actor.list.User.Context).ToList();
        await Assert.That(rows.Count).IsEqualTo(2);
        var unread = rows.Single(row => row.Name == "Key2");
        await unread.IsFailure();
    }

    [Test]
    public async Task Tables_ReturnsTableNames()
    {
        using var ds = await CreateDataSource();
        await ds.Set("settings", "Key1", new Data("Key1", "Value1", context: _app.actor.list.System.Context!));
        await ds.Set("encryption", "Key2", new Data("Key2", "Value2", context: _app.actor.list.System.Context!));

        var result = await ds.Tables();
        await result.IsSuccess();
        var tables = result.GetValue<List<string>>();
        await Assert.That(tables).IsNotNull();
        await Assert.That(tables!.Count).IsGreaterThanOrEqualTo(2);
    }

    [Test]
    public async Task Set_NullValue_StoresAndRetrieves()
    {
        using var ds = await CreateDataSource();
        await ds.Set("settings", "NullKey", new Data("NullKey", null, context: _app.actor.list.System.Context!));
        var result = await ds.Get<global::app.type.item.@this>("settings", "NullKey");
        await result.IsSuccess();
        await Assert.That((await result.Value())!.IsTruthy()).IsFalse();
    }

    [Test]
    public async Task Set_IntegerValue_PreservesType()
    {
        using var ds = await CreateDataSource();
        await ds.Set("settings", "Count", new Data("Count", 42, context: _app.actor.list.System.Context!));
        var result = await ds.Get<global::app.type.item.@this>("settings", "Count");
        await result.IsSuccess();
        // JSON deserialization may box as long
        var value = Convert.ToInt64((await result.Value()));
        await Assert.That(value).IsEqualTo(42L);
    }

    [Test]
    public async Task MultipleTables_AreIsolated()
    {
        using var ds = await CreateDataSource();
        await ds.Set("settings", "Key", new Data("Key", "SettingsValue", context: _app.actor.list.System.Context!));
        await ds.Set("encryption", "Key", new Data("Key", "EncryptionValue", context: _app.actor.list.System.Context!));

        var settingsResult = await ds.Get<global::app.type.item.@this>("settings", "Key");
        var encryptionResult = await ds.Get<global::app.type.item.@this>("encryption", "Key");

        await Assert.That((await settingsResult.Value())?.ToString()).IsEqualTo("SettingsValue");
        await Assert.That((await encryptionResult.Value())?.ToString()).IsEqualTo("EncryptionValue");
    }

    // --- Table names: kept as given, quoted ---

    // a name that reads as SQL is a name: one table, nothing else run, the rows of the other table untouched
    [Test]
    public async Task ATableNameHoldingSql_IsOneTable_NotSql()
    {
        using var ds = await CreateDataSource();
        await (await ds.Set("settings", "Key", new Data("Key", "Kept", context: _app.actor.list.System.Context!))).IsSuccess();
        foreach (var name in new[] { "settings; DROP TABLE settings", "a\"b", "a]b", "a\"; DROP TABLE settings; --" })
        {
            await (await ds.Set(name, "Key", new Data("Key", name, context: _app.actor.list.System.Context!))).IsSuccess();
            await Assert.That((await (await ds.Get<global::app.type.item.@this>(name, "Key")).Value())?.ToString()).IsEqualTo(name);
        }
        await Assert.That((await (await ds.Get<global::app.type.item.@this>("settings", "Key")).Value())?.ToString()).IsEqualTo("Kept");
    }

    // two names that differ by a character the old store stripped are two tables
    [Test]
    public async Task TwoNames_DifferingOnlyByAStrippableCharacter_AreTwoTables()
    {
        using var ds = await CreateDataSource();
        await ds.Set("setting.a-b", "Key", new Data("Key", "dash", context: _app.actor.list.System.Context!));
        await ds.Set("setting.ab", "Key", new Data("Key", "plain", context: _app.actor.list.System.Context!));
        await Assert.That((await (await ds.Get<global::app.type.item.@this>("setting.a-b", "Key")).Value())?.ToString()).IsEqualTo("dash");
        await Assert.That((await (await ds.Get<global::app.type.item.@this>("setting.ab", "Key")).Value())?.ToString()).IsEqualTo("plain");
        await Assert.That((await ds.Get<global::app.type.item.@this>("settings", "Key")).Peek() is null or { IsNull: true }).IsTrue();
    }

    [Test]
    public async Task Set_TableNameWithUnderscores_PreservesUnderscores()
    {
        using var ds = await CreateDataSource();
        var result = await ds.Set("my_table", "Key", new Data("Key", "Value", context: _app.actor.list.System.Context!));
        await result.IsSuccess();

        var getResult = await ds.Get<global::app.type.item.@this>("my_table", "Key");
        await Assert.That((await getResult.Value())?.ToString()).IsEqualTo("Value");
    }

    // an empty name is no table: refused, nothing kept
    [Test]
    public async Task AnEmptyTableName_IsRefused()
    {
        using var ds = await CreateDataSource();
        var result = await ds.Set("", "Key", new Data("Key", "Value", context: _app.actor.list.System.Context!));
        await Assert.That(result.Error?.Key).IsEqualTo("TableNameEmpty");
    }

    // SQLite folds the case of a name's ASCII letters: two names differing only in that case are one table
    [Test]
    public async Task Set_MixedCaseTableName_IsOneTable()
    {
        using var ds = await CreateDataSource();
        await ds.Set("Settings", "Key", new Data("Key", "Value1", context: _app.actor.list.System.Context!));

        var getResult = await ds.Get<global::app.type.item.@this>("settings", "Key");
        await Assert.That((await getResult.Value())?.ToString()).IsEqualTo("Value1");
    }

    // --- ClassifyException tests ---

    [Test]
    public async Task SettingsError_ClassifiesLockedDatabase()
    {
        var ex = new Exception("database is locked");
        var error = SettingsError.FromException(ex, "settings", "key");
        await Assert.That(error.Key).IsEqualTo("DatabaseLocked");
    }

    [Test]
    public async Task SettingsError_ClassifiesDiskError()
    {
        var ex = new Exception("disk I/O error");
        var error = SettingsError.FromException(ex, "settings");
        await Assert.That(error.Key).IsEqualTo("DiskError");
    }

    [Test]
    public async Task SettingsError_ClassifiesCorrupt()
    {
        var ex = new Exception("database disk image is corrupt");
        var error = SettingsError.FromException(ex);
        await Assert.That(error.Key).IsEqualTo("DatabaseCorrupt");
    }

    [Test]
    public async Task SettingsError_ClassifiesPermissionDenied()
    {
        var ex = new Exception("permission denied");
        var error = SettingsError.FromException(ex);
        await Assert.That(error.Key).IsEqualTo("PermissionDenied");
    }

    [Test]
    public async Task SettingsError_ClassifiesUnknownAsDefault()
    {
        var ex = new Exception("something unexpected");
        var error = SettingsError.FromException(ex);
        await Assert.That(error.Key).IsEqualTo("SettingsError");
        await Assert.That(error.Status.Code.ToInt32()).IsEqualTo(500);
    }

    // --- In-memory datasource tests ---

    [Test]
    public async Task InMemory_CrudOperations()
    {
        using var ds = new global::app.store.sqlite.@this(null, true, _app.actor.list.User.Context);

        // Set
        var setResult = await ds.Set("items", "key1", new Data("key1", "value1", context: _app.actor.list.System.Context!));
        await setResult.IsSuccess();

        // Get
        var getResult = await ds.Get<global::app.type.item.@this>("items", "key1");
        await getResult.IsSuccess();
        await Assert.That((await getResult.Value())?.ToString()).IsEqualTo("value1");

        // Exists
        var existsResult = await ds.Exists("items", "key1");
        await Assert.That((await existsResult.Value())!.Value).IsTrue();

        // GetAll
        await ds.Set("items", "key2", new Data("key2", "value2", context: _app.actor.list.System.Context!));
        var allResult = await ds.GetAll<global::app.type.item.@this>("items");
        var items = (await allResult.Value<global::app.type.item.list.@this>())!.Items(_app.actor.list.User.Context).ToList();
        await Assert.That(items.Count).IsEqualTo(2);

        // Remove
        var removeResult = await ds.Remove("items", "key1");
        await removeResult.IsSuccess();
        var afterRemove = await ds.Exists("items", "key1");
        await Assert.That((await afterRemove.Value())!.Value).IsFalse();
    }

    [Test]
    public async Task InMemory_SchemaPersistsAcrossOperations()
    {
        using var ds = new global::app.store.sqlite.@this(null, true, _app.actor.list.User.Context);

        // First operation creates the table
        await ds.Set("persistent", "key1", new Data("key1", "value1", context: _app.actor.list.System.Context!));

        // Second operation should see the same table (no re-creation needed)
        var result = await ds.Get<global::app.type.item.@this>("persistent", "key1");
        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("value1");

        // Tables() should list it
        var tablesResult = await ds.Tables();
        var tables = tablesResult.GetValue<List<string>>();
        await Assert.That(tables).IsNotNull();
        await Assert.That(tables!).Contains("persistent");
    }

    [Test]
    public async Task InMemory_TwoNamesAreIsolated()
    {
        using var ds1 = new global::app.store.sqlite.@this(null, true, _app.actor.list.User.Context);
        using var ds2 = new global::app.store.sqlite.@this(null, true, _app.actor.list.User.Context);

        await ds1.Set("shared", "key", new Data("key", "alpha_value", context: _app.actor.list.System.Context!));
        await ds2.Set("shared", "key", new Data("key", "beta_value", context: _app.actor.list.System.Context!));

        var result1 = await ds1.Get<global::app.type.item.@this>("shared", "key");
        var result2 = await ds2.Get<global::app.type.item.@this>("shared", "key");

        await Assert.That((await result1.Value())?.ToString()).IsEqualTo("alpha_value");
        await Assert.That((await result2.Value())?.ToString()).IsEqualTo("beta_value");
    }

    [Test]
    public async Task InMemory_DisposeClosesDb()
    {
        // Create, populate, dispose
        var ds1 = new global::app.store.sqlite.@this(null, true, _app.actor.list.User.Context);
        await ds1.Set("data", "key", new Data("key", "value", context: _app.actor.list.System.Context!));
        ds1.Dispose();

        // New datasource with same name should start empty (sentinel closed → DB vanished)
        using var ds2 = new global::app.store.sqlite.@this(null, true, _app.actor.list.User.Context);
        var result = await ds2.Get<global::app.type.item.@this>("data", "key");
        await result.IsSuccess();
        await Assert.That((await result.Value())!.IsTruthy()).IsFalse();
    }

    [Test]
    public async Task App_UsesInMemory_WhenTestingEnabled()
    {
        await using var engine = global::PLang.Tests.Root.App(_tempDir).TestSigning();
        await engine.Test().list.Open();

        // app.store is in-memory under Testing — no .data directory created.
        var ds = engine.store;
        var setResult = await ds.Set("test_table", "k", new Data("k", "v", context: _app.actor.list.System.Context!));
        await setResult.IsSuccess();

        var getResult = await ds.Get<global::app.type.item.@this>("test_table", "k");
        await Assert.That((await getResult.Value())?.ToString()).IsEqualTo("v");

        // Verify no .data directory was created on disk
        var dbDir = System.IO.Path.Combine(_tempDir, ".data");
        await Assert.That(System.IO.Directory.Exists(dbDir)).IsFalse();
    }

    [Test]
    public async Task App_UsesFileBacked_ByDefault()
    {
        await using var engine = global::PLang.Tests.Root.App(_tempDir).TestSigning();
        // Testing not enabled → file-backed .data/data.sqlite.

        var ds = engine.store;
        var setResult = await ds.Set("file_table", "k", new Data("k", "v", context: _app.actor.list.System.Context!));
        await setResult.IsSuccess();

        // Verify .data directory WAS created on disk
        var dbDir = System.IO.Path.Combine(_tempDir, ".data");
        await Assert.That(System.IO.Directory.Exists(dbDir)).IsTrue();
    }
}
