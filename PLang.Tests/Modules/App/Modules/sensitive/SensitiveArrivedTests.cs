namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>A secret one plang sends another: it arrives a secret, held to its signature by its characters; whoever
/// receives it shows the mask. Bytes nobody can read are never passed on as they stand.</summary>
[Category("2")]
public class SensitiveArrivedTests : SensitiveFixture
{
    // %password% sent by the step that names it, inside what the step writes
    private async Task<string> Sent(string value)
    {
        App.TestIdentity();
        await Secret("password");
        var action = await Ctx.Action($"output.write(Data={value})");
        using var stream = new System.IO.MemoryStream();
        await (await App.type.list.Plang.Encode(stream, action["Data"]!.Data(Ctx), Ctx, global::app.View.Send)).IsSuccess();
        var wire = System.Text.Encoding.UTF8.GetString(stream.ToArray());
        await Assert.That(wire).Contains(Password);
        return wire;
    }

    private async Task<global::app.data.@this> Arrives(string wire)
        => await App.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(wire), Ctx, view: global::app.View.Out);

    [Test]
    [Arguments("%password%", "")]
    [Arguments("{\"p\": %password%}", ".p")]
    [Arguments("[%password%]", "[0]")]
    public async Task ItArrives_ASecret(string value, string at)
    {
        var received = await Arrives(await Sent(value));

        await Assert.That(received.Success).IsTrue().Because(Why(received));
        received.Name = "got";
        await Ctx.Variable.Set(received);
        await IsSecret("got" + at);
        await Answers($"Left=%got{at}%, Operator=\"==\", Right=%password%", true);
    }

    [Test]
    [Arguments("%password%")]
    [Arguments("{\"p\": %password%}")]
    [Arguments("[%password%]")]
    public async Task ChangedOnTheWay_ItIsRefused(string value)
    {
        var received = await Arrives((await Sent(value)).Replace("Zq7xK", "Zq7xL"));

        await Assert.That(received.Success).IsFalse();
        await Assert.That(received.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    [Test]
    [Arguments("%password%", "application/plang")]
    [Arguments("{\"p\": %password%}", "application/plang")]
    [Arguments("{\"p\": %password%}", "application/json")]
    [Arguments("{\"p\": %password%}", "text/plain")]
    public async Task ShownByWhoeverReceivedIt_IsTheMask(string value, string mime)
    {
        var received = await Arrives(await Sent(value));
        using var stream = new System.IO.MemoryStream();

        await (await App.type.list.Mime(mime).Encode(stream, received, Ctx, global::app.View.Out)).IsSuccess();

        var shown = System.Text.Encoding.UTF8.GetString(stream.ToArray());
        await Assert.That(shown).Contains("****");
        await Assert.That(shown).DoesNotContain(Password);
    }

    // it can't be judged, so it is the write's error
    [Test]
    public async Task BytesThatCantBeRead_AreNotPassedOn()
    {
        var type = App.type.list["datetime"];
        var slice = new global::app.type.item.wire.@this("\"no date at all\"", type, App.type.list.Plang, global::app.View.Out);
        using var stream = new System.IO.MemoryStream();

        var answer = await App.type.list.Mime("application/json").Encode(stream, new global::app.data.@this("x", slice, context: Ctx), Ctx, global::app.View.Out);

        await Assert.That(answer.Success).IsFalse();
        await Assert.That(answer.Error!.Key).IsEqualTo("MaterializeFailed");
    }
}
