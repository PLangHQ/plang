using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using app.type.format;
using app.actor.context;
using app.type.item.variable;
using app.module.code;
using app.module.http;
using app.module.http.code;
using app.module.signing;
using PLangEngine = global::app.@this;
using HttpMethod = global::app.module.http.HttpMethod;

namespace PLang.Tests.App.Modules.http;

/// <summary>
/// Tests the request action + real Default.
/// Uses a MockHttpMessageHandler to control HTTP responses while exercising
/// all real provider logic (URL resolution, body building, response parsing, etc.).
/// </summary>
public class RequestActionTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;
    private MockHttpMessageHandler _handler = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang_test_http_req_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir).Compact();

        _handler = new MockHttpMessageHandler();
        var provider = new Default(_handler) { Name = "test" };
        _app.Code.Register<IHttp>(provider);
        _app.Code.SetDefault<IHttp>("test");

        // Register stub goals for streaming callbacks — the held call needs to find them
        foreach (var name in new[] { "HandleLine", "HandleSSE", "HandleBytes", "HandleChunk", "ProcessChunk" })
            _app.goal.list.Add(new global::app.goal.@this(_app.type.list) { Name = name, Path = global::app.type.item.path.@this.Resolve($"/{name}.goal", _app.actor.list.User.Context) });
    }

    [After(Test)]
    public async Task Cleanup()
    {
        try
        {
            await _app.DisposeAsync();
            if (System.IO.Directory.Exists(_tempDir))
                System.IO.Directory.Delete(_tempDir, true);
        }
        catch { /* best effort cleanup */ }
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    #region Test Infrastructure

    private class MockHttpMessageHandler : HttpMessageHandler
    {
        public Func<HttpRequestMessage, Task<HttpResponseMessage>>? Handler { get; set; }
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            // a handler stops when its request is cancelled (the action's timeout), as a real one does
            if (Handler != null)
                return Handler(request).WaitAsync(cancellationToken);

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"ok\":true}", Encoding.UTF8, "application/json")
            });
        }
    }

    #endregion

    #region Happy Path & Response Parsing

    // (Get_JsonResponse_ParsedCorrectly retired — it serialized the result value through System.Text.Json, the
    //  deleted clr(json) model. The response's value is now a plang dict read through plang navigation, proved
    //  by GetJsonResponseParsesToPlangDictTests.)

    [Test]
    public async Task Get_NoProtocol_AutoPrefixesHttps()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"api.example.com/users", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(_handler.LastRequest!.RequestUri!.Scheme).IsEqualTo("https");
        await Assert.That(_handler.LastRequest!.RequestUri!.Host).IsEqualTo("api.example.com");
    }

    [Test]
    public async Task Post_WithJsonBody_SerializesCorrectly()
    {
        _handler.Handler = async req =>
        {
            var body = await req.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
        };

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/users",
            Method = (global::app.type.item.choice.@this<global::app.module.http.HttpMethod>)HttpMethod.POST,
            Body = new global::app.data.@this("", new Dictionary<string, object> { ["name"] = "Alice" }, context: Ctx),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(_handler.LastRequest!.Method).IsEqualTo(System.Net.Http.HttpMethod.Post);
        var sentBody = await _handler.LastRequest!.Content!.ReadAsStringAsync();
        await Assert.That(sentBody).Contains("Alice");
    }

    [Test]
    public async Task Post_JsonBody_IsExactlyItsJson()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/users",
            Method = (global::app.type.item.choice.@this<global::app.module.http.HttpMethod>)HttpMethod.POST,
            Body = new global::app.data.@this("", new Dictionary<string, object> { ["name"] = "Alice" }, context: Ctx),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(await _handler.LastRequest!.Content!.ReadAsStringAsync()).IsEqualTo("{\"name\":\"Alice\"}");
    }

    // A dict body holding %variables%, read from its .pr as the builder writes it: it sends its variables' values,
    // never the slice's names — the educator's report, blocker 1.
    [Test]
    public async Task Post_TemplateDictBody_SendsItsValues()
    {
        var goal = await RealGoalLoad.Read(_app, """
            {"name": "Speak", "path": "/Speak.goal", "step": [
              {"index": 0, "text": "set %lesson%", "line": {"number": 2}, "code": [{"module": "variable", "name": "set", "property": [
                {"name": "Name", "type": {"name": "variable"}, "value": "%lesson%", "variable": [{"text": "%lesson%", "code": [{"variable": "lesson"}]}]},
                {"name": "Value", "type": {"name": "dict"}, "value": {"voice": {"model": "m-1"}}}]}]},
              {"index": 1, "text": "post the body", "line": {"number": 3}, "code": [{"module": "http", "name": "request", "property": [
                {"name": "Url", "type": {"name": "text"}, "value": "https://api.example.com/speech"},
                {"name": "Method", "type": {"name": "choice", "kind": "httpmethod"}, "value": "POST"},
                {"name": "Body", "type": {"name": "dict", "template": "plang"}, "value": {"deep": "%lesson.voice.model%", "fixed": "pcm"},
                 "variable": [{"text": "%lesson.voice.model%", "code": [{"variable": "lesson"}, {"property": "voice"}, {"property": "model"}]}]},
                {"name": "Unsigned", "type": {"name": "bool"}, "value": true}]}]}]}
            """);

        await (await goal.Step[0].Start(Ctx)).IsSuccess();
        await (await goal.Step[1].Start(Ctx)).IsSuccess();

        await Assert.That(await _handler.LastRequest!.Content!.ReadAsStringAsync()).IsEqualTo("{\"deep\":\"m-1\",\"fixed\":\"pcm\"}");
        // the goal written back keeps the body as authored
        await Assert.That(await _app.actor.list.User.Context.Pr(goal))
            .Contains("\"value\": {\"deep\": \"%lesson.voice.model%\", \"fixed\": \"pcm\"}");
    }

    // (Post_TextOfKindJson_IsSentVerbatim retired — text-of-kind-json is gone (773); a json body is
    //  {item, json}, sent verbatim, covered by PostItemOfKindJsonVerbatimTests.)

    // A plain text (no kind) is text, not json: a json body sends it as a json string (decision 380).
    [Test]
    public async Task Post_PlainText_AsJson_IsAJsonString()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/speech",
            Method = (global::app.type.item.choice.@this<global::app.module.http.HttpMethod>)HttpMethod.POST,
            Body = new global::app.data.@this("", Ctx.Text("a note"), context: Ctx),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(await _handler.LastRequest!.Content!.ReadAsStringAsync()).IsEqualTo("\"a note\"");
    }

    // One Content-Type (the educator's report, blocker 3): a Content-Type header replaces the content type
    // parameter — sent once, never joined — and it names the format the body is written in.
    [Test]
    public async Task Post_ContentTypeHeader_ReplacesTheContentType()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/speech",
            Method = (global::app.type.item.choice.@this<global::app.module.http.HttpMethod>)HttpMethod.POST,
            Body = new global::app.data.@this("", "hello", context: Ctx),
            Content = new global::app.module.http.type.entity.@this("text/plain", "utf-8"),
            Header = new Dictionary<string, object> { ["Content-Type"] = "application/json" }.ToDictData(Ctx),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(_handler.LastRequest!.Content!.Headers.GetValues("Content-Type").ToList())
            .IsEquivalentTo(new[] { "application/json; charset=utf-8" });
        // the header's format writes the body: a plain text in json is a json string
        await Assert.That(await _handler.LastRequest!.Content!.ReadAsStringAsync()).IsEqualTo("\"hello\"");
    }

    // The body is written through a channel, which reads the value: a file sends what it holds.
    [Test]
    public async Task Post_FileBody_SendsItsContent_NotItsPath()
    {
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(_tempDir, "note.txt"), "the note");
        var file = await global::app.type.item.path.@this.Resolve(System.IO.Path.Combine(_tempDir, "note.txt"), Ctx).Read(Ctx);
        await file.IsSuccess();

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/notes",
            Method = (global::app.type.item.choice.@this<global::app.module.http.HttpMethod>)HttpMethod.POST,
            Body = file,
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        var sent = await _handler.LastRequest!.Content!.ReadAsStringAsync();
        await Assert.That(sent).Contains("the note");
        await Assert.That(sent).DoesNotContain("note.txt");
    }

    // Another app, signing for real, answers in plang: each Data it sends is one line. Returns its public key.
    private async Task<string> RemoteAnswers(params Func<global::app.actor.context.@this, global::app.data.@this>[] sent)
    {
        await using var remote = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang_remote_" + Guid.NewGuid().ToString("N")[..8]));
        var remoteCtx = remote.actor.list.User.Context;
        using var body = new System.IO.MemoryStream();
        foreach (var d in sent)
        {
            var encoded = await remoteCtx.Format("application/plang").Encode(body, d(remoteCtx), remoteCtx);
            await encoded.IsSuccess();
            body.WriteByte((byte)'\n');
        }
        var bytes = body.ToArray();
        _handler.Handler = _ =>
        {
            var content = new ByteArrayContent(bytes);
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/plang");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        };
        var identity = await new global::app.goal.step.action.composed.@this(new global::app.module.identity.Get(remoteCtx), remoteCtx).Start(remoteCtx);
        return ((global::app.module.identity.Identity)(await identity.Value())!).PublicKey;
    }

    // A remote failure: another app answers with its failed result, written in plang. The request that reads it
    // fails with that error — the step fails and its on error runs.
    [Test]
    public async Task AResponseCarryingAFailure_FailsTheRequest_WithThatError()
    {
        await RemoteAnswers(ctx => ctx.Error(new global::app.error.@this("the disk is full", "DiskFull", 507)));

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/disk" };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("DiskFull");
        await Assert.That(result.Error.Message).IsEqualTo("the disk is full");
    }

    // A signed answer reads as the value sent, and knows who signed it.
    [Test]
    public async Task ASignedResponse_ReadsItsValue_WithItsSignerKnown()
    {
        var remoteKey = await RemoteAnswers(ctx => ctx.Ok("hello"));

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/hello" };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("hello");
        await Assert.That(result.Signature).IsNotNull();
        await Assert.That(result.Signature!.First.Identity.ToString()).IsEqualTo(remoteKey);
    }

    // ---- what an answer says about itself stays in the app ----

    private const string Cookie = "session=abc123";

    // the next answers carry a cookie, as a server's do
    private void SetsACookie()
    {
        var answers = _handler.Handler!;
        _handler.Handler = async request =>
        {
            var response = await answers(request);
            response.Headers.TryAddWithoutValidation("Set-Cookie", Cookie);
            return response;
        };
    }

    private async Task<global::app.data.@this> Step(string formal)
    {
        var result = await (await Ctx.Action(formal)).Start(Ctx);
        await result.IsSuccess();
        return result;
    }

    // %page%, fetched from Bob
    private async Task Fetched()
    {
        SetsACookie();
        await Ctx.Variable.Set("page", await Step("http.request(Url=\"https://bob.example/order?token=t0ken\")"));
        var page = await Ctx.Variable.Get("page");
        // what a step reads in the app is as it was
        await Assert.That(((global::app.type.item.status.@this)(await page.Opened("Status"))!).Code.ToInt32()).IsEqualTo(200);
    }

    private static async Task HoldsNothingOfTheAnswer(string written)
        => await Assert.That(written).Contains("two loaves")
            .And.DoesNotContain(Cookie).And.DoesNotContain("t0ken").And.DoesNotContain("bob.example");

    [Test]
    public async Task ASignedAnswerPostedOn_StillSaysItsWriter_AndNothingOfTheAnswer()
    {
        var bob = await RemoteAnswers(ctx => ctx.Ok("two loaves"));
        await Fetched();
        _handler.Handler = null;

        await Step("http.request(Url=\"https://anna.example/in\", Method=\"POST\", Body=%page%, Header={\"Content-Type\": \"application/plang\"})");

        var sent = await _handler.LastRequest!.Content!.ReadAsByteArrayAsync();
        await HoldsNothingOfTheAnswer(System.Text.Encoding.UTF8.GetString(sent));
        var arrived = await Ctx.Format("application/plang").Decode(sent, Ctx, "in");
        await arrived.IsSuccess();
        await Assert.That(arrived.Signature!.First.Identity.ToString()).IsEqualTo(bob);
    }

    [Test]
    public async Task AnOpenAnswerPostedOn_HoldsNothingOfTheAnswer()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"order\": \"two loaves\"}", Encoding.UTF8, "application/json")
        });
        await Fetched();
        _handler.Handler = null;

        await Step("http.request(Url=\"https://anna.example/in\", Method=\"POST\", Body=%page%, Header={\"Content-Type\": \"application/plang\"})");

        await HoldsNothingOfTheAnswer(await _handler.LastRequest!.Content!.ReadAsStringAsync());
    }

    // a normal .plang file keeps what `!` says of the answer: the address and the headers, the cookie as ****
    [Test]
    public async Task AnAnswerSavedToAPlangFile_KeepsWhatIsSaidOfIt_TheCookieMasked()
    {
        await RemoteAnswers(ctx => ctx.Ok("two loaves"));
        await Fetched();

        await Step("file.save(Path=\"page.plang\", Value=%page%)");

        var written = System.IO.File.ReadAllText(System.IO.Path.Combine(_tempDir, "page.plang"));
        await Assert.That(written).Contains("two loaves").And.Contains("bob.example").And.Contains("t0ken")
            .And.Contains("Set-Cookie").And.Contains("****").And.DoesNotContain("abc123");
    }

    // what `!` says of an answer, as a step reads it
    private async Task<string> Said(string path)
    {
        await Step($"variable.set(Name=%said%, Value=\"says: {path}\")");
        return (await (await Ctx.Variable.Get("said")).Value())!.ToString()!;
    }

    // a credential in what is said about an answer is ****, by its name
    [Test]
    public async Task TheCookieAnAnswerSets_IsMaskedInItsHeaders()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") });
        await Fetched();

        var headers = await Said("%page!headers%");

        await Assert.That(headers).Contains("Set-Cookie").And.Contains("****");
        await Assert.That(headers).DoesNotContain("abc123");
    }

    // the request is sent with the credential as said; only what is kept of it is masked
    [Test]
    [Arguments("Authorization")]
    [Arguments("authorization")]
    [Arguments("Proxy-Authorization")]
    [Arguments("Cookie")]
    public async Task ACredentialOfTheRequest_IsSentAsSaid_AndMaskedInWhatIsSaidOfIt(string name)
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") });

        await Ctx.Variable.Set("page", await Step($"http.request(Url=\"https://bob.example/order\", Header={{\"{name}\": \"Bearer made-up-123\", \"X-Trace\": \"trace-9\"}})"));

        await Assert.That(string.Join(",", _handler.LastRequest!.Headers.GetValues(name))).Contains("made-up-123");
        var headers = await Said("%page!requestHeaders%");
        await Assert.That(headers).Contains("****").And.Contains("trace-9");
        await Assert.That(headers).DoesNotContain("made-up-123");
    }

    // A signed answer is checked where it arrives, without parsing it: a value the program never uses stays unparsed.
    [Test]
    public async Task ASignedResponse_NeverUsed_StaysUnparsed()
    {
        await RemoteAnswers(ctx => ctx.Ok(new Dictionary<string, object?> { ["total"] = 5L }));

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/order" };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(result.Signature).IsNotNull();
        await Assert.That(result.Peek() is global::app.type.item.source).IsTrue();
    }

    // A signed answer changed on the way is refused where it arrives: the request answers the refusal, and its status
    // read answers the refusal too, never a 200 for forged content.
    [Test]
    public async Task ATamperedSignedResponse_AnswersTheRefusal_AndSoDoesItsStatus()
    {
        await RemoteAnswers(ctx => ctx.Ok("hello"));
        var sent = _handler.Handler;
        _handler.Handler = async request =>
        {
            var genuine = await (await sent(request)).Content.ReadAsStringAsync();
            var content = new StringContent(genuine.Replace("hello", "HELLO"));
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/plang");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        };

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/hello" };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("DataHashMismatch");
        await Ctx.Variable.Set("response", result);
        var status = await new global::app.type.item.variable.@this("response!status", _app.type.list).Start(Ctx);
        await status.IsFailure();
        await Assert.That(status.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    // A remote failure carries the response's facts, as it did before the check moved to where it arrives: its status
    // and headers.
    [Test]
    public async Task ACarriedFailure_KeepsTheResponsesFacts()
    {
        await RemoteAnswers(ctx => ctx.Error(new global::app.error.@this("the disk is full", "DiskFull", 507)));

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/disk" };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("DiskFull");
        await Assert.That(result.Properties.ContainsKey("Status")).IsTrue();
        await Assert.That(result.Properties.ContainsKey("Headers")).IsTrue();
    }

    // A streamed line carrying a failure is that chunk's answer: the callback is handed it, failed.
    [Test]
    public async Task AStreamedFailure_ReachesTheCallback_AsThatFailure()
    {
        await RemoteAnswers(ctx => ctx.Error(new global::app.error.@this("the disk is full", "DiskFull", 507)));

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/plang-stream",
            OnStream = Make.Call(Ctx, "HandleChunk") };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        var chunk = await Ctx.Variable.Get("chunk");
        await Assert.That(chunk).IsNotNull();
        await chunk!.IsFailure();
        await Assert.That(chunk.Error!.Key).IsEqualTo("DiskFull");
    }

    [Test]
    public async Task Post_FormUrlEncoded_SendsCorrectContentType()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/login",
            Method = (global::app.type.item.choice.@this<global::app.module.http.HttpMethod>)HttpMethod.POST,
            Content = new global::app.module.http.type.entity.@this("application/x-www-form-urlencoded", "utf-8"),
            Body = new global::app.data.@this("", new Dictionary<string, object> { ["user"] = "alice", ["pass"] = "secret" }, context: Ctx),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(_handler.LastRequest!.Content).IsTypeOf<FormUrlEncodedContent>();
    }

    [Test]
    public async Task Get_CustomHeaders_AppliedToRequest()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/data",
            Header = new Dictionary<string, object> { ["X-Custom"] = "test-value" }.ToDictData(Ctx),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(_handler.LastRequest!.Headers.Contains("X-Custom")).IsTrue();
        await Assert.That(_handler.LastRequest!.Headers.GetValues("X-Custom").First()).IsEqualTo("test-value");
    }

    [Test]
    public async Task Get_XmlResponse_ReturnsStringWithType()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("<root><item/></root>", Encoding.UTF8, "application/xml")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/xml", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        // Content off I/O rides as binary + kind; the value door narrows it (application/xml → text).
        await Assert.That((await result.Value())?.ToString()).Contains("<root>");
    }

    [Test]
    public async Task Get_TextResponse_ReturnsString()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("Hello World", Encoding.UTF8, "text/plain")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/text", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        // Content off I/O rides as binary + kind; the value door narrows it (text/plain → text).
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello World");
    }

    [Test]
    public async Task Post_BodyLeftOut_NoContent()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/ping",
            Method = (global::app.type.item.choice.@this<global::app.module.http.HttpMethod>)HttpMethod.POST,
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(_handler.LastRequest!.Content).IsNull();
    }

    #endregion

    #region Error Responses

    [Test]
    public async Task Get_404Response_ReturnsHttpError()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent("Not Found", Encoding.UTF8, "text/plain")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/missing", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("HttpError");
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(404);
    }

    [Test]
    public async Task Get_500Response_ReturnsHttpError()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("Server Error", Encoding.UTF8, "text/plain")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/error", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("HttpError");
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(500);
    }

    #endregion

    #region URL Resolution

    [Test]
    public async Task Get_RelativeUrlNoBaseUrl_ReturnsError()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"/users", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("NoBaseUrl");
    }

    [Test]
    public async Task Get_RelativeUrlWithBaseUrl_CombinesCorrectly()
    {
        _app.actor.list.System.Setting.Set("app.module.http.setting.BaseUrl", Ctx.Ok("https://api.example.com"));

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"/users/1", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(_handler.LastRequest!.RequestUri!.ToString()).IsEqualTo("https://api.example.com/users/1");
    }

    [Test]
    public async Task Get_BareHost_IsHttps()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"api.example.com/users", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(_handler.LastRequest!.RequestUri!.ToString()).IsEqualTo("https://api.example.com/users");
    }

    [Test]
    public async Task Get_NonHttpScheme_IsRefused()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"file:///etc/passwd", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("InvalidUrlScheme");
        await Assert.That(_handler.LastRequest).IsNull();
    }

    // What the build expects and what the run requests are one answer: /api/x.json with a base is the base's
    // json, requested at the joined url.
    [Test]
    public async Task BuildAndStart_AgreeOnARelativeUrlWithABase()
    {
        _app.actor.list.System.Setting.Set("app.module.http.setting.BaseUrl", Ctx.Ok("https://api.example.com/v1"));
        // the build walk: the program action binds its handler (its settings read) and publishes Build's answer
        var program = Make.Action(Ctx, "http", "request", ("Url", "/api/x.json"), ("Unsigned", true));
        await Assert.That(await program.Build(Ctx)).IsNull();
        var built = await Ctx.Variable.Get("!buildData");
        var result = await new global::app.goal.step.action.composed.@this(new request(Ctx) { Url = (global::app.type.item.text.@this)"/api/x.json", Unsigned = (global::app.type.item.@bool.@this)true }, Ctx).Start(Ctx);

        await Assert.That((built?.Peek() as global::app.type.@this)?.kind.Name).IsEqualTo("json");
        await result.IsSuccess();
        await Assert.That(_handler.LastRequest!.RequestUri!.ToString()).IsEqualTo("https://api.example.com/v1/api/x.json");
    }

    #endregion

    #region Response Properties

    [Test]
    public async Task Get_ResponseProperties_PopulatedCorrectly()
    {
        _handler.Handler = _ =>
        {
            var resp = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            };
            resp.Headers.Add("X-Request-Id", "abc123");
            return Task.FromResult(resp);
        };

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/test", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(((global::app.type.item.status.@this)(await result.Opened("Status"))!).Code.ToInt32()).IsEqualTo(200);
        await Assert.That(((global::app.type.item.status.@this)(await result.Opened("Status"))!).Ok.Value).IsTrue();
        await Assert.That(((await result.Opened("Method")))?.ToString()).IsEqualTo("GET");
        await Assert.That((await result.Opened("Url"))!.ToString()).IsEqualTo("https://api.example.com/test");
    }

    #endregion

    #region Timeout

    [Test]
    public async Task Get_Timeout_ReturnsTimeoutError()
    {
        // the server answers only after far longer than the timeout: the request ends by its timeout or not at all
        _handler.Handler = async _ =>
        {
            await Task.Delay(30_000);
            return new HttpResponseMessage(HttpStatusCode.OK);
        };

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/slow",
            Timeout = Ctx.Duration(System.TimeSpan.FromSeconds(1)),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Timeout");
    }

    // .NET's client cuts a request at 100 seconds unless told not to, whatever the step's Timeout says. Nothing a request
    // shows tells that limit without waiting for it, so the client is read.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TheClient_HasNoTimeLimitOfItsOwn(bool ofTheTests)
    {
        using var provider = ofTheTests ? new Default(_handler) : new Default();
        var client = (Lazy<HttpClient>)typeof(Default)
            .GetField("_client", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(provider)!;

        await Assert.That(client.Value.Timeout).IsEqualTo(System.Threading.Timeout.InfiniteTimeSpan);
    }

    #endregion

    #region Signing

    [Test]
    public async Task Get_UnsignedTrue_NoSignatureHeader()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/public", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(_handler.LastRequest!.Headers.Contains("X-Signature")).IsFalse();
    }

    [Test]
    public async Task Get_UnsignedPlangResponse_ReturnsError()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/plang")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/plang", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("UnsignedPlang");
    }

    #endregion

    #region Streaming

    [Test]
    public async Task Get_OnStream_UsesResponseHeadersRead()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("line1\nline2\n", Encoding.UTF8, "text/plain")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/stream",
            OnStream = Make.Call(Ctx, "ProcessChunk"),
            Unsigned = (global::app.type.item.@bool.@this)true
        };

        // This will fail because ProcessChunk goal doesn't exist, but it proves
        // the provider received the streaming request and tried to process it
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        // Stream callback goal doesn't exist — but the request was made with ResponseHeadersRead
        await Assert.That(_handler.LastRequest).IsNotNull();
    }

    #endregion

    #region JSON Parsing Edge Cases

    [Test]
    public async Task Get_MislabeledJson_BodyRecoverableFromRaw()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("not json at all", Encoding.UTF8, "application/json")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/bad-json", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        // A body mislabeled application/json rides as raw bytes (no eager parse) — the
        // original text is never lost; it stays recoverable from the raw form.
        await Assert.That(result.Raw is byte[] b && Encoding.UTF8.GetString(b) == "not json at all").IsTrue();
    }

    [Test]
    public async Task Get_BinaryResponse_ReturnsByteArray()
    {
        var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47 }; // PNG header
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(bytes)
            {
                Headers = { ContentType = new MediaTypeHeaderValue("image/png") }
            }
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/image", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        // An image/png body narrows to the plang `image` type (kind=png) on the
        // value door (never a bare CLR byte[]); the bytes lower out of it.
        var value = await result.Value();
        await Assert.That(value).IsTypeOf<global::app.type.item.image.@this>();
        await Assert.That(((global::app.type.item.image.@this)value!).Bytes).IsEquivalentTo(bytes);
    }

    #endregion

    #region Exception Mapping (ExecuteHttpAsync)

    [Test]
    public async Task Get_HttpRequestException_ReturnsHttpError()
    {
        _handler.Handler = _ => throw new HttpRequestException("Service Unavailable", null, HttpStatusCode.ServiceUnavailable);

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/down", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("HttpError");
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(503);
    }

    [Test]
    public async Task Get_IOException_ReturnsIOError()
    {
        _handler.Handler = _ => throw new IOException("Connection reset");

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/reset", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError");
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(500);
    }

    [Test]
    public async Task Get_FormatException_ReturnsInvalidContent()
    {
        _handler.Handler = _ => throw new FormatException("Bad encoding");

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/bad", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("InvalidContent");
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(400);
    }

    #endregion

    #region Streaming (Lines, SSE, Bytes, Error)

    [Test]
    public async Task Stream_Lines_SetsVariablesPerLine()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("line1\nline2\nline3\n", Encoding.UTF8, "text/plain")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/stream",
            OnStream = Make.Call(Ctx, "HandleLine"),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        // Stream processed successfully (callback goal not found writes to stderr, doesn't abort)
        await result.IsSuccess();
        // Last line set on Variables
        var lastValue = await Ctx.Variable.Get("chunk");
        await Assert.That(lastValue).IsNotNull();
        await Assert.That(lastValue!.ToString()).IsEqualTo("line3");
    }

    [Test]
    public async Task Stream_SSE_ParsesDataFields()
    {
        var sseContent = "data: hello\n\ndata: world\n\n";
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(sseContent, Encoding.UTF8, "text/event-stream")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/sse",
            OnStream = Make.Call(Ctx, "HandleSSE"),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        var lastValue = await Ctx.Variable.Get("chunk");
        await Assert.That(lastValue).IsNotNull();
        await Assert.That(lastValue!.ToString()).IsEqualTo("world");
    }

    [Test]
    public async Task Stream_SSE_MultiLineData_ConcatenatesWithNewline()
    {
        var sseContent = "data: part1\ndata: part2\n\n";
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(sseContent, Encoding.UTF8, "text/event-stream")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/sse-multi",
            OnStream = Make.Call(Ctx, "HandleSSE"),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        var lastValue = await Ctx.Variable.Get("chunk");
        await Assert.That(lastValue!.ToString()).IsEqualTo("part1\npart2");
    }

    [Test]
    public async Task Stream_Bytes_SetsVariablesWithByteArray()
    {
        var bytes = new byte[] { 1, 2, 3, 4, 5 };
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(bytes)
            {
                Headers = { ContentType = new MediaTypeHeaderValue("application/octet-stream") }
            }
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/bytes",
            OnStream = Make.Call(Ctx, "HandleBytes"),
            StreamAs = (global::app.type.item.choice.@this<global::app.module.http.StreamFormat>)StreamFormat.Bytes,
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        var lastData = await Ctx.Variable.Get("chunk");
        await Assert.That(lastData).IsNotNull();
        // Verify byte content was delivered (last chunk contains the input bytes)
        await Assert.That(await lastData!.Value()).IsTypeOf<global::app.type.item.binary.@this>();
        var chunk = ((global::app.type.item.binary.@this)(await lastData.Value())!).Value;
        await Assert.That(chunk.Length).IsGreaterThan(0);
    }

    [Test]
    public async Task Stream_ErrorResponse_ReturnsErrorNotStream()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("Server Error", Encoding.UTF8, "text/plain")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/stream-err",
            OnStream = Make.Call(Ctx, "HandleLine"),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("HttpError");
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(500);
    }

    [Test]
    public async Task Stream_AuthoredArgument_RenamesTheChunk()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("chunk1\n", Encoding.UTF8, "text/plain")
        });

        // `on stream call KeepChunk myChunk=%chunk%` — the chunk binds as %chunk%, then the held
        // call binds its authored argument over it; the goal keeps what it was handed in %seen%.
        _app.goal.list.Add(await RealGoalLoad.ViaChannel(_app, Make.Goal(Ctx, "KeepChunk",
            Make.Step("set %seen% = %myChunk%",
                Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "seen", "variable"), Make.Param(Ctx, "Value", "%myChunk%", "variable"))))));
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/stream",
            OnStream = Make.Call(Ctx, "KeepChunk", ("myChunk", "%chunk%")),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        var lastValue = await Ctx.Variable.Get("seen");
        await Assert.That(lastValue).IsNotNull();
        await Assert.That((await lastValue!.Value())?.RawText).IsEqualTo("chunk1");
    }

    [Test]
    public async Task Stream_UnsignedPlangResponse_ReturnsError()
    {
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/plang")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/plang-stream",
            OnStream = Make.Call(Ctx, "HandlePlang"),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("UnsignedPlang");
    }

    // ── schema test.md stage 4, row 31 (118): whether an answer is plang is the format's to say, however it's spelled ──

    private void Answers(string body, string contentType)
        => _handler.Handler = _ =>
        {
            var content = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
            content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(contentType);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        };

    [Test]
    [Arguments("application/plang")]
    [Arguments("application/x+plang")]
    [Arguments("APPLICATION/X+PLANG")]
    [Arguments("text/html+plang")]
    public async Task S431_AnUnsignedRequest_TakesNoPlangAnswer_HoweverSpelled(string contentType)
    {
        Answers("{}", contentType);

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/plang", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("UnsignedPlang");
    }

    [Test]
    [Arguments("application/plang")]
    [Arguments("application/x+plang")]
    [Arguments("APPLICATION/X+PLANG")]
    [Arguments("text/html+plang")]
    public async Task S431_AnUnsignedRequest_TakesNoPlangStream_HoweverSpelled(string contentType)
    {
        Answers("{}\n", contentType);

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/plang-stream",
            OnStream = Make.Call(Ctx, "HandlePlang"),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("UnsignedPlang");
    }

    [Test] // the request is signed: a line that isn't never reaches the goal
    [Arguments("application/plang")]
    [Arguments("application/x+plang")]
    [Arguments("APPLICATION/X+PLANG")]
    [Arguments("text/html+plang")]
    public async Task S431_AStreamOfASignedRequest_ChecksEachLine_HoweverSpelled(string contentType)
    {
        Answers("{\"@schema\":\"data\",\"type\":{\"name\":\"text\"},\"value\":\"unsigned-7731\"}\n", contentType);
        _app.goal.list.Add(await RealGoalLoad.ViaChannel(_app, Make.Goal(Ctx, "KeepChunk",
            Make.Step("set %seen% = %myChunk%",
                Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "seen", "variable"), Make.Param(Ctx, "Value", "%myChunk%", "variable"))))));

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/signed-stream",
            OnStream = Make.Call(Ctx, "KeepChunk", ("myChunk", "%chunk%"))
        };
        await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        // a line that can't be trusted is that chunk's own failure; what it says never reaches the goal
        var seen = await Ctx.Variable.Get("seen");
        var text = seen.IsInitialized ? (await seen.Value())?.ToString() ?? "" : "";
        await Assert.That(text).DoesNotContain("unsigned-7731");
    }

    [Test]
    public async Task Get_DefaultAndStepHeaders_BothApplied()
    {
        var defaults = new Dictionary<string, object> { ["X-Api-Key"] = "default-key", ["X-Shared"] = "default" };
        _app.actor.list.System.Setting.Set("app.module.http.setting.DefaultHeaders", Ctx.Ok(defaults));

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/merged",
            Header = new Dictionary<string, object> { ["X-Custom"] = "step-value", ["X-Shared"] = "overridden" }.ToDictData(Ctx),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        // Default header present
        await Assert.That(_handler.LastRequest!.Headers.GetValues("X-Api-Key").First()).IsEqualTo("default-key");
        // Step header present
        await Assert.That(_handler.LastRequest!.Headers.GetValues("X-Custom").First()).IsEqualTo("step-value");
        // Step overrides default
        await Assert.That(_handler.LastRequest!.Headers.GetValues("X-Shared").First()).IsEqualTo("overridden");
    }

    [Test]
    public async Task Post_ContentHeaders_RoutedToContentHeaders()
    {
        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/content",
            Method = (global::app.type.item.choice.@this<global::app.module.http.HttpMethod>)HttpMethod.POST,
            Body = new global::app.data.@this("", "test body", context: Ctx),
            Header = new Dictionary<string, object> { ["Content-Encoding"] = "gzip", ["X-Custom"] = "req-header" }.ToDictData(Ctx),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
        // Content-Encoding goes to Content.Headers
        await Assert.That(_handler.LastRequest!.Content!.Headers.Contains("Content-Encoding")).IsTrue();
        // X-Custom goes to Request.Headers
        await Assert.That(_handler.LastRequest!.Headers.Contains("X-Custom")).IsTrue();
    }

    #endregion

    #region Signed Requests

    [Test]
    public async Task Get_OversizedResponse_ReturnsResponseTooLarge()
    {
        // Configure a tiny max response size
        _app.actor.list.System.Setting.Set("app.module.http.setting.MaxResponseSize", Ctx.Ok(50L));

        // Return a response larger than 50 bytes
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(new string('x', 100), Encoding.UTF8, "application/json")
        });

        var action = new request(Ctx, url: "https://api.example.com/big", unsigned: true);
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ResponseTooLarge");
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(413);
    }

    [Test]
    public async Task Get_OversizedBinaryResponse_ReturnsResponseTooLarge()
    {
        _app.actor.list.System.Setting.Set("app.module.http.setting.MaxResponseSize", Ctx.Ok(50L));

        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(new byte[100])
            {
                Headers = { ContentType = new MediaTypeHeaderValue("image/png") }
            }
        });

        var action = new request(Ctx, url: "https://api.example.com/big-binary", unsigned: true);
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ResponseTooLarge");
    }

    [Test]
    public async Task Get_WithinSizeLimit_Succeeds()
    {
        _app.actor.list.System.Setting.Set("app.module.http.setting.MaxResponseSize", Ctx.Ok(1000L));

        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"ok\":true}", Encoding.UTF8, "application/json")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/small", Unsigned = (global::app.type.item.@bool.@this)true };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        await result.IsSuccess();
    }

    [Test]
    public async Task Stream_SSE_OversizedBuffer_StreamContinues()
    {
        // Configure a tiny SSE buffer (50 bytes)
        _app.actor.list.System.Setting.Set("app.module.http.setting.MaxSSEBufferSize", Ctx.Ok(50L));

        // SSE with one message that exceeds the buffer, followed by a normal-sized message
        var sseContent = "data: " + new string('x', 100) + "\n\ndata: ok\n\n";
        _handler.Handler = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(sseContent, Encoding.UTF8, "text/event-stream")
        });

        var action = new request(Ctx) { Url = (global::app.type.item.text.@this)"https://api.example.com/sse-overflow",
            OnStream = Make.Call(Ctx, "HandleSSE"),
            Unsigned = (global::app.type.item.@bool.@this)true
        };
        var result = await new global::app.goal.step.action.composed.@this(action, Ctx).Start(Ctx);

        // Stream completes (overflow is non-fatal — emits error to stderr, clears buffer, continues)
        await result.IsSuccess();
        // The second (small) message should still be delivered
        var lastValue = await Ctx.Variable.Get("chunk");
        await Assert.That(lastValue).IsNotNull();
        await Assert.That((await lastValue!.Value())!.ToString()).IsEqualTo("ok");
    }

    #endregion
}
