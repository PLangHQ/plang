using PLang.Tests.App.Modules.llm;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.http;

/// <summary>schema test.md stage 4, row 24 (109): a refused request keeps the body the service sent under
/// <c>%!error.detail.body%</c>, so a program reads the service's own error.</summary>
public class RefusedBodyTests : NeverSetFixture
{
    private const string Json = """{"detail":{"error_type":"max_tokens_exceeded"}}""";
    private const string Plain = "the service is down";

    private void Refuses(string body, string contentType, System.Net.HttpStatusCode status = System.Net.HttpStatusCode.BadRequest)
        => LlmTestHelper.SetupMockHttp(App).Handler = _ =>
        {
            var content = new System.Net.Http.ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(body));
            content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(contentType);
            return Task.FromResult(new System.Net.Http.HttpResponseMessage(status) { Content = content });
        };

    // the step is refused, and its recovery writes what it reads of the error
    private async Task Request(params (string name, string path)[] read)
    {
        var set = string.Join(", ", read.Select(one => $"variable.set(Name=%{one.name}%, Value={one.path})"));
        var result = await Run($"http.request(Url=\"https://service.example/ask\"); on.error(Recovery=[{set}])");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    [Test]
    public async Task S424_AJsonBody_IsKept_AndAFieldOfItIsRead()
    {
        Refuses(Json, "application/json");

        await Request(("body", "%!error.detail.body%"), ("type", "%!error.detail.body.detail.error_type%"));

        await Assert.That(await Held("body")).Contains("max_tokens_exceeded");
        await Assert.That(await Held("type")).IsEqualTo("max_tokens_exceeded");
    }

    [Test]
    public async Task S424_APlainTextBody_IsKeptAsItIs()
    {
        Refuses(Plain, "text/plain");

        await Request(("body", "%!error.detail.body%"));

        await Assert.That(await Held("body")).IsEqualTo(Plain);
    }

    // ── 30 (115): it is `detail`, a dict ──

    [Test]
    public async Task S430_TheDetail_IsADict_AndDetailsIsntThere()
    {
        Refuses(Json, "application/json");

        var result = await Run("http.request(Url=\"https://service.example/ask\"); on.error(Recovery=["
            + "variable.set(Name=%detail%, Value=%!error.detail%), variable.set(Name=%type%, Value=%detail!type%), "
            + "variable.set(Name=%body%, Value=%!error.detail.body%), "
            + "variable.exists(Name=%!error.details%), variable.set(Name=%old%, Value=%!data%)])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("type")).StartsWith("dict");
        await Assert.That(await Held("body")).Contains("max_tokens_exceeded");
        await Assert.That(await Held("old")).IsEqualTo("false");
    }

    // ── 27 (114): `+json` is json, refused or not ──

    private const string Problem = """{"title":"out of credit","balance":30}""";

    [Test]
    [Arguments("application/problem+json")]
    [Arguments("application/vnd.api+json; charset=utf-8")]
    public async Task S427_PlusJson_ARefusedBodysFieldIsRead(string contentType)
    {
        Refuses(Problem, contentType);

        await Request(("title", "%!error.detail.body.title%"));

        await Assert.That(await Held("title")).IsEqualTo("out of credit");
    }

    [Test]
    [Arguments("application/problem+json")]
    [Arguments("application/vnd.api+json; charset=utf-8")]
    public async Task S427_PlusJson_AGoodBodysFieldIsRead(string contentType)
    {
        Refuses(Problem, contentType, System.Net.HttpStatusCode.OK);

        var result = await Run("http.request(Url=\"https://service.example/ask\"); variable.set(Name=%body%, Value=%!data%)",
            "variable.set(Name=%title%, Value=%body.title%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("title")).IsEqualTo("out of credit");
    }

    [Test] // one a format answers to stays what that says, and one after whose `+` nothing is known stays bytes
    [Arguments("application/geo+json")]
    [Arguments("application/x+nosuch")]
    public async Task S427_ARegisteredOrUnknownPlusType_StaysBytes(string contentType)
    {
        Refuses(Problem, contentType, System.Net.HttpStatusCode.OK);

        var result = await Run("http.request(Url=\"https://service.example/ask\"); variable.set(Name=%body%, Value=%!data%)",
            "variable.set(Name=%type%, Value=%body!type%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("type")).StartsWith("binary");
    }

    // ── 28 (114): a body that isn't what it says stops where it is read ──

    private const string Page = "<html><body>Bad Gateway</body></html>";

    [Test]
    public async Task S428_APageThatSaysJson_TheStepFailsWithItsStatus()
    {
        Refuses(Page, "application/json", System.Net.HttpStatusCode.BadGateway);

        var result = await Run("http.request(Url=\"https://service.example/ask\")");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("HttpError");
        await Assert.That(result.Error.Status.Code.ToInt32()).IsEqualTo(502);
        await Assert.That(result.Error.Message).Contains(Page);
    }

    [Test]
    public async Task S428_APageThatSaysJson_TheHandlerReadsTheMessage()
    {
        Refuses(Page, "application/json", System.Net.HttpStatusCode.BadGateway);

        await Request(("message", "%!error.message%"));

        await Assert.That(await Held("message")).Contains(Page);
    }

    [Test] // a set reads nothing: the body is the text it is, as in a good answer
    public async Task S428_APageThatSaysJson_ItsBodyIsTheTextItIs()
    {
        Refuses(Page, "application/json", System.Net.HttpStatusCode.BadGateway);

        Listen();

        var result = await Run("http.request(Url=\"https://service.example/ask\"); "
            + "on.error(Recovery=[variable.set(Name=%body%, Value=%!error.detail.body%), output.write(Data=%body%)])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains(Page);
    }

    [Test]
    public async Task S428_APageThatSaysJson_AFieldOfIt_StopsThere()
    {
        Refuses(Page, "application/json", System.Net.HttpStatusCode.BadGateway);

        var result = await Run("http.request(Url=\"https://service.example/ask\"); "
            + "on.error(Recovery=[variable.set(Name=%title%, Value=%!error.detail.body.title%)])");

        // the step's error is the 502 still; why its recovery stopped is under it
        await Assert.That(result.Success).IsFalse().Because("the body can't be read as json");
        await Assert.That(result.Error!.list.Select(one => one.Key)).Contains("MaterializeFailed");
        await Assert.That(await IsSet("title")).IsFalse();
    }

    // ── 31 (118): an unsigned request's refused answer takes no plang body either ──

    [Test]
    [Arguments("application/plang")]
    [Arguments("application/x+plang")]
    [Arguments("APPLICATION/X+PLANG")]
    [Arguments("text/html+plang")]
    public async Task S431_AnUnsignedRequestsRefusedPlang_IsTheStatus_ItsBodyNotKept(string contentType)
    {
        Refuses("{}", contentType, System.Net.HttpStatusCode.Forbidden);

        var result = await Run("http.request(Url=\"https://service.example/ask\", Unsigned=true)");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("HttpError");
        await Assert.That(result.Error.Status.Code.ToInt32()).IsEqualTo(403);
        await Assert.That(result.Error.list.Select(one => one.Key)).Contains("UnsignedPlang");

        await Assert.That(await Kept("Unsigned=true")).IsEqualTo("kept:");
    }

    // what `%!error.detail.body%` holds after the refused request; asked of a request that keeps its body, it says it
    private async Task<string?> Kept(string more = "")
    {
        var options = more == "" ? "" : ", " + more;
        await Succeeds($"http.request(Url=\"https://service.example/ask\"{options}); "
            + "on.error(Recovery=[variable.set(Name=%kept%, Value=\"kept:%!error.detail.body%\")])");
        return await Held("kept");
    }

    [Test] // the ask of the two rows above and below does see a body that is kept
    public async Task S431_TheAsk_SaysWhatABodyHolds()
    {
        Refuses(Plain, "text/plain", System.Net.HttpStatusCode.Forbidden);

        await Assert.That(await Kept()).IsEqualTo("kept:" + Plain);
        await Assert.That(await Kept("Unsigned=true")).IsEqualTo("kept:" + Plain);
    }

    // ── 32 (125): a signed request's refused plang body: its text is never the message ──

    private async Task<string> Plang(string how)
    {
        if (how == "unsigned") return """{"@schema":"data","type":{"name":"text"},"value":"marker7731"}""";
        var signed = (await Ctx.Format("application/plang").Serialize(Ctx.Ok("marker7731"), Ctx).Value())!.Clr<string>()!;
        return how == "changed" ? signed.Replace("marker7731", "marker7732") : signed;
    }

    [Test]
    [Arguments("signed")]
    [Arguments("changed")]
    [Arguments("unsigned")]
    public async Task S432_ASignedRequestsRefusedPlang_TheMessageIsTheStatus(string how)
    {
        // each request is answered with one signed for it: the same signed answer twice is a replay, and refused
        LlmTestHelper.SetupMockHttp(App).Handler = async _ =>
        {
            var content = new System.Net.Http.ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(await Plang(how)));
            content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse("application/plang");
            return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.Forbidden) { Content = content };
        };

        var result = await Run("http.request(Url=\"https://service.example/ask\")");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("HttpError");
        await Assert.That(result.Error.Message).IsEqualTo("403 Forbidden");
        if (how == "signed")
        {
            await Request(("body", "%!error.detail.body%"));
            await Assert.That(await Held("body")).Contains("marker7731");
            return;
        }
        // why it couldn't be read
        await Assert.That(result.Error.list).IsNotEmpty();
        await Assert.That(await Kept()).IsEqualTo("kept:");
    }

    private async Task Succeeds(string step)
    {
        var result = await Run(step);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    [Test]
    [Arguments(Json, "application/json")]
    [Arguments(Plain, "text/plain")]
    public async Task S424_TheMessage_IsAsBefore(string body, string contentType)
    {
        Refuses(body, contentType);

        await Request(("message", "%!error.message%"), ("key", "%!error.key%"));

        await Assert.That(await Held("message")).IsEqualTo($"400 Bad Request: {body}");
        await Assert.That(await Held("key")).IsEqualTo("HttpError");
    }
}
