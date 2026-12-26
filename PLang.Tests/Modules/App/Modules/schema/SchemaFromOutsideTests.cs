using PLang.Tests.App.Modules.llm;

namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 5, row 20 (123): json from somebody else holds no rows. A field shaped like plang's own
/// <c>{type, value}</c> is a dict with a <c>type</c> and a <c>value</c>, whoever's body it is in.</summary>
public class SchemaFromOutsideTests : SchemaFixture
{
    // the type a sender claims, as it writes it, and the value beside it
    private static readonly (string type, string value)[] Claims =
    [
        ("\"number\"", "42"), ("\"file\"", "missing-7731.txt"), ("\"url\"", "https://elsewhere.example/7731"),
        ("\"path\"", "/etc/hostname"), ("\"goal\"", "/Secret.goal"), ("\"sensitive\"", "hunter-7731"),
    ];

    private const string SchemaType = "{\"name\":\"dict\",\"schema\":\"/u.schema.json\"}";

    private static string Body(string type, string value) => $"{{\"f\":{{\"type\":{{\"name\":{type}}},\"value\":\"{value}\"}}}}";

    public static IEnumerable<(string source, string type, string value)> Sent() =>
        from source in new[] { "a json file", "a jsonl line", "an http answer", "an llm answer" }
        from claim in Claims
        select (source, claim.type, claim.value);

    // %read% is `body`, come from `source`; the requests made
    private async Task<int> Arrives(string source, string body)
    {
        var requests = 0;
        var mock = LlmTestHelper.SetupMockHttp(App);
        mock.Handler = _ =>
        {
            requests++;
            return Task.FromResult(source == "an llm answer"
                ? LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse(body))
                : new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
                { Content = new System.Net.Http.StringContent(body, System.Text.Encoding.UTF8, "application/json") });
        };
        switch (source)
        {
            case "a json file":
                File("sent.json", body);
                await Succeeds("file.read(Path=\"sent.json\"); variable.set(Name=%read%, Value=%!data%)");
                break;
            case "a jsonl line":
                File("sent.jsonl", body + "\n" + body + "\n");
                await Succeeds("file.read(Path=\"sent.jsonl\"); variable.set(Name=%lines%, Value=%!data%)",
                    "variable.set(Name=%read%, Value=%lines[1]%)");
                break;
            case "an http answer":
                await Succeeds("http.request(Url=\"https://service.example/ask\"); variable.set(Name=%read%, Value=%!data%)");
                break;
            default:
                File("any.schema.json", "{\"type\":\"object\",\"properties\":{\"f\":{}}}");
                await Succeeds("llm.query(Message=[{Role: \"user\", Content: \"go\"}], Schema=\"any.schema.json\"); variable.set(Name=%read%, Value=%!data%)");
                break;
        }
        return requests;
    }

    [Test]
    [MethodDataSource(nameof(Sent))]
    public async Task S520_AFieldShapedLikeARow_IsADictWithATypeAndAValue(string source, string type, string value)
    {
        var requests = await Arrives(source, Body(type, value));

        await Assert.That(await Type("read.f")).StartsWith("dict");
        await Assert.That(await Text("read.f.type.name")).IsEqualTo(type.Trim('"'));
        await Assert.That(await Text("read.f.value")).IsEqualTo(value);
        // nothing but the request that brought it
        await Assert.That(requests).IsEqualTo(source is "an http answer" or "an llm answer" ? 1 : 0);
    }

    [Test] // a `dict` with a `schema`: the file it names isn't opened
    [Arguments("a json file")]
    [Arguments("a jsonl line")]
    [Arguments("an http answer")]
    [Arguments("an llm answer")]
    public async Task S520_AFieldThatNamesASchema_IsADict_AndTheFileIsNotOpened(string source)
    {
        // a file that would stop whoever opens it
        File("u.schema.json", "marker7731 is no schema");

        await Arrives(source, $"{{\"f\":{{\"type\":{SchemaType},\"value\":{{\"a\":1}}}}}}");

        await Assert.That(await Type("read.f")).StartsWith("dict");
        await Assert.That(await Text("read.f.type.schema")).IsEqualTo("/u.schema.json");
        await Assert.That(await Text("read.f.value.a")).IsEqualTo("1");
    }

    [Test] // 127: a field with plang's marker is refused, never a Data
    [Arguments("a json file")]
    [Arguments("a jsonl line")]
    [Arguments("an http answer")]
    public async Task S520_AFieldWithPlangsMarker_IsRefused_NeverAData(string source)
    {
        const string body = "{\"f\":{\"@schema\":\"data\",\"type\":{\"name\":\"number\"},\"value\":\"42\"}}";
        var path = source == "a jsonl line" ? "sent.jsonl" : "sent.json";
        File(path, body);
        LlmTestHelper.SetupMockHttp(App).Handler = _ => Task.FromResult(LlmTestHelper.JsonResponse(body));
        var arrives = source == "an http answer" ? "http.request(Url=\"https://service.example/ask\")" : $"file.read(Path=\"{path}\")";

        var result = await Run($"{arrives}; variable.set(Name=%read%, Value=%!data%)",
            source == "a jsonl line" ? "variable.set(Name=%n%, Value=%read[0].f%)" : "variable.set(Name=%n%, Value=%read.f%)");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.ToString()).Contains("@schema");
    }

    [Test] // plang's own format keeps its types, as today
    public async Task S520_APlangAnswersField_KeepsItsType()
    {
        await Succeeds("variable.set(Name=%sent%, Value={f: 42})");
        var signed = (await Ctx.Format("application/plang").Serialize(await Ctx.Variable.Get("sent"), Ctx).Value())!.Clr<string>()!;
        LlmTestHelper.SetupMockHttp(App).Handler = _ =>
        {
            var content = new System.Net.Http.ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(signed));
            content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse("application/plang");
            return Task.FromResult(new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = content });
        };

        await Succeeds("http.request(Url=\"https://service.example/ask\"); variable.set(Name=%read%, Value=%!data%)");

        await Assert.That(await Type("read.f")).StartsWith("number");
    }
}
