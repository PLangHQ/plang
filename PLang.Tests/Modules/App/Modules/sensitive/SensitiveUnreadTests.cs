using item = global::app.type.item.@this;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// Stage 0: a value read from plang's own store and written out before anything opened it. Its bytes are the store's, with
/// the secret's characters in them: they are pasted only into a write for that view, else read, and the value writes itself.
/// </summary>
[Category("0")]
public class SensitiveUnreadTests : SensitiveFixture
{
    public static IEnumerable<(string, bool)> Kept()
    {
        foreach (var set in new[]
        {
            "variable.set(Name=%kept%, Value=%password%)",
            "variable.set(Name=%kept%, Value={\"user\": \"ingi\", \"password\": %password%})",
            "variable.set(Name=%kept%, Value={\"login\": {\"user\": \"ingi\", \"password\": %password%}})",
            "variable.set(Name=%kept%, Value=[\"ingi\", %password%])",
        })
        {
            yield return (set, false);
            yield return (set, true);
        }
    }

    /// <summary>The value <paramref name="set"/> makes, saved in the store and read back — its outer value opened, or nothing.
    /// It is held by <c>%kept%</c>, as a program holds it.</summary>
    private async Task<global::app.data.@this> FromStore(string set, bool opened)
    {
        App.TestIdentity();
        await App.Test().list.Open();
        await Secret("password");
        await Run(set);
        await (await App.store.Set("secret", "kept", await Ctx.Variable.Get("kept"))).IsSuccess();
        Ctx.Variable.Remove("kept");
        Ctx.Variable.Remove("password");
        global::app.data.@this read = await App.store.Get<item>("secret", "kept");
        await Assert.That(read.Success).IsTrue().Because(Why(read));
        // a secret by itself has no outer value: opening it opens the secret
        if (opened) await read.Value();
        await Ctx.Variable.Set(read);
        return await Ctx.Variable.Get("kept");
    }

    [Test]
    [MethodDataSource(nameof(Kept))]
    public async Task WrittenForOthers_InPlang_ShowsTheMask(string set, bool opened)
    {
        var kept = await FromStore(set, opened);

        var written = await Written(kept, global::app.View.Out);

        await Assert.That(written).DoesNotContain(Password);
        await Assert.That(written).Contains("****");
    }

    [Test]
    [MethodDataSource(nameof(Kept))]
    public async Task WrittenForOthers_InJson_ShowsTheMask(string set, bool opened)
    {
        var kept = await FromStore(set, opened);

        using var stream = new System.IO.MemoryStream();
        await (await App.type.list.Mime("application/json").Encode(stream, kept, Ctx, global::app.View.Out)).IsSuccess();
        var written = System.Text.Encoding.UTF8.GetString(stream.ToArray());

        await Assert.That(written).DoesNotContain(Password);
        await Assert.That(written).Contains("****");
    }

    // the same through a step a program writes
    [Test]
    [MethodDataSource(nameof(Kept))]
    public async Task WriteOut_ShowsTheMask(string set, bool opened)
    {
        Listen();
        await FromStore(set, opened);

        var result = await Run("output.write(Data=%kept%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).DoesNotContain(Password);
        await Assert.That(Output).Contains("****");
    }

    [Test]
    [MethodDataSource(nameof(Kept))]
    public async Task Debug_ShowsTheMask(string set, bool opened)
    {
        var kept = await FromStore(set, opened);

        var written = await Written(kept, global::app.View.Debug);

        await Assert.That(written).DoesNotContain(Password);
        await Assert.That(written).Contains("****");
    }

    [Test]
    [MethodDataSource(nameof(Kept))]
    public async Task ASnapshot_LeavesItOut(string set, bool opened)
    {
        await FromStore(set, opened);

        var text = await App.Snapshot(Ctx).Saved().Text(Ctx);

        await Assert.That(text).Contains("kept");
        await Assert.That(text).DoesNotContain(Password);
    }

    [Test]
    [MethodDataSource(nameof(Kept))]
    public async Task WrittenBackIntoTheStore_TheCharactersAreKept(string set, bool opened)
    {
        var kept = await FromStore(set, opened);

        await (await App.store.Set("secret", "again", kept)).IsSuccess();
        global::app.data.@this again = await App.store.Get<item>("secret", "again");
        await again.Value();

        await Assert.That(again.Success).IsTrue().Because(Why(again));
        await Assert.That(await Written(again, global::app.View.Store)).Contains(Password);
    }

    // a message passed on as it came: its content the same bytes under a new signature, and the one it came with holds
    [Test]
    [Arguments("variable.set(Name=%v%, Value={\"user\": \"ingi\", \"password\": %password%})")]
    [Arguments("variable.set(Name=%v%, Value={\"login\": {\"password\": %password%}})")]
    [Arguments("variable.set(Name=%v%, Value=[\"ingi\", %password%])")]
    public async Task AReceivedMessage_PassedOnUnread_HasItsContentByteForByte_AndVerifies(string set)
    {
        App.TestIdentity();
        await Secret("password");
        await Run(set);
        var sent = await Written(await Ctx.Variable.Get("v"), global::app.View.Out);

        var received = await App.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(sent), Ctx, view: global::app.View.Out);
        var passed = await Written(received, global::app.View.Out);

        // the same content bytes; the one read checks the signature on them (a second read of them would be a replay)
        using var first = System.Text.Json.JsonDocument.Parse(sent);
        using var second = System.Text.Json.JsonDocument.Parse(passed);
        var content = second.RootElement.GetProperty("value");
        await Assert.That(content.GetRawText()).IsEqualTo(first.RootElement.GetProperty("value").GetRawText());
        await Assert.That(content.TryGetProperty("signature", out _)).IsFalse();
        // told by the nonce: the test signer writes no signature bytes
        await Assert.That(second.RootElement.GetProperty("nonce").GetString())
            .IsNotEqualTo(first.RootElement.GetProperty("nonce").GetString());
        await received.Value();
        await Assert.That(received.Success).IsTrue().Because(Why(received));
    }

    // formal pastes a bare text's bytes too
    [Test]
    public async Task ABareSecret_WrittenInFormal_IsTheMask()
    {
        var kept = await FromStore("variable.set(Name=%kept%, Value=%password%)", opened: false);
        var writer = new global::app.goal.step.action.formal.Writer(Ctx);

        await kept.Peek().Output(writer);

        await Assert.That(writer.ToString()).Contains("****");
        await Assert.That(writer.ToString()).DoesNotContain(Password);
    }

    // stays green: the store's bytes are pasted for no other view, and the signature still holds over what is sent on
    [Test]
    public async Task AValueSignedForOthers_KeptInTheStore_AndSentOn_StillVerifies()
    {
        App.TestIdentity();
        await App.Test().list.Open();
        // a text: a dict signed for others already doesn't read back from the store (its rows are written with their names there)
        var signed = await (await Ctx.Action("signing.sign(Data=\"an order of five\")")).Start(Ctx);
        await signed.IsSuccess();
        await (await App.store.Set("secret", "signed", signed)).IsSuccess();
        global::app.data.@this kept = await App.store.Get<item>("secret", "signed");
        await Assert.That(kept.Success).IsTrue().Because(Why(kept));

        var sent = await Written(kept, global::app.View.Out);
        var arrived = await App.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(sent), Ctx, view: global::app.View.Out);
        if (arrived.Success) await arrived.Value();

        await Assert.That(arrived.Success).IsTrue().Because(Why(arrived));
        await Assert.That(arrived.Signature).IsNotNull();
    }
}
