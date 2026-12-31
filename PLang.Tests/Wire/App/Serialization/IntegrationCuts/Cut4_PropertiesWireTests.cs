using System.Text.Json;

namespace PLang.Tests.App.Serialization.IntegrationCuts;

// data-serialize-cleanup — Integration Cut 4: Properties wire shape + navigation.
// What is about a value (its Properties) is written in what plang keeps, never in what is sent (decision 60).

public class Cut4_PropertiesWireTests
{
    private static global::app.@this NewApp() => global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-cut4-" + Guid.NewGuid().ToString("N")[..8])).Testing();

    private static global::app.data.@this Response(global::app.actor.context.@this context)
    {
        var d = new global::app.data.@this("response", "Hello!", context: context);
        d.Properties["cost"] = 100;
        d.Properties["model"] = "claude-opus-4-7";
        return d;
    }

    // what plang keeps: its store's view
    private static async Task<(string wire, global::app.data.@this back, global::app.@this app)> WriteAndRead()
    {
        var app = NewApp();
        var context = app.actor.list.User.Context;
        var plang = context.App.type.list.Plang;
        using var bytes = new System.IO.MemoryStream();
        await (await plang.Encode(bytes, Response(context), context, global::app.View.Store)).IsSuccess();
        var back = await plang.Decode(bytes.ToArray(), context, global::app.View.Store);
        return (System.Text.Encoding.UTF8.GetString(bytes.ToArray()), back, app);
    }

    // A Data serialized within an actor scope is wrapped in a `signature` layer;
    // the data record (name/type/value/properties) rides under `value`.
    private static JsonElement Inner(string wire)
    {
        using var doc = JsonDocument.Parse(wire);
        var root = doc.RootElement;
        return root.TryGetProperty("@schema", out var s) && s.GetString() == "signature"
            ? root.GetProperty("value").Clone()
            : root.Clone();
    }

    [Test] public async Task Cut4_WireJson_SaysNothingAboutTheValue()
    {
        await using var app = NewApp();
        var context = app.actor.list.User.Context;
        var wire = (await context.Format("application/plang").Serialize(Response(context), context).Value())!.Clr<string>()!;

        // The outbound wire is the signature LAYER; the data record rides under value.
        using var doc = JsonDocument.Parse(wire);
        await Assert.That(doc.RootElement.GetProperty("@schema").GetString()).IsEqualTo("signature");

        var rec = Inner(wire);
        var fields = new HashSet<string>();
        foreach (var p in rec.EnumerateObject()) fields.Add(p.Name);
        // binding label off the outbound wire
        await Assert.That(fields.Contains("name")).IsFalse();
        await Assert.That(fields.Contains("type")).IsTrue();
        await Assert.That(fields.Contains("value")).IsTrue();
        await Assert.That(fields.Contains("properties")).IsFalse();
        // The data record no longer carries a `signature` field — signing is the outer layer.
        await Assert.That(fields.Contains("signature")).IsFalse();
        await Assert.That(wire).DoesNotContain("claude-opus-4-7");
    }

    [Test] public async Task Cut4_PropertiesObject_IsNested_NotFlattenedToRoot()
    {
        var (wire, _, app) = await WriteAndRead();
        await using (app)
        {
            var rec = Inner(wire);
            var props = rec.GetProperty("properties");
            await Assert.That(props.ValueKind).IsEqualTo(JsonValueKind.Object);
            await Assert.That(props.GetProperty("cost").GetInt64()).IsEqualTo(100L);
            await Assert.That(props.GetProperty("model").GetString()).IsEqualTo("claude-opus-4-7");
            // Not at the data record's root.
            await Assert.That(rec.TryGetProperty("cost", out _)).IsFalse();
        }
    }

    [Test] public async Task Cut4_ReadBack_PropertiesValuesPreserved_IntPromotedToLong()
    {
        var (_, back, app) = await WriteAndRead();
        await using (app)
        {
            await Assert.That((await back.Opened("cost"))).IsEqualTo(100L);
            await Assert.That(((await back.Opened("model")))?.ToString()).IsEqualTo("claude-opus-4-7");
        }
    }

    private static global::app.data.@this Priced(global::app.actor.context.@this context)
        => new("response", new Dictionary<string, object?> { ["cost"] = 100L }, context: context);

    // What is on the value is inside the signature: real signing refuses a tampered one at its first open.
    [Test] public async Task Cut4_TamperingPropertyValue_FailsOuterSignatureVerify()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "plang-cut4-" + System.Guid.NewGuid().ToString("N")[..8])).TestIdentity();
        var ctx = app.actor.list.User.Context;
        var plang = ctx.Format("application/plang");
        var wire = (await plang.Serialize(Priced(ctx), ctx).Value())!.Clr<string>()!;
        var tampered = wire.Replace("100", "999");
        await Assert.That(tampered).IsNotEqualTo(wire);

        var back = plang.Deserialize(tampered, ctx);
        await back.Value();

        await back.IsFailure();
        await Assert.That(back.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    // A tampered copy read first is refused on its hash and uses up nothing: the genuine wire,
    // carrying the same nonce, still verifies after it.
    [Test] public async Task TamperedCopyReadFirst_GenuineWireStillVerifies()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "plang-cut4-" + System.Guid.NewGuid().ToString("N")[..8])).TestIdentity();
        var ctx = app.actor.list.User.Context;
        var plang = ctx.Format("application/plang");
        var wire = (await plang.Serialize(Priced(ctx), ctx).Value())!.Clr<string>()!;

        // the value's own number, not one that happens to be in the signature
        var tampered = plang.Deserialize(wire.Replace("\"cost\":100", "\"cost\":999").Replace("\"value\":100", "\"value\":999"), ctx);
        await tampered.Value();
        await Assert.That(tampered.Error?.Key).IsEqualTo("DataHashMismatch");

        var genuine = plang.Deserialize(wire, ctx);
        await genuine.Value();
        await genuine.IsSuccess();
    }
}
