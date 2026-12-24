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

    // whoever writes a value out shows the secret beside it as the mask: the message is still the one that was signed
    [Test]
    [Arguments("variable.set(Name=%x!token%, Value=%password%)")]
    [Arguments("variable.set(Name=%x%, Value={\"a\": %password%})")]
    public async Task AMessageThatShowsASecret_IsTaken(string holds)
    {
        App.TestIdentity();
        await Secret("password");
        await Run("variable.set(Name=%x%, Value=\"hello\")", holds);
        await MessageOf("x");
    }

    // a property a program added to the value (%x.token%) is beside it too
    [Test]
    public async Task AMessageThatShowsASecretInAnAddedProperty_IsTaken()
    {
        App.TestIdentity();
        await Secret("password");
        await Ctx.Variable.Set("x", new global::app.data.@this("x", "hello", context: Ctx));
        await (await new global::app.type.item.variable.parser.@this("%x.token%", App.type.list).Whole!.Set(Ctx.Ok(Sensitive(Password)), Ctx)).IsSuccess();
        await IsSecret("x.token");
        await MessageOf("x");
    }

    private async Task MessageOf(string name)
    {
        using var stream = new System.IO.MemoryStream();
        await (await App.type.list.Plang.Encode(stream, await Ctx.Variable.Get(name), Ctx, global::app.View.Out)).IsSuccess();
        var wire = System.Text.Encoding.UTF8.GetString(stream.ToArray());
        await Assert.That(wire).Contains("****");
        await Assert.That(wire).DoesNotContain(Password);

        var received = await Arrives(wire);

        await Assert.That(received.Success).IsTrue().Because(Why(received));
    }

    // what holds nothing arrives holding nothing, never as a dict
    [Test]
    [Arguments("[1, null]", "got[1]")]
    [Arguments("[1, %nothing%]", "got[1]")]
    [Arguments("{\"a\": null}", "got.a")]
    [Arguments("{\"a\": [null, 2]}", "got.a[0]")]
    public async Task ANullInside_ArrivesANull(string value, string at)
    {
        App.TestIdentity();
        await Run("variable.set(Name=%nothing%, Value=null)");
        var action = await Ctx.Action($"output.write(Data={value})");
        using var stream = new System.IO.MemoryStream();
        await (await App.type.list.Plang.Encode(stream, action["Data"]!.Data(Ctx), Ctx, global::app.View.Out)).IsSuccess();

        var received = await Arrives(System.Text.Encoding.UTF8.GetString(stream.ToArray()));

        await Assert.That(received.Success).IsTrue().Because(Why(received));
        received.Name = "got";
        await Ctx.Variable.Set(received);
        var read = await new global::app.type.item.variable.parser.@this("%" + at + "%", App.type.list).Whole!.Start(Ctx);
        await Assert.That((await read.Value())!.IsNull).IsTrue();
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
