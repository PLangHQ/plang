namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>A step that uses a value with a secret inside stops, and says where the secret is, by the name the step gave
/// the value. One with no secret inside is used over the very bytes it came with.</summary>
public class InsideTests : SensitiveFixture
{
    [Test]
    [Arguments("{\"password\": %password%}", "v.password")]
    [Arguments("{\"users\": [{\"password\": %password%}]}", "v.users[0].password")]
    [Arguments("[\"a\", [%password%]]", "v[1][0]")]
    [Arguments("{\"note\": \"my code is %password%\"}", "v.note")]
    public async Task TheError_SaysWhereTheSecretIs(string value, string field)
    {
        App.TestIdentity();
        await Secret("password");
        await Run($"variable.set(Name=%v%, Value={value})");

        foreach (var step in new[] { "crypto.hash(Data=%v%)", "signing.sign(Data=%v%)" })
        {
            var result = await Run(step);

            await StopsKeeping(result);
            await Assert.That(result.Error!.Key).IsEqualTo("SecretInside").Because(result.Error.Message);
            await Assert.That(result.Error.Message).IsEqualTo($"{field} is a secret, and this step can't use a value that holds one");
        }
    }

    [Test]
    public async Task ASecretInAProperty_IsNamedAsOne()
    {
        App.TestIdentity();
        await Secret("password");
        await Run("variable.set(Name=%v%, Value=\"doc\")", "variable.set(Name=%v!pin%, Value=%password%)");

        var result = await Run("signing.sign(Data=%v%)");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Message).IsEqualTo("v!pin is a secret, and this step can't use a value that holds one");
    }

    // the secret by itself: there is no field to name
    [Test]
    public async Task SigningTheSecretItself_Stops_WithoutAskingForItByItself()
    {
        App.TestIdentity();
        await Secret("password");

        var result = await Run("signing.sign(Data=%password%)");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Key).IsEqualTo("SecretInside").Because(result.Error.Message);
        await Assert.That(result.Error.Message).DoesNotContain("name it by itself");
    }

    // a received value nobody opened, its numbers spelled as only its sender would
    [Test]
    public async Task AReceivedValue_WithNoSecret_IsWrittenForUse_AsItCame()
    {
        const string value = """{"n":1.50,"list":[1e2,"a"]}""";
        var received = new global::app.data.@this("v", new global::app.type.item.wire.@this(value,
            App.type.list[typeof(global::app.type.item.dict.@this)], App.type.list.Plang, global::app.View.Out), context: Ctx);

        async Task<string> Bytes(global::app.View view)
        {
            using var stream = new System.IO.MemoryStream();
            await using (var utf8 = new System.Text.Json.Utf8JsonWriter(stream))
                await received.Output(new global::app.type.item.wire.kind.plang.Writer(utf8, view, Ctx), layer: true);
            return System.Text.Encoding.UTF8.GetString(stream.ToArray());
        }

        var used = await Bytes(global::app.View.Use);

        await Assert.That(used).Contains(value);
        await Assert.That(used).IsEqualTo(await Bytes(global::app.View.Out));
    }
}
