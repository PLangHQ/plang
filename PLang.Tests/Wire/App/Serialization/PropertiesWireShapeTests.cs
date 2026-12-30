using System.Reflection;
using System.Text.Json;

namespace PLang.Tests.App.Serialization;

// data-serialize-cleanup — Stage 4
// Properties are what is about a value: written in what plang keeps (the store's view), as a nested `properties` object
// next to name/type/value, and never in what is sent (decision 60).

public class PropertiesWireShapeTests
{
    private static global::app.@this NewApp() => global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-prop-" + Guid.NewGuid().ToString("N")[..8])).Testing();

    private static (global::app.type.kind.@this plang, global::app.data.@this data, Action dispose)
        SeedData(string name = "thing", object? value = null)
    {
        var app = NewApp();
        var plang = app.actor.list.User.Context.Format("application/plang");
        var d = new global::app.data.@this(name, value ?? "v", context: app.actor.list.User.Context);
        return (plang, d, () => app.DisposeAsync().GetAwaiter().GetResult());
    }

    // A Data serialized within an actor scope is wrapped in a `signature` layer;
    // the data record (with name/type/value/properties) rides under `value`. Tests
    // that inspect the data envelope unwrap to it here.
    private static JsonElement Inner(string wire)
    {
        using var doc = JsonDocument.Parse(wire);
        var root = doc.RootElement;
        return root.TryGetProperty("@schema", out var s) && s.GetString() == "signature"
            ? root.GetProperty("value").Clone()
            : root.Clone();
    }

    [Test] public async Task Properties_Surface_IsStringKeyedBag_NotDictionary_NotIListData()
    {
        var t = typeof(global::app.data.Properties);
        // A string-keyed metadata bag (enumerable as KeyValuePair<string, object?>) — but NOT a
        // mutable IDictionary (no sync getter; values read async via Value/Get) and NOT a list of Data.
        await Assert.That(typeof(IEnumerable<KeyValuePair<string, object?>>).IsAssignableFrom(t)).IsTrue();
        await Assert.That(typeof(IDictionary<string, object?>).IsAssignableFrom(t)).IsFalse();
        await Assert.That(typeof(System.Collections.Generic.IList<global::app.data.@this>).IsAssignableFrom(t)).IsFalse();
    }

    private static async Task<global::app.data.@this> RoundTrip(object propValue)
    {
        var (plang, d, dispose) = SeedData();
        try
        {
            d.Properties["k"] = propValue;
            return await ReadBack(await Kept(d), d.Context);
        }
        finally { dispose(); }
    }

    // what plang keeps of `data`, and it read back
    private static async Task<string> Kept(global::app.data.@this data)
    {
        using var bytes = new System.IO.MemoryStream();
        await (await data.Context.App.type.list.Plang.Encode(bytes, data, data.Context, global::app.View.Store)).IsSuccess();
        return System.Text.Encoding.UTF8.GetString(bytes.ToArray());
    }

