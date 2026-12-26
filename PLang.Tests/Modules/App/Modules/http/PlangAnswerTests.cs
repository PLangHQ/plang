using PLang.Tests.App.Modules.llm;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.http;

/// <summary>An answer is plang's when its format is, however its content type spells it: an unsigned request takes none,
/// good, refused or streamed, and a signed one's is checked, each line of a stream too.</summary>
public class PlangAnswerTests : NeverSetFixture
{
    public static IEnumerable<string> Spelled()
        => ["application/plang", "application/plang+json", "application/x+plang", "APPLICATION/X+PLANG", "text/html+plang"];

    private const string Ask = "http.request(Url=\"https://service.example/ask\"";

    private async Task<string> Signed(string text)
        => (await Ctx.Format("application/plang").Serialize(Ctx.Ok(text), Ctx).Value())!.Clr<string>()!;

    private void Answers(string body, string contentType, System.Net.HttpStatusCode status = System.Net.HttpStatusCode.OK)
        => LlmTestHelper.SetupMockHttp(App).Handler = _ =>
        {
            var content = new System.Net.Http.ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(body));
            content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(contentType);
            return Task.FromResult(new System.Net.Http.HttpResponseMessage(status) { Content = content });
        };

    // Each line reaches the goal as %chunk%.
    private Task<global::app.data.@this> Streamed(bool isUnsigned)
        => new global::app.goal.step.action.composed.@this(new global::app.module.http.request(Ctx)
        {
            Url = (global::app.type.item.text.@this)"https://service.example/ask", OnStream = Make.Call(Ctx, "Keep"),
            Unsigned = (global::app.type.item.@bool.@this)isUnsigned,
        }, Ctx).Start(Ctx);

    [Test]
    [MethodDataSource(nameof(Spelled))]
    public async Task EachLineOfAStream_IsChecked(string contentType)
    {
        Answers(await Signed("hello"), contentType);
        await Assert.That((await Streamed(isUnsigned: false)).Success).IsTrue();
        await Assert.That(await Held("chunk")).IsEqualTo("hello");
    }

    [Test]
    [MethodDataSource(nameof(Spelled))]
    public async Task ALineThatWasChanged_ReachesTheGoalAsWhyItIsRefused(string contentType)
    {
        Answers((await Signed("hello")).Replace("hello", "hullo"), contentType);
        await Streamed(isUnsigned: false);
        var chunk = await Ctx.Variable.Get("chunk");
        await Assert.That(chunk!.Error?.Key).IsEqualTo("DataHashMismatch");
    }

    [Test]
    [MethodDataSource(nameof(Spelled))]
    public async Task AnUnsignedRequest_TakesNone(string contentType)
    {
        Answers(await Signed("hello"), contentType);

        await Assert.That((await Run($"{Ask}, Unsigned=true)")).Error?.Key).IsEqualTo("UnsignedPlang");
        await Assert.That((await Streamed(isUnsigned: true)).Error?.Key).IsEqualTo("UnsignedPlang");
    }

    [Test]
    [MethodDataSource(nameof(Spelled))]
    public async Task ARefusedOne_StaysTheStatus_AndItsBodyIsNotKept(string contentType)
    {
        Answers(await Signed("hello"), contentType, System.Net.HttpStatusCode.Forbidden);

        var error = (await Run($"{Ask}, Unsigned=true)")).Error!;

        await Assert.That(error.Status.Code.ToInt32()).IsEqualTo(403);
        await Assert.That(error.Key).IsEqualTo("HttpError");
        await Assert.That(error.Message).DoesNotContain("hello");
        await Assert.That(error.list.Select(one => one.Key)).Contains("UnsignedPlang");
    }

    [Test]
    [MethodDataSource(nameof(Spelled))]
    public async Task ASignedRequest_ReadsIt(string contentType)
    {
        Answers(await Signed("hello"), contentType);
        var result = await Run($"{Ask})", "variable.set(Name=%body%, Value=%!data%)");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("body")).IsEqualTo("hello");
    }

    [Test]
    [MethodDataSource(nameof(Spelled))]
    public async Task OneThatWasChanged_IsRefused(string contentType)
    {
        Answers((await Signed("hello")).Replace("hello", "hullo"), contentType);

        await Assert.That((await Run($"{Ask})")).Error?.Key).IsEqualTo("DataHashMismatch");
    }
}
