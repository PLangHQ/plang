using System.Net;
using System.Net.Http;
using app.module.http.code;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// A text built from a secret is a secret: a use reads it whole, a showing is as before, piece by piece. One built from a
/// value that only holds a secret stops when it is used, and a step that takes a text never gets ****.
/// </summary>
[Category("1d")]
public class SensitiveBuiltTextTests : SensitiveFixture
{
    private async Task<string> Digest(string data)
    {
        var result = await Run($"crypto.hash(Data={data})", "variable.set(Name=%digest%, Value=%!data%)");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        return ((global::app.module.crypto.type.hash.@this)(await (await Ctx.Variable.Get("digest")).Value())!).ToBase64();
    }

    // salt and password, the common way to hash one: the step's own text, or kept in a variable first
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ASaltedPasswordsHash_IsTheHashOfTheWholeText(bool kept)
    {
        await Ctx.Variable.Set("salt", "s1-");
        await Secret("password");
        if (kept) await Run("variable.set(Name=%salted%, Value=\"%salt%%password%\")");

        var built = await Digest(kept ? "%salted%" : "\"%salt%%password%\"");
        var byHand = await Digest($"\"s1-{Password}\"");

        await Assert.That(built).IsEqualTo(byHand);
    }

    [Test]
    public async Task ASaltedHash_DiffersForTwoPasswords()
    {
        await Ctx.Variable.Set("salt", "s1-");
        await Secret("password", "one-secret");
        var first = await Digest("\"%salt%%password%\"");
        await Secret("password", "another-secret");
        var second = await Digest("\"%salt%%password%\"");

        await Assert.That(first).IsNotEqualTo(second);
    }

