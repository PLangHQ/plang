using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.schema;

/// <summary>
/// A dict that has the names plang's own row has is the program's value still: a snapshot reads it back as it was, and
/// loads nothing for it.
/// </summary>
public class SnapshotRowTests : SchemaFixture
{
    private const string Number = "{\"type\": {\"name\": \"number\"}, \"value\": \"42\"}";
    private const string Schema = "{\"type\": {\"name\": \"dict\", \"schema\": \"/createUser.schema.json\"}, \"value\": {\"admin\": true}}";
    private const string Goal = "{\"type\": {\"name\": \"goal\"}, \"value\": {\"name\": \"Gone\", \"path\": \"/Gone.goal\"}}";
    private const string Twice = "{\"type\": {\"name\": \"dict\"}, \"value\": {\"type\": {\"name\": \"goal\"}, \"value\": {\"name\": \"Gone\", \"path\": \"/Gone.goal\"}}}";

    public static IEnumerable<string> Sent() => [Number, Schema, Goal, Twice];

    // The value json says, every object in it a plain dict whatever its names.
    private global::app.type.item.@this Plain(JsonNode? node)
    {
        if (node is JsonObject all)
        {
            var dict = new global::app.type.item.dict.@this(App.type.list["dict"]);
            foreach (var (name, value) in all) dict = dict.Set(name, Plain(value));
            return dict;
        }
        if (node is JsonArray rows)
            return new global::app.type.item.list.@this(rows.Select(row => (object?)Plain(row)).ToList(), App.type.list["list"]);
        return (global::app.type.item.@this)Ctx.Json.Parse(JsonDocument(node))!;
    }

    private static object JsonDocument(JsonNode? node)
        => System.Text.Json.JsonDocument.Parse(node?.ToJsonString() ?? "null").RootElement.Clone();

    // What a plain dict or list holds, told by its values and never by a row's names.
    private async Task<string> Shown(global::app.data.@this data)
    {
        var value = (await data.Value())!;
        var held = new List<string>();
        if (value is global::app.type.item.dict.@this dict)
        {
            foreach (var entry in dict.Entries(Ctx)) held.Add(entry.Name + ":" + await Shown(entry));
            return "{" + string.Join(",", held) + "}";
        }
        if (value is not global::app.type.item.list.@this list) return value.Type.Name + " " + value;
        foreach (var row in list.Items(Ctx)) held.Add(await Shown(row));
        return "[" + string.Join(",", held) + "]";
    }

    private async Task<string> Shown(string name) => await Shown(await Read(name));

    private async Task<string> Again(string text)
    {
        Another();
        await App.Restore(await Ctx.Snapshot(text), Ctx);
        return await App.Snapshot(Ctx).Saved().Text(Ctx);
    }

    [Test]
    [MethodDataSource(nameof(Sent))]
    public async Task ItIsTheDictItWas(string sent)
    {
        foreach (var held in new[] { sent, $"{{\"a\": {sent}, \"b\": 1}}", $"[{sent}, 1]" })
        {
            await Ctx.Variable.Set("form", Plain(JsonNode.Parse(held)));
            var before = await Shown("form");

            await Again(await App.Snapshot(Ctx).Saved().Text(Ctx));

            await Assert.That(await Shown("form")).IsEqualTo(before).Because(held);
        }
    }

    [Test]
    [MethodDataSource(nameof(Sent))]
    public async Task ReadBackAndNeverOpened_ItIsKeptAgain(string sent)
    {
        await Ctx.Variable.Set("form", Plain(JsonNode.Parse(sent)));
        var before = await Shown("form");

        await Again(await Again(await App.Snapshot(Ctx).Saved().Text(Ctx)));

        await Assert.That(await Shown("form")).IsEqualTo(before);
    }

    // A body nobody has read is written as its characters stand.
    [Test]
    [Arguments(Number, "")]
    [Arguments(Schema, "")]
    [Arguments(Goal, "")]
    [Arguments(Twice, "")]
    [Arguments(Number, ", Type=\"dict\"")]
    [Arguments(Schema, ", Type=\"dict\"")]
    [Arguments(Goal, ", Type=\"dict\"")]
    [Arguments(Twice, ", Type=\"dict\"")]
    public async Task ABodyNobodyHasRead_IsTheDictItWas(string sent, string type)
    {
        var body = await App.type.list.Mime("application/json").Decode(System.Text.Encoding.UTF8.GetBytes(sent), Ctx, "request");
        await Ctx.Variable.Set("request", body);
        await Succeeds($"variable.set(Name=%form%, Value=%request%{type})");

        await Again(await App.Snapshot(Ctx).Saved().Text(Ctx));

        await Assert.That((await (await Read("form")).Value() as global::app.type.item.dict.@this)?.KeyNames)
            .IsEquivalentTo(new[] { "type", "value" });
    }

    [Test]
    public async Task AProgramsOwnTypeAndValueVariables_AreWhatTheyWere()
    {
        await Ctx.Variable.Set("type", Plain(JsonNode.Parse("{\"name\": \"goal\"}")));
        await Ctx.Variable.Set("value", Plain(JsonNode.Parse("{\"name\": \"Gone\", \"path\": \"/Gone.goal\"}")));

        await Again(await App.Snapshot(Ctx).Saved().Text(Ctx));

        await Assert.That(await Shown("type")).IsEqualTo("{name:text goal}");
        await Assert.That(await Shown("value")).IsEqualTo("{name:text Gone,path:text /Gone.goal}");
    }

    [Test]
    public async Task APlainDict_IsStillWrittenBare()
    {
        await Ctx.Variable.Set("form", Plain(JsonNode.Parse("{\"type\": \"card\", \"kind\": {\"value\": 1}}")));

        using var written = new System.IO.MemoryStream();
        await using (var utf8 = new System.Text.Json.Utf8JsonWriter(written))
            await (await Ctx.Variable.Get("form"))!.Output(
                new global::app.type.item.wire.kind.plang.Writer(utf8, global::app.View.Snapshot, Ctx));

        await Assert.That(System.Text.Encoding.UTF8.GetString(written.ToArray()))
            .StartsWith("{\"type\":\"card\",\"kind\":{\"value\":");
    }
}
