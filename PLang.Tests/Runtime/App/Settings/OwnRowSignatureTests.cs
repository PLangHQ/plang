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
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Store};Pooling=False"))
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
    }

    // what a setting holds, read: a setting whose row was refused answers why, for any option it is asked
    private static async Task<global::app.data.@this> Opened(global::app.data.@this read)
        => await read.Peek().Get(read, "enabled");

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
        var read = await Opened(await next.actor.list.System.Setting.Get(Address));
        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("SettingUnsigned");
        await Assert.That(read.Error.Message).Contains("An app's own identity can't be replaced by a step");
        await Assert.That(read.Error.Message).Contains($"move the app's settings store ({next.filesystem.store.Combine("setting").Combine("data.sqlite")}) aside and run again, and a new identity is made");
    }

    // the row changed below plang inside its signature layer (its signature kept): one string of its value altered
    private void Tampered()
    {
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Store};Pooling=False"))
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
    }

    // an own row changed after it was signed is refused on read: the setting verifies its row before it trusts its signer
    [Test] public async Task AnOwnRowChangedAfterSigning_IsRefusedOnRead()
    {
        await Made();
        Tampered();
        await using var next = global::PLang.Tests.Root.App(root);
        var read = await Opened(await next.actor.list.System.Setting.Get(Address));
        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("SettingSignatureInvalid");
        await Assert.That(read.Error.Message).Contains("An app's own identity can't be replaced by a step");
        await Assert.That(read.Error.Message).Contains($"move the app's settings store ({next.filesystem.store.Combine("setting").Combine("data.sqlite")}) aside and run again, and a new identity is made");
    }

    // a member of a refused setting is a read of it: it answers why, never nothing
    [Test] public async Task AnOwnRowRefused_AMembersRead_AnswersWhy()
    {
        await Made();
        Unsigned();
        await using var next = global::PLang.Tests.Root.App(root);
        var context = next.actor.list.System.Context;

        var member = await new global::app.type.item.variable.parser.@this("%!app.module.identity.setting.identity%", next.type.list)
            .Whole!.Start(context);
        await member.Value();

        await member.IsFailure();
        await Assert.That(member.Error!.Key).IsEqualTo("SettingUnsigned");
    }

    private const string Keys = "app.module.key.setting";

    // an app at folder with its identity and one encryption key, each saved by its owner's door
    private static async Task MadeWithAKey(string folder)
    {
        await using var app = global::PLang.Tests.Root.App(folder);
        await app.Identity();
        var context = app.actor.list.System.Context;
        await (await (await context.Action("key.create(Name=\"work\")")).Start(context)).IsSuccess();
    }

    // the keys' row another app signed, put in this app's store: what a stranger would write. (The identities' row
    // brings the key it is signed with, so another's is that app's identity, not a foreign row.)
    [Test] public async Task AnotherKeysRow_AMembersRead_IsSettingForeign()
    {
        await MadeWithAKey(root);
        var theirs = System.IO.Directory.CreateDirectory(root + "-other").FullName;
        await MadeWithAKey(theirs);
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Store};Pooling=False"))
        {
            connection.Open();
            var copy = connection.CreateCommand();
            copy.CommandText = "ATTACH DATABASE @theirs AS theirs; UPDATE \"setting.system\" SET data = "
                + "(SELECT data FROM theirs.\"setting.system\" WHERE key = @key) WHERE key = @key";
            copy.Parameters.AddWithValue("@theirs", System.IO.Path.Combine(theirs, ".data", "setting", "data.sqlite"));
            copy.Parameters.AddWithValue("@key", Keys);
            if (copy.ExecuteNonQuery() != 1) throw new System.Exception($"no row at {Keys}");
        }
        await using var next = global::PLang.Tests.Root.App(root);

        var member = await new global::app.type.item.variable.parser.@this("%!app.module.key.setting.key%", next.type.list)
            .Whole!.Start(next.actor.list.System.Context);
        await member.Value();

        await member.IsFailure();
        await Assert.That(member.Error!.Key).IsEqualTo("SettingForeign");
    }

    // C#'s door to a setting (Get<T>) throws a refused row's why, as a plang read answers it
    [Test] public async Task AnOwnRowRefused_IsThrownByTheTypedRead_WithItsWhy()
    {
        await Made();
        Unsigned();
        await using var next = global::PLang.Tests.Root.App(root);
        var context = next.actor.list.System.Context;

        for (var ask = 0; ask < 2; ask++)
        {
            var thrown = await Assert.That(async () => await context.Setting.Get<global::app.module.identity.setting.@this>())
                .Throws<global::app.error.AppException>();
            await Assert.That(thrown!.Error.Key).IsEqualTo("SettingUnsigned");
        }
    }

    private const string Llm = "app.module.llm.setting";

    // a row put below plang at another setting's key: the row at `from` copied over (or into) the one at `to`
    private void Moved(string from, string to)
    {
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Store};Pooling=False"))
        {
            connection.Open();
            var copy = connection.CreateCommand();
            copy.CommandText = "INSERT INTO \"setting.system\" (key, data) SELECT @to, data FROM \"setting.system\" WHERE key = @from "
                + "ON CONFLICT(key) DO UPDATE SET data = excluded.data";
            copy.Parameters.AddWithValue("@from", from);
            copy.Parameters.AddWithValue("@to", to);
            if (copy.ExecuteNonQuery() != 1) throw new System.Exception($"no row at {from}");
        }
    }

    // the app's identity and an llm setting, each saved by its owner's door, in a first run
    private async Task MadeWithLlm()
    {
        await using var first = global::PLang.Tests.Root.App(root);
        await first.Identity();
        var settings = first.actor.list.System.Setting;
        await (await settings.Save(settings.Default(Llm)!)).IsSuccess();
    }

    private static async Task IsUnreadable(global::app.data.@this read, string address)
    {
        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("SettingsUnreadable");
        await Assert.That(read.Error.Message).Contains(address);
        await Assert.That(read.Error.list.Single().Key).IsEqualTo("TypeMismatch");
    }

    // a reader never answers another type: the identity's signed row at the llm setting's key is no llm setting
    [Test] public async Task TheIdentityRow_AtTheLlmKey_IsUnreadableThere()
    {
        await MadeWithLlm();
        Moved(Address, Llm);
        await using var next = global::PLang.Tests.Root.App(root);
        var read = await Opened(await next.actor.list.System.Setting.Get(Llm));
        await IsUnreadable(read, Llm);
        await Assert.That(read.Error!.Message).Contains("Set it again: a step `set %!app.module.llm.setting.<option>% = …`");
        await Assert.That(read.Error.Message).DoesNotContain("identity can't be replaced");
    }

    // and the llm setting's row at the identity's key is no identity setting: refused before its signature is asked
    [Test] public async Task TheLlmRow_AtTheIdentityKey_IsUnreadableThere()
    {
        await MadeWithLlm();
        Moved(Llm, Address);
        await using var next = global::PLang.Tests.Root.App(root);
        var read = await Opened(await next.actor.list.System.Setting.Get(Address));
        await IsUnreadable(read, Address);
        await Assert.That(read.Error!.Message).Contains("An app's own identity can't be replaced by a step");
        await Assert.That(read.Error.Message).DoesNotContain("Set it again");
    }
}