    [Test]
    [Arguments(Password, true)]
    [Arguments("a-wrong-guess", false)]
    public async Task Verify_ASaltedPassword_IsTrueForTheRightOneOnly(string typed, bool right)
    {
        await Ctx.Variable.Set("salt", "s1-");
        await Secret("password", typed);
        var kept = await Digest($"\"s1-{Password}\"");

        var result = await Run($"crypto.verify(Data=\"%salt%%password%\", Hash=\"{kept}\")", "variable.set(Name=%ok%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("ok")).IsEqualTo(right ? "true" : "false");
    }

    [Test]
    [Arguments("Left=\"%salt%%password%\", Operator=\"==\", Right=\"s1-abc\"", true)]
    [Arguments("Left=\"%salt%%password%\", Operator=\"==\", Right=\"s1-ABC\"", false)]
    [Arguments("Left=\"%salt%%password%\", Operator=\"==\", Right=\"s1-****\"", false)]
    public async Task ABuiltText_IsEqualByItsWholeCharacters(string condition, bool answer)
    {
        await Ctx.Variable.Set("salt", "s1-");
        await Secret("password", "abc");

        await Answers(condition, answer);
    }

    // stays green: a showing doesn't change
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WriteOut_ShowsOnlyTheSecretPiece_AsTheMask(bool kept)
    {
        Listen();
        await Ctx.Variable.Set("name", "Jón");
        await Secret("code");
        if (kept) await Run("variable.set(Name=%greeting%, Value=\"Hello %name%, your code is %code%\")");

        var result = await Run(kept ? "output.write(Data=%greeting%)" : "output.write(Data=\"Hello %name%, your code is %code%\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains("Hello Jón, your code is ****");
        await Assert.That(Output).DoesNotContain(Password);
    }

    // what only shows is no use of the secret: a thrown or asserted message prints the built text piece by piece
    [Test]
    [Arguments("error.throw(Message=\"bad code %password%\")", "bad code ****")]
    [Arguments("assert.compare(Left=2, Operator=\"==\", Right=1, Message=\"bad code %password%\")", "bad code ****")]
    [Arguments("assert.compare(Left=2, Operator=\"==\", Right=1, Message=\"for %name%\")", "for Jón")]
    public async Task AMessageThatOnlyShows_PrintsPieceByPiece(string step, string message)
    {
        await Ctx.Variable.Set("name", "Jón");
        await Secret("password");

        var result = await Run(step);

        await StopsKeeping(result);
        await Assert.That(result.Error!.Message).Contains(message);
    }

    [Test]
    public async Task AThrowsFixSuggestion_PrintsPieceByPiece()
    {
        await Ctx.Variable.Set("name", "Jón");
        await Secret("password");

        var result = await Run("error.throw(Message=\"no\", FixSuggestion=\"%name%, try %password%\")");

        await StopsKeeping(result);
        await Assert.That(result.Error!.FixSuggestion).IsEqualTo("Jón, try ****");
    }

    [Test]
    public async Task AQuestionAsked_PrintsPieceByPiece()
    {
        Listen();
        var user = App.actor.list.User;
        user.Channel.Register(new global::app.channel.type.stream.@this(user.Channel, global::app.channel.list.@this.Input,
            new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes("yes\n")), global::app.channel.ChannelDirection.Input, ownsStream: true));
        await Ctx.Variable.Set("name", "Jón");
        await Secret("password");

        var result = await Run("output.ask(Question=\"%name%, is your code %password%?\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains("Jón, is your code ****?");
        await Assert.That(Output).DoesNotContain(Password);
    }

    [Test]
    [Arguments("\"Got %form%\"")]
    [Arguments("%got%")]
    public async Task ATextBuiltFromAValueHoldingOne_StopsWhenUsed(string data)
    {
        await Secret("password");
        await Run("variable.set(Name=%form%, Value={\"password\": %password%})", "variable.set(Name=%got%, Value=\"Got %form%\")");

        var result = await Run($"crypto.hash(Data={data})", "variable.set(Name=%digest%, Value=%!data%)");

        await StopsKeeping(result);
        await Assert.That(await IsSet("digest")).IsFalse();
    }

    private sealed class Sent : HttpMessageHandler
    {
        public string? Url { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri!.ToString();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") });
        }
    }

    // what .NET says of a host nobody knows: it names the host
    private sealed class Unknown : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new HttpRequestException(HttpRequestError.NameResolutionError,
                $"Name or service not known ({request.RequestUri!.Host}:{request.RequestUri.Port})");
    }

    // an error about a url says the url as it shows (a host is lowercase, so the secret is too)
    [Test]
    [Arguments("ftp://x.test/?k=%key%", "InvalidUrlScheme")]
    [Arguments("http://%key%.invalid/", "HttpError")]
    public async Task AnErrorAboutAUrl_ShowsTheMask(string url, string key)
    {
        const string characters = "zq7xk-only-in-the-secret";
        App.Code.Register<IHttp>(new Default(new Unknown()) { Name = "unknown" });
        App.Code.SetDefault<IHttp>("unknown");
        await Secret("key", characters);

        var result = await Run($"http.request(Url=\"{url}\", Unsigned=true)");

        await StopsKeeping(result, characters);
        await Assert.That(result.Error!.Key).IsEqualTo(key);
        await Assert.That(result.Error.Message).Contains("****");
    }

    // a step that takes a text: until it can have the characters it stops (1d); then it sends them (stage 2). Never ****
    [Test]
    public async Task AStepThatTakesAText_GivenABuiltSecret_NeverGetsTheMask()
    {
        var sent = new Sent();
        App.Code.Register<IHttp>(new Default(sent) { Name = "sent" });
        App.Code.SetDefault<IHttp>("sent");
        await Secret("password");

        var result = await Run("http.request(Url=\"http://api.test/x?key=%password%\", Unsigned=true)");

        if (result.Success) await Assert.That(sent.Url!).EndsWith($"key={Password}");
        else
        {
            await StopsKeeping(result);
            await Assert.That(sent.Url).IsNull();
        }
    }
}
