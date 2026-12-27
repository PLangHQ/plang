namespace PLang.Tests.App.Modules.schema;

/// <summary>Content that says it is json and that nobody has read is kept as it came, whatever it holds: read back it is
/// the value it was, or gives the error it gave.</summary>
public class UnreadJsonTests : SchemaFixture
{
    private static readonly string[] Broken = ["{\"name\": ", "{\"name\": 1} x", "nope", " \n", "%name%", "\"open"];

    private static readonly string[] Whole = ["", "\"abc\"", " \"{\\\"name\\\": 1}\"\n", "\"42\"", "\"a \\u00e6 \\n\"", "42\n", "null", "[1, 2]\n",
        "{\"name\": \"\\u00e6\"}\n"];

    private static readonly string[] Ways = ["a snapshot", "the store", "sent", "a .plang file"];

    public static IEnumerable<(string body, string way)> Bodies() =>
        (from body in Whole.Concat(Broken) from way in Ways select (body, way)).Concat(Whole.Select(body => (body, "sent on")));

    private Task<global::app.data.@this> Arrives(string body)
        => App.type.list.Mime("application/json").Decode(System.Text.Encoding.UTF8.GetBytes(body), Ctx, "form");

    // What it is when it is read: its value and its type, or why it can't be.
    private async Task<string> Asked(global::app.data.@this data)
    {
        // each is asked by the one name, which its error says
        var read = new global::app.data.@this("form", data.Peek() as global::app.type.item.@this, context: Ctx);
        var value = await read.Value();
        return !read.Success ? $"{read.Error!.Key}: {read.Error.Message}" : value is null or { IsNull: true } ? "null" : $"{value} ({value.Type})";
    }

    [Test]
    [MethodDataSource(nameof(Bodies))]
    public async Task IsKeptAsItCame(string body, string way)
    {
        var before = await Asked(await Arrives(body));
        await Assert.That(before.StartsWith("MaterializeFailed")).IsEqualTo(Broken.Contains(body)).Because(before);
        await Ctx.Variable.Set("rest", "here");
        await Ctx.Variable.Set("form", await Arrives(body));

        var back = await Kept(way);

        await Assert.That(await Asked(back)).IsEqualTo(before);
        await Assert.That(await Text("rest")).IsEqualTo("here");
    }

    private async Task<global::app.data.@this> Kept(string way)
    {
        var form = await Ctx.Variable.Get("form");
        switch (way)
        {
            case "a snapshot":
                var text = await App.Snapshot(Ctx).Saved().Text(Ctx);
                await App.Restore(await Ctx.Snapshot(text), Ctx);
                return await Ctx.Variable.Get("form");
            case "the store":
                var saved = await App.store.Set("kept", "value", form);
                await Assert.That(saved.Success).IsTrue().Because(saved.Error?.Message ?? "");
                return await App.store.Get<global::app.type.item.@this>("kept", "value");
            case "a .plang file":
                await Succeeds("file.save(Path=\"kept.plang\", Value=%form%)", "file.read(Path=\"kept.plang\"); variable.set(Name=%back%, Value=%!data%)");
                var file = await Ctx.Variable.Get("back");
                return (await (file.Peek() as global::app.type.item.content.@this)!.Decoded(Ctx));
            default:
                var once = await Sent(form);
                // the value alone goes on, signed anew
                return way == "sent" ? once : await Sent(Alone(once));
        }
    }

    [Test] // plain json has no type beside a value: characters quoted there would arrive as a text, and nobody would know
    [Arguments(false)]
    [Arguments(true)]
    public async Task ABrokenOne_IsNotWrittenInPlainJson(bool isInside)
    {
        foreach (var body in Broken)
        {
            await Ctx.Variable.Set("form", await Arrives(body));
            if (isInside) await Ctx.Variable.Set("form", Dict(await Ctx.Variable.Get("form")));
            using var stream = new System.IO.MemoryStream();

            var written = await Ctx.Format("application/json").Encode(stream, await Ctx.Variable.Get("form"), Ctx, global::app.View.Out);

            await Assert.That(written.Success).IsFalse().Because(System.Text.Encoding.UTF8.GetString(stream.ToArray()));
            await Assert.That(stream.Length).IsEqualTo(0);
        }
    }

    [Test] // good json, nested deeper than it can be written inside something else
    [MethodDataSource(nameof(Kept))]
    public async Task OneNestedTooDeep_IsKeptAsItCame(string way)
    {
        var body = new string('[', 100) + new string(']', 100);
        var before = await Asked(await Arrives(body));
        await Ctx.Variable.Set("form", await Arrives(body));

        await Assert.That(await Asked(await Kept(way))).IsEqualTo(before);
    }

    [Test] // plain json refuses it inside another value, as it does a broken one
    public async Task OneNestedTooDeep_IsNotWrittenInsidePlainJson()
    {
        var form = Dict(await Arrives(new string('[', 100) + new string(']', 100)));
        using var stream = new System.IO.MemoryStream();

        var written = await Ctx.Format("application/json").Encode(stream, Ctx.Ok(form), Ctx, global::app.View.Out);

        await Assert.That(written.Error?.Key).IsEqualTo("ValueTooDeep");
        await Assert.That(stream.Length).IsEqualTo(0);
    }

    public static IEnumerable<string> Kept() => Ways;

    [Test] // inside a dict it stands beside the rest as it does alone
    [MethodDataSource(nameof(Inside))]
    public async Task InsideADict_IsKeptAsItCame(string body, string way)
    {
        var before = await Asked(await Arrives(body));
        await Ctx.Variable.Set("form", Dict(await Arrives(body)));

        var back = await Kept(way);

        var dict = (await back.Value()) as global::app.type.item.dict.@this;
        await Assert.That(await Asked(dict!.Get("a", Ctx)!)).IsEqualTo(before);
        await Assert.That((await dict.Get("b", Ctx)!.Value())?.ToString()).IsEqualTo("here");
    }

    public static IEnumerable<(string body, string way)> Inside() => from body in Whole.Concat(Broken) from way in Ways select (body, way);

    // `body`, unread, in a dict beside another value: a step that puts it there reads it
    private global::app.type.item.dict.@this Dict(global::app.data.@this body)
        => new global::app.type.item.dict.@this(App.type.list["dict"]).Set("a", body).Set("b", "here");

    private global::app.data.@this Alone(global::app.data.@this data)
        => new("form", data.Peek() as global::app.type.item.@this, context: Ctx);

    [Test] // from another app, it can't be looked into for a secret, so it goes no further
    public async Task ABrokenOneThatWasReceived_IsNotSentOn()
    {
        foreach (var body in Broken)
        {
            var received = await Sent(await Arrives(body));
            using var stream = new System.IO.MemoryStream();

            var written = await Ctx.Format("application/plang").Encode(stream, Alone(received), Ctx, global::app.View.Out);

            await Assert.That(written.Error?.Key).IsEqualTo("MaterializeFailed");
            await Assert.That(stream.Length).IsEqualTo(0);
        }
    }

    private async Task<global::app.data.@this> Sent(global::app.data.@this data)
    {
        var plang = Ctx.Format("application/plang");
        using var stream = new System.IO.MemoryStream();
        var written = await plang.Encode(stream, data, Ctx, global::app.View.Out);
        await Assert.That(written.Success).IsTrue().Because(written.Error?.Message ?? "");
        var back = await plang.Decode(stream.ToArray(), Ctx, global::app.View.Out, "form");
        await Assert.That(back.Success).IsTrue().Because(back.Error?.Message ?? "");
        return back;
    }
}
