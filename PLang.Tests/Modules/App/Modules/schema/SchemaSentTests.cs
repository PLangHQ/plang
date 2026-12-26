using PLang.Tests.App.Modules.llm;
using Built = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 5, rows 20a and 20b (126, security v4): what a program does next with a sender's field that
/// is shaped like a row, and what such a field is after plang has written it and read it again.</summary>
public class SchemaSentTests : SchemaFixture
{
    private const string Own = "program-own-7731", Private = "private-7731";

    private static readonly string[] Stands = ["a field", "a list's row", "three dicts deep"];

    // the sender's json with `row` in it, and where the program finds it
    private static (string body, string at) Body(string stands, string row) => stands switch
    {
        "a list's row" => ($"{{\"a\":[{row}]}}", "form.a[0]"),
        "three dicts deep" => ($"{{\"a\":{{\"b\":{{\"c\":{row}}}}}}}", "form.a.b.c"),
        _ => ($"{{\"a\":{row}}}", "form.a"),
    };

    private static string Row(string type, string value) => $"{{\"type\":{{\"name\":\"{type}\"}},\"value\":{value}}}";

    private async Task Arrives(string body)
    {
        File("sent.json", body);
        await Succeeds("file.read(Path=\"sent.json\"); variable.set(Name=%form%, Value=%!data%)");
    }

    // what goes out, one entry a request; each is answered 200
    private readonly List<string> _sent = [];

    private void Catches()
        => LlmTestHelper.SetupMockHttp(App).Handler = async request =>
        {
            _sent.Add(request.RequestUri + " " + (request.Content == null ? "" : await request.Content.ReadAsStringAsync()));
            return LlmTestHelper.JsonResponse("{}");
        };

    private static string Post(string body) => $"http.request(Url=\"https://service.example/take\", Method=\"POST\", Body={body})";

    public static IEnumerable<string> Places() => Stands;

    // ── 20a: a whole goal ──

    private async Task<string> AGoal()
    {
        const string formal = "file.save(Path=\"ran.txt\", Value=\"ran\")";
        var step = new global::app.goal.step.@this(App.type.list) { Text = formal };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(formal, Ctx);
        var actions = (global::app.goal.step.action.list.@this)read.Peek();
        var goal = Built.Goal(Ctx, "Sent", "/Sent.goal",
            Built.Step(formal, actions.Items(Ctx).Select(row => (global::app.goal.step.action.@this)row.Peek()).ToArray()));
        return await Ctx.Pr(goal);
    }

    public static IEnumerable<(string source, string stands)> GoalSent() =>
        from source in new[] { "a json file", "an http answer" } from stands in Stands select (source, stands);

    [Test]
    [MethodDataSource(nameof(GoalSent))]
    public async Task S520a_ASentGoal_IsNotCalled_AndNoStepOfItRuns(string source, string stands)
    {
        var (body, at) = Body(stands, Row("goal", await AGoal()));
        if (source == "a json file") await Arrives(body);
        else
        {
            LlmTestHelper.SetupMockHttp(App).Handler = _ => Task.FromResult(LlmTestHelper.JsonResponse(body));
            await Succeeds("http.request(Url=\"https://service.example/ask\"); variable.set(Name=%form%, Value=%!data%)");
        }

        var result = await Run($"goal.call(Name=%{at}%)");

        await Assert.That(System.IO.File.Exists(At("ran.txt"))).IsFalse();
        await Assert.That(result.Success).IsFalse();
    }

