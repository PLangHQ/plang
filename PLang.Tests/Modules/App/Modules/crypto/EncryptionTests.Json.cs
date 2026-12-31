using System.Text;
using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>An api's answer sent on to a friend by somebody who never read it (`.bot/encryption/coder/json-rows.md`).
/// </summary>
public partial class EncryptionTests
{
    // Bob asks an api and sends its answer on, unread. Anna gets it, as %got%, and answers who Bob is
    private async Task<string> AnApisAnswerArrives(HttpTestServer server, string answer)
    {
        var url = server.MapStoredBody(Encoding.UTF8.GetBytes(answer), "application/json");
        At(Bob);
        await _app.Give(Ctx.Url(url));
        await Into("order", $"http.request(Url=\"{url}\")");
        var held = (await Ctx.Variable.Get("order")).Peek();
        var message = await Wire("order");
        await Assert.That(ReferenceEquals((await Ctx.Variable.Get("order")).Peek(), held)).IsTrue();
        var bob = await PublicKey(Bob);
        await Arrives(message);
        return bob;
    }

    private async Task OpensInTheNextRun(string at, string bob)
    {
        await NextRun();
        await Ctx.Variable.Set("kept", await Run("file.read(Path=\"kept.plang\")"));
        var kept = await Ctx.Variable.Get("kept");
        await kept.Value();
        await Assert.That(kept.Success).IsTrue().Because($"{kept.Error?.Key}: {kept.Error?.Message}");
        await Assert.That(await Read("kept" + at)).IsEqualTo("5");
        await Assert.That(kept.Signature!.First.Identity.PublicKey).IsEqualTo(bob);
    }

    // the two saved with use encryption are refused today with SignedFormNotKept, and are stage 2's
    [Test]
    [Arguments("{\"a\": 5}", ".a", true, false)]
    [Arguments("5", "", true, false)]
    [Arguments("{\"a\": 5}", ".a", false, false)]
    [Arguments("{\"a\": 5}", ".a", true, true)]
    [Arguments("5", "", true, true)]
    public async Task AnApisAnswer_SentOnUnread_Saved_OpensInTheNextRun(string answer, string at, bool read, bool encrypted)
    {
        using var server = new HttpTestServer();
        var bob = await AnApisAnswerArrives(server, answer);
        if (read)
        {
            await (await Ctx.Variable.Get("got")).Value();
            await Assert.That(await Read("got" + at)).IsEqualTo("5");
        }

        await Done($"file.save(Path=\"kept.plang\", Value=%got%{(encrypted ? ", Encryption={}" : "")})");

        await OpensInTheNextRun(at, bob);
    }

    // what is encrypted for others is never refused for its form
    [Test]
    public async Task AnApisAnswer_SentOnUnread_Read_IsEncryptedWithAPassword()
    {
        using var server = new HttpTestServer();
        var bob = await AnApisAnswerArrives(server, "{\"a\": 5}");
        await Assert.That(await Read("got.a")).IsEqualTo("5");
        await Done("variable.set(Name=%password%, Value=\"a made up password\")");

        await Into("secret", "crypto.encrypt(Value=%got%, Encryption={password: %password%})");

        await Into("back", "crypto.decrypt(Value=%secret%, Password=%password%)");
        await Assert.That(await Read("back.a")).IsEqualTo("5");
        await Assert.That((await Ctx.Variable.Get("back")).Signature!.First.Identity.PublicKey).IsEqualTo(bob);
    }
}
