using PLang.Tests.App.Modules.llm;

namespace PLang.Tests.App.Modules.http;

/// <summary>An address that ends in <c>.plang</c>: what comes from it is the value that was sent, of its own type. The
/// build can't know that type, and a step that keeps the answer isn't told one.</summary>
public class PlangAddressTests : schema.SchemaFixture
{
    private const string Url = "https://service.example/order.plang";

    private async Task Serves(string mime)
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });
        using var bytes = new System.IO.MemoryStream();
        if (mime == "application/json") bytes.Write("{\"total\": 5}"u8);
        else await (await App.type.list.Plang.Encode(bytes, await Ctx.Variable.Get("order"), Ctx, global::app.View.Out)).IsSuccess();
        LlmTestHelper.SetupMockHttp(App).Handler = _ =>
        {
            var content = new System.Net.Http.ByteArrayContent(bytes.ToArray());
            content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(mime);
            return Task.FromResult(new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = content });
        };
    }

    // The step as the build leaves it: what the action says of its answer is the type the capturing step takes.
    private async Task<string> Built(string action)
    {
        var step = await Ctx.Action(action);
        var refused = await step.Build(Ctx);
        await Assert.That(refused).IsNull().Because(refused?.Message ?? "");
        var type = (await Ctx.Variable.Get("!buildData")).Peek() is global::app.type.@this { IsNull: false } its
            ? $", Type={{name: \"{its.Name}\"{(its.kind.IsEmpty ? "" : $", kind: \"{its.kind.Name}\"")}}}" : "";
        return $"{action}; variable.set(Name=%back%, Value=%!data%{type})";
    }

    public static IEnumerable<(string action, string mime)> Asked() =>
        from action in new[] { $"http.request(Url=\"{Url}\")", $"http.upload(Url=\"{Url}\", Content=\"a\")" }
        from mime in new[] { "application/plang", "application/json" }
        select (action, mime);

    [Test]
    [MethodDataSource(nameof(Asked))]
    public async Task AnAnswerFromAPlangAddress_IsTheValueSent(string action, string mime)
    {
        var step = await Built(action);
        await Serves(mime);

        await Succeeds(step);

        await Assert.That(await Text("back.total")).IsEqualTo("5");
        await Assert.That(await Type("back")).IsEqualTo("dict");
    }

    // an extension that does say what comes still does
    [Test]
    public async Task AnAnswerFromAJsonAddress_IsStillToldAtBuild()
        => await Assert.That(await Built("http.request(Url=\"https://service.example/order.json\")")).Contains("json");
}
