namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>What View.Send writes: a secret the step names whole, in every format; one inside something it names, or in a
/// property, stops the write. What arrives is held to its signature over the characters that came.</summary>
[Category("2")]
public class SensitiveSendTests : SensitiveFixture
{
    private async Task Holding()
    {
        App.TestIdentity();
        await Secret("password");
        await Run("variable.set(Name=%form%, Value={\"user\": \"ingi\", \"password\": %password%})", "variable.set(Name=%plain%, Value={\"user\": \"ingi\"})");
        await IsSecret("form.password");
    }

    // the value as the step wrote it, its variables in it, sent in a format
    private async Task<(global::app.data.@this Answer, string Sent)> Sent(string value, string mime)
    {
        var action = await Ctx.Action($"output.write(Data={value})");
        using var stream = new System.IO.MemoryStream();
        var answer = await App.type.list.Mime(mime).Encode(stream, action["Data"]!.Data(Ctx), Ctx, global::app.View.Send);
        return (answer, System.Text.Encoding.UTF8.GetString(stream.ToArray()));
    }

    public static IEnumerable<string> Formats() => ["application/json", "application/plang", "text/plain", "application/jsonl"];

    [Test]
    [MatrixDataSource]
    public async Task ASecretTheStepNames_IsSentWhole(
        [Matrix("%password%", "%form.password%", "{\"password\": %password%}", "[%password%]", "\"key=%password%\"", "{\"a\": {\"b\": [%password%, %plain%]}}")] string value,
        [MatrixMethod<SensitiveSendTests>(nameof(Formats))] string mime)
    {
        await Holding();

        var (answer, sent) = await Sent(value, mime);

        await Assert.That(answer.Success).IsTrue().Because(Why(answer));
        await Assert.That(sent).Contains(Password);
        await Assert.That(sent).DoesNotContain("****");
    }

    [Test]
    [MatrixDataSource]
    public async Task ASecretInsideWhatTheStepNames_Stops_AndNothingIsWritten(
        [Matrix("%form%", "{\"data\": %form%}", "\"Got %form%\"", "[%password%, %form%]")] string value,
        [MatrixMethod<SensitiveSendTests>(nameof(Formats))] string mime)
    {
        await Holding();

        var (answer, sent) = await Sent(value, mime);

        await StopsKeeping(answer);
        await Assert.That(answer.Error!.Message).Contains("form.password");
        await Assert.That(sent).IsEqualTo("");
    }

    // a value with nothing named in it is one value
    [Test]
    public async Task AValueThatNamesNothing_IsJudgedAsOne()
    {
        await Holding();
        using var stream = new System.IO.MemoryStream();

        var answer = await App.type.list.Plang.Encode(stream, await Ctx.Variable.Get("form"), Ctx, global::app.View.Send);

        await StopsKeeping(answer);
        await Assert.That(answer.Error!.Message).Contains("form.password");
    }

    // plang's own format carries a value's properties: nobody named what is in them
    [Test]
    public async Task ASecretInAProperty_Stops_WherePropertiesAreSent()
    {
        await Holding();
        await Run("variable.set(Name=%plain!pin%, Value=%password%)");

        await StopsKeeping((await Sent("%plain%", "application/plang")).Answer);
        var (answer, sent) = await Sent("%plain%", "application/json");
        await Assert.That(answer.Success).IsTrue().Because(Why(answer));
        await Assert.That(sent).DoesNotContain(Password);
    }

    // a hidden one is no secret to send
    [Test]
    public async Task AHiddenSecret_Stops()
    {
        await Secret("password", "****");

        var (answer, _) = await Sent("%password%", "application/json");

        await Assert.That(answer.Success).IsFalse();
        await Assert.That(answer.Error!.Key).IsEqualTo("SecretHidden");
    }

    [Test]
    [MethodDataSource(nameof(Formats))]
    public async Task WithoutASecret_WhatIsSent_IsWhatOutWrites(string mime)
    {
        await Run("variable.set(Name=%plain%, Value={\"user\": \"ingi\", \"n\": 1.5})");
        // unsigned bytes: a signature holds a nonce of its own
        if (mime == "application/plang") return;
        var action = await Ctx.Action("output.write(Data={\"data\": %plain%})");
        using var stream = new System.IO.MemoryStream();
        await (await App.type.list.Mime(mime).Encode(stream, action["Data"]!.Data(Ctx), Ctx, global::app.View.Out)).IsSuccess();

        await Assert.That((await Sent("{\"data\": %plain%}", mime)).Sent).IsEqualTo(System.Text.Encoding.UTF8.GetString(stream.ToArray()));
    }
}
