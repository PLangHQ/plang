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

    // a table is a list, so its row is named as a list's
    [Test]
    [Arguments("application/json")]
    [Arguments("text/plain")]
    public async Task ASecretInATablesRow_Stops_NamingTheRow(string mime)
    {
        App.TestIdentity();
        await Secret("password");
        await Ctx.Variable.Set("t", global::PLang.Tests.Shared.Make.FromRaw("name,password\nAda,x\n",
            App.type.list[new global::app.type.@this("table", "csv"), Ctx], Ctx, "t"));
        await (await Run("list.add(ListName=%t%, Value={\"name\": \"Eve\", \"password\": %password%})")).IsSuccess();

        var (answer, sent) = await Sent("%t%", mime);

        await StopsKeeping(answer);
        await Assert.That(answer.Error!.Message).Contains("t[1].password");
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

    // a property a program added to the value is beside it too
    [Test]
    public async Task ASecretInAnAddedProperty_Stops_NamingIt()
    {
        App.TestIdentity();
        await Secret("password");
        await Ctx.Variable.Set("name", new global::app.data.@this("name", "Ingi", context: Ctx));
        await (await new global::app.type.item.variable.parser.@this("%name.pin%", App.type.list).Whole!.Set(Ctx.Ok(Sensitive(Password)), Ctx)).IsSuccess();
        await IsSecret("name.pin");

        var (answer, sent) = await Sent("%name%", "application/plang");

        await StopsKeeping(answer);
        await Assert.That(answer.Error!.Message).Contains("name.pin");
        await Assert.That(sent).DoesNotContain(Password);
    }

    // a format that writes in the view it was given, without asking it to judge the value first
    private sealed class Forgetful(global::app.type.@this owner) : global::app.type.kind.@this("forgetful", owner)
    {
        public override async Task<global::app.data.@this> Encode(System.IO.Stream stream, global::app.data.@this data,
            global::app.actor.context.@this context, global::app.View view, System.Text.Encoding? encoding = null, CancellationToken ct = default)
        {
            try
            {
                await using var utf8 = new System.Text.Json.Utf8JsonWriter(stream);
                await data.Output(new global::app.type.item.kind.json.Writer(utf8, view, context));
                return context.Ok();
            }
            catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
        }
    }

    [Test]
    [Arguments("%password%", Password)]
    [Arguments("%password%", "key=****")]
    [Arguments("{\"p\": %password%}", Password)]
    public async Task AFormatThatNeverAsks_SendsNoSecret(string value, string characters)
    {
        await Secret("password", characters);
        var action = await Ctx.Action($"output.write(Data={value})");
        using var stream = new System.IO.MemoryStream();

        var answer = await new Forgetful(App.type.list["item"]).Encode(stream, action["Data"]!.Data(Ctx), Ctx, global::app.View.Send);

        await StopsKeeping(answer, characters);
        await Assert.That(System.Text.Encoding.UTF8.GetString(stream.ToArray())).DoesNotContain(characters);
    }

    // a file of a name no format knows holds plain bytes
    [Test]
    [Arguments("application/octet-stream")]
    [Arguments("image/png")]
    public async Task AsBytes_ASecretInsideStops_AndANamedOneIsNeverTheMask(string mime)
    {
        await Holding();

        await StopsKeeping((await Sent("%form%", mime)).Answer);
        var (answer, sent) = await Sent("%password%", mime);

        await Keeps(answer, Password);
        await Assert.That(sent).DoesNotContain("****");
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