    private static Task<global::app.data.@this> ReadBack(string kept, global::app.actor.context.@this context)
        => context.App.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(kept), context, global::app.View.Store);

    [Test] public async Task Properties_RoundTrip_StringPrimitive()
    {
        var back = await RoundTrip("hello");
        await Assert.That(((await back.Opened("k")))?.ToString()).IsEqualTo("hello");
    }

    [Test] public async Task Properties_RoundTrip_IntPrimitive()
    {
        var back = await RoundTrip(42);
        await Assert.That(Convert.ToInt64((await back.Opened("k")))).IsEqualTo(42L);
    }

    [Test] public async Task Properties_RoundTrip_LongPrimitive()
    {
        var back = await RoundTrip(123456789012L);
        await Assert.That((await back.Opened("k"))).IsEqualTo(123456789012L);
    }

    [Test] public async Task Properties_RoundTrip_DoublePrimitive()
    {
        var back = await RoundTrip(3.14);
        // JSON 3.14 deserialises to decimal in our reader path; coerce for equality.
        await Assert.That(Convert.ToDouble((await back.Opened("k")))).IsEqualTo(3.14);
    }

    [Test] public async Task Properties_RoundTrip_BoolPrimitive()
    {
        var back = await RoundTrip(true);
        await Assert.That((await back.Opened("k"))).IsEqualTo(true);
    }

    [Test] public async Task Properties_RoundTrip_DateTimePrimitive()
    {
        var dt = new DateTime(2026, 5, 27, 12, 0, 0, DateTimeKind.Utc);
        var back = await RoundTrip(dt);
        // its token is a string, which says text: the type is written beside it, and a datetime comes back
        var read = await back.Opened("k") as global::app.type.item.datetime.@this;
        await Assert.That(read).IsNotNull();
        await Assert.That(read!.Value.UtcDateTime).IsEqualTo(dt);
    }

    // A datetime on a value, signed for the wire, verifies when it is read back: the digest hashes the characters the
    // wire writes, the same whether the value is the datetime signed or the one read back. On the real signer.
    [Test] public async Task Properties_RoundTrip_DateTimePrimitive_VerifiesOnTheRealSigner()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-prop-" + Guid.NewGuid().ToString("N")[..8]));
        app.Test().list.Open(app.actor.list.User);
        app.Code.Register<global::app.module.identity.code.IIdentity>(new global::PLang.Tests.Shared.TestIdentity { IsBuiltIn = true });
        app.Code.SetDefault<global::app.module.identity.code.IIdentity>("test-identity");
        var context = app.actor.list.User.Context;
        var plang = context.Format("application/plang");
        var d = new global::app.data.@this("thing", new Dictionary<string, object?> { ["k"] = new DateTime(2026, 5, 27, 12, 0, 0, DateTimeKind.Utc) }, context: context);

        var wire = (await plang.Serialize(d, context).Value())!.Clr<string>()!;
        var back = plang.Deserialize(wire, context);

        var value = await back.Value();
        await Assert.That(back.Error?.Key).IsNull();
        await Assert.That((await ((global::app.type.item.dict.@this)value!).Get("k", context)!.Value())?.ToString()).Contains("2026-05-27T12:00:00");
    }

    [Test] public async Task Properties_RoundTrip_ByteArrayPrimitive()
    {
        var bytes = new byte[] { 1, 2, 3, 4 };
        var back = await RoundTrip(bytes);
        // its token is a base64 string, which says text: the type is written beside it, and the bytes come back
        var read = await back.Opened("k") as global::app.type.item.binary.@this;
        await Assert.That(read).IsNotNull();
        await Assert.That(read!.Value).IsEquivalentTo(bytes);
    }

    [Test] public async Task Properties_RoundTrip_NestedDictOfPrimitives()
    {
        var dict = new Dictionary<string, object?> { ["cost"] = 100L, ["model"] = "claude" };
        var back = await RoundTrip(dict);
        // the dict comes back as the dict it was written as, its entries keeping their types
        var roundDict = (await back.Opened("k")) as global::app.type.item.dict.@this;
        await Assert.That(roundDict).IsNotNull();
        var cost = await roundDict!.Get("cost", back.Context!)!.Value();
        await Assert.That(cost is global::app.type.item.number.@this).IsTrue();
        await Assert.That(cost!.ToString()).IsEqualTo("100");
        await Assert.That((await roundDict.Get("model", back.Context!)!.Value())?.ToString()).IsEqualTo("claude");
    }

    [Test] public async Task Properties_RoundTrip_ListOfPrimitives()
    {
        var list = new List<object?> { 1L, 2L, "three" };
        var back = await RoundTrip(list);
        // the list comes back as the list it was written as, its elements keeping their types
        var roundList = (await back.Opened("k")) as global::app.type.item.list.@this;
        await Assert.That(roundList).IsNotNull();
        await Assert.That(roundList!.Count.ToString()).IsEqualTo("3");
        await Assert.That((await roundList.At(2L, back.Context!).Value())?.ToString()).IsEqualTo("three");
        await Assert.That(await roundList.At(0L, back.Context!).Value() is global::app.type.item.number.@this).IsTrue();
    }

    [Test] public async Task Wire_PropertiesEmittedAsNestedObject_SiblingOfReservedFields()
    {
        var (plang, d, dispose) = SeedData();
        try
        {
            d.Properties["cost"] = 100L;
            var rec = Inner(await Kept(d));
            await Assert.That(rec.TryGetProperty("properties", out var props)).IsTrue();
            await Assert.That(props.ValueKind).IsEqualTo(JsonValueKind.Object);
            await Assert.That(props.GetProperty("cost").GetInt64()).IsEqualTo(100L);
        }
        finally { dispose(); }
    }

    [Test] public async Task Wire_Properties_AreNotSent()
    {
        var (plang, d, dispose) = SeedData();
        try
        {
            d.Properties["cost"] = "about-it";
            var wire = (await plang.Serialize(d, d.Context).Value())!.Clr<string>()!;
            await Assert.That(Inner(wire).TryGetProperty("properties", out _)).IsFalse();
            await Assert.That(wire).DoesNotContain("about-it");
        }
        finally { dispose(); }
    }

    [Test] public async Task Wire_PropertyKey_DoesNotLeakToRootLevel()
    {
        var (plang, d, dispose) = SeedData();
        try
        {
            d.Properties["cost"] = 100L;
            using var doc = JsonDocument.Parse(await Kept(d));
            await Assert.That(doc.RootElement.TryGetProperty("cost", out _)).IsFalse();
        }
        finally { dispose(); }
    }

    [Test] public async Task Wire_EmptyProperties_OmitsPropertiesFieldEntirely()
    {
        var (plang, d, dispose) = SeedData();
        try
        {
            var wire = (await plang.Serialize(d, d.Context).Value())!.Clr<string>()!;
            using var doc = JsonDocument.Parse(wire);
            await Assert.That(doc.RootElement.TryGetProperty("properties", out _)).IsFalse();
        }
        finally { dispose(); }
    }

    [Test] public async Task Properties_KeyNamedValue_RoundTripsIntact()
    {
        var (plang, d, dispose) = SeedData();
        try
        {
            d.Properties["value"] = "stays-in-properties-scope";
            var back = await ReadBack(await Kept(d), d.Context);
            await Assert.That(((await back.Opened("value")))?.ToString()).IsEqualTo("stays-in-properties-scope");
        }
        finally { dispose(); }
    }

    [Test] public async Task Properties_KeyNamedSignature_RoundTripsIntact()
    {
        var (plang, d, dispose) = SeedData();
        try
        {
            d.Properties["signature"] = "not-the-outer-sig";
            var back = await ReadBack(await Kept(d), d.Context);
            await Assert.That(((await back.Opened("signature")))?.ToString()).IsEqualTo("not-the-outer-sig");
        }
        finally { dispose(); }
    }

    [Test] public async Task Properties_KeyNamedName_RoundTripsIntact()
    {
        var (plang, d, dispose) = SeedData();
        try
        {
            d.Properties["name"] = "metadata-name";
            var back = await ReadBack(await Kept(d), d.Context);
            await Assert.That(((await back.Opened("name")))?.ToString()).IsEqualTo("metadata-name");
        }
        finally { dispose(); }
    }

    [Test] public async Task Properties_IntValue_ReadBackAsLong_JsonPromotion()
    {
        var back = await RoundTrip(42);
        // JSON has no distinct int type — TryGetInt64 wins, so we get long on read.
        await Assert.That((await back.Opened("k"))).IsTypeOf<long>();
    }

    // What is on the value is inside the signature: real signing refuses a tampered one at its first open.
    [Test] public async Task OuterSignature_AfterPropertiesValueTamper_FailsVerify()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "plang-propwire-" + System.Guid.NewGuid().ToString("N")[..8])).TestIdentity();
        var ctx = app.actor.list.User.Context;
        var plang = ctx.Format("application/plang");
        var d = new global::app.data.@this("thing", new Dictionary<string, object?> { ["total"] = 424242L }, context: ctx);
        var wire = (await plang.Serialize(d, ctx).Value())!.Clr<string>()!;
        var tampered = wire.Replace("424242", "999999");
        await Assert.That(tampered).IsNotEqualTo(wire);
        // the same Data signed again (its own nonce) reads back untampered
        var again = plang.Deserialize((await plang.Serialize(d, ctx).Value())!.Clr<string>()!, ctx);
        await again.Value();
        await again.IsSuccess();

        var back = plang.Deserialize(tampered, ctx);
        await back.Value();

        await back.IsFailure();
        await Assert.That(back.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    [Test] public async Task Wire_PropertiesValues_HaveNoNestedSignatures()
    {
        var (plang, d, dispose) = SeedData();
        try
        {
            d.Properties["cost"] = 100L;
            d.Properties["model"] = "claude";
            var rec = Inner(await Kept(d));
            var props = rec.GetProperty("properties");
            // Each Property value is a primitive — no signature objects under properties.
            foreach (var p in props.EnumerateObject())
            {
                if (p.Value.ValueKind == JsonValueKind.Object)
                    await Assert.That(p.Value.TryGetProperty("signature", out _)).IsFalse();
            }
        }
        finally { dispose(); }
    }

    [Test] public async Task WireRead_UnknownTopLevelField_SilentlyIgnored_NotCapturedAsProperty()
    {
        var (plang, d, dispose) = SeedData();
        try
        {
            d.Properties["k"] = "v";
            var wire = await Kept(d);
            // Inject a top-level field at the start of the object.
            var injected = wire.Replace("{\"name\":", "{\"traceId\":\"abc\",\"name\":");
            await Assert.That(injected).IsNotEqualTo(wire);
            var back = await ReadBack(injected, d.Context);
            // Properties dictionary doesn't capture the unknown field.
            await Assert.That(back.Properties.ContainsKey("traceId")).IsFalse();
        }
        finally { dispose(); }
    }

    [Test] public async Task Properties_OldIListByIntIndexer_NoLongerExists()
    {
        var t = typeof(global::app.data.Properties);
        // The old IList surface had this[int]; new IDictionary surface only has this[string].
        var intIndexer = t.GetProperty("Item", new[] { typeof(int) });
        await Assert.That(intIndexer).IsNull();
    }
}
