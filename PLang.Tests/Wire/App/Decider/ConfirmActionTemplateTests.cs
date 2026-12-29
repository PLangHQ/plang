namespace PLang.Tests.App.Decider;

// The questions a real build.match leaves for the decider about actions (goal.step.question.action) beside a number's:
// one of each place (main, body, recovery, left out), a step whose code holds nothing, and all of them in one call. They render
// into the confirm state and questions the decider is given (confirm.state.template, confirm.template), pinned in
// confirm_actions_golden.json.
public class ConfirmActionTemplateTests
{
    private const string Pinned = "PLang.Tests/Wire/App/Decider/confirm_actions_golden.json";

    private static string RepoRoot()
    {
        var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "os", "system", "builder")))
            dir = dir.Parent;
        return dir!.FullName;
    }

    private static async Task<string> Rendered(string template, global::app.actor.context.@this context)
    {
        var render = new global::app.module.ui.Render(context)
        {
            Template = (global::app.type.item.text.@this)System.IO.File.ReadAllText(
                System.IO.Path.Combine(RepoRoot(), "os", "system", "builder", "llm", "templates", template)),
            IsFile = (global::app.type.item.@bool.@this)false,
        };
        var result = await new global::app.module.ui.code.Fluid().Render(render);
        return result.Success ? (await result.Value())!.ToString() : $"render failed: {result.Error!.Message}";
    }

    private static Dictionary<string, object?> Noul(double yes) => new() { ["type"] = "noul", ["noul"] = yes };

    private static Dictionary<string, object?> Choice(string choice, double confidence, Dictionary<string, object?>? shares = null)
        => new() { ["type"] = "choice", ["choice"] = choice, ["confidence"] = confidence, ["probabilities"] = shares };

    // the questions one match leaves over four steps, each answered by the writer as the test names: 0 a number and an
    // action in a recovery, 1 an action in the main work, 2 one left out through its module's part, 3 one in a body.
    // A left-out question is only asked of a line that was read, so its code is never empty
    private static async Task<List<global::app.goal.step.question.@this>> Questions(global::app.@this app)
    {
        var system = app.actor.list.System.Context;
        var goal = Make.Goal(app.actor.list.User.Context, "G",
            Make.Step("on error key 'PermissionDenied' in action permission.check, request permission for %!error%, then retry"),
            Make.Step("empty %cart%"),
            Make.Step("clear %x%, write to %y%"),
            Make.Step("if %ready%, write out %x%"));
        await goal.Step[0].Pick.Take(Make.Dict(new Dictionary<string, object?>
        {
            ["s0_on.event"] = Noul(0.99), ["s0_on.error"] = Noul(0.99),
        }, system), [], system);
        await goal.Step[1].Pick.Take(Make.Dict(new Dictionary<string, object?> { ["s1_condition.else"] = Noul(0.6) }, system), [], system);
        await goal.Step[2].Pick.Take(Make.Dict(new Dictionary<string, object?>
        {
            ["s2_@module"] = Choice("list", 0.75, new() { ["list"] = 0.75, ["variable"] = 0.2 }),
            ["s2_variable.set"] = Noul(0.95), ["s2_@also.list"] = Noul(0.95), ["s2_list"] = Choice("query", 0.94),
        }, system), [], system);

        await goal.Step[3].Pick.Take(Make.Dict(new Dictionary<string, object?> { ["s3_condition.if"] = Noul(0.99) }, system), [], system);

        var answer = string.Join("\n",
            "[0] on.event(Event=%!app.module.permission.check.on.error%, When=before, Action=on.error(Key=\"PermissionDenied\", RetryCount=1, Order=GoalFirst, Recovery=[permission.request(Error=%!error%)]))",
            "[1] variable.set(Name=%cart%, Value=null)",
            "[2] variable.set(Name=%x%, Value=null); variable.set(Name=%y%, Value=%x%)",
            "[3] condition.if(Left=%ready%) { output.write(Data=%x%) }");
        var match = new global::app.module.build.match(system)
        {
            Goal = system.Ok<Goal>(goal),
            Answer = system.Ok<global::app.type.item.text.@this>(answer),
        };
        var result = await new global::app.module.build.code.Default().Match(match);
        await result.IsSuccess();
        var list = (global::app.type.item.list.@this)(await result.Value())!;
        var questions = new List<global::app.goal.step.question.@this>();
        foreach (var row in list.Items(result.Context!))
            questions.Add((global::app.goal.step.question.@this)(await row.Value())!.Clr<object>()!);
        return questions;
    }

    private static async Task<(string State, System.Text.Json.Nodes.JsonNode Questions, List<string> Ids)> Render(
        global::app.@this app, global::app.actor.context.@this context)
    {
        var questions = await Questions(app);
        await context.Variable.Set(new global::app.data.@this("questions", questions, context: context));
        await context.Variable.Set(new global::app.data.@this("modules", context.App.module.list, context: context));
        return (await Rendered("confirm.state.template", context),
            System.Text.Json.Nodes.JsonNode.Parse(await Rendered("confirm.template", context))!, questions.Select(q => q.Id).ToList());
    }

    // The match's questions render the pinned state, byte for byte, and the pinned questions, one noul under each id.
    // An intended change re-pins it through AcceptTheFixture.
    [Test]
    public async Task AnActionsQuestions_BesideANumbers_ArePinned()
    {
        var golden = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(Fixture.Root(), Pinned))).RootElement;
        await using var os = global::PLang.Tests.Parent.App(System.IO.Path.Combine(RepoRoot(), "os")).Testing().Building();
        var (state, questions, ids) = await Render(os, os.actor.list.User.Context);

        await Assert.That(state).IsEqualTo(golden.GetProperty("state").GetString());
        await Assert.That(System.Text.Json.Nodes.JsonNode.DeepEquals(questions,
            System.Text.Json.Nodes.JsonNode.Parse(golden.GetProperty("questions").GetRawText()))).IsTrue();
        await Assert.That(ids).IsEquivalentTo(golden.GetProperty("ids").EnumerateArray().Select(i => i.GetString()!));
    }

    // Re-pins confirm_actions_golden.json from C#: run by hand after an intended change to the confirm templates, then
    // read the diff, it is what the decider is given.
    [Test, Explicit]
    public async Task AcceptTheFixture()
    {
        await using var os = global::PLang.Tests.Parent.App(System.IO.Path.Combine(RepoRoot(), "os")).Testing().Building();
        var (state, questions, ids) = await Render(os, os.actor.list.User.Context);
        var pinned = new System.Text.Json.Nodes.JsonObject
        {
            ["ids"] = new System.Text.Json.Nodes.JsonArray(ids.Select(i => (System.Text.Json.Nodes.JsonNode)i).ToArray()),
            ["state"] = state,
            ["questions"] = questions,
        };
        Fixture.Write(Pinned, pinned);
    }
}
