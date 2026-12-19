using System.Text.Json;

namespace PLang.Tests.App.Serialization;

// A property is written and read back as itself: a leaf as its bare token, any other value as its own layer
// (`@schema` first, its type named), read back through its type. An object with no schema is a dict, as written.
public class PropertyLayerTests
{
    private global::app.@this _app = null!;
    private global::app.actor.context.@this Context => _app.actor.list.User.Context;

    [Before(Test)] public void Setup() => _app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-proplayer-" + Guid.NewGuid().ToString("N")[..8])).Testing();
    [After(Test)] public async Task Cleanup() => await _app.DisposeAsync();

    private async Task<string> Written(global::app.data.@this data)
        => (await Context.Format("application/plang").Serialize(data, Context).Value())!.Clr<string>()!;

    private async Task<global::app.data.@this> RoundTrip(object value)
    {
        var data = Context.Ok("v");
        data.Properties["k"] = value;
        return Context.Format("application/plang").Deserialize(await Written(data), Context);
    }

    [Test] public async Task ADictProperty_ReadsBackAsADict()
    {
        var back = await RoundTrip(global::PLang.Tests.Shared.Make.Dict(new Dictionary<string, object?> { ["a"] = "x" }, Context));
        var dict = await back.Properties.Value("k");
        await Assert.That(dict).IsTypeOf<global::app.type.item.dict.@this>();
        await Assert.That((await ((global::app.type.item.dict.@this)dict!).Get("a", Context)!.Value())?.ToString()).IsEqualTo("x");
    }

    [Test] public async Task AListProperty_ReadsBackAsAList()
    {
        var back = await RoundTrip(global::PLang.Tests.Shared.Make.List(new List<string> { "x", "y" }, Context));
        var list = await back.Properties.Value("k");
        await Assert.That(list).IsTypeOf<global::app.type.item.list.@this>();
        await Assert.That(((global::app.type.item.list.@this)list!).Items(Context).Count()).IsEqualTo(2);
    }

    [Test] public async Task ATypedProperty_ReadsBackAsItself()
    {
        var back = await RoundTrip(Context.File("/a/b.txt"));
        var path = await back.Properties.Value("k");
        await Assert.That(path).IsAssignableTo<global::app.type.item.path.@this>();
        await Assert.That(path!.ToString()).IsEqualTo("/a/b.txt");
    }

    [Test] public async Task ANonLeafProperty_IsWrittenAsItsOwnLayer_ALeafBare()
    {
        var data = Context.Ok("v");
        data.Properties["leaf"] = "x";
        data.Properties["dict"] = global::PLang.Tests.Shared.Make.Dict(new Dictionary<string, object?> { ["a"] = "x" }, Context);
        using var doc = JsonDocument.Parse(await Written(data));
        var root = doc.RootElement;
        var row = root.GetProperty("@schema").GetString() == "signature" ? root.GetProperty("value") : root;
        var properties = row.GetProperty("properties");
        await Assert.That(properties.GetProperty("leaf").GetString()).IsEqualTo("x");
        await Assert.That(properties.GetProperty("dict").GetProperty("@schema").GetString()).IsEqualTo("data");
        await Assert.That(properties.GetProperty("dict").GetProperty("type").GetProperty("name").GetString()).IsEqualTo("dict");
    }

    // a signed layer held as a property: what it signed, under its own signature
    private async Task<string> SignedLayer(string text)
    {
        var context = _app.actor.list.System.Context;
        var signed = await new global::app.goal.step.action.composed.@this(
            new global::app.module.signing.sign(context) { Data = context.Ok(text) }, context).Start(context);
        await signed.IsSuccess();
        return (await context.Format("application/plang").Serialize(signed, context).Value())!.Clr<string>()!;
    }

    private global::app.data.@this Holding(string layer)
        => Context.Format("application/plang").Stored(
            "{\"@schema\":\"data\",\"name\":\"v\",\"type\":{\"name\":\"text\"},\"value\":\"v\",\"properties\":{\"k\":" + layer + "}}", Context);

    private static global::app.data.@this Held(global::app.data.@this data) => (global::app.data.@this)data.Properties.Single().Value!;

    private async Task<global::app.data.@this> Verified(global::app.data.@this data)
    {
        var context = _app.actor.list.System.Context;
        return await new global::app.goal.step.action.composed.@this(new global::app.module.signing.verify(context) { Data = data }, context).Start(context);
    }

    // a signed layer read as a property keeps its signature: the read decides no trust, and writes it back signed
    [Test, Skip("waits on fix 3: the signature names its view")]
    public async Task ASignedProperty_ReadsBackWithItsSignature_AndWritesBackSigned()
    {
        var back = Holding(await SignedLayer("hello"));
        var held = Held(back);
        await Assert.That(held.Signature).IsNotNull();
        await Assert.That((await held.Value())?.ToString()).IsEqualTo("hello");
        await (await Verified(held)).IsSuccess();

        var again = Holding(await SignedLayer("hello"));
        var written = await Written(again);
        await Assert.That(written).Contains("\"@schema\":\"signature\"");
    }

    // a tampered signed property reads (nothing counts it on read) and is refused when it is asked to verify
    [Test] public async Task ATamperedSignedProperty_Reads_AndIsRefusedWhenAsked()
    {
        var layer = await SignedLayer("hello");
        await Assert.That(layer).Contains("\"hello\"");
        var held = Held(Holding(layer.Replace("\"hello\"", "\"howdy\"")));
        await Assert.That(held.Signature).IsNotNull();
        await Assert.That((await held.Value())?.ToString()).IsEqualTo("howdy");
        await Assert.That((await Verified(held)).Error?.Key).IsEqualTo("DataHashMismatch");
    }

    // an object with no schema is a dict, as written: no type is guessed from what it holds
    [Test] public async Task AnObjectPropertyWithNoSchema_ReadsAsADict()
    {
        var wire = "{\"@schema\":\"data\",\"name\":\"v\",\"type\":{\"name\":\"text\"},\"value\":\"v\","
                   + "\"properties\":{\"k\":{\"type\":{\"name\":\"path\"},\"value\":\"/a\"}}}";
        var back = Context.Format("application/plang").Stored(wire, Context);
        await Assert.That(await back.Properties.Value("k")).IsTypeOf<global::app.type.item.dict.@this>();
    }
}
