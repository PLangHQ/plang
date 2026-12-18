namespace PLang.Tests.App.Serialization;

// A goal's literal (`set %d% = {"a": 1}`) is a value whose bytes aren't read yet, declared its type. Written out it is
// that value: json lays it out as the setting says, JSON Lines writes a list's elements a line each, text writes what the
// value writes as text. Kept (Store), it stays as written.
public class LiteralWriteTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = new global::app.@this("/app", global::PLang.Tests.Parent.Actor).Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();
    private global::app.actor.context.@this Ctx => app.actor.list.User.Context;

    private const string Dict = "{\"a\": 1,  \"b\": \"x\"}";
    private const string List = "[{\"a\": 1}, {\"a\": 2}, \"three\"]";

    // the literal as the build keeps it: a slice of the .pr, declared its type
    private global::app.type.item.wire.@this Literal(string slice, System.Type type)
        => new(slice, app.type.list[type], app.type.list.Plang, global::app.View.Store);

    // a step's %name%, as the build marks it
    private global::app.data.@this Named(string name)
        => global::PLang.Tests.Shared.Make.Built(Ctx, "", $"%{name}%",
            new global::app.type.@this("item", template: new global::app.type.item.template.kind.plang.@this()));

    private async Task Holding(string name, global::app.type.item.@this literal)
        => await Ctx.Variable.Set(name, literal);

    private async Task<string> Written(string mime, global::app.data.@this data)
    {
        using var stream = new System.IO.MemoryStream();
        await (await Ctx.App.type.list.Mime(mime).Encode(stream, data, Ctx)).IsSuccess();
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    [Test]
    public async Task ADictLiteral_AsJson_IsLaidOutAsTheSettingSays()
    {
        await Holding("d", Literal(Dict, typeof(global::app.type.item.dict.@this)));

        await Assert.That(await Written("application/json", Named("d"))).IsEqualTo("{\n  \"a\": 1,\n  \"b\": \"x\"\n}");
    }

    [Test]
    public async Task AListLiteral_AsJsonLines_IsALineAnElement()
    {
        await Holding("rows", Literal(List, typeof(global::app.type.item.list.@this)));

        await Assert.That(await Written("application/jsonl", Named("rows"))).IsEqualTo("{\"a\":1}\n{\"a\":2}\n\"three\"\n");
    }

    [Test]
    public async Task ADictLiteral_AsText_IsTheTextItsValueWrites()
    {
        var literal = Literal(Dict, typeof(global::app.type.item.dict.@this));
        await Holding("d", literal);
        var read = new global::app.data.@this("", literal, context: Ctx);
        var value = new global::app.data.@this("", await read.Value(), context: Ctx);

        await Assert.That(await Written("text/plain", Named("d"))).IsEqualTo(await Written("text/plain", value));
    }

    // a declared scalar is a plain source, not a slice: json writes the number it is, never its characters quoted
    [Test]
    public async Task ANumberLiteral_AsJson_IsTheNumber()
    {
        await Holding("n", new global::app.type.item.source("42", app.type.list[typeof(global::app.type.item.number.@this)]));

        await Assert.That(await Written("application/json", Named("n"))).IsEqualTo("42");
    }

    // kept, the literal is as written — also after a write out opened it in the same context
    [Test]
    public async Task ALiteral_Kept_IsAsWritten()
    {
        var literal = Literal(Dict, typeof(global::app.type.item.dict.@this));
        await Holding("d", literal);
        await Written("application/json", Named("d"));

        using var bytes = new System.IO.MemoryStream();
        await using (var utf8 = new System.Text.Json.Utf8JsonWriter(bytes))
            await literal.Output(new global::app.type.item.wire.kind.plang.Writer(utf8, global::app.View.Store, Ctx));

        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes.ToArray())).IsEqualTo(Dict);
    }
}
