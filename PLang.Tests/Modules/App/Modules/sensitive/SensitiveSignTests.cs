namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// The sign step refuses a secret: the signature would cover ****. What plang signs itself when a value goes out covers
/// what the other side gets, which is ****.
/// </summary>
[Category("1b")]
public class SensitiveSignTests : SensitiveFixture
{
    public static IEnumerable<string> Holding() =>
    [
        "variable.set(Name=%v%, Value=%password%)",
        "variable.set(Name=%v%, Value={\"name\": \"a\", \"password\": %password%})",
        "variable.set(Name=%v%, Value={\"user\": {\"login\": {\"password\": %password%}}})",
        "variable.set(Name=%v%, Value=[\"a\", %password%])",
    ];

    private async Task SignStops(string set)
    {
        var result = await Run("signing.sign(Data=%v%)", "variable.set(Name=%signed%, Value=%!data%)");

        await StopsKeeping(result);
        await Assert.That(await IsSet("signed")).IsFalse().Because(set);
    }

    [Test]
    [MethodDataSource(nameof(Holding))]
    public async Task Sign_OfASecret_OrAValueHoldingOne_Stops(string set)
    {
        App.TestIdentity();
        await Secret("password");
        await Run(set);

        await SignStops(set);
    }

    // the digest doesn't cover what is about a value: a secret there is in nothing that is signed
    [Test]
    public async Task Sign_OfAValueWithASecretAboutIt_Signs()
    {
        App.TestIdentity();
        await Secret("password");
        await Run("variable.set(Name=%v%, Value=\"doc\")", "variable.set(Name=%v!pin%, Value=%password%)");
        await IsSecret("v!pin");

        var result = await Run("signing.sign(Data=%v%)", "variable.set(Name=%signed%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Written(await Ctx.Variable.Get("signed"), global::app.View.Out)).DoesNotContain(Password);
    }

    // shown, and signed by plang on the way out: the other side gets ****, and the signature holds
    [Test]
    [MethodDataSource(nameof(Holding))]
    public async Task AValueThatIsOnlyShown_GoesOut_SignedOverTheMask(string set)
    {
        App.TestIdentity();
        await Secret("password");
        await Run(set);

        var wire = await Written(await Ctx.Variable.Get("v"), global::app.View.Out);

        await Assert.That(wire).DoesNotContain(Password);
        await Assert.That(wire).Contains("****");
        await Assert.That(wire).Contains("signature");
        var read = await Received(wire);
        await Assert.That(read.Success).IsTrue().Because(Why(read));
    }

    // holds today because the digest reads a slice it hasn't parsed; the branch works on this type
    [Test]
    [MethodDataSource(nameof(Holding))]
    public async Task ASignedMessage_WhoseSecretWasAltered_IsRefused(string set)
    {
        App.TestIdentity();
        await Secret("password");
        await Run(set);
        var wire = await Written(await Ctx.Variable.Get("v"), global::app.View.Out);
        var altered = wire.Replace("\"****\"", "\"altered-on-the-way\"");
        await Assert.That(altered).IsNotEqualTo(wire);

        var read = await Received(altered);

        await Assert.That(read.Success).IsFalse().Because("the message was altered");
        await Assert.That(read.Error!.Key).IsEqualTo("DataHashMismatch").Because(read.Error.Message);
    }

    // a hidden secret inside a received value stops a use, whether the value was opened before or not
    [Test]
    [Arguments("crypto.hash(Data=%msg%)", false)]
    [Arguments("crypto.hash(Data=%msg%)", true)]
    [Arguments("signing.sign(Data=%msg%)", false)]
    [Arguments("signing.sign(Data=%msg%)", true)]
    public async Task AReceivedDict_WithAHiddenSecret_Stops(string step, bool opened)
    {
        App.TestIdentity();
        await Secret("password");
        await Run("variable.set(Name=%sent%, Value={\"user\": \"ingi\", \"password\": %password%})");
        var received = await App.type.list.Plang.Decode(
            System.Text.Encoding.UTF8.GetBytes(await Written(await Ctx.Variable.Get("sent"), global::app.View.Out)), Ctx,
            view: global::app.View.Out);
        if (opened) await received.Value();
        received.Name = "msg";
        await Ctx.Variable.Set(received);

        var result = await Run(step, "variable.set(Name=%out%, Value=%!data%)");

        await Assert.That(result.Success).IsFalse().Because("the secret in it was hidden by who sent it");
        await Assert.That(await IsSet("out")).IsFalse();
    }

    private async Task<global::app.data.@this> Received(string wire)
    {
        var read = await App.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(wire), Ctx, view: global::app.View.Out);
        if (read.Success) await read.Value();
        return read;
    }
}
