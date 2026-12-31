using item = global::app.type.item.@this;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// A property a value holds (<c>%kept!token%</c>), kept in the store and read back: it is what it was. A property is
/// written as its bare token only when that token says what it is; a secret's or a datetime's says text, so it keeps its
/// row.
/// </summary>
public class StoredPropertyTests : SensitiveFixture
{
    // the value holding the property, saved in the store and read back, its value opened or not
    private async Task<global::app.data.@this> FromStore(string value, string property, bool opened)
    {
        App.TestIdentity();
        await App.Test().list.Open();
        await Secret("password");
        await Run($"variable.set(Name=%kept%, Value={value})", $"variable.set(Name=%kept!token%, Value={property})");
        await (await App.store.Set("secret", "kept", await Ctx.Variable.Get("kept"))).IsSuccess();
        Ctx.Variable.Remove("kept");
        Ctx.Variable.Remove("password");
        global::app.data.@this read = await App.store.Get<item>("secret", "kept");
        await Assert.That(read.Success).IsTrue().Because(Why(read));
        if (opened) await read.Value();
        await Ctx.Variable.Set(read);
        return await Ctx.Variable.Get("kept");
    }

    public static IEnumerable<(string, bool)> Values()
    {
        foreach (var value in new[] { "\"a\"", "{\"a\": 1}", "[1, 2]" })
        {
            yield return (value, false);
            yield return (value, true);
        }
    }

    [Test]
    [MethodDataSource(nameof(Values))]
    public async Task ASecretProperty_Sent_IsLeftOut(string value, bool opened)
    {
        var kept = await FromStore(value, "%password%", opened);

        var written = await Written(kept, global::app.View.Out);

        // what is about a value stays in the app, the secret with it
        await Assert.That(written).DoesNotContain(Password).And.DoesNotContain("token").And.DoesNotContain("****");
    }

    [Test]
    [MethodDataSource(nameof(Values))]
    public async Task ASecretProperty_SavedToAFile_IsNotInIt(string value, bool opened)
    {
        await FromStore(value, "%password%", opened);

        var saved = await Run("file.save(Path=\"out.plang\", Value=%kept%)");

        // a step may refuse a value with a secret inside; it never writes the secret
        var file = System.IO.Path.Combine(Dir, "out.plang");
        if (saved.Success) await Assert.That(System.IO.File.Exists(file)).IsTrue();
        if (System.IO.File.Exists(file)) await Assert.That(await System.IO.File.ReadAllTextAsync(file)).DoesNotContain(Password);
        await Keeps(saved);
    }

    // a property's value has properties of its own
    [Test]
    public async Task ASecretInAPropertysOwnProperty_Sent_IsNeverInClear()
    {
        App.TestIdentity();
        await App.Test().list.Open();
        await Secret("password");
        await Run("variable.set(Name=%inner%, Value=\"b\")", "variable.set(Name=%inner!token%, Value=%password%)",
            "variable.set(Name=%kept%, Value=\"a\")", "variable.set(Name=%kept!inner%, Value=%inner%)");
        await (await App.store.Set("secret", "kept", await Ctx.Variable.Get("kept"))).IsSuccess();
        global::app.data.@this read = await App.store.Get<item>("secret", "kept");

        await Assert.That(await Written(read, global::app.View.Out)).DoesNotContain(Password);
    }

    [Test]
    public async Task ADatetimeProperty_ComesBackAsADatetime()
    {
        var set = await Run("variable.set(Name=%at%, Value=\"2026-12-24T10:00:00Z\", Type=\"datetime\")");
        await Assert.That(set.Success).IsTrue().Because(Why(set));

        var kept = await FromStore("\"a\"", "%at%", opened: false);

        await Assert.That(await kept.Opened("token")).IsTypeOf<global::app.type.item.datetime.@this>();
    }

    [Test]
    public async Task ASecretProperty_ComesBackAsTheSecret()
    {
        await FromStore("\"a\"", "%password%", opened: false);

        await IsSecret("kept!token");
    }

    // what a program reads off an answer (a status, a name) is the bare token it was
    [Test]
    [Arguments("200", "200")]
    [Arguments("\"ok\"", "\"ok\"")]
    [Arguments("true", "true")]
    public async Task ATextANumberABool_StaysItsBareToken(string property, string token)
    {
        var data = Ctx.Ok("v");
        data.Properties["token"] = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(property) switch
        {
            { ValueKind: System.Text.Json.JsonValueKind.Number } number => number.GetInt32(),
            { ValueKind: System.Text.Json.JsonValueKind.String } text => text.GetString(),
            _ => true,
        };

        await Assert.That(await Written(data, global::app.View.Store)).Contains($"\"token\":{token}");
    }

    // a slice whose view needs something loaded first (a snapshot's step, whose goal is in its .pr): a goal that can't be
    // loaded is the write's error, met before the slice is read
    [Test]
    public async Task ASlice_WhoseGoalCantBeLoaded_FailsTheWrite_NamingTheGoal()
    {
        App.TestIdentity();
        var step = new global::app.data.@this("v", new global::app.type.item.wire.@this(
            """{"goal":{"name":"Gone","path":"/Gone.goal","pr":"/.build/gone.pr"},"index":0}""",
            App.type.list[typeof(global::app.goal.step.@this)], App.type.list.Plang, global::app.View.Snapshot), context: Ctx);

        using var stream = new System.IO.MemoryStream();
        var written = await App.type.list.Mime("application/json").Encode(stream, step, Ctx, global::app.View.Out);

        await Assert.That(written.Success).IsFalse();
        await Assert.That(written.Error!.Key).IsEqualTo("GoalNotBuilt").Because(Why(written));
        await Assert.That(written.Error.Message).Contains("/Gone.goal");
    }

    // a slice written for the store, met by a write for others, that doesn't read as its type: the write says why
    [Test]
    public async Task ABrokenSlice_WrittenForOthers_FailsTheWrite_SayingWhy()
    {
        App.TestIdentity();
        var broken = new global::app.data.@this("v", new global::app.type.item.wire.@this("\"not a date\"",
            App.type.list[typeof(global::app.type.item.datetime.@this)], App.type.list.Plang, global::app.View.Store), context: Ctx);

        using var stream = new System.IO.MemoryStream();
        var written = await App.type.list.Mime("application/json").Encode(stream, broken, Ctx, global::app.View.Out);

        await Assert.That(written.Success).IsFalse();
        await Assert.That(written.Error!.Key).IsEqualTo("MaterializeFailed").Because(Why(written));
    }
}