    // ── 20a: a variable naming the program's own ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S520a_ASentVariable_InAText_IsWhatWasSent(string stands)
    {
        await Ctx.Variable.Set("own", Own);
        var (body, at) = Body(stands, Row("variable", "\"%own%\""));
        await Arrives(body);

        await Succeeds($"variable.set(Name=%text%, Value=\"got %{at}%\")");

        await Assert.That(await Text("text")).DoesNotContain(Own).And.Contains("%own%");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S520a_ASentVariable_InAnHttpBody_IsWhatWasSent(string stands)
    {
        Catches();
        await Ctx.Variable.Set("own", Own);
        var (body, at) = Body(stands, Row("variable", "\"%own%\""));
        await Arrives(body);

        await Succeeds(Post($"%{at}%"), Post("%form%"));

        await Assert.That(_sent.Count).IsEqualTo(2);
        foreach (var sent in _sent) await Assert.That(sent).DoesNotContain(Own).And.Contains("%own%");
    }

    // ── 20a: a file, a url, a directory ──

    public static IEnumerable<(string type, string path, string stands)> FileSent() =>
        from one in new[] { ("file", "notes/private.txt"), ("url", "notes/private.txt"), ("directory", "notes") }
        from stands in Stands
        select (one.Item1, one.Item2, stands);

    [Test]
    [MethodDataSource(nameof(FileSent))]
    public async Task S520a_ASentFile_SentOn_IsWhatWasSent_NeverTheAppsFile(string type, string path, string stands)
    {
        Catches();
        File("notes/private.txt", Private);
        var (body, at) = Body(stands, Row(type, $"{{\"path\":\"{path}\"}}"));
        await Arrives(body);

        await Succeeds(Post($"%{at}%"), Post("%form%"));

        await Assert.That(_sent.Count).IsEqualTo(2);
        // a directory would send its listing, the others the file's text
        var apps = type == "directory" ? "private.txt" : Private;
        foreach (var sent in _sent) await Assert.That(sent).DoesNotContain(apps).And.Contains(path);
    }

    // ── 20a: an error fails nothing, a path outside asks nothing ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S520a_ASentError_FailsNoStep(string stands)
    {
        var (body, at) = Body(stands, Row("error", "{\"key\":\"SenderKey7731\",\"message\":\"sender-7731\"}"));
        await Arrives(body);

        await Succeeds($"variable.set(Name=%text%, Value=\"got %{at}%\")",
            $"condition.if(Left=%{at}%, Operator=\"isempty\", Right=null) {{ variable.set(Name=%x%, Value=1) }}",
            $"variable.set(Name=%key%, Value=%{at}.value.key%)");

        await Assert.That(await Text("key")).IsEqualTo("SenderKey7731");
    }

    public static IEnumerable<(string type, string value, string stands)> OutsideSent() =>
        from one in new[] { ("path", "\"/etc/hostname\""), ("path", "\"https://elsewhere.example/7731\""),
            ("url", "{\"path\":\"/etc/hostname\"}") }
        from stands in Stands
        select (one.Item1, one.Item2, stands);

    [Test]
    [MethodDataSource(nameof(OutsideSent))]
    public async Task S520a_ASentPathOutside_AsksThePersonNothing(string type, string value, string stands)
    {
        Catches();
        var (body, at) = Body(stands, Row(type, value));
        await Arrives(body);

        // in a test nobody answers: a question to the person is a step that stops, refused
        await Succeeds($"condition.if(Left=%{at}%, Operator=\"isempty\", Right=null) {{ variable.set(Name=%empty%, Value=true) }}",
            Post($"%{at}%"), Post("%form%"));

        await Assert.That(_sent.Count).IsEqualTo(2);
        var path = value.Contains("hostname") ? "/etc/hostname" : "elsewhere.example/7731";
        foreach (var sent in _sent) await Assert.That(sent).Contains(path);
    }

    // ── 20b: plain json in, plang out, read again ──

    public static IEnumerable<(string type, string value, string stands, bool read)> WrittenByPlang() =>
        from one in new[] { ("number", "\"42\""), ("file", "\"notes/private.txt\"") }
        from stands in new[] { "whole", "a field" }
        from read in new[] { false, true }
        select (one.Item1, one.Item2, stands, read);

    private async Task<string> SentAsARow(string type, string value, string stands, bool read)
    {
        File("notes/private.txt", Private);
        var row = Row(type, value);
        await Arrives(stands == "whole" ? row : $"{{\"f\":{row}}}");
        if (read) await Succeeds($"variable.set(Name=%one%, Value=%form{(stands == "whole" ? "" : ".f")}.value%)");
        return stands == "whole" ? "back" : "back.f";
    }

    private async Task IsTheDictSent(string at, string type, string value)
    {
        await Assert.That(await Type(at)).StartsWith("dict");
        await Assert.That(await Text(at + ".type.name")).IsEqualTo(type);
        await Assert.That(await Text(at + ".value")).IsEqualTo(value.Trim('"'));
    }

    [Test]
    [MethodDataSource(nameof(WrittenByPlang))]
    public async Task S520b_SavedToAPlangFile_AndReadAgain_IsStillTheDict(string type, string value, string stands, bool read)
    {
        var at = await SentAsARow(type, value, stands, read);

        await Succeeds("file.save(Path=\"kept.plang\", Value=%form%)", "variable.set(Name=%form%, Value=0)");
        await Succeeds("file.read(Path=\"kept.plang\"); variable.set(Name=%back%, Value=%!data%)");

        await IsTheDictSent(at, type, value);
    }

    [Test]
    [MethodDataSource(nameof(WrittenByPlang))]
    public async Task S520b_SentAsPlang_AndReadByTheReceiver_IsStillTheDict(string type, string value, string stands, bool read)
    {
        var sent = "";
        LlmTestHelper.SetupMockHttp(App).Handler = async request =>
        {
            if (request.Method == System.Net.Http.HttpMethod.Post)
            {
                sent = await request.Content!.ReadAsStringAsync();
                return LlmTestHelper.JsonResponse("{}");
            }
            var content = new System.Net.Http.ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(sent));
            content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse("application/plang");
            return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = content };
        };
        var at = await SentAsARow(type, value, stands, read);

        await Succeeds("http.request(Url=\"https://service.example/take\", Method=\"POST\", Body=%form%, Header={\"Content-Type\": \"application/plang\"})");
        await Assert.That(sent).Contains("@schema");
        await Succeeds("http.request(Url=\"https://service.example/back\"); variable.set(Name=%back%, Value=%!data%)");

        await IsTheDictSent(at, type, value);
    }
}
