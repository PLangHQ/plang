using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.Types;

/// <summary>
/// A choice of an enum's members is one of them, by its one name in any case or by its number (as an older .pr holds it):
/// several names, or a number that is none's, are refused with the options named, never read as another option.
/// </summary>
public class ChoiceMemberTests
{
    private static async Task<global::app.data.@this<global::app.type.item.choice.@this<T>>> Read<T>(string text) where T : struct, System.Enum
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.GetTempPath()).Testing();
        var read = new global::app.data.@this("x", text, context: app.actor.list.User.Context)
            .As<global::app.type.item.choice.@this<T>>();
        await read.Value();
        return read;
    }

    [Test]
    [Arguments("write", Verb.write)]
    [Arguments("WRITE", Verb.write)]
    [Arguments(" write ", Verb.write)]
    [Arguments("0", Verb.read)]
    [Arguments("3", Verb.execute)]
    public async Task OneNameOrItsNumber_IsThatOption(string text, Verb verb)
    {
        var read = await Read<Verb>(text);
        await read.IsSuccess();
        await Assert.That((await read.Value())!.Value).IsEqualTo(verb);
    }

    [Test]
    [Arguments("write, delete")]
    [Arguments("read,write")]
    [Arguments("4")]
    [Arguments("-1")]
    [Arguments("4294967297")]
    [Arguments("")]
    public async Task SeveralNames_OrANumberOfNone_AreRefused(string text)
    {
        var read = await Read<Verb>(text);
        await Assert.That(read.Error?.Key).IsEqualTo("ChoiceInvalid").Because($"'{text}' read as {read.Peek()}");
        await Assert.That(read.Error!.Message).Contains("execute");
    }

    [Test]
    public async Task AnyEnumsChoice_RefusesSeveralNames()
        => await Assert.That((await Read<global::app.@event.When>("before, after")).Error?.Key).IsEqualTo("ChoiceInvalid");
}
