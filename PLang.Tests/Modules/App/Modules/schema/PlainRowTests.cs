namespace PLang.Tests.App.Modules.schema;

/// <summary>
/// json that isn't plang's own holds no rows: a field that has a row's names is a dict with those names, whatever type
/// it names, also after plang has written it in its own form and read it back.
/// </summary>
public class PlainRowTests : SchemaFixture
{
    public static IEnumerable<string> Sent() =>
    [
        "{\"type\": {\"name\": \"number\"}, \"value\": \"42\"}",
        "{\"type\": {\"name\": \"goal\"}, \"value\": {\"name\": \"Gone\", \"path\": \"/Gone.goal\"}}",
        "{\"type\": {\"name\": \"variable\"}, \"value\": \"secret\"}",
        "{\"type\": {\"name\": \"file\"}, \"value\": {\"path\": \"private-notes.txt\"}}",
        "{\"type\": {\"name\": \"path\"}, \"value\": \"/etc/passwd\"}",
        "{\"type\": {\"name\": \"error\"}, \"value\": {\"key\": \"K\", \"message\": \"m\"}}",
        "{\"type\": {\"name\": \"dict\", \"schema\": \"/createUser.schema.json\"}, \"value\": {\"admin\": true}}",
    ];

    private async Task Request(string body, string mime = "application/json")
    {
        await AsOneTest();
        await Ctx.Variable.Set("form", await App.type.list.Mime(mime).Decode(System.Text.Encoding.UTF8.GetBytes(body), Ctx, "request"));
    }

    private async Task IsADict(string path)
    {
        var read = await Read(path);
        var value = await read.Value();
        await Assert.That(read.Success).IsTrue().Because(read.Error?.Message ?? "");
        await Assert.That(value!.Type.Name).IsEqualTo("dict").Because(path);
        await Assert.That(((global::app.type.item.dict.@this)value).KeyNames).IsEquivalentTo(new[] { "type", "value" });
    }

    [Test]
    [MethodDataSource(nameof(Sent))]
    public async Task AField_ARow_AndThreeDeep_AreDicts(string sent)
    {
        await Request($"{{\"a\": {sent}, \"rows\": [{sent}], \"b\": {{\"c\": {{\"d\": {sent}}}}}}}");
        await IsADict("form.a");
        await IsADict("form.rows[0]");
        await IsADict("form.b.c.d");
    }

    [Test]
    [MethodDataSource(nameof(Sent))]
    public async Task ALineOfJsonl_IsADict(string sent)
    {
        await Request($"{{\"a\": {sent}}}\n{sent}\n", "application/jsonl");
        await IsADict("form[0].a");
        await IsADict("form[1]");
    }

    // What way it was held when plang wrote it: unread, or after a field of it was read; as it came, or declared a dict.
    [Test]
    [MatrixDataSource]
    public async Task WrittenAsPlang_AndReadAgain_ItIsADict([MatrixMethod<PlainRowTests>(nameof(Sent))] string sent,
        [Matrix("", "read", "dict", "in a list")] string held, [Matrix("sent", "store", "snapshot")] string way)
    {
        await Request($"{{\"a\": {sent}, \"rows\": [{sent}], \"b\": 1}}");
        if (held == "read") await Read("form.b");
        if (held == "dict") await Succeeds("variable.set(Name=%form%, Value=%form%, Type=\"dict\")");
        if (held == "in a list") await Succeeds("variable.set(Name=%l%, Value=[1])", "list.add(ListName=%l%, Value=%form%)");
        var name = held == "in a list" ? "l" : "form";
        var at = held == "in a list" ? "l[1]" : "form";

        if (way == "sent")
        {
            using var bytes = new System.IO.MemoryStream();
            var plang = App.type.list.Mime("application/plang");
            var written = await plang.Encode(bytes, (await Ctx.Variable.Get(name))!, Ctx, global::app.View.Out);
            await Assert.That(written.Success).IsTrue().Because(written.Error?.Message ?? "");
            var back = await plang.Decode(bytes.ToArray(), Ctx, global::app.View.Out);
            await Assert.That(back.Success).IsTrue().Because(back.Error?.Message ?? "");
            await Ctx.Variable.Set(name, back);
        }
        else if (way == "store")
        {
            await App.store.Set("kept", "value", (await Ctx.Variable.Get(name))!);
            var kept = await App.store.Get<global::app.type.item.@this>("kept", "value");
            await Ctx.Variable.Set(name, kept);
        }
        else
        {
            var text = await App.Snapshot(Ctx).Saved().Text(Ctx);
            await App.Restore(await Ctx.Snapshot(text), Ctx);
        }

        await IsADict(at + ".a");
        await IsADict(at + ".rows[0]");
    }
}
