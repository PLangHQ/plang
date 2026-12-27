using System.Text.Json.Nodes;
using PLang.Tests.App.Modules.llm;
using Built = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.schema;

/// <summary>schema test.md rows 24 to 27 (197): a step's own inner work leaves <c>%!data%</c> as it was.</summary>
public class SchemaDataTests : SchemaFixture
{
    private const string Before = "made-up-line-4417";
    private const string Pw = "made-up-pw-907";
    private const string ReadA = "file.read(Path=\"a.txt\")";

    private readonly string _outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N")[..10]);
    private readonly List<string> _asked = [];

    public SchemaDataTests()
    {
        System.IO.Directory.CreateDirectory(_outside);
        File("a.txt", Before);
        File("login.schema.json", """
            { "type": "object", "properties": { "user": { "type": "string" }, "password": { "type": "string", "format": "sensitive" } },
              "required": ["user", "password"] }
            """);
        File("review.schema.json", """{ "type": "object", "properties": { "score": { "type": "integer" } }, "required": ["score"] }""");
    }

    [After(Test)]
    public void Outside() => System.IO.Directory.Delete(_outside, true);

    // a made-up server: the nth request gets the nth answer, the last one every request after it
    private void Model(params string[] answers)
    {
        var at = 0;
        LlmTestHelper.SetupMockHttp(App).Handler = async request =>
        {
            _asked.Add(request.Content == null ? "" : await request.Content.ReadAsStringAsync());
            return LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse(answers[Math.Min(at++, answers.Length - 1)]));
        };
    }

    private const string Login = "llm.query(Message=[{Role: \"user\", Content: \"log in\"}], Schema=\"login.schema.json\", Limit={retry: 0})";

    // ── 24: the model's reply, secrets and all, is no step's %!data% ──

    [Test]
    [Arguments("the password is " + Pw)]
    [Arguments("{\"password\": \"" + Pw + "\"}")]
    [Arguments("[{\"user\": \"eva\", \"password\": \"" + Pw + "\"}]")]
    public async Task S824_AnAnswerThatDoesNotFit_IsNotInData_AtTheRecovery(string answer)
    {
        Model(answer);
        Listen();

        await Run(ReadA, Login + "; on.error(Recovery=[output.write(Data=%!data%)])");

        await Assert.That(_asked.Count).IsEqualTo(1);
        await Assert.That(Output).Contains(Before).And.DoesNotContain(Pw);
    }

    [Test] // the likely way to meet it: a program that logs its answers
    public async Task S824_AGoodAnswer_IsNotShownByAnEventAfterTheQuery()
    {
        Model("{\"user\": \"eva\", \"password\": \"" + Pw + "\"}");
        await Goal("Log", "output.write(Data=%!data%)");
        Listen();

        await Succeeds("on.event(Event=%!app.module.llm.query.on.start%, When=after, Action=goal.call(Name=\"Log\"))", ReadA, Login);

        await Assert.That(_asked.Count).IsEqualTo(1);
        await Assert.That(Output).Contains(Before).And.DoesNotContain(Pw);
    }

    // ── 25: a save and a request of %!data% hold what the step before read ──

    // the app gives itself whatever it is asked for, and counts in %asked% each time it is asked
    private async Task Giving()
    {
        await Ctx.Variable.Set("asked", new List<object?>());
        App.goal.list.Add(Built.Goal(Ctx, "CountAsked", Built.Step("add 1 to %asked%",
            Built.Action(Ctx, "list", "add", Built.Param(Ctx, "ListName", "asked", "variable"), ("Value", 1)))));
        await (await Built.Action(Ctx, "on", "event", ("Event", "%!app.module.permission.request.on.start%"), ("When", "before"),
            ("Action", Built.Call(Ctx, "CountAsked"))).Start(Ctx)).IsSuccess();
        var system = App.actor.list.System.Context;
        App.goal.list.Add(Built.Goal(system, "HandlePermissionDenied", "/system/permission/HandlePermissionDenied.goal",
            Built.Step("give %identity% permission to %path%",
                Built.Action(system, "permission", "give", [("Identity", "%identity%"), ("Path", "%path%"),
                    ("Verbs", new List<object?> { "write" }), .. system.ForGood()])),   // no verb means read, and a save writes
            Built.Step("return it", Built.Action(system, "goal", "return", ("Data", "%!data%")))));
    }

    private async Task<int?> Asked()
        => ((await (await Ctx.Variable.Get("asked")).Value()) as global::app.type.item.list.@this)?.CountRaw;

    [Test]
    public async Task S825_ASaveOutsideTheApp_OfData_HoldsWhatWasRead()
    {
        await Rooted();
        await Giving();
        var path = System.IO.Path.Combine(_outside, "out.txt");
        await Ctx.Variable.Set("out", "/" + path);   // `//…` is the machine's path; one slash is the app's root
        // the permission is there before the save that is looked at
        await Succeeds("file.save(Path=%out%, Value=\"first\")");
        var asked = await Asked();
        await Assert.That(System.IO.File.Exists(path)).IsTrue().Because("the first save is outside the app");

        await Succeeds(ReadA, "file.save(Path=%out%, Value=%!data%)");

        await Assert.That(asked > 0).IsTrue().Because("the place is one the app has to be given");
        await Assert.That(System.IO.File.ReadAllText(path)).IsEqualTo(Before);
    }

    [Test]
    public async Task S825_ASignedRequest_WithDataAsItsBody_SendsWhatWasRead()
    {
        Model("ok");

        await Succeeds(ReadA, "http.request(Url=\"https://made-up.test/take\", Method=\"POST\", Body=%!data%)");

        await Assert.That(_asked.Count).IsEqualTo(1);
        await Assert.That(_asked[0]).Contains(Before);
    }

    // ── 26: a retry asks what the first request asked ──

    [Test]
    public async Task S826_ARetriedQuery_WhoseMessageIsData_SaysThePromptAgain()
    {
        File("prompt.txt", Before);
        Model("""{"score": "not a number"}""", """{"score": 8}""");

        await Succeeds("file.read(Path=\"prompt.txt\")",
            "llm.query(Message=[{Role: \"user\", Content: %!data%}], Schema=\"review.schema.json\", Limit={retry: 0}); on.error(RetryCount=1)");

        await Assert.That(_asked.Count).IsEqualTo(2);
        await Assert.That(Said(0)).Contains(Before);
        await Assert.That(Said(1)).Contains(Before);
    }

    // ── 28: the same, with a goal run before the retry ──

    [Test, Skip("waits for its own branch, schema 199")]
    public async Task S828_ARetryAfterARecoveryGoal_WhoseMessageIsData_SaysThePromptAgain()
    {
        File("prompt.txt", Before);
        Model("""{"score": "not a number"}""", """{"score": 8}""");
        await Goal("Fix", "output.write(Data=\"fixing;\")");
        Listen();

        await Succeeds("file.read(Path=\"prompt.txt\")",
            "llm.query(Message=[{Role: \"user\", Content: %!data%}], Schema=\"review.schema.json\", Limit={retry: 0}); on.error(Recovery=[goal.call(Name=\"Fix\")], RetryCount=1, Order=\"GoalFirst\")");

        await Assert.That(Output).Contains("fixing;");
        await Assert.That(_asked.Count).IsEqualTo(2);
        await Assert.That(Said(1)).Contains(Before);
    }

    // what the user's message of the nth request says
    private string Said(int request) => string.Join("\n", JsonNode.Parse(_asked[request])!["messages"]!.AsArray()
        .Where(m => m!["role"]!.GetValue<string>() == "user").Select(m => m!["content"]?.ToJsonString() ?? "no content"));

    // ── 27: an event before the save, whose goal does something of its own ──

    [Test, Skip("waits for its own branch, schema 199")]
    public async Task S827_AnEventBeforeASave_DoesNotChangeWhatIsSaved()
    {
        await Goal("Noise", "output.write(Data=\"noise;\")");
        Listen();

        await Succeeds("on.event(Event=%!app.module.file.save.on.start%, When=before, Action=goal.call(Name=\"Noise\"))",
            ReadA, "file.save(Path=\"/out.txt\", Value=%!data%)");

        await Assert.That(Output).Contains("noise;");
        await Assert.That(System.IO.File.ReadAllText(At("out.txt"))).IsEqualTo(Before);
    }
}
