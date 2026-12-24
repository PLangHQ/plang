using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;
using System.Net;
using System.Net.Http;
using app.module.http;
using app.module.http.code;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>A redirect to an origin the step didn't name gets no secret: a header that holds one is left out and stays out,
/// and a body that holds one and would be sent again stops the step.</summary>
public class SensitiveRedirectTests : SensitiveFixture
{
    // the servers: each address answers with a redirect, or 200; what each request held is kept as it came
    private sealed class Wire : HttpMessageHandler
    {
        public Dictionary<string, (int Status, string To)> Redirects { get; } = [];
        public List<(string Method, Uri Address, string Headers, string ContentHeaders, string Body)> Sent { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent.Add((request.Method.Method, request.RequestUri!, request.Headers.ToString(), request.Content?.Headers.ToString() ?? "",
                request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken)));
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"ok\": 1}", System.Text.Encoding.UTF8, "application/json") };
            if (!Redirects.TryGetValue(request.RequestUri!.ToString(), out var redirect)) return response;
            response.StatusCode = (HttpStatusCode)redirect.Status;
            response.Headers.TryAddWithoutValidation("Location", redirect.To);
            return response;
        }
    }

    private const string Start = "http://api.test/start";
    private readonly Wire _wire = new();

    private async Task Redirecting(params (string From, int Status, string To)[] redirects)
    {
        App.Code.Register<IHttp>(new Default(_wire) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");
        await Secret("password");
        foreach (var (from, status, to) in redirects) _wire.Redirects[from] = (status, to);
    }

    private async Task<global::app.data.@this> Follows(string step)
    {
        var result = await Run(step + "; variable.set(Name=%answer%, Value=%!data%)");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        return await Ctx.Variable.Get("answer");
    }

    private static string Everything((string Method, Uri Address, string Headers, string ContentHeaders, string Body) sent)
        => sent.Address + sent.Headers + sent.ContentHeaders + sent.Body;

    [Test]
    [Arguments("http://other.test/end", false)]
    [Arguments("http://sub.api.test/end", false)]
    [Arguments("http://api.test:8080/end", false)]
    [Arguments("https://api.test:8443/end", false)]
    [Arguments("http://api.test/end", true)]
    [Arguments("/end", true)]
    [Arguments("http://API.test:80/end", true)]
    [Arguments("https://api.test/end", true)]
    public async Task AHeader_GoesOnlyToTheOriginTheStepNamed(string to, bool goes)
    {
        foreach (var given in new[] { "Header={\"X-Key\": %password%, \"X-Built\": \"key %password%\", \"X-Plain\": \"mine\"}",
                     "DefaultHeaders={\"X-Key\": %password%, \"X-Plain\": \"mine\"}" })
        {
            _wire.Sent.Clear();
            await Redirecting((Start, 302, to));

            await Follows($"http.request(Url=\"{Start}\", {given}, Unsigned=true)");

            await Assert.That(_wire.Sent.Count).IsEqualTo(2);
            await Assert.That(_wire.Sent[0].Headers).Contains(Password);
            await Assert.That(_wire.Sent[1].Headers).Contains("X-Plain: mine");
            await Assert.That(_wire.Sent[1].Headers.Contains(Password)).IsEqualTo(goes);
            await Assert.That(_wire.Sent[1].Headers.Contains("X-Key")).IsEqualTo(goes);
        }
    }

    [Test]
    public async Task AHeaderLeftOut_StaysOut_AlsoBackAtTheStepsOrigin()
    {
        await Redirecting((Start, 302, "http://api.test/a"), ("http://api.test/a", 302, "http://other.test/b"),
            ("http://other.test/b", 302, "http://api.test/end"));

        await Follows($"http.request(Url=\"{Start}\", Header={{\"X-Key\": %password%}}, Unsigned=true)");

        await Assert.That(_wire.Sent.Select(sent => sent.Headers.Contains(Password))).IsEquivalentTo([true, true, false, false]);
    }

    // .NET keeps these with the content: each goes with it, and one that holds a secret stays at the origin the step named
    [Test, MatrixDataSource]
    public async Task AHeaderDotNetKeepsWithTheContent_IsSent_AndASecretOneOnlyAtItsOrigin(
        [Matrix("Expires", "Allow", "Last-Modified", "Content-MD5", "Content-Location", "Content-Language")] string name,
        [Matrix(true, false)] bool isSecret, [Matrix(true, false)] bool isSameOrigin)
    {
        await Redirecting((Start, 307, isSameOrigin ? "http://api.test/end" : "http://other.test/end"));
        var sent = isSecret ? Password : "mine";

        await Follows($"http.request(Url=\"{Start}\", Method=\"POST\", Body={{\"a\": 1}}, "
            + $"Header={{\"{name}\": {(isSecret ? "%password%" : "\"mine\"")}}}, Unsigned=true)");

        await Assert.That(_wire.Sent.Count).IsEqualTo(2);
        await Assert.That(_wire.Sent[0].ContentHeaders).Contains($"{name}: {sent}");
        await Assert.That(_wire.Sent[1].ContentHeaders.Contains($"{name}: {sent}")).IsEqualTo(!isSecret || isSameOrigin);
        await Assert.That(_wire.Sent[1].Body).IsEqualTo(_wire.Sent[0].Body);
    }

    // with no content there is nothing to hold one: it isn't sent, and the redirect is followed
    [Test]
    public async Task AHeaderDotNetKeepsWithTheContent_WithNoContent_IsLeftOut()
    {
        await Redirecting((Start, 307, "http://other.test/end"));

        await Follows($"http.request(Url=\"{Start}\", Header={{\"Expires\": %password%, \"X-Plain\": \"mine\"}}, Unsigned=true)");

        await Assert.That(_wire.Sent.Select(sent => Everything(sent).Contains(Password))).IsEquivalentTo([false, false]);
        await Assert.That(_wire.Sent[1].Headers).Contains("X-Plain: mine");
    }

    // an address that isn't http is none to follow, and the redirect is the answer: here plang differs from .NET on purpose,
    // whose client speaks http to that host
    [Test]
    [Arguments("ftp://other.test/end")]
    [Arguments("mailto:someone@other.test")]
    [Arguments("file:///x")]
    public async Task ARedirectToWhatIsNotHttp_IsTheAnswer(string location)
    {
        await Redirecting((Start, 302, location));

        var result = await Run($"http.request(Url=\"{Start}\", Unsigned=true)");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("HttpError").Because(Why(result));
        await Assert.That(result.Error.Status.Code).IsEqualTo(302);
        await Assert.That(_wire.Sent.Count).IsEqualTo(1);
    }

    // a header of the content's goes with the content: it is left out there too
    [Test]
    public async Task AContentsHeader_IsLeftOut_OfABodySentAgain()
    {
        await Redirecting((Start, 307, "http://other.test/end"));

        await Follows($"http.request(Url=\"{Start}\", Method=\"POST\", Body={{\"a\": 1}}, "
            + "Header={\"Content-Disposition\": \"name=%password%\", \"Content-Language\": \"is\"}, Unsigned=true)");

        await Assert.That(_wire.Sent[0].ContentHeaders).Contains(Password);
        await Assert.That(_wire.Sent[1].ContentHeaders).DoesNotContain("Content-Disposition");
        await Assert.That(_wire.Sent[1].ContentHeaders).Contains("Content-Language: is");
        await Assert.That(_wire.Sent[1].Body).IsEqualTo(_wire.Sent[0].Body);
        await Assert.That(Everything(_wire.Sent[1])).DoesNotContain(Password);
    }

    // the llm's key is a header of plang's own
    [Test]
    public async Task TheLlmsKey_IsLeftOut()
    {
        await Redirecting(("https://api.openai.com/v1/chat/completions", 307, "https://other.test/v1"));
        await Run("variable.set(Name=%!llm.setting.key%, Value=\"sk-made-up\")");

        await Run("llm.query(Message=[{Role: \"user\", Content: \"hello\"}])");

        await Assert.That(_wire.Sent.Count).IsGreaterThanOrEqualTo(2);
        await Assert.That(Everything(_wire.Sent[0])).Contains("sk-made-up");
        await Assert.That(Everything(_wire.Sent[1])).DoesNotContain("sk-made-up");
    }

    public static IEnumerable<Func<(string, int)>> SentAgain()
    {
        foreach (var body in new[]
                 {
                     "http.request(Url=\"{0}\", Method=\"{1}\", Body=%password%, Unsigned=true)",
                     "http.request(Url=\"{0}\", Method=\"{1}\", Body={\"p\": %password%}, Unsigned=true)",
                     "http.request(Url=\"{0}\", Method=\"{1}\", Body={\"p\": %password%}, Header={\"Content-Type\": \"application/x-www-form-urlencoded\"}, Unsigned=true)",
                     "http.upload(Url=\"{0}\", Method=\"{1}\", Content={\"p\": %password%}, Unsigned=true)",
                     "http.upload(Url=\"{0}\", Method=\"{1}\", Content=%password%, Unsigned=true)",
                 })
        {
            yield return () => (body.Replace("{1}", "POST"), 307);
            yield return () => (body.Replace("{1}", "POST"), 308);
            // a POST that moved becomes a GET; a PUT doesn't, and its body goes again
            yield return () => (body.Replace("{1}", "PUT"), 301);
            yield return () => (body.Replace("{1}", "PUT"), 302);
        }
    }

    [Test]
    [MethodDataSource(nameof(SentAgain))]
    public async Task ABodySentAgain_ToAnotherOrigin_Stops_NamingOnlyTheOrigin(string step, int status)
    {
        await Redirecting((Start, status, "http://api.test/a"),
            ("http://api.test/a", status, $"https://user:{Password}@other.test:8443/end?echo={Password}"));

        var result = await Run(step.Replace("{0}", Start));

        await StopsKeeping(result);
        await Assert.That(result.Error!.Key).IsEqualTo("SecretRedirected").Because(Why(result));
        await Assert.That(result.Error.Message).Contains("https://other.test:8443,");
        await Assert.That(result.Error.Message).DoesNotContain("/end");
        await Assert.That(_wire.Sent.Select(sent => sent.Address.Host)).IsEquivalentTo(["api.test", "api.test"]);
        await Assert.That(_wire.Sent[1].Body).Contains(Password);
    }

    [Test]
    [Arguments("https://api.test/end")]
    [Arguments("http://api.test/end")]
    public async Task ABodySentAgain_ToTheSameOrigin_Goes(string to)
    {
        await Redirecting((Start, 307, to));

        await Follows($"http.request(Url=\"{Start}\", Method=\"POST\", Body={{\"p\": %password%}}, Unsigned=true)");

        await Assert.That(_wire.Sent[1].Body).Contains(Password);
    }

    // a login answered with "see other": nothing of the body goes on
    [Test]
    [Arguments("POST", 303)]
    [Arguments("PUT", 303)]
    [Arguments("POST", 302)]
    [Arguments("POST", 301)]
    public async Task ABodyNotSentAgain_IsFollowed(string method, int status)
    {
        await Redirecting((Start, status, "http://other.test/end"));

        await Follows($"http.request(Url=\"{Start}\", Method=\"{method}\", Body={{\"p\": %password%}}, Unsigned=true)");

        await Assert.That(_wire.Sent[1].Method).IsEqualTo("GET");
        await Assert.That(Everything(_wire.Sent[1])).DoesNotContain(Password);
    }

    // a body with no secret goes on wherever it is sent; https never goes on to http, and its answer is the redirect
    [Test]
    public async Task ABodyWithNoSecret_GoesOn()
    {
        await Redirecting((Start, 307, "http://other.test/end"));

        await Follows($"http.request(Url=\"{Start}\", Method=\"POST\", Body={{\"p\": 1}}, Header={{\"X-Key\": %password%}}, Unsigned=true)");

        await Assert.That(_wire.Sent[1].Body).IsEqualTo(_wire.Sent[0].Body);
        await Assert.That(Everything(_wire.Sent[1])).DoesNotContain(Password);
    }

    [Test]
    public async Task HttpsToHttp_IsNotFollowed()
    {
        await Redirecting(("https://api.test/start", 302, "http://api.test/end"));

        var result = await Run("http.request(Url=\"https://api.test/start\", Header={\"X-Key\": %password%}, Unsigned=true)");

        await StopsKeeping(result);
        await Assert.That(_wire.Sent.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ADownload_HandedToAStorageHost_Works()
    {
        await Redirecting((Start, 302, "https://storage.test/file"));

        await Follows($"http.download(Url=\"{Start}\", Header={{\"X-Key\": %password%}}, Path=\"got.json\", Unsigned=true)");

        await Assert.That(Everything(_wire.Sent[1])).DoesNotContain(Password);
        var got = await global::app.type.item.path.@this.Resolve("got.json", Ctx).Bytes(Ctx);
        await Assert.That(System.Text.Encoding.UTF8.GetString((await got.Value())!.Clr<byte[]>()!)).IsEqualTo("{\"ok\": 1}");
    }

    // a server can write the secret into the address it redirects to: what is kept is the step's own, as shown
    [Test]
    [Arguments("Url=\"http://api.test/start\", Header={\"X-Key\": %password%}", "http://api.test/start")]
    [Arguments("Url=\"http://api.test/start\", Method=\"POST\", Body=%password%", "http://api.test/start")]
    [Arguments("Url=\"http://api.test/start?key=%password%\"", "http://api.test/start?key=****")]
    [Arguments("Url=\"http://api.test/start\"", "http://api.test/end?echo=" + Password)]
    public async Task WhatIsKeptOfTheUrl_IsTheStepsOwn_WhenItHeldASecret(string request, string kept)
    {
        await Redirecting((Start, 307, $"/end?echo={Password}"), ($"{Start}?key={Password}", 307, $"/end?echo={Password}"));

        var answer = await Follows($"http.request({request}, Unsigned=true)");

        await Assert.That(answer.Properties["Url"]?.ToString()).IsEqualTo(kept);
        if (!kept.Contains(Password)) await Keeps(answer, Password);
    }

    // a save to a url: its client keeps a POST's body on 301 and 302 too
    [Test]
    [Arguments(301, false)]
    [Arguments(302, false)]
    [Arguments(307, false)]
    [Arguments(308, false)]
    [Arguments(303, true)]
    public async Task ASaveToAUrl_ThatRedirectsToAnother_NeverSendsTheSecretThere(int status, bool follows)
    {
        using var named = new HttpTestServer();
        using var other = new HttpTestServer();
        var end = other.MapStoredBody("theirs"u8.ToArray());
        var start = named.MapRedirect(status, end + "?echo=" + Password);
        App.TestIdentity();
        await Secret("password");
        foreach (var url in new[] { start, end + "?echo=" + Password })
            await App.Give(global::app.type.item.path.@this.Resolve(url, Ctx), global::app.type.item.path.verb.read, global::app.type.item.path.verb.write);

        var result = await Run($"file.save(Path=\"{start}\", Value=%password%)");

        await Assert.That(result.Success).IsEqualTo(follows).Because(Why(result));
        await Assert.That(other.Requests.Count).IsEqualTo(follows ? 1 : 0);
        await Assert.That(other.Requests.Sum(request => request.BodyLength)).IsEqualTo(0);
        if (follows) return;
        await StopsKeeping(result);
        await Assert.That(result.Error!.Key).IsEqualTo("SecretRedirected");
        await Assert.That(result.Error.Message).Contains(other.BaseAddress.GetLeftPart(UriPartial.Authority) + ",");
    }

    [Test]
    [Arguments("%password%", true)]
    [Arguments("\"no secret\"", false)]
    public async Task ASaveToAUrl_IsSentAgain_AtItsOwnOrigin_OrWithNoSecret(string value, bool isSameOrigin)
    {
        using var named = new HttpTestServer();
        using var other = new HttpTestServer();
        var end = (isSameOrigin ? named : other).NewResourceUrl();
        var start = named.MapRedirect(302, end);
        App.TestIdentity();
        await Secret("password");
        foreach (var url in new[] { start, end })
            await App.Give(global::app.type.item.path.@this.Resolve(url, Ctx), global::app.type.item.path.verb.read, global::app.type.item.path.verb.write);

        var result = await Run($"file.save(Path=\"{start}\", Value={value})");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        using var client = new HttpClient();
        await Assert.That(await client.GetStringAsync(end)).IsEqualTo(isSameOrigin ? Password : "no secret");
    }

    [Test]
    public async Task ASaveRedirected_ToWhereNothingAnswers_NamesOnlyTheOrigin()
    {
        using var named = new HttpTestServer();
        var end = "http://127.0.0.1:1/end?echo=" + Password;
        var start = named.MapRedirect(303, end);
        App.TestIdentity();
        await Secret("password");
        foreach (var url in new[] { start, end })
            await App.Give(global::app.type.item.path.@this.Resolve(url, Ctx), global::app.type.item.path.verb.read, global::app.type.item.path.verb.write);

        var result = await Run($"file.save(Path=\"{start}\", Value=%password%)");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Key).IsEqualTo("NetworkError").Because(Why(result));
        await Assert.That(result.Error.Message).Contains("http://127.0.0.1:1");
    }

    // an upload that reports its progress sends its content again as any other
    [Test]
    public async Task AnUploadWithProgress_IsSentAgainWhole()
    {
        using var server = new HttpTestServer();
        var end = server.NewResourceUrl();
        var action = new upload(Ctx)
        {
            Url = (global::app.type.item.text.@this)server.MapRedirect(307, end),
            Content = new global::app.data.@this("", "all of it", context: Ctx),
            As = (global::app.type.item.choice.@this<ContentAs>)ContentAs.Text,
            Unsigned = (global::app.type.item.@bool.@this)true,
            OnProgress = global::PLang.Tests.Shared.Make.Call(Ctx, "Progressed"),
        };

        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        using var client = new HttpClient();
        await Assert.That(await client.GetStringAsync(end)).IsEqualTo("all of it");
    }
}
