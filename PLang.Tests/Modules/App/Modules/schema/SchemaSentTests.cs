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

    [Test] // 239: what the other side gets of a createUser: its plain data, nothing about its schema
    public async Task S239_AFormSentByHttp_IsItsPlainData()
    {
        File("createUser.schema.json", """
            {"type":"object","properties":{"name":{"type":"string"},"email":{"type":"string"}}}
            """);
        await Ctx.Variable.Set("request", """{"name":"Jon","email":"jon@example.com"}""");
        Catches();
        Listen();

        await Succeeds("variable.set(Name=%form%, Value=%request%, Type=\"createUser.schema.json\")",
            "output.write(Data=%form!type%)", Post("%form%"));

        await Assert.That(Output).Contains("createUser");   // it is one, so what goes out could have said so
        await Assert.That(_sent.Count).IsEqualTo(1);
        await Assert.That(_sent[0]).Contains("jon@example.com");
        await Assert.That(_sent[0]).DoesNotContain("createUser");
    }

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

        // the step lists a goal that is there, so it stops because what was sent is data, not for a missing list
        await Goal("There", "variable.set(Name=%there%, Value=true)");

        var result = await Run($"goal.call(Name=%{at}%, Allow=[\"There\"])");

        await Assert.That(await IsSet("there")).IsFalse();
        await Assert.That(System.IO.File.Exists(At("ran.txt"))).IsFalse();
        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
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

    // what a service answers: `_answer` as json at /ask, what was posted to it as plang at /back
    private string _answer = "", _posted = "";

    private void Serves()
        => LlmTestHelper.SetupMockHttp(App).Handler = async request =>
        {
            if (request.Method == System.Net.Http.HttpMethod.Post)
            {
                _posted = await request.Content!.ReadAsStringAsync();
                return LlmTestHelper.JsonResponse("{}");
            }
            var isBack = request.RequestUri!.AbsolutePath == "/back";
            var content = new System.Net.Http.ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(isBack ? _posted : _answer));
            content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(isBack ? "application/plang" : "application/json");
            return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = content };
        };

    private const string Ask = "http.request(Url=\"https://service.example/ask\")";
    private const string SendOn = "http.request(Url=\"https://service.example/take\", Method=\"POST\", Body=%form%, Header={\"Content-Type\": \"application/plang\"})";
    private const string Back = "http.request(Url=\"https://service.example/back\"); variable.set(Name=%back%, Value=%!data%)";

    private async Task<string> SentAsARow(string type, string value, string stands, bool read)
    {
        File("notes/private.txt", Private);
        var row = Row(type, value);
        Serves();
        _answer = stands == "whole" ? row : $"{{\"f\":{row}}}";
        await Succeeds(Ask + "; variable.set(Name=%form%, Value=%!data%)");
        if (read) await Succeeds($"variable.set(Name=%one%, Value=%form{(stands == "whole" ? "" : ".f")}.value%)");
        return stands == "whole" ? "back" : "back.f";
    }

    private async Task IsTheDictSent(string at, string type, string value)
    {
        // asked of what it holds first: a value nobody has read says only how it is held
        await Assert.That(await Text(at + ".type.name")).IsEqualTo(type);
        await Assert.That(await Text(at + ".value")).IsEqualTo(value.Trim('"'));
        // a file read as a whole stays a file that holds the dict
        var held = await Type(at);
        if (!held.StartsWith("file")) await Assert.That(held).StartsWith("dict");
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
        var at = await SentAsARow(type, value, stands, read);

        await Succeeds(SendOn);
        await Assert.That(_posted).Contains("@schema");
        await Succeeds(Back);

        await IsTheDictSent(at, type, value);
    }

    // ── 25a (145): unread json at every depth, past what plang's readers read, is kept and sent as it came ──

    public static IEnumerable<(string shape, string stands, string way)> Depths() =>
        from shape in new[] { "arrays", "objects" }
        from stands in new[] { "alone", "a field", "a row" }
        from way in Ways
        select (shape, stands, way);

    // the depths that can answer differently: the smallest; 32 and 33, where json stops being pasted and is quoted; and
    // those where one pasted too deep would pass what plang's readers read (64), which with what stands around it is from
    // 54 up, the way it is kept and where it stands deciding which (241)
    private static readonly int[] Differing = [1, 2, 32, 33, 54, 55, 61, 62, 63, 64, 65, 70];

    [Test]
    [MethodDataSource(nameof(Depths))]
    public async Task S525a_UnreadJson_AtEveryDepth_ReadsBackAsItCame_OrWithTheErrorItGave(string shape, string stands, string way)
    {
        var wrong = new List<string>();
        foreach (var depth in Differing)
        {
            // an app of its own for each depth: a snapshot takes every variable, and none is left of the depth before
            Another();
            Serves();
            var json = shape == "arrays" ? new string('[', depth) + new string(']', depth)
                : string.Concat(Enumerable.Repeat("{\"a\":", depth - 1)) + "{}" + new string('}', depth - 1);
            try
            {
                // one is read, to know what it answers; the one kept is never read
                await Holds(json, stands);
                var deepest = string.Concat(Enumerable.Repeat(shape == "arrays" ? "[0]" : ".a", depth - 1)) + ".count";
                var before = await Answer("form", stands, deepest);
                await Holds(json, stands);

                await KeptAs(way, depth);

                var after = await Answer("back", stands, deepest);
                if (after != before) wrong.Add($"{depth}: {Short(before)} is now {Short(after)}");
            }
            catch (Exception broke) { wrong.Add($"{depth}: {Short(broke.Message)}"); }
        }

        await Assert.That(string.Join("\n", wrong.Take(5))).IsEqualTo("");

        static string Short(string said) => said.Length > 200 ? said[..200] : said;
    }

    // %form% is the json, as a request's body brings it: by itself, in a dict's field, or as a list's row
    private async Task Holds(string json, string stands)
    {
        await Ctx.Variable.Set("body", await App.type.list.Mime("application/json")
            .Decode(System.Text.Encoding.UTF8.GetBytes(json), Ctx, "request"));
        // put in by a write: a dict or list written out in a step with %body% in it reads the body
        await Succeeds(stands switch
        {
            "alone" => ["variable.set(Name=%form%, Value=%body%)"],
            "a field" => ["variable.set(Name=%form%, Value={})", "variable.set(Name=%form.f%, Value=%body%)"],
            _ => new[] { "variable.set(Name=%form%, Value=[0])", "variable.set(Name=%form[0]%, Value=%body%)" },
        });
        await Succeeds("variable.set(Name=%body%, Value=0)");
    }

    // what reading down the json in %name% answers: the count at its deepest, or the error's key
    private async Task<string> Answer(string name, string stands, string deepest)
    {
        var at = stands switch { "alone" => name, "a field" => name + ".f", _ => name + "[0]" };
        var read = await Run($"variable.set(Name=%seen%, Value=\"<%{at}{deepest}%>\")");
        return read.Success ? await Text("seen") ?? "" : "error " + read.Error!.Key;
    }

    // %back% is %form% kept the given way and read back; a failure to keep or read it is thrown
    private async Task KeptAs(string way, int depth)
    {
        switch (way)
        {
            case "a .plang file":
                await Succeeds("file.save(Path=\"kept.plang\", Value=%form%)", "variable.set(Name=%form%, Value=0)",
                    "file.read(Path=\"kept.plang\"); variable.set(Name=%back%, Value=%!data%)");
                break;
            case "sent as plang":
                await Succeeds(SendOn, Back);
                break;
            case "a snapshot":
                var text = await App.Snapshot(Ctx).Saved().Text(Ctx);
                await App.Restore(await Ctx.Snapshot(text), Ctx);
                await Ctx.Variable.Set("back", await Ctx.Variable.Get("form"));
                break;
            default:
                var saved = await App.store.Set("kept", "deep" + depth, await Ctx.Variable.Get("form"));
                await Assert.That(saved.Success).IsTrue().Because(saved.Error?.Message ?? "");
                var kept = await App.store.Get<global::app.type.item.@this>("kept", "deep" + depth);
                await Assert.That(kept.Success).IsTrue().Because(kept.Error?.Message ?? "");
                // handed on as it was read back, its content unread
                await Ctx.Variable.Set("back", new global::app.data.@this("back", kept.Peek() as global::app.type.item.@this, context: Ctx));
                break;
        }
    }

    // ── 25 (131): json with a line break after it, or spaces before it, never read, is kept and sent as it came ──

    private static readonly string[] Spaced = ["{\"a\": 1}\n", "  {\"a\": 1}", "{\"a\": 1}\r\n"];

    private static readonly string[] Ways = ["a .plang file", "sent as plang", "a snapshot", "the store"];

    public static IEnumerable<(string source, string body, string way)> SpacedKept() =>
        from source in new[] { "an http answer", "a request's body", "a .json file" }
        from body in Spaced
        from way in Ways
        select (source, body, way);

    [Test]
    [MethodDataSource(nameof(SpacedKept))]
    public async Task S525_JsonWithSpaceAroundIt_NeverRead_IsKept_AndIsNotRefused(string source, string body, string way)
    {
        Serves();
        _answer = body;
        switch (source)
        {
            case "an http answer": await Succeeds(Ask + "; variable.set(Name=%form%, Value=%!data%)"); break;
            case "a request's body":
                await Ctx.Variable.Set("form", await App.type.list.Mime("application/json")
                    .Decode(System.Text.Encoding.UTF8.GetBytes(body), Ctx, "request"));
                break;
            default:
                File("spaced.json", body);
                await Succeeds("file.read(Path=\"spaced.json\"); variable.set(Name=%form%, Value=%!data%)");
                break;
        }

        switch (way)
        {
            case "a .plang file":
                await Succeeds("file.save(Path=\"kept.plang\", Value=%form%)", "variable.set(Name=%form%, Value=0)",
                    "file.read(Path=\"kept.plang\"); variable.set(Name=%back%, Value=%!data%)");
                break;
            case "sent as plang":
                await Succeeds(SendOn, Back);
                break;
            case "a snapshot":
                var text = await App.Snapshot(Ctx).Saved().Text(Ctx);
                await App.Restore(await Ctx.Snapshot(text), Ctx);
                await Ctx.Variable.Set("back", await Ctx.Variable.Get("form"));
                break;
            default:
                await App.store.Set("kept", "spaced", await Ctx.Variable.Get("form"));
                var kept = await App.store.Get<global::app.type.item.@this>("kept", "spaced");
                await Assert.That(kept.Success).IsTrue().Because(kept.Error?.Message ?? "");
                await Ctx.Variable.Set("back", await kept.Value());
                break;
        }

        // what a .json file reads back as is another branch's: here only that it isn't refused
        var read = await Run("variable.set(Name=%seen%, Value=\"%back%\")");
        await Assert.That(read.Success).IsTrue().Because(Why(read));
        if (source != "a .json file") await Assert.That(await Text("back.a")).IsEqualTo("1");
    }
}
