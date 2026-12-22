namespace PLang.Tests.App.Types;

// json's layout is the program's say: %!app.type.kind.json.setting.layout% — formatted (the default) or compact. Only
// json's own encode reads it: plang's wire, a digest and a .pr have writers of their own.
public class JsonLayoutSettingTests
{
    private const string Address = "app.type.kind.json.setting.layout";

    private static global::app.@this App() =>
        global::PLang.Tests.Parent.App("/tmp/jsonfmt-" + System.Guid.NewGuid().ToString("N")[..8]).Testing();

    private static global::app.data.@this Dict(global::app.@this app) =>
        new("d", new global::app.type.item.dict.@this(app.type.list[typeof(global::app.type.item.dict.@this)])
            .Set("name", (global::app.type.item.text.@this)"þú <b> & '—'").Set("n", global::app.type.item.@this.Create(1L, app.actor.list.User.Context)),
            context: app.actor.list.User.Context);

    private static async Task<string> Written(global::app.@this app, string mime, global::app.data.@this data)
    {
        using var stream = new System.IO.MemoryStream();
        await (await app.type.list.Mime(mime).Encode(stream, data, app.actor.list.User.Context)).IsSuccess();
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    // a signed wire without what each sign stamps anew (its nonce, when it was made), its bytes otherwise as written
    private static string Unstamped(string wire) =>
        System.Text.RegularExpressions.Regex.Replace(wire, "\"(nonce|created)\":\"[^\"]*\"", "\"$1\":\"\"");

    private static void Compact(global::app.@this app) =>
        app.actor.list.User.Context.Setting.Set(Address, new global::app.type.item.text.@this("compact",
            app.type.list[typeof(global::app.type.item.text.@this)]));

    [Test]
    public async Task Json_IsFormatted_ByDefault()
    {
        await using var app = App();

        await Assert.That(await Written(app, "application/json", Dict(app)))
            .IsEqualTo("{\n  \"name\": \"þú <b> & '—'\",\n  \"n\": 1\n}");
    }

    [Test]
    public async Task Json_IsCompact_WhenTheSettingSays()
    {
        await using var app = App();
        Compact(app);

        await Assert.That(await Written(app, "application/json", Dict(app))).IsEqualTo("{\"name\":\"þú <b> & '—'\",\"n\":1}");
    }

    private static global::app.type.item.variable.@this Path(global::app.@this app, string path)
        => new global::app.type.item.variable.parser.@this(path, app.type.list).Variable.Single();

    // the walk follows the address: app.type.kind is item's kinds, json one of them, its settings its own class's
    [Test]
    public async Task TheLayout_IsReadAlongItsPath()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;

        var json = await Path(app, "%!app.type.kind.json%").Start(context);
        await Assert.That(await json.Value()).IsTypeOf<global::app.type.item.kind.json.@this>();
        var layout = await Path(app, "%!app.type.kind.json.setting.layout%").Start(context);
        await layout.IsSuccess();
        await Assert.That((await layout.Value())!.ToString()).IsEqualTo("formatted");
    }

    [Test]
    public async Task TheLayout_IsSetAlongItsPath()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;

        await (await Path(app, "%!app.type.kind.json.setting.layout%").Set(context.Ok(context.Text("compact")), context)).IsSuccess();

        await Assert.That(await Written(app, "application/json", Dict(app))).IsEqualTo("{\"name\":\"þú <b> & '—'\",\"n\":1}");
    }

    // a type's own settings still answer by its type, and a kind answering its kinds never takes `setting`
    [Test]
    public async Task ATypesSetting_IsItsOwn()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;

        await Assert.That((await (await Path(app, "%!app.type.size.setting.standard%").Start(context)).Value())!.ToString()).IsEqualTo("iec");
        await Assert.That(await (await Path(app, "%!app.type.kind.setting%").Start(context)).Value()).IsNotTypeOf<global::app.type.kind.@this>();
    }

    [Test]
    public async Task TheWire_IsUntouched()
    {
        await using var app = App();
        var formatted = await Written(app, "application/plang", Dict(app));
        Compact(app);

        // each write signs anew: its nonce and when it was made are its own, the rest is the wire's layout
        await Assert.That(Unstamped(await Written(app, "application/plang", Dict(app)))).IsEqualTo(Unstamped(formatted));
        await Assert.That(formatted).DoesNotContain("\n");
    }

    [Test]
    public async Task ADigest_IsUntouched()
    {
        await using var app = App();
        var context = app.actor.list.User.Context;
        async Task<string> Poured()
        {
            using var stream = new System.IO.MemoryStream();
            await (await (await Dict(app).Value())!.Pour(stream, context)).IsSuccess();
            return System.Convert.ToHexString(stream.ToArray());
        }
        var formatted = await Poured();
        Compact(app);

        await Assert.That(await Poured()).IsEqualTo(formatted);
    }

    [Test]
    public async Task APr_IsUntouched()
    {
        await using var app = App();
        var goal = await RealGoalLoad.Read(app, """
            {"name": "Start", "path": "/Start.goal", "step": [
              {"index": 0, "text": "set x", "line": {"number": 2}, "code": [
                {"module": "variable", "name": "set", "property": [
                  {"name": "Name", "type": {"name": "variable"}, "value": "%x%", "variable": [{"text": "%x%", "code": [{"variable": "x"}]}]},
                  {"name": "Value", "type": {"name": "text"}, "value": "hello"}]}]}]}
            """);
        var context = app.actor.list.User.Context;
        async Task<string> Pr()
        {
            using var stream = new System.IO.MemoryStream();
            await (await app.type.list["goal"].kind.Encode(stream, context.Ok(goal), context, global::app.View.Store)).IsSuccess();
            return System.Text.Encoding.UTF8.GetString(stream.ToArray());
        }
        var formatted = await Pr();
        Compact(app);

        await Assert.That(await Pr()).IsEqualTo(formatted);
    }
}
