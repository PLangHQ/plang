using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests.Runtime.App.Settings;

/// An actor's own setting (its identities) is read from its row only when the row is signed — as its owner's code saves
/// it. A row written below plang without its signature (the store's file edited) is refused on read, in the Store view
/// too: never an identity nobody made.
public class OwnRowSignatureTests
{
    private readonly string root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-ownrow-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;

    private string Store => System.IO.Path.Combine(root, ".data", "setting", "data.sqlite");
    private const string Address = "app.module.identity.setting";

    // the app's identity, made and saved by its owner's door (signed), in a first run
    private async Task<string> Made()
    {
        await using var first = global::PLang.Tests.Root.App(root);
        return (await first.Identity()).PublicKey;
    }

    // the row's signature layer taken off below plang: its data layer written in its place
    private void Unsigned()
    {
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Store}"))
        {
            connection.Open();
            var read = connection.CreateCommand();
            read.CommandText = "SELECT data FROM \"setting.system\" WHERE key = @key";
            read.Parameters.AddWithValue("@key", Address);
            var wire = System.Text.Json.Nodes.JsonNode.Parse((string)read.ExecuteScalar()!)!.AsObject();
            var layer = wire["@schema"]?.GetValue<string>() == "signature" ? wire["value"]!.ToJsonString() : wire.ToJsonString();
            var write = connection.CreateCommand();
            write.CommandText = "UPDATE \"setting.system\" SET data = @data WHERE key = @key";
            write.Parameters.AddWithValue("@key", Address);
            write.Parameters.AddWithValue("@data", layer);
            write.ExecuteNonQuery();
        }
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    }

    [Test] public async Task ASignedOwnRow_IsReadBack()
    {
        var made = await Made();
        await using var next = global::PLang.Tests.Root.App(root);
        await Assert.That((await next.Identity()).PublicKey).IsEqualTo(made);
    }

    [Test] public async Task AnOwnRowWithoutItsSignature_IsRefusedOnRead()
    {
        await Made();
        Unsigned();
        await using var next = global::PLang.Tests.Root.App(root);
        var read = await next.actor.list.System.Setting.Get(Address);
        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("SettingUnsigned");
    }

    // the row changed below plang inside its signature layer (its signature kept): one string of its value altered
    private void Tampered()
    {
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Store}"))
        {
            connection.Open();
            var read = connection.CreateCommand();
            read.CommandText = "SELECT data FROM \"setting.system\" WHERE key = @key";
            read.Parameters.AddWithValue("@key", Address);
            var wire = System.Text.Json.Nodes.JsonNode.Parse((string)read.ExecuteScalar()!)!.AsObject();
            static bool Alter(System.Text.Json.Nodes.JsonNode? node)
            {
                switch (node)
                {
                    case System.Text.Json.Nodes.JsonObject o:
                        foreach (var (key, child) in o.ToList())
                        {
                            if (key == "@schema" || key == "type") continue;
                            if (child is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var text)) { o[key] = text + "x"; return true; }
                            if (Alter(child)) return true;
                        }
                        return false;
                    case System.Text.Json.Nodes.JsonArray a:
                        foreach (var child in a) if (Alter(child)) return true;
                        return false;
                    default: return false;
                }
            }
            if (!Alter(wire["value"]!["value"])) throw new System.Exception("nothing to alter in the row");
            var write = connection.CreateCommand();
            write.CommandText = "UPDATE \"setting.system\" SET data = @data WHERE key = @key";
            write.Parameters.AddWithValue("@key", Address);
            write.Parameters.AddWithValue("@data", wire.ToJsonString());
            write.ExecuteNonQuery();
        }
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    }

    // an own row changed after it was signed is refused on read: the setting verifies its row before it trusts its signer
    [Test] public async Task AnOwnRowChangedAfterSigning_IsRefusedOnRead()
    {
        await Made();
        Tampered();
        await using var next = global::PLang.Tests.Root.App(root);
        var read = await next.actor.list.System.Setting.Get(Address);
        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("SettingSignatureInvalid");
    }
}
