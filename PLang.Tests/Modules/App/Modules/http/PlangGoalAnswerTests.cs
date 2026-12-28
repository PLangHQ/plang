using PLang.Tests.App.Modules.llm;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.http;

/// <summary>schema test.md stage 4, row 33 (133): a service never hands the program a goal. An answer that says
/// <c>application/plang-goal</c> is refused, and no step of the goal in it runs.</summary>
public class PlangGoalAnswerTests : NeverSetFixture
{
    private const string Request = "http.request(Url=\"https://service.example/ask\"";

    public static IEnumerable<(string contentType, bool isUnsigned)> Spelled() =>
        from contentType in new[] { "application/plang-goal", "Application/Plang-Goal", "APPLICATION/PLANG-GOAL" }
        from isUnsigned in new[] { false, true }
        select (contentType, isUnsigned);

    private bool Ran => System.IO.File.Exists(System.IO.Path.Combine(Dir, "ran.txt"));

    // a goal that writes a file, as its .pr says it, in one line so a stream takes it whole
    private async Task<string> AGoal()
        => System.Text.Json.Nodes.JsonNode.Parse(await Ctx.Pr(await Built()))!.ToJsonString();

    private async Task<global::app.goal.@this> Built()
    {
        const string formal = "file.save(Path=\"ran.txt\", Value=\"ran\")";
        var step = new global::app.goal.step.@this(App.type.list) { Text = formal };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(formal, Ctx);
        var actions = (global::app.goal.step.action.list.@this)read.Peek();
        return Make.Goal(Ctx, "Sent", "/Sent.goal",
            Make.Step(formal, actions.Items(Ctx).Select(row => (global::app.goal.step.action.@this)row.Peek()).ToArray()));
    }

    private void Answers(string body, string contentType, System.Net.HttpStatusCode status = System.Net.HttpStatusCode.OK)
        => LlmTestHelper.SetupMockHttp(App).Handler = _ =>
        {
            var content = new System.Net.Http.ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(body));
            content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(contentType);
            return Task.FromResult(new System.Net.Http.HttpResponseMessage(status) { Content = content });
        };

    private static string Asked(bool isUnsigned) => Request + (isUnsigned ? ", Unsigned=true)" : ")");

    [Test] // the goal of the rows below does run, as the app's own
    public async Task S433_TheGoal_AsTheAppsOwn_Runs()
    {
        App.goal.list.Add(await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(App, await Built()));

        var result = await Run("goal.call(Name=\"Sent\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Ran).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(Spelled))]
    public async Task S433_AGoodAnswer_IsRefused_AndNothingRuns(string contentType, bool isUnsigned)
    {
        Answers(await AGoal(), contentType);

        var result = await Run(Asked(isUnsigned) + "; variable.set(Name=%sent%, Value=%!data%)", "goal.call(Name=%sent%)");

        await Assert.That(Ran).IsFalse();
        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("UnsignedPlang");
    }

    [Test]
    [MethodDataSource(nameof(Spelled))]
    public async Task S433_AStream_IsRefused_AndNothingRuns(string contentType, bool isUnsigned)
    {
        await Goal("Keep", "goal.call(Name=%chunk%)");
        Answers(await AGoal() + "\n", contentType);

        var result = await new global::app.goal.step.action.composed.@this(new global::app.module.http.request(Ctx)
        {
            Url = (global::app.type.item.text.@this)"https://service.example/ask", OnStream = Make.Call(Ctx, "Keep"),
            Unsigned = (global::app.type.item.@bool.@this)isUnsigned,
        }, Ctx).Start(Ctx);

        await Assert.That(Ran).IsFalse();
        // the step's error, or the line that reached the goal as why it is refused
        var chunk = await Ctx.Variable.Get("chunk");
        await Assert.That(result.Error?.Key ?? chunk?.Error?.Key).IsEqualTo("UnsignedPlang");
    }

    [Test]
    [MethodDataSource(nameof(Spelled))]
    public async Task S433_ARefusedAnswer_StaysTheStatus_AndHoldsNoGoal(string contentType, bool isUnsigned)
    {
        Answers(await AGoal(), contentType, System.Net.HttpStatusCode.Forbidden);

        var result = await Run(Asked(isUnsigned));

        await Assert.That(result.Error!.Key).IsEqualTo("HttpError");
        await Assert.That(result.Error.Status.Code.ToInt32()).IsEqualTo(403);
        await Assert.That(result.Error.Message).DoesNotContain("ran.txt");
        // why it couldn't be read
        await Assert.That(result.Error.list.Select(one => one.Key)).Contains("UnsignedPlang");

        var recovered = await Run(Asked(isUnsigned)
            + "; on.error(Recovery=[variable.set(Name=%kept%, Value=\"kept:%!error.detail.body%\")])");
        await Assert.That(recovered.Success).IsTrue().Because(Why(recovered));
        await Assert.That(await Held("kept")).IsEqualTo("kept:");
        await Assert.That(Ran).IsFalse();
    }

    [Test] // the same bytes as json are data
    public async Task S433_TheSameBytes_AsJson_AreADict_AndCallRefusesIt()
    {
        Answers(await AGoal(), "application/json");
        // the step lists a goal that is there, so it stops because what was sent is data, not for a missing list
        await Goal("There", "variable.set(Name=%there%, Value=true)");

        var result = await Run(Request + "); variable.set(Name=%sent%, Value=%!data%)",
            "variable.set(Name=%name%, Value=%sent.name%)", "goal.call(Name=%sent%, Allow=[\"There\"])");

        await Assert.That(await IsSet("there")).IsFalse();
        await Assert.That(await Held("name")).IsEqualTo("Sent");
        await Assert.That(result.Success).IsFalse();
        await Assert.That(Ran).IsFalse();
    }
}
