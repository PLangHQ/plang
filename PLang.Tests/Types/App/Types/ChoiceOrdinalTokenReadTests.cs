namespace PLang.Tests.App.Types;

// A choice member of a host read off tokens is read by choice's own reader: an enum member written by its value (a
// number) reads as that member, as one written by its name does.
public class ChoiceOrdinalTokenReadTests
{
    public sealed class Box
    {
        [global::app.Store]
        public global::app.type.item.choice.@this<global::app.module.debug.Level>? Level { get; set; }
    }

    // a host holding the bare enum
    public sealed class Bare
    {
        [global::app.Store]
        public global::app.module.debug.Level Level { get; set; }
    }

    // one member, by its name in any case or by its number
    [Test]
    [Arguments("\"action\"")]
    [Arguments("1")]
    public async Task ABareEnum_ReadsTheMemberNamed(string written)
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();

        await Assert.That(Read<Bare>(app, $"{{\"level\": {written}}}").Level).IsEqualTo(global::app.module.debug.Level.Action);
    }

    // several names, and a number no member has, name none: refused, saying the options
    [Test]
    [Arguments("\"Step, Action\"")]
    [Arguments("99")]
    public async Task ABareEnum_WrittenAsNoMember_IsRefused(string written)
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();

        var refused = await Assert.That(() => Read<Bare>(app, $"{{\"level\": {written}}}")).Throws<global::app.error.DeclinedException>();
        await Assert.That(refused!.Error.Key).IsEqualTo("ChoiceInvalid");
        await Assert.That(refused.Error.Message).Contains("Action");
    }

    private static Box Read(global::app.@this app, string json) => Read<Box>(app, json);

    private static T Read<T>(global::app.@this app, string json)
    {
        var context = app.actor.list.User.Context;
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);
        var utf8 = new System.Text.Json.Utf8JsonReader(bytes);
        utf8.Read();
        var reader = new global::app.type.item.kind.json.Reader(utf8, bytes, global::app.View.Store, context);
        var reflection = (global::app.type.item.kind.reflection.@this)app.type.list["item"].kind["*"]!;
        // the box's members are what plang's store keeps, so it is read as the store wrote it
        return (T)reflection.Read(ref reader, typeof(T))!;
    }

    [Test]
    public async Task AChoiceWrittenByItsValue_ReadsAsItsMember()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();

        var box = Read(app, "{\"level\": 1}");

        await Assert.That(box.Level?.Value).IsEqualTo(global::app.module.debug.Level.Action);
    }

    [Test]
    public async Task AChoiceWrittenByItsName_ReadsAsItsMember()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();

        var box = Read(app, "{\"level\": \"Action\"}");

        await Assert.That(box.Level?.Value).IsEqualTo(global::app.module.debug.Level.Action);
    }
}
