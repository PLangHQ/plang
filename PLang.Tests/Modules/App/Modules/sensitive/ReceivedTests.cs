namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>What another plang sent and nobody opened is plang's own bytes: they go on as they are in plang's format, and
/// in any other the value they are writes itself, so a json file holds plain json.</summary>
public class ReceivedTests : SensitiveFixture
{
    private const string Value = "{\"a\": {\"n\": 1, \"t\": [\"x\"]}, \"b\": [{\"c\": null}, 2.5]}";

    private async Task<global::app.data.@this> Received(global::app.data.@this data)
    {
        using var stream = new MemoryStream();
        await (await App.type.list.Plang.Encode(stream, data, Ctx, global::app.View.Out)).IsSuccess();
        var received = await App.type.list.Plang.Decode(stream.ToArray(), Ctx, view: global::app.View.Out);
        await received.IsSuccess();
        received.Name = "got";
        await Ctx.Variable.Set(received);
        return received;
    }

    private async Task Receive(string value)
    {
        App.TestIdentity();
        await (await Run($"variable.set(Name=%d%, Value={value})")).IsSuccess();
        await Received(await Ctx.Variable.Get("d"));
    }

    private async Task<string> Saved(string file)
    {
        var read = await global::app.type.item.path.@this.Resolve(file, Ctx).Bytes(Ctx);
        await read.IsSuccess();
        return System.Text.Encoding.UTF8.GetString((await read.Value())!.Clr<byte[]>()!);
    }

    private static string Compact(string json)
        => System.Text.Json.JsonSerializer.Serialize(System.Text.Json.JsonDocument.Parse(json).RootElement);

    [Test]
    [Arguments("%got%", "{\"a\":{\"n\":1,\"t\":[\"x\"]},\"b\":[{\"c\":null},2.5]}")]
    [Arguments("%got.a%", "{\"n\":1,\"t\":[\"x\"]}")]
    [Arguments("%got.b%", "[{\"c\":null},2.5]")]
    [Arguments("{\"in\": %got%}", "{\"in\":{\"a\":{\"n\":1,\"t\":[\"x\"]},\"b\":[{\"c\":null},2.5]}}")]
    public async Task SavedAsJson_IsPlainJson(string value, string json)
    {
        await Receive(Value);

        await (await Run($"file.save(Path=\"out.json\", Value={value})")).IsSuccess();

        await Assert.That(Compact(await Saved("out.json"))).IsEqualTo(json);
    }

    [Test]
    public async Task SavedAsJsonLines_EachLineIsPlainJson()
    {
        await Receive("[{\"n\": 1}, {\"n\": 2}]");

        await (await Run("file.save(Path=\"out.jsonl\", Value=%got%)")).IsSuccess();

        await Assert.That(await Saved("out.jsonl")).IsEqualTo("{\"n\":1}\n{\"n\":2}\n");
    }

    [Test]
    public async Task AnUnpackedArchive_SavedAsJson_IsPlainJson()
    {
        App.TestIdentity();
        await (await Run($"variable.set(Name=%d%, Value={Value})",
            "archive.pack(Value=%d%); variable.set(Name=%packed%, Value=%!data%)",
            "archive.unpack(Value=%packed%); variable.set(Name=%got%, Value=%!data%)",
            "file.save(Path=\"out.json\", Value=%got%)")).IsSuccess();

        await Assert.That(Compact(await Saved("out.json"))).IsEqualTo("{\"a\":{\"n\":1,\"t\":[\"x\"]},\"b\":[{\"c\":null},2.5]}");
    }

    // what a dict written in a step is sent as: each value beside its type
    [Test]
    public async Task ALiteralDict_IsSentWithItsTypes()
    {
        var action = await Ctx.Action("output.write(Data={\"n\": 1, \"t\": [\"x\"]})");
        using var stream = new MemoryStream();
        await using (var utf8 = new System.Text.Json.Utf8JsonWriter(stream))
            await action["Data"]!.Data(Ctx).Output(new global::app.type.item.wire.kind.plang.Writer(utf8, global::app.View.Out, Ctx));

        await Assert.That(System.Text.Encoding.UTF8.GetString(stream.ToArray())).IsEqualTo(
            "{\"type\":{\"name\":\"dict\"},\"value\":{\"n\":{\"type\":{\"name\":\"number\",\"kind\":\"long\"},\"value\":1},"
            + "\"t\":{\"type\":{\"name\":\"list\"},\"value\":[{\"type\":{\"name\":\"text\"},\"value\":\"x\"}]}}}");
    }

    // a live snapshot writes itself as its own bytes, and what those read to does the same: a look ends at the bytes
    [Test]
    public async Task ALookAtASnapshot_Ends()
        => await global::app.View.Use.Look((await (await App.Snapshot(Ctx)).Value())!, Ctx);

    // a run's saved state leaves every secret out, and goes on as the bytes it is
    [Test]
    public async Task ASnapshotSentOn_IsItsOwnBytes()
    {
        App.TestIdentity();
        await Secret("password");
        var received = await Received(Ctx.Ok(App.Snapshot(Ctx).Saved()));

        foreach (var view in new[] { global::app.View.Out, global::app.View.Use, global::app.View.Send })
        {
            using var stream = new MemoryStream();
            await (await App.type.list.Plang.Encode(stream, received, Ctx, view)).IsSuccess();
            await Assert.That(System.Text.Encoding.UTF8.GetString(stream.ToArray())).DoesNotContain(Password);
        }
    }

    // A message passed on is looked through for a secret by its types, and no value is made of it: the bound stands between
    // what 2,000 records of three members take told that way and what they take read into values.
    [Test]
    public async Task AMessagePassedOn_IsNotReadIntoValues()
    {
        App.TestIdentity();
        var type = App.type.list[typeof(global::app.type.item.dict.@this)];
        var records = new Dictionary<string, object?>();
        for (var at = 0; at < 2_000; at++)
            records["r" + at] = new Dictionary<string, object?> { ["id"] = at, ["name"] = "x" + at, ["tags"] = new List<object?> { "a", null } };
        var received = await Received(Ctx.Ok(new global::app.type.item.dict.@this(records, type)));
        using var to = new MemoryStream(2_000_000);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var sending = App.type.list.Plang.Encode(to, received, Ctx, global::app.View.Out);
        var taken = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(sending.IsCompletedSuccessfully).IsTrue().Because("it never leaves this thread, so its bytes are all counted");
        await (await sending).IsSuccess();
        await Assert.That(taken).IsLessThan(18_000_000);
    }
}
