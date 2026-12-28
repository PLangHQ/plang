using PLang.Tests.App.Modules.llm;
using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.builder;

/// <summary>
/// A whole build of one goal by the builder's own goals (<c>/system/builder/Build</c>), its decider and its writer
/// answered here: what is asked, how often the writer is, and what the goal's .pr holds when an answer is refused.
/// </summary>
public class RefusedAnswerBuildTests : System.IAsyncDisposable
{
    protected readonly string _root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "refused-" + System.Guid.NewGuid().ToString("N")[..8]);
    protected readonly global::app.@this _app;

    // what the decider scores at 0.99, what it chooses, and the questions it is down for
    protected string[] _certain = [];
    protected Dictionary<string, string> _choice = new();
    // a yes to each question whose id holds this, for one whose whole id the test doesn't say
    protected string? _yesTo;
    // what the decider scores as one the step may hold, short of certain: an answer may use it or leave it out
    protected string[] _possible = [];
    private string[] _down = [];
    // the writer's answers in the order it is asked, the last repeated as often as it is asked after
    protected string[] _answer = [];
    // the ids of the questions of each exchange with the decider, and how often the writer was asked
    protected readonly List<List<string>> _asked = new();
    // what each of those questions says
    protected readonly List<string> _says = new();
    protected int _written;
    // the body of each request to the writer
    protected readonly List<string> _requests = new();

    public RefusedAnswerBuildTests()
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_root, ".build"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(_root, ".build", "app.pr"),
            System.Text.Json.JsonSerializer.Serialize(new { Id = System.Guid.NewGuid().ToString(), Created = System.DateTime.UtcNow }, global::app.Utils.Json.CamelCaseIndented));
        _app = global::PLang.Tests.Parent.App(_root).Testing().Building();
        LlmTestHelper.SetupMockHttp(_app).Handler = async request => request.RequestUri!.AbsolutePath.Contains("systemone")
            ? Decide(JsonNode.Parse(await request.Content!.ReadAsStringAsync())!["questions"]!.AsObject())
            : Write(await request.Content!.ReadAsStringAsync());
        _app.actor.list.System.Context.Setting.Set("app.module.llm.decider.setting.key", "test");
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        System.IO.Directory.Delete(_root, true);
    }

    // certain of what the test names, no to anything else; a choice takes what the test names, else none
    private System.Net.Http.HttpResponseMessage Decide(JsonObject questions)
    {
        _asked.Add(questions.Select(q => q.Key).ToList());
        if (_asked[^1].Any(_down.Contains))
            return LlmTestHelper.JsonResponse("""{"error":{"message":"decider is down"}}""", System.Net.HttpStatusCode.BadRequest);
        var answers = new JsonObject();
        _says.AddRange(questions.Select(q => q.Value!["instructions"]?.ToString() ?? ""));
        foreach (var (id, question) in questions)
            answers[id] = question!["type"]!.GetValue<string>() == "noul"
                ? new JsonObject { ["type"] = "noul", ["noul"] = _certain.Contains(id) || _yesTo != null && (id.Contains(_yesTo) || (question["instructions"]?.ToString() ?? "").Contains(_yesTo)) ? 0.99 : _possible.Contains(id) ? 0.6 : 0.03 }
                : new JsonObject { ["type"] = "choice", ["choice"] = _choice.GetValueOrDefault(id, "none"), ["confidence"] = 0.99 };
        return LlmTestHelper.JsonResponse(new JsonObject { ["answers"] = answers, ["usage"] = new JsonObject() }.ToJsonString());
    }

    // a writer asked for ever is stopped, so a build that goes round ends
    private System.Net.Http.HttpResponseMessage Write(string request)
    {
        _requests.Add(request);
        return ++_written > 6
            ?LlmTestHelper.JsonResponse("""{"error":{"message":"asked too often"}}""", System.Net.HttpStatusCode.BadRequest)
            : LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse(_answer[System.Math.Min(_written, _answer.Length) - 1]));
    }

    // schema test.md stage 6, row 19 (168): a query with a schema, then a set with no `as`: the set gets no type, the
    // answer being made its schema's type when it comes
    [Test]
    [Arguments("review.schema.json", "\"review.schema.json\"")]
    [Arguments("list of review.schema.json", "{name: \"list\", kind: \"review.schema.json\"}")]
    [Arguments("{score: number}", "{name: \"dict\", schema: {score: \"number\"}}")]
    public async Task AQuerysSchema_GivesTheSetAfterItNoType(string said, string schema)
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(_root, "review.schema.json"),
            """{"title": "review", "type": "object", "properties": {"score": {"type": "number"}}}""");
        _certain = ["s0_@main.llm.query", "s0_variable.set"];
        _answer = [$"[0] llm.query(Message=[{{Role: \"user\", Content: \"review this\"}}], Schema={schema}); variable.set(Name=%review%, Value=%!data%)"];

        await (await Build($"Start\n- ask the llm to review this, schema {said}, write to %review%\n")).IsSuccess();

        var set = Steps()![0]!["code"]!.AsArray().Single(a => a!["name"]!.GetValue<string>() == "set")!;
        var type = set["property"]!.AsArray().SingleOrDefault(p => p!["name"]!.GetValue<string>() == "Type")?.ToJsonString() ?? "no Type";
        await Assert.That(type).IsEqualTo("no Type");
    }

    protected async Task<global::app.data.@this> Build(string source)
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(_root, "Start.goal"), source);
        return await _app.build!.Start(_app.actor.list.System.Context);
    }

    // the built goal's steps, as its .pr writes them; null when none was saved
    protected JsonArray? Steps()
    {
        var pr = System.IO.Path.Combine(_root, ".build", "start.pr");
        return System.IO.File.Exists(pr) ? JsonNode.Parse(System.IO.File.ReadAllText(pr))!["step"]!.AsArray() : null;
    }

    private const string Flaky = "Start\n- call Flaky, on error retry, ignore\n- write out \"b\"\n";
    private const string Asks = "[0] goal.call(Name=\"Flaky\"); on.error(RetryCount=7, Ignore=true)\n[1] output.write(Data=\"b\")";
    private const string RetryId = "s0_on.error.RetryCount=7";

    // what the decider confirms is the step's: the writer is asked once and its code is saved
    [Test]
    public async Task AConfirmedAnswer_IsSaved_TheWriterAskedOnce()
    {
        _certain = ["s0_goal.call", "s0_on.error", "s1_output.write", RetryId, "s0_@recovery.variable.clear"];
        _answer = ["[0] goal.call(Name=\"Flaky\"); on.error(RetryCount=7, Recovery=[variable.clear()])\n[1] output.write(Data=\"b\")"];

        var built = await Build(Flaky);

        await built.IsSuccess();
        await Assert.That(_written).IsEqualTo(1);
        await Assert.That(_asked.Count(ids => ids.Contains(RetryId) && ids.Contains("s0_@recovery.variable.clear"))).IsEqualTo(1);
        var code = Steps()![0]!["code"]!.ToJsonString();
        await Assert.That(code).Contains("RetryCount");
        await Assert.That(code).Contains("clear");
        await Assert.That(Steps()![0]!["error"]).IsNull();
    }

    // a decider that is down when it is asked to confirm refuses nothing: the writer isn't asked again, and the goal's
    // build ends with the decider's error
    [Test]
    public async Task ADeciderDownWhileItConfirms_EndsTheBuild_TheWriterAskedOnce()
    {
        _certain = ["s0_goal.call", "s0_on.error", "s1_output.write"];
        _down = [RetryId];
        _answer = [Asks];

        var built = await Build(Flaky);

        await built.IsFailure();
        await Assert.That(built.Error!.Message).Contains("decider is down");
        await Assert.That(_written).IsEqualTo(1);
        await Assert.That(Steps()).IsNull();
    }

    // an error and every cause it holds, however deep
    protected static IEnumerable<global::app.error.@this> Causes(global::app.error.@this error)
        => error.list.SelectMany(Causes).Prepend(error);

    // the same after one refusal, while the second answer is confirmed: the step that built is saved, the other says what
    // was not confirmed, and the build's error holds the decider's
    [Test]
    public async Task ADeciderDownWhileItConfirmsTheRetry_LeavesTheStepBroken_SayingWhatWasNotConfirmed()
    {
        _certain = ["s0_goal.call", "s0_on.error", "s1_output.write"];
        _down = [RetryId];
        _answer = ["[1] output.write(Data=\"b\")", Asks];   // step 0 has no entry

        var built = await Build(Flaky);

        await built.IsFailure();
        await Assert.That(_written).IsEqualTo(2);
        await Assert.That(built.Error!.Key).IsEqualTo("StepsBroken");
        await Assert.That(Causes(built.Error).Any(cause => cause.Message.Contains("decider is down"))).IsTrue();
        await Assert.That(Steps()![0]!["error"]!["message"]!.GetValue<string>()).Contains("was not confirmed");
        await Assert.That(Steps()![0]!["error"]!["list"]![0]!["message"]!.GetValue<string>()).Contains("your answer writes 7");
        await Assert.That(Steps()![1]!["code"]!.AsArray().Count).IsEqualTo(1);
    }

    // a query of a written list names nowhere for its answer: the step stands as written, and the next one reads the answer
    // as %!data%
    [Test]
    public async Task ASortOfAWrittenList_IsTheNextStepsData()
    {
        _certain = ["s1_variable.set"];
        _choice = new() { ["s0_@module"] = "list", ["s0_list"] = "query" };
        _answer = ["[0] list.query(List=[3, 1, 2], Query={order: {}})\n[1] variable.set(Name=%sorted%, Value=%!data%)"];

        await (await Build("Start\n- sort [3, 1, 2]\n- set %sorted% = %!data%\n")).IsSuccess();

        await Assert.That(_written).IsEqualTo(1);
        await Assert.That(Steps()![0]!["code"]!.AsArray().Count).IsEqualTo(1);
        await Assert.That(await AfterRun("sorted")).IsEqualTo("1,2,3");
    }

    // the built goal, run in an app with %people% = 3, 1, 2 and %x% true
    private static async Task<global::app.data.@this> Run(global::app.@this app)
    {
        var context = app.actor.list.User.Context;
        await context.Variable.Set("people", new List<object?> { 3, 1, 2 });
        await context.Variable.Set("x", true);
        var goal = (global::app.goal.@this)(await (await app.goal.Load("/Start.goal")).Value())!;
        return await goal.Start(context);
    }

    // what a variable holds after that run, a list as its rows
    private async Task<string> AfterRun(string name)
    {
        await using var app = global::PLang.Tests.Parent.App(_root).Testing();
        await (await Run(app)).IsSuccess();
        var context = app.actor.list.User.Context;
        var value = await new global::app.type.item.variable.parser.@this($"%{name}%", context.App.type.list).Variable.Single().Start(context);
        return await value.Value() is global::app.type.item.list.@this list
            ? string.Join(",", list.Items(context).Select(row => row.Peek())) : value.Peek().ToString()!;
    }

    private const string Sort = "list.query(List=%people%, Query={order: {}})";
    private const string Loop = "loop.foreach(Collection=[5, 4], Item=%person%)";
    private const string Add = "list.add(ListName=%people%, Value=%person%)";

    // in a loop's step each item runs the sort and its write-back, however the sorted list came to be written back; any
    // other write of the answer at the step's end keeps the loop's
    [Test]
    [Arguments($"{Loop}; {Add}; {Sort}", "people", "1,2,3,4,5")]
    [Arguments($"condition.if(Left=%x%) {{ {Loop}; {Add}; {Sort} }}", "people", "1,2,3,4,5")]
    [Arguments($"{Loop}; {Add}; {Sort}; variable.set(Name=%people%, Value=%!data%)", "people", "1,2,3,4,5")]
    [Arguments($"{Loop}; {Add}; {Sort}; on.error(Ignore=true)", "people", "1,2,3,4,5")]
    [Arguments($"{Loop}; {Add}; {Sort}; on.error(Ignore=true); variable.set(Name=%people%, Value=%!data%)", "people", "1,2,3,4,5")]
    [Arguments($"{Loop}; {Sort}; {Add}", "people", "1,2,3,5,4")]
    [Arguments($"{Loop}; {Add}; variable.set(Name=%r%, Value=%!data%)", "r.count", "2")]
    [Arguments($"{Loop}; {Sort}; variable.set(Name=%r%, Value=%!data%)", "r.count", "2")]
    [Arguments($"{Loop}; {Sort}; variable.set(Name=%r%, Value=%!data%)", "people", "3,1,2")]
    public async Task ASortInALoopsStep_IsWrittenBackByEachItem(string step, string name, string holds)
    {
        await (await Build($"Start\n- {step}\n")).IsSuccess();

        await Assert.That(await AfterRun(name)).IsEqualTo(holds);
    }

    // the app's own variable is written back as the program's is
    [Test]
    public async Task ASortOfAnAppsVariable_WritesBack()
    {
        await (await Build("Start\n- variable.set(Name=%!app.basket%, Value=[3, 1, 2])\n- list.query(List=%!app.basket%, Query={order: {}})\n"
            + "- variable.set(Name=%basket%, Value=%!app.basket%)\n")).IsSuccess();

        await Assert.That(await AfterRun("basket")).IsEqualTo("1,2,3");
    }

    // one the app only reads fails when it is run, by its name
    [Test]
    public async Task ASortOfWhatTheAppOnlyReads_FailsByItsName()
    {
        await (await Build("Start\n- list.query(List=%!app.module.list%, Query={order: \"name\"})\n")).IsSuccess();

        await using var app = global::PLang.Tests.Parent.App(_root).Testing();
        var ran = await Run(app);

        await Assert.That(ran.Error?.Key).IsEqualTo("ReadOnly");
        await Assert.That(ran.Error!.Message).Contains("module.list");
    }

    // a set of the answer after an if never holds it (a branch taken ends the step), so it is refused, and the writer puts
    // it in the body
    [Test]
    public async Task ASetOfTheAnswerAfterAnIf_IsRefused_AndItsRetryTaken()
    {
        _certain = ["s0_condition.if", "s0_variable.set"];
        _choice = new() { ["s0_@module"] = "list", ["s0_list"] = "query" };
        const string sort = "[0] condition.if(Left=%x%) { list.query(List=%people%, Query={order: {}})", set = "; variable.set(Name=%sorted%, Value=%!data%)";
        _answer = [$"{sort} }}{set}", $"{sort}{set} }}"];

        await (await Build("Start\n- if %x%, sort %people%, write to %sorted%\n")).IsSuccess();

        await Assert.That(_written).IsEqualTo(2);
        await Assert.That(await AfterRun("sorted")).IsEqualTo("1,2,3");
        await Assert.That(await AfterRun("people")).IsEqualTo("3,1,2");
    }

    // a sort with no destination writes back to its list wherever in the step it runs, unless the next action that runs
    // reads its answer: after that one, %!data% is another's
    [Test]
    [Arguments("sort %people%, count %people%, write to %total%",
        "list.query(List=%people%, Query={order: {}}); list.count(ListName=%people%); variable.set(Name=%total%, Value=%!data%)", "1,2,3")]
    [Arguments("call Missing, on error sort %people%, count %people%, write to %total%",
        "goal.call(Name=\"Missing\"); on.error(Recovery=[list.query(List=%people%, Query={order: {}})]); list.count(ListName=%people%); variable.set(Name=%total%, Value=%!data%)", "1,2,3")]
    [Arguments("if %x%, sort %people%, else if %!data%, set %y% = true",
        "condition.if(Left=%x%) { list.query(List=%people%, Query={order: {}}) }; condition.elseif(Left=%!data%) { variable.set(Name=%y%, Value=true) }", "1,2,3")]
    [Arguments("call Missing, on error if %x% sort %people%, write to %sorted%",
        "goal.call(Name=\"Missing\"); on.error(Recovery=[condition.if(Left=%x%) { list.query(List=%people%, Query={order: {}}) }]); variable.set(Name=%sorted%, Value=%!data%)", "3,1,2")]
    [Arguments("sort %people%, on error ignore, write to %sorted%",
        "list.query(List=%people%, Query={order: {}}); on.error(Ignore=true); variable.set(Name=%sorted%, Value=%!data%)", "3,1,2")]
    [Arguments("if %x%, sort %people%", "condition.if(Left=%x%) { list.query(List=%people%, Query={order: {}}) }", "1,2,3")]
    [Arguments("call Missing, on error sort %people%", "goal.call(Name=\"Missing\"); on.error(Recovery=[list.query(List=%people%, Query={order: {}})])", "1,2,3")]
    [Arguments("if %x%, sort %people%, write to %sorted%",
        "condition.if(Left=%x%) { list.query(List=%people%, Query={order: {}}); variable.set(Name=%sorted%, Value=%!data%) }", "3,1,2")]
    [Arguments("call Missing, on error sort %people%, write to %sorted%",
        "goal.call(Name=\"Missing\"); on.error(Recovery=[list.query(List=%people%, Query={order: {}})]); variable.set(Name=%sorted%, Value=%!data%)", "3,1,2")]
    public async Task ASortInABodyOrARecovery_WritesBack_UnlessItsAnswerIsTaken(string step, string code, string people)
    {
        _certain = [.. new[] { "condition.if", "condition.elseif", "goal.call", "on.error", "variable.set", "@main.list.count" }.Select(action => $"s0_{action}")
            .Where(id => code.Contains(id.Replace("s0_", "").Replace("@main.", "")))];
        _choice = new() { ["s0_@module"] = "list", ["s0_list"] = "query" };
        _answer = [$"[0] {code}"];

        await (await Build($"Start\n- {step}\n")).IsSuccess();

        await Assert.That(await AfterRun("people")).IsEqualTo(people);
    }

    // what the decider denies, written again by the writer: asked after each answer, and after one retry its step alone
    // is left broken
    [Test]
    [Arguments("goal.call(Name=\"Flaky\"); on.error(RetryCount=7, Ignore=true)", "s0_on.error.RetryCount=7")]
    [Arguments("goal.call(Name=\"Flaky\"); on.error(Recovery=[variable.clear()])", "s0_@recovery.variable.clear")]
    public async Task ADeniedAnswerWrittenAgain_LeavesItsStepBroken_AndTheOthersBuilt(string code, string question)
    {
        _certain = ["s0_goal.call", "s0_on.error", "s1_output.write"];
        _answer = [$"[0] {code}\n[1] output.write(Data=\"b\")"];

        var built = await Build(Flaky);

        await built.IsFailure();
        await Assert.That(built.Error!.Key).IsEqualTo("StepsBroken");
        await Assert.That(_written).IsEqualTo(2);
        await Assert.That(_asked.Count(ids => ids.Contains(question))).IsEqualTo(2);
        await Assert.That(Steps()![0]!["error"]).IsNotNull();
        await Assert.That(Steps()![1]!["code"]!.AsArray().Count).IsEqualTo(1);
    }

    // an answer that leaves nothing to ask makes no exchange with the decider after it is written
    [Test]
    public async Task AnAnswerWithNothingToAsk_AsksNoOne()
    {
        _certain = ["s0_output.write"];
        _answer = ["[0] output.write(Data=\"b\")"];

        var built = await Build("Start\n- write out \"b\"\n");

        await built.IsSuccess();
        await Assert.That(_written).IsEqualTo(1);
        await Assert.That(_asked.Count).IsEqualTo(1);
        await Assert.That(Steps()![0]!["code"]!.AsArray().Count).IsEqualTo(1);
    }
}
