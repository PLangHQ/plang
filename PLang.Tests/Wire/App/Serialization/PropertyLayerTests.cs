using System.Text.Json;

namespace PLang.Tests.App.Serialization;

// A property is written and read back as itself in what plang keeps: a leaf as its bare token, any other value as its
// own layer (`@schema` first, its type named), read back through its type. An object with no schema is a dict, as written.
public class PropertyLayerTests
{
    private global::app.@this _app = null!;
    private global::app.actor.context.@this Context => _app.actor.list.User.Context;

    [Before(Test)] public void Setup() => _app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-proplayer-" + Guid.NewGuid().ToString("N")[..8])).Testing();
    [After(Test)] public async Task Cleanup() => await _app.DisposeAsync();

    // the store's view: the one that writes what is about a value
    private async Task<string> Written(global::app.data.@this data)
    {
        using var bytes = new System.IO.MemoryStream();
        await (await _app.type.list.Plang.Encode(bytes, data, Context, global::app.View.Store)).IsSuccess();
        return System.Text.Encoding.UTF8.GetString(bytes.ToArray());
    }

    private async Task<global::app.data.@this> RoundTrip(object value)
    {
        var data = Context.Ok("v");
        data.Properties["k"] = value;
        return await _app.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(await Written(data)), Context, global::app.View.Store);
    }

    [Test] public async Task ADictProperty_ReadsBackAsADict()
    {
        var back = await RoundTrip(global::PLang.Tests.Shared.Make.Dict(new Dictionary<string, object?> { ["a"] = "x" }, Context));
        var dict = await back.Opened("k");
        await Assert.That(dict).IsTypeOf<global::app.type.item.dict.@this>();
        await Assert.That((await ((global::app.type.item.dict.@this)dict!).Get("a", Context)!.Value())?.ToString()).IsEqualTo("x");
    }

    [Test] public async Task AListProperty_ReadsBackAsAList()
    {
        var back = await RoundTrip(global::PLang.Tests.Shared.Make.List(new List<string> { "x", "y" }, Context));
        var list = await back.Opened("k");
        await Assert.That(list).IsTypeOf<global::app.type.item.list.@this>();
        await Assert.That(((global::app.type.item.list.@this)list!).Items(Context).Count()).IsEqualTo(2);
    }

    [Test] public async Task ATypedProperty_ReadsBackAsItself()
    {
        var back = await RoundTrip(Context.File("/a/b.txt"));
        var path = await back.Opened("k");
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

    // no write puts a signed layer in a bag (a property holds a value, never a Data): one spliced in refuses the whole
    // Data, sound or tampered — never read as if it were plain, never dropped
    [Test] public async Task ASignedLayerSplicedInAsAProperty_RefusesTheWholeData()
    {
        var layer = await SignedLayer("hello");
        await Assert.That(layer).Contains("\"hello\"");
        foreach (var spliced in new[] { layer, layer.Replace("\"hello\"", "\"howdy\"") })
        {
            var back = Holding(spliced);
            await back.IsFailure();
            await Assert.That(back.Error!.Key).IsEqualTo("PropertyInvalid");
        }
    }

    // the schema is named as the schema table names it, in any case: a signed layer written "Signature" or "SIGNATURE"
    // is the same layer, refused the same — never read as a value with its signature dropped
    [Test]
    [Arguments("signature")]
    [Arguments("Signature")]
    [Arguments("SIGNATURE")]
    public async Task ASignedLayer_InAnyCase_RefusesTheWholeData(string schema)
    {
        var layer = await SignedLayer("hello");
        await Assert.That(layer).Contains("\"@schema\":\"signature\"");
        var back = Holding(layer.Replace("\"@schema\":\"signature\"", "\"@schema\":\"" + schema + "\""));
        await back.IsFailure();
        await Assert.That(back.Error!.Key).IsEqualTo("PropertyInvalid");
    }

    // an object with no schema is a dict, as written: no type is guessed from what it holds
    [Test] public async Task AnObjectPropertyWithNoSchema_ReadsAsADict()
    {
        var wire = "{\"@schema\":\"data\",\"name\":\"v\",\"type\":{\"name\":\"text\"},\"value\":\"v\","
                   + "\"properties\":{\"k\":{\"type\":{\"name\":\"path\"},\"value\":\"/a\"}}}";
        var back = Context.Format("application/plang").Stored(wire, Context);
        await Assert.That(await back.Opened("k")).IsTypeOf<global::app.type.item.dict.@this>();
    }
}
