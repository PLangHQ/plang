using PLang.Tests.App.Modules.llm;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.http;

/// <summary>schema test.md stage 4, row 24 (109): a refused request keeps the body the service sent under
/// <c>%!error.details.body%</c>, so a program reads the service's own error.</summary>
public class RefusedBodyTests : NeverSetFixture
{
    private const string Json = """{"detail":{"error_type":"max_tokens_exceeded"}}""";
    private const string Plain = "the service is down";

    private void Refuses(string body, string contentType)
        => LlmTestHelper.SetupMockHttp(App).Handler = _ => Task.FromResult(
            new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.BadRequest)
            {
                Content = new System.Net.Http.StringContent(body, System.Text.Encoding.UTF8, contentType)
            });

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

        await Request(("body", "%!error.details.body%"), ("type", "%!error.details.body.detail.error_type%"));

        await Assert.That(await Held("body")).Contains("max_tokens_exceeded");
        await Assert.That(await Held("type")).IsEqualTo("max_tokens_exceeded");
    }

    [Test]
    public async Task S424_APlainTextBody_IsKeptAsItIs()
    {
        Refuses(Plain, "text/plain");

        await Request(("body", "%!error.details.body%"));

        await Assert.That(await Held("body")).IsEqualTo(Plain);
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
