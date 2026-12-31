namespace PLang.Tests.App.actions.list;

/// <summary>A query whose parts came in a message, or were read from json, and nobody has opened yet filters as one the
/// step wrote.</summary>
public class ArrivedQueryTests : global::PLang.Tests.App.Modules.variable.NeverSetFixture
{
    private const string People = """[{"name": "a", "age": 30}, {"name": "b", "age": 10}, {"name": "c", "age": 20}]""";

    // the query's parts as another plang's message holds them, and as json holds them: neither opened
    private async Task<string> Names(string parts, string query, bool json)
    {
        var data = json
            ? await App.type.list["item"].kind["json"]!.Decode(System.Text.Encoding.UTF8.GetBytes(parts), Ctx, global::app.View.Out, "q")
            : await Sent(parts);
        await data.IsSuccess();
        await Ctx.Variable.Set(data.Copy("q"));

        var result = await Run($"variable.set(Name=%list%, Value={People})",
            $"list.query(List=%list%, Query={query}); variable.set(Name=%found%, Value=%!data%)");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var names = new List<string>();
        foreach (var row in ((global::app.type.item.list.@this)await (await Ctx.Variable.Get("found")).Value()).Items(Ctx))
            names.Add((await (await row.Get("name")).Value()).ToString()!);
        return string.Join(",", names);
    }

    private async Task<global::app.data.@this> Sent(string parts)
    {
        var literal = Ctx.Ok(global::app.type.item.@this.Create(Ctx.Json.Parse(System.Text.Json.JsonDocument.Parse(parts).RootElement), Ctx));
        await literal.Value();
        using var stream = new System.IO.MemoryStream();
        await (await App.type.list.Plang.Encode(stream, literal, Ctx, global::app.View.Out)).IsSuccess();
        return await App.type.list.Plang.Decode(stream.ToArray(), Ctx, global::app.View.Out);
    }

    [Test]
    [Arguments("""{"part": {"field": "age", "op": ">", "value": 15}}""", "{\"where\": %q.part%}", "a,c")]
    [Arguments("""{"part": [{"field": "age", "op": ">", "value": 15}, {"field": "name", "value": "c"}]}""", "{\"where\": %q.part%}", "c")]
    [Arguments("""{"part": {"or": [{"field": "age", "value": 10}, {"field": "age", "value": 20}]}}""", "{\"where\": %q.part%}", "b,c")]
    [Arguments("""{"part": {"and": [{"or": [{"field": "age", "value": 10}, {"field": "age", "value": 20}]}, {"field": "name", "value": "b"}]}}""", "{\"where\": %q.part%}", "b")]
    [Arguments("""{"part": {"or": [{"or": [{"field": "age", "value": 10}, {"field": "age", "value": 20}]}]}}""", "{\"where\": %q.part%}", "b,c")]
    [Arguments("""{"part": {"or": [{"and": [{"or": [{"field": "name", "value": "a"}, {"field": "name", "value": "b"}]}, {"field": "age", "value": 30}]}, {"field": "name", "value": "c"}]}}""", "{\"where\": %q.part%}", "a,c")]
    [Arguments("""{"part": "age"}""", "{\"order\": %q.part%}", "b,c,a")]
    [Arguments("""{"part": {"field": "age", "desc": true}}""", "{\"order\": %q.part%}", "a,c,b")]
    [Arguments("""{"part": [{"field": "age", "desc": true}]}""", "{\"order\": %q.part%}", "a,c,b")]
    [Arguments("""{"part": true}""", "{\"distinct\": %q.part%, \"order\": \"age\"}", "b,c,a")]
    [Arguments("""{"part": {"where": {"field": "age", "op": ">", "value": 15}, "distinct": true, "order": {"field": "age", "desc": false}}}""", "%q.part%", "c,a")]
    public async Task APartNobodyOpened_IsRead(string parts, string query, string names)
    {
        await Assert.That(await Names(parts, query, json: false)).IsEqualTo(names).Because("sent by a plang");
        await Assert.That(await Names(parts, query, json: true)).IsEqualTo(names).Because("read as json");
    }
}
