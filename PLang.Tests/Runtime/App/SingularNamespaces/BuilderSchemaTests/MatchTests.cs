using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests.App.SingularNamespaces.BuilderSchemaTests;

/// <summary><c>build.match</c>: the stage-3 answer is text, one line per step in formal. Each open
/// step's line is read and checked — every problem at once — and a step that passes takes its code. A
/// refused step stays open and the error names it; a retry answers only those steps, the others keep
/// their code.</summary>
public class MatchTests
{
    // BuildGoal/Start.goal's old MenuModule — the steps the eval's MenuModule case builds.
    private static Goal MenuModule(global::app.actor.context.@this context) => Make.Goal(context, "MenuModule",
        Make.Step("set %key% = \"s%step.Index%_%module.Name%\""),
        Make.Step("if %moduleAnswer[key].noul% is less than %threshold%, return"),
        Make.Step("if %module.Action.Count% is 1, add \"%module.Name%.%module.Action[0].Name%\" to %choices%"),
        Make.Step("if %module.Action.Count% is more than 1, add \"%module.Name%.%actionAnswer[key].choice%\" to %choices%"));

    // The decider's certain picks for MenuModule's steps.
    private static readonly (int, string)[] MenuModulePicks =
    [
        (0, "variable.set"), (1, "condition.if"), (1, "goal.return"),
        (2, "condition.if"), (2, "list.add"), (3, "condition.if"), (3, "list.add"),
    ];

    // gpt-5.4-nano's answer for MenuModule, one line per step.
    private const string NanoAnswer = """
        [0] variable.set(Name=%key%, Value="s%step.Index%_%module.Name%")
        [1] condition.if(Left=%moduleAnswer[key].noul%, Operator="<", Right=%threshold%) { goal.return() }
        [2] condition.if(Left=%module.Action.Count%, Operator="==", Right=1) { list.add(ListName=%choices%, Value="%module.Name%.%module.Action[0].Name%") }
        [3] condition.if(Left=%module.Action.Count%, Operator=">", Right=1) { list.add(ListName=%choices%, Value="%module.Name%.%actionAnswer[key].choice%") }
        """;

    // gpt-5.4-mini's answer: steps 2 and 3 merged into line 2 as an if/else — step 3 has no line.
    private const string MiniMergedAnswer = """
        [0] variable.set(Name=%key%, Value="s%step.Index%_%module.Name%")
        [1] condition.if(Left=%moduleAnswer[key].noul%, Operator="<", Right=%threshold%) { goal.return() }
        [2] condition.if(Left=%module.Action.Count%, Operator="==", Right=1) { list.add(ListName=%choices%, Value="%module.Name%.%module.Action[0].Name%") }; condition.else() { list.add(ListName=%choices%, Value="%module.Name%.%actionAnswer[key].choice%") }
        """;

    // Each step's certain picks, taken as the decider's answer would give them.
    private static async Task Picked(Goal goal, global::app.actor.context.@this context, params (int Step, string Action)[] picks)
    {
        var answer = new Dictionary<string, object?>();
        foreach (var (step, action) in picks)
            answer[$"s{step}_{action}"] = new Dictionary<string, object?> { ["type"] = "noul", ["noul"] = 0.99 };
        var dict = Make.Dict(answer, context);
        foreach (var step in goal.Step.Items()) await step.Pick.Take(dict, [], context);
    }

    private static async Task<global::app.data.@this> Match(Goal goal, string answer, global::app.actor.context.@this context,
        Dictionary<string, object?>? confirmed = null)
    {
        var action = new global::app.module.build.match(context)
        {
            Goal = context.Ok<Goal>(goal),
            Answer = context.Ok<global::app.type.item.text.@this>(answer),
            Confirmed = confirmed == null ? null : context.Ok<global::app.type.item.dict.@this>(Make.Dict(confirmed, context)),
        };
        return await new global::app.module.build.code.Default().Match(action);
    }

    // The decider's yes or no to one number, under its id.
    private static Dictionary<string, object?> Confirm(string id, double noul)
        => new() { [id] = new Dictionary<string, object?> { ["type"] = "noul", ["noul"] = noul } };

    private static Goal RetryOnce(global::app.actor.context.@this context) => Make.Goal(context, "G", Make.Step("call Flaky, on error retry once, ignore"));
    private const string RetryOnceAnswer = "[0] goal.call(Name=\"Flaky\"); on.error(RetryCount=1, Ignore=true)";

    [Test]
    public async Task ANumberTheWordsDontWriteAsDigits_IsAskedOfTheDecider_AndTheStepStaysOpen()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = RetryOnce(app.actor.list.User.Context);
        await Picked(goal, app.actor.list.System.Context, (0, "goal.call"), (0, "on.error"));

        var result = await Match(goal, RetryOnceAnswer, app.actor.list.System.Context);

        await Assert.That(await Asked(result)).IsEquivalentTo(new[] { "s0_on.error.RetryCount=1" });
        await Assert.That(goal.Step[0].Code.Count).IsEqualTo(0);
    }

    // `request permission …` in a recovery, the decider listing only the clauses: the writer's own answer for plang's
    // PermissionDenied event
    private const string PermissionText = "on error key 'PermissionDenied' in action permission.check, request permission for %!error%, then retry";
    private static string PermissionAnswer(string action = "permission.request")
        => "[0] on.event(Event=%!app.module.permission.check.on.error%, When=before, Action=on.error(Key=\"PermissionDenied\", RetryCount=1, Order=GoalFirst, "
           + $"Recovery=[{action}(Error=%!error%)]))";
    private const string PermissionId = "s0_@recovery.permission.request", RetryId = "s0_on.error.RetryCount=1";

    private static async Task<Goal> Permission(global::app.@this app)
    {
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step(PermissionText));
        await Picked(goal, app.actor.list.System.Context, (0, "on.event"), (0, "on.error"));
        return goal;
    }

    // the ids a match leaves for the decider
    private static async Task<List<string>> Asked(global::app.data.@this result)
    {
        await result.IsSuccess();
        var list = (global::app.type.item.list.@this)(await result.Value())!;
        var questions = new List<string>();
        foreach (var row in list.Items(result.Context!))
            questions.Add(((global::app.goal.step.question.@this)(await row.Value())!.Clr<object>()!).Id);
        return questions;
    }

    // an action of a recovery the decider didn't list, and a number the words don't write: both are asked in one
    // match, and the step stays open
    [Test]
    public async Task AnUnlistedActionInARecovery_IsAskedOfTheDecider_BesideANumber()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = await Permission(app);

        var result = await Match(goal, PermissionAnswer(), app.actor.list.System.Context);

        await Assert.That(await Asked(result)).IsEquivalentTo(new[] { RetryId, PermissionId });
        await Assert.That(goal.Step[0].Code.Count).IsEqualTo(0);
    }

    // a sure yes and the step takes the writer's code; anything less, or no answer, and it is refused, with no way out
    // named
    [Test]
    [Arguments(0.9, true)]
    [Arguments(0.89, false)]
    [Arguments(null, false)]
    public async Task AnUnlistedAction_StandsOnASureYes(double? yes, bool stands)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = await Permission(app);
        var confirmed = Confirm(RetryId, 0.97);
        if (yes is { } said) confirmed[PermissionId] = Confirm(PermissionId, said)[PermissionId];

        var result = await Match(goal, PermissionAnswer(), app.actor.list.System.Context, confirmed);

        await Assert.That(goal.Step[0].Code.Count > 0).IsEqualTo(stands);
        if (stands) { await Assert.That((await Asked(result)).Count).IsEqualTo(0); return; }
        await Assert.That(result.Error!.Key).IsEqualTo("StepsRefused");
        await Assert.That(result.Error.Message).Contains("permission.request isn't one of step 0's actions (on.event, on.error)");
        await Assert.That(result.Error.Message).DoesNotContain("goal.call");
    }

    // the step's own action is asked in its place too
    [Test]
    public async Task AnUnlistedActionTheStepUses_IsAsked_AndStandsOnAYes()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("empty %cart%"));
        // listed, and only possible: leaving it out refuses nothing
        await goal.Step[0].Pick.Take(Make.Dict(new Dictionary<string, object?>
        {
            ["s0_condition.else"] = new Dictionary<string, object?> { ["type"] = "noul", ["noul"] = 0.6 },
        }, app.actor.list.System.Context), [], app.actor.list.System.Context);
        const string answer = "[0] variable.set(Name=%cart%, Value=null)", id = "s0_@main.variable.set";

        await Assert.That(await Asked(await Match(goal, answer, app.actor.list.System.Context))).IsEquivalentTo(new[] { id });
        var refused = await Match(goal, answer, app.actor.list.System.Context, Confirm(id, 0.04));
        await Assert.That(refused.Error!.Message).Contains("variable.set isn't one of step 0's actions (condition.else)");
        var taken = await Match(goal, answer, app.actor.list.System.Context, Confirm(id, 0.96));

        await Assert.That((await Asked(taken)).Count).IsEqualTo(0);
        await Assert.That(goal.Step[0].Code.Count).IsEqualTo(1);
    }

    // an action held anywhere else (a callback, an event's) is refused as it is, and asked of no one
    [Test]
    public async Task AnUnlistedActionACallbackHolds_IsRefused_NothingAsked()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("on start of %!app.goal%, write out 'x'"));
        await Picked(goal, app.actor.list.System.Context, (0, "on.event"));

        var result = await Match(goal, "[0] on.event(Event=%!app.goal.on.start%, When=before, Action=output.write(Data=\"x\"))", app.actor.list.System.Context);

        await Assert.That(result.Error?.Key).IsEqualTo("StepsRefused");
        await Assert.That(result.Error!.Message).Contains("output.write isn't one of step 0's actions (on.event)");
        await Assert.That(result.Error.Message).DoesNotContain("goal.call");
    }

    // one in a condition's body is asked about in its place, a body in that body too: a sure yes lets it stand, a no
    // refuses it
    [Test]
    [Arguments("condition.if(Left=%x%) { output.write(Data=%x%) }")]
    [Arguments("condition.if(Left=%x%) { condition.if(Left=%x%) { output.write(Data=%x%) } }")]
    public async Task AnUnlistedActionInABody_IsAsked_AndStandsOnASureYes(string code)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var system = app.actor.list.System.Context;
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("if %x%, write out %x%"));
        await Picked(goal, system, (0, "condition.if"));
        const string id = "s0_@body.output.write";

        await Assert.That(await Asked(await Match(goal, $"[0] {code}", system))).IsEquivalentTo(new[] { id });
        var refused = await Match(goal, $"[0] {code}", system, Confirm(id, 0.89));
        await Assert.That(refused.Error?.Key).IsEqualTo("StepsRefused");
        await Assert.That(refused.Error!.Message).Contains("output.write isn't one of step 0's actions (condition.if)");
        var taken = await Match(goal, $"[0] {code}", system, Confirm(id, 0.9));

        await Assert.That((await Asked(taken)).Count).IsEqualTo(0);
        await Assert.That(goal.Step[0].Code.Count).IsEqualTo(1);
    }

    // an event held in a condition's body holds its action as any event does
    [Test]
    public async Task AnUnlistedActionACallbackInABodyHolds_IsRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("if %x%, on start of %!app.goal%, write out 'x'"));
        await Picked(goal, app.actor.list.System.Context, (0, "condition.if"), (0, "on.event"));

        var result = await Match(goal, "[0] condition.if(Left=%x%) { on.event(Event=%!app.goal.on.start%, When=before, Action=output.write(Data=\"x\")) }",
            app.actor.list.System.Context);

        await Assert.That(result.Error?.Key).IsEqualTo("StepsRefused");
        await Assert.That(result.Error!.Message).Contains("output.write isn't one of step 0's actions");
    }

    // what a recovery runs is the recovery's, its bodies too: an unlisted action there is asked about, a goal.call let
    // through as a held one is; in a callback's body it is refused
    [Test]
    public async Task AnUnlistedActionInABodyOfARecovery_IsAsked_ACallbacksIsRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var system = app.actor.list.System.Context;
        const string gate = "condition.if(Left=%!error%) { output.write(Data=%!error%); goal.call(Name=\"Tell\") }";
        async Task<Goal> Goal(string text, params (int, string)[] picks)
        {
            var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step(text));
            await Picked(goal, system, picks);
            // listed, and only possible: its place in the code refuses nothing
            await goal.Step[0].Pick.Take(Make.Dict(new Dictionary<string, object?>
                { ["s0_condition.if"] = new Dictionary<string, object?> { ["type"] = "noul", ["noul"] = 0.6 } }, system), [], system);
            return goal;
        }

        var recovery = await Match(await Goal("read 'a.txt', on error if %!error%, write out %!error% and call Tell", (0, "file.read"), (0, "on.error")),
            $"[0] file.read(Path=\"a.txt\"); on.error(Recovery=[{gate}])", system);
        var callback = await Match(await Goal("on start of %!app.goal%, if %!error%, write out %!error% and call Tell", (0, "on.event")),
            $"[0] on.event(Event=%!app.goal.on.start%, When=before, Action={gate})", system);

        await Assert.That(await Asked(recovery)).IsEquivalentTo(new[] { "s0_@recovery.output.write" });
        await Assert.That(callback.Error?.Key).IsEqualTo("StepsRefused");
        await Assert.That(callback.Error!.Message).Contains("output.write isn't one of step 0's actions");
        await Assert.That(callback.Error.Message).DoesNotContain("goal.call isn't one of");
    }

    // `clear %x%, write to %y%`: variable.set is certain on its own, and takes 0.2 of the work; list's 0.75 of what is
    // left makes list.query certain, on a forced choice among list's actions
    private static async Task<Goal> Cleared(global::app.@this app, double list = 0.75)
    {
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("clear %x%, write to %y%"));
        Dictionary<string, object?> Choice(string choice, double confidence, Dictionary<string, object?>? shares = null)
            => new() { ["type"] = "choice", ["choice"] = choice, ["confidence"] = confidence, ["probabilities"] = shares };
        var yes = new Dictionary<string, object?> { ["type"] = "noul", ["noul"] = 0.95 };
        await goal.Step[0].Pick.Take(Make.Dict(new Dictionary<string, object?>
        {
            ["s0_@module"] = Choice("list", list, new() { ["list"] = list, ["variable"] = 0.95 - list }),
            ["s0_variable.set"] = yes, ["s0_@also.list"] = yes, ["s0_list"] = Choice("query", 0.94),
        }, app.actor.list.System.Context), [], app.actor.list.System.Context);
        return goal;
    }
    private const string ClearedAnswer = "[0] variable.set(Name=%x%, Value=null); variable.set(Name=%y%, Value=%x%)";
    private const string LeftId = "s0_@left.list.query";

    // one certain only because a settled module's part of the work was taken away, left out: asked plainly. The code
    // stands unless the answer leans to a yes
    [Test]
    [Arguments(0.06, true)]
    [Arguments(0.5, false)]
    [Arguments(null, false)]
    public async Task ALeftOutAction_CertainOnlyByItsPart_IsAsked_AndANoLetsTheCodeStand(double? yes, bool stands)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = await Cleared(app);
        await Assert.That(goal.Step[0].Pick.Listed.Single(l => l.Name == "list.query").Mark).IsEqualTo(global::app.goal.step.pick.listed.Mark.Certain);

        var asked = await Match(goal, ClearedAnswer, app.actor.list.System.Context);
        await Assert.That(await Asked(asked)).IsEquivalentTo(new[] { LeftId });

        var result = await Match(goal, ClearedAnswer, app.actor.list.System.Context, yes is { } said ? Confirm(LeftId, said) : new());
        await Assert.That(goal.Step[0].Code.Count > 0).IsEqualTo(stands);
        if (!stands) await Assert.That(result.Error!.Message).Contains("step 0 leaves out list.query, which the decider is certain of");
    }

    // one whose module the decider is certain of at stage 1, before any part is taken away: refused at once
    [Test]
    public async Task ALeftOutAction_WhoseModuleIsCertain_IsRefused_NothingAsked()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = await Cleared(app, list: 0.9);

        var result = await Match(goal, ClearedAnswer, app.actor.list.System.Context);

        await Assert.That(result.Error?.Key).IsEqualTo("StepsRefused");
        await Assert.That(result.Error!.Message).Contains("step 0 leaves out list.query, which the decider is certain of");
    }

    // one certain on its own, left out: refused at once
    [Test]
    public async Task ALeftOutAction_CertainOnItsOwn_IsRefused_NothingAsked()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("clear %x%"));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"), (0, "variable.remove"));

        var result = await Match(goal, "[0] variable.set(Name=%x%, Value=null)", app.actor.list.System.Context);

        await Assert.That(result.Error?.Key).IsEqualTo("StepsRefused");
        await Assert.That(result.Error!.Message).Contains("leaves out variable.remove");
    }

    // a line that doesn't parse says why, and nothing of the actions it names
    [Test]
    public async Task ALineThatDoesNotParse_SaysOnlyWhy()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("write out \"b\""));
        await Picked(goal, app.actor.list.System.Context, (0, "output.write"));

        var result = await Match(goal, "[0] file.read(Path=\"b\"", app.actor.list.System.Context);

        await Assert.That(result.Error!.Message).Contains("does not parse");
        await Assert.That(result.Error.Message).DoesNotContain("isn't one of");
    }

    [Test]
    public async Task ANumberTheDeciderConfirms_IsTaken()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = RetryOnce(app.actor.list.User.Context);
        await Picked(goal, app.actor.list.System.Context, (0, "goal.call"), (0, "on.error"));

        var result = await Match(goal, RetryOnceAnswer, app.actor.list.System.Context, Confirm("s0_on.error.RetryCount=1", 0.97));

        await result.IsSuccess();
        await Assert.That(goal.Step[0].Code.Count).IsGreaterThan(0);
    }

    [Test]
    public async Task ANumberTheDeciderDenies_IsRefusedAsInvented()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = RetryOnce(app.actor.list.User.Context);
        await Picked(goal, app.actor.list.System.Context, (0, "goal.call"), (0, "on.error"));

        var result = await Match(goal, RetryOnceAnswer, app.actor.list.System.Context, Confirm("s0_on.error.RetryCount=1", 0.03));

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("StepsRefused");
        await Assert.That(result.Error.Message).Contains("your answer writes 1, which the step doesn't");
    }

    // a step with no code always says why: one left open by its questions holds what was not confirmed, until they are
    // answered
    [Test]
    public async Task AStepLeftOpenByItsQuestions_SaysWhatWasNotConfirmed_UntilTheyAreAnswered()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = RetryOnce(app.actor.list.User.Context);
        await Picked(goal, app.actor.list.System.Context, (0, "goal.call"), (0, "on.error"));

        await Match(goal, RetryOnceAnswer, app.actor.list.System.Context);

        await Assert.That(goal.Step[0].Error?.Key).IsEqualTo("StepUnconfirmed");
        await Assert.That(goal.Step[0].Error!.list.Single().Message).Contains("your answer writes 1");

        await Match(goal, RetryOnceAnswer, app.actor.list.System.Context, Confirm("s0_on.error.RetryCount=1", 0.97));

        await Assert.That(goal.Step[0].Error).IsNull();
    }

    // a number stands from the half up
    [Test]
    [Arguments(0.5, true)]
    [Arguments(0.49, false)]
    public async Task ANumber_StandsFromTheHalfUp(double yes, bool stands)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = RetryOnce(app.actor.list.User.Context);
        await Picked(goal, app.actor.list.System.Context, (0, "goal.call"), (0, "on.error"));

        await Match(goal, RetryOnceAnswer, app.actor.list.System.Context, Confirm("s0_on.error.RetryCount=1", yes));

        await Assert.That(goal.Step[0].Code.Count > 0).IsEqualTo(stands);
    }

    // a query's answer is written back to its list when its step takes the code, once, whatever is asked of or refused in
    // the steps beside it
    [Test]
    public async Task AQueryBesideARefusedStep_IsWrittenBack()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("sort %people%"), Make.Step("write out \"b\""));
        await Picked(goal, app.actor.list.System.Context, (0, "list.query"), (1, "output.write"));

        var result = await Match(goal, "[0] list.query(List=%people%, Query={order: {}})", app.actor.list.System.Context);   // step 1 has no line

        await Assert.That(result.Error!.Detail!.Get("steps", app.actor.list.System.Context)?.Peek().ToString()).IsEqualTo("1");
        await Assert.That(goal.Step[0].Code.Own).IsEquivalentTo(new[] { "list.query", "variable.set" });
    }

    // an input that is no single variable, is %!data% itself, or whose path calls a method, has nothing to write back to: the answer is in %!data%
    [Test]
    [Arguments("[3, 1, 2]")]
    [Arguments("%!data%")]
    [Arguments("[%a%, %b%]")]
    [Arguments("[1, %people%]")]
    [Arguments("%people.first()%")]
    public async Task AQueryOfNoVariableOfItsOwn_IsLeftAlone(string input)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step($"sort {input}"));
        await Picked(goal, app.actor.list.System.Context, (0, "list.query"));

        await (await Match(goal, $"[0] list.query(List={input}, Query={{order: {{}}}})", app.actor.list.System.Context)).IsSuccess();

        await Assert.That(goal.Step[0].Code.Own).IsEquivalentTo(new[] { "list.query" });
    }

    [Test]
    public async Task AQueryBesideAnOpenQuestion_IsWrittenBackOnce()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("sort %people%"), Make.Step("call Flaky, on error retry once, ignore"));
        await Picked(goal, app.actor.list.System.Context, (0, "list.query"), (1, "goal.call"), (1, "on.error"));
        var answer = "[0] list.query(List=%people%, Query={order: {}})\n" + RetryOnceAnswer.Replace("[0]", "[1]");

        await Assert.That(await Asked(await Match(goal, answer, app.actor.list.System.Context))).IsEquivalentTo(new[] { "s1_on.error.RetryCount=1" });
        await Assert.That(goal.Step[0].Code.Own).IsEquivalentTo(new[] { "list.query", "variable.set" });

        await (await Match(goal, answer, app.actor.list.System.Context, Confirm("s1_on.error.RetryCount=1", 0.97))).IsSuccess();
        await Assert.That(goal.Step[0].Code.Own).IsEquivalentTo(new[] { "list.query", "variable.set" });
    }

    // A number is confirmed before anything is refused: among other problems it is still asked of the decider first, and
    // the confirmed read refuses only what is really wrong — the step whose number the decider confirms keeps its answer.
    [Test]
    public async Task AmongOtherProblems_AnUnwrittenNumberIsConfirmedFirst()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("call Flaky, on error retry once, ignore"), Make.Step("write out \"b\""));
        await Picked(goal, app.actor.list.System.Context, (0, "goal.call"), (0, "on.error"), (1, "output.write"));

        var asked = await Match(goal, RetryOnceAnswer, app.actor.list.System.Context);   // step 1 has no line

        await Assert.That(await Asked(asked)).IsEquivalentTo(new[] { "s0_on.error.RetryCount=1" });

        var confirmed = await Match(goal, RetryOnceAnswer, app.actor.list.System.Context, Confirm("s0_on.error.RetryCount=1", 0.97));

        await confirmed.IsFailure();
        await Assert.That(confirmed.Error!.Key).IsEqualTo("StepsRefused");
        await Assert.That(confirmed.Error.Message).Contains("step 1 (\"write out \"b\"\") — has no entry");
        await Assert.That(confirmed.Error.Message).DoesNotContain("your answer writes 1");
        await Assert.That(goal.Step[0].Code.Count).IsGreaterThan(0);
        await Assert.That(confirmed.Error.Detail!.Get("steps", app.actor.list.System.Context)?.Peek().ToString()).IsEqualTo("1");
    }

    // A quoted text carrying \n (BuildGoal/Start's SourceError message): the answer that writes it holds
    // what the step's words say.
    [Test]
    public async Task AQuotedTextWithEscapes_IsHeldByTheAnswerThatWritesIt()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("""set %sourceFixMessages% = [{"Role":"system", "Content":"%sourceFixSystem%"}, {"Role":"user", "Content":"%!error.Key%: %!error.Message%\n\nThe goal:\n%goal%"}]"""));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"));

        var result = await Match(goal, """[0] variable.set(Name=%sourceFixMessages%, Value=[{"Role":"system", "Content":"%sourceFixSystem%"}, {"Role":"user", "Content":"%!error.Key%: %!error.Message%\n\nThe goal:\n%goal%"}])""", app.actor.list.System.Context);

        await result.IsSuccess();
        await Assert.That(goal.Step[0].Code.Count).IsEqualTo(1);
    }

    // A variable is one by its name whatever its case, as the variable list holds it: the answer that writes the
    // step's %greeting% as %Greeting% holds it, both ways.
    [Test]
    public async Task AVariableTheAnswerWritesInAnotherCase_IsTheStepsVariable()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("write out %greeting%"));
        await Picked(goal, app.actor.list.System.Context, (0, "output.write"));

        var result = await Match(goal, "[0] output.write(Data=%Greeting%)", app.actor.list.System.Context);

        await result.IsSuccess();
    }

    // A number is the answer's only when its text writes it: a member its type fills by default (Limit's tool and retry)
    // is no number the answer wrote, so nothing is asked of the decider about it.
    [Test]
    public async Task ANumberTheTypeFilledByDefault_IsNoUnwrittenNumber()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G",
            Make.Step("ask llm %m%, temperature 0.5, at most 50 tokens, write to %answer%"));
        await Picked(goal, app.actor.list.System.Context, (0, "llm.query"), (0, "variable.set"));

        var result = await Match(goal,
            "[0] llm.query(Message=%m%, Temperature=0.5, Limit={\"token\":50}); variable.set(Name=%answer%, Value=%!data%)",
            app.actor.list.System.Context);

        await Assert.That((await Asked(result)).Count).IsEqualTo(0);
        await Assert.That(goal.Step[0].Code.Count).IsGreaterThan(0);
    }

    // A value that refuses itself while its step is read (a query `{}`) is that step's refusal: the read goes on, and the
    // other steps take their code.
    [Test]
    public async Task AValueThatRefusesItselfInTheRead_IsItsStepsRefusal_TheOthersTakeTheirCode()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G",
            Make.Step("query %nums%"), Make.Step("set %x% to \"a\""), Make.Step("set %y% to \"b\""));
        await Picked(goal, app.actor.list.System.Context, (0, "list.query"), (1, "variable.set"), (2, "variable.set"));

        var result = await Match(goal,
            "[0] list.query(List=%nums%, Query={})\n[1] variable.set(Name=%x%, Value=\"a\")\n[2] variable.set(Name=%y%, Value=\"b\")",
            app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("StepsRefused");
        await Assert.That(result.Error.Detail!.Get("steps", app.actor.list.System.Context)?.Peek().ToString()).IsEqualTo("0");
        await Assert.That(result.Error.Message).Contains("step 0 (");
        await Assert.That(goal.Step[1].Code.Count).IsGreaterThan(0);
        await Assert.That(goal.Step[2].Code.Count).IsGreaterThan(0);
    }

    // A variable in a closed-set slot (a choice) stays the variable: the build answer holds it, and the check passes it.
    [Test]
    public async Task AVariableInAChoiceSlot_StaysTheVariable()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G",
            Make.Step("ask llm %m%, model gpt-5.4-nano, cache %!build.setting.cache%, write to %answer%"));
        await Picked(goal, app.actor.list.System.Context, (0, "llm.query"), (0, "variable.set"));

        var result = await Match(goal,
            "[0] llm.query(Message=%m%, Model=\"gpt-5.4-nano\", Cache=%!build.setting.cache%); variable.set(Name=%answer%, Value=%!data%)",
            app.actor.list.System.Context);

        await Assert.That(result.Error?.Message ?? "").DoesNotContain("%!build.setting.cache% is in the step but not in your answer");
        await result.IsSuccess();
    }

    // A refusal quotes the step's own text and the answer's, so the retry copies the step's: an answer whose variable
    // doesn't close names the step's variable it should be.
    [Test]
    public async Task AnAnswerWhoseVariableDoesNotClose_IsRefused_NamingTheStepsVariable()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("set %x% = %!error.data[1]%"));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"));

        var result = await Match(goal, "[0] variable.set(Name=%x%, Value=%!error.data[1%])", app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("the step writes `%!error.data[1]%`");
        await Assert.That(result.Error!.Message).Contains("your answer has `%!error.data[1%]`");
        await Assert.That(result.Error!.Message).Contains("copy it exactly");
    }

    // What the step writes and the answer dropped is quoted to be copied exactly.
    [Test]
    public async Task WhatTheStepWritesAndTheAnswerDropped_IsToBeCopiedExactly()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("set %Name% to \"each element is born typed\""));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"));

        var result = await Match(goal, "[0] variable.set(Name=%Name%, Value=\"each element\")", app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("\"each element is born typed\" is in the step but not in your answer: copy it exactly");
    }

    [Test]
    public async Task AVariableTheStepWrites_MissingFromTheAnswer_IsRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("set %Name% to %other%"));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"));

        var result = await Match(goal, "[0] variable.set(Name=%name%)", app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("%other% is in the step but not in your answer");
        await Assert.That(result.Error!.Message).DoesNotContain("%Name% is in the step");
    }

    // A variable the step writes on its own is missing though it stands inside a path of the answer, when the step writes
    // that path too
    [Test]
    [Arguments("set %seen[%i%]% = %i%", "variable.set(Name=%seen[%i%]%, Value=true)", false)]
    [Arguments("set %seen[%i%]% = %i%", "variable.set(Name=%seen[%i%]%, Value=%i%)", true)]
    [Arguments("write out %i% and %names[%i%]%", "output.write(Data=%names[%i%]%)", false)]
    [Arguments("write out %i% and %names[\"n/%i%\"]%", "output.write(Data=%names[\"n/%i%\"]%)", false)]
    [Arguments("write out %names[%i%]%", "output.write(Data=%names[%i%]%)", true)]
    public async Task AVariableTheStepWritesAloneAndInsideAPath_IsInTheAnswerTwice(string words, string answer, bool isWhole)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step(words));
        await Picked(goal, app.actor.list.System.Context, (0, answer[..answer.IndexOf('(')]));

        var result = await Match(goal, $"[0] {answer}", app.actor.list.System.Context);

        if (isWhole) await result.IsSuccess();
        else await Assert.That(result.Error?.Message ?? "").Contains("%i% is in the step but not in your answer");
    }

    // The answer names the step's variable by its path through the app's variables: the path selects `count`, so the
    // step's %count% is in the answer, though its text isn't.
    [Test]
    public async Task AStepsVariable_NamedByItsPathThroughTheAppsVariables_IsCovered()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("after %count% is set, call Log"));
        await Picked(goal, app.actor.list.System.Context, (0, "on.event"));

        var result = await Match(goal, """[0] on.event(Event=%!app.variable["count"].on.set%, When="after", Action=goal.call(Name="Log"))""",
            app.actor.list.System.Context);

        await result.IsSuccess();
    }

    // a variable that is not the step's, though it starts like it, is refused, its nearest told
    [Test]
    public async Task AnAnswersVariableThatOnlyStartsLikeTheSteps_IsRefused_WithItsNearest()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("set %count% to 1"));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"));

        var result = await Match(goal, "[0] variable.set(Name=%counts%, Value=1)", app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("%count% is in the step but not in your answer: the step writes `%count%`; your answer has `%counts%`");
    }

    // A duration answers itself in its own words (1000 ms is 1s): the step's number is held by the span it is in one
    // of its units, so `sleep 1000 ms` builds as `sleep 2 seconds` does; a number it isn't in any unit is still missing.
    [Test]
    [Arguments("sleep 1000 ms", "1000ms", null)]
    [Arguments("sleep 2 seconds", "2s", null)]
    [Arguments("sleep 7 seconds", "1s", "7 is in the step but not in your answer")]
    public async Task ADurationHoldsTheNumberItIsInAUnit(string step, string duration, string? refused)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step(step));
        await Picked(goal, app.actor.list.System.Context, (0, "timer.sleep"));

        var result = await Match(goal, $"""[0] timer.sleep(Duration="{duration}")""", app.actor.list.System.Context);

        if (refused == null) await result.IsSuccess();
        else
        {
            await result.IsFailure();
            await Assert.That(result.Error!.Message).Contains(refused);
        }
    }

    // A text made of the step's own pieces isn't invented (schema row 35, 219); a piece the step doesn't write still is,
    // and is named.
    [Test]
    [Arguments("add \" world\" to %note%", "variable.set(Name=%note%, Value=\"%note% world\")", null)]
    [Arguments("add \" world\" to %note%", "variable.set(Name=%note%, Value=\"%note% friend\")", "%note% friend")]
    [Arguments("add \" world\" to %note%", "variable.set(Name=%note%, Value=\"%other% world\")", "%other%")]
    [Arguments("set %name% = %first% + \" \" + %last%", "variable.set(Name=%name%, Value=\"%first% %last%\")", null)]
    public async Task ATextOfTheStepsOwnPieces_IsNotInvented(string step, string answer, string? refused)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step(step));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"));

        var result = await Match(goal, "[0] " + answer, app.actor.list.System.Context);

        if (refused == null) await result.IsSuccess();
        else
        {
            await result.IsFailure();
            await Assert.That(result.Error!.Message).Contains(refused);
        }
    }

    // A number the step writes is one of its markers: an answer that drops it (no Operator, no Right) is refused,
    // never taken silently.
    [Test]
    public async Task ANumberTheStepWrites_MissingFromTheAnswer_IsRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("""if %itemCount% is 0, write out "Your cart is empty" """.TrimEnd()));
        await Picked(goal, app.actor.list.System.Context, (0, "condition.if"), (0, "output.write"));

        var result = await Match(goal, """[0] condition.if(Left=%itemCount%) { output.write(Data="Your cart is empty") }""", app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("0 is in the step but not in your answer: give it to the action that needs it");
    }

    // A step number equal to a chosen action's [Default] is covered: the default is frozen into the .pr's default
    // rows, so the program holds the number even though the answer leaves the property unset. (math.random's Max
    // defaults to 100.) A different unwritten number — 50, with Max still at its 100 default — is still refused.
    [Test]
    public async Task ANumberEqualToAChosenActionsDefault_IsCovered_AnotherUnwrittenNumberIsStillRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var context = app.actor.list.System.Context;

        var covered = Make.Goal(app.actor.list.User.Context, "G", Make.Step("get random number between 1 and 100, write to %rand%"));
        await Picked(covered, context, (0, "math.random"), (0, "variable.set"));
        var ok = await Match(covered, "[0] math.random(Min=1); variable.set(Name=%rand%, Value=%!data%)", context);

        var other = Make.Goal(app.actor.list.User.Context, "G", Make.Step("get random number between 1 and 50, write to %rand%"));
        await Picked(other, context, (0, "math.random"), (0, "variable.set"));
        var refused = await Match(other, "[0] math.random(Min=1); variable.set(Name=%rand%, Value=%!data%)", context);

        await Assert.That(ok.Error?.Message ?? "").DoesNotContain("is in the step but not in your answer");
        await refused.IsFailure();
        await Assert.That(refused.Error!.Message).Contains("50 is in the step but not in your answer");
    }

    // A quoted literal is held by one of the answer's values, never by the line's syntax: `if "= %oldHash%" is
    // "= %hash%"` answered Left=%oldHash%, Operator="==" dropped the "= " the step wrote (the line's `Left=%oldHash%`
    // holds the characters, no value does) — refused; written whole, taken.
    [Test]
    public async Task AQuotedLiteral_OnlyInTheLinesSyntax_IsRefused_AndHeldByAValue_IsTaken()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var context = app.actor.list.System.Context;
        Goal Checked()
        {
            var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("""if "= %oldHash%" is "= %hash%", call Keep"""));
            return goal;
        }

        var dropped = Checked();
        await Picked(dropped, context, (0, "condition.if"), (0, "goal.call"));
        var refused = await Match(dropped, """[0] condition.if(Left=%oldHash%, Operator="==", Right=%hash%) { goal.call(Name="Keep") }""", context);

        var whole = Checked();
        await Picked(whole, context, (0, "condition.if"), (0, "goal.call"));
        var taken = await Match(whole, """[0] condition.if(Left="= %oldHash%", Operator="==", Right="= %hash%") { goal.call(Name="Keep") }""", context);

        await refused.IsFailure();
        await Assert.That(refused.Error!.Message).Contains("\"= %oldHash%\" is in the step but not in your answer");
        await Assert.That(taken.Error?.Message ?? "").DoesNotContain("is in the step but not in your answer");
    }

    // A %!…% the answer names reads one of plang's own — a run's binding (%!data%), a shortcut, the app's, a module's
    // setting; one naming nothing (%!photo.png%, a file named as if it were one) is refused, never saved to read nothing
    [Test]
    public async Task ABangVariableNamingNothing_IsRefused_PlangsOwnAreTaken()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var context = app.actor.list.System.Context;
        async Task<string> Refusal(string step, string pick, string answer)
        {
            var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step(step));
            await Picked(goal, context, (0, pick));
            return (await Match(goal, answer, context)).Error?.Message ?? "";
        }

        var photo = await Refusal("upload 'photo.png' to %url%", "http.upload", """[0] http.upload(Url=%url%, Content=%!photo.png%)""");
        await Assert.That(photo).Contains("%!photo.png% names nothing plang has");

        foreach (var named in new[] { "%!data%", "%!goal.Name%", "%!app.Name%", "%!llm.setting.cache%",
            // a shortcut, though none is in play while building
            "%!error%", "%!error.Message%", "%!test%", "%!event%" })
        {
            var taken = await Refusal($"write out {named}", "output.write", $"[0] output.write(Data={named})");
            await Assert.That(taken).DoesNotContain("names nothing plang has");
        }
    }

    // A path a step writes bare is a marker like a quoted literal: `pack /photos to /backup/photos.tar.gz` answered with
    // neither path is refused, answered with both is taken; a word with a slash (and/or) is no path
    [Test]
    public async Task ABarePath_DroppedFromTheAnswer_IsRefused_KeptIsTaken()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var context = app.actor.list.System.Context;
        async Task<string> Refusal(string step, string pick, string answer)
        {
            var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step(step));
            await Picked(goal, context, (0, pick));
            return (await Match(goal, answer, context)).Error?.Message ?? "";
        }
        const string pack = "pack /photos to /backup/photos.tar.gz";

        var dropped = await Refusal(pack, "archive.pack", "[0] archive.pack(Value=%!data%)");
        var kept = await Refusal(pack, "archive.pack", """[0] archive.pack(Value="/photos", To="/backup/photos.tar.gz")""");
        var prose = await Refusal("write out \"x\" and/or \"y\"", "output.write", """[0] output.write(Data="x and/or y")""");

        await Assert.That(dropped).Contains("/photos is in the step but not in your answer");
        await Assert.That(dropped).Contains("/backup/photos.tar.gz is in the step but not in your answer");
        await Assert.That(kept).DoesNotContain("is in the step but not in your answer");
        await Assert.That(prose).DoesNotContain("/or is in the step");
    }

    // A value answers whether it holds what the step quoted: `split %csv% by ","` answered with the named separator
    // comma keeps the "," — a separator holds its characters
    [Test]
    public async Task AQuotedLiteral_HeldByANamedValue_IsTaken()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var context = app.actor.list.System.Context;
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("""split %csv% by ",", write to %parts%"""));
        await Picked(goal, context, (0, "list.split"));

        var result = await Match(goal, """[0] list.split(Value=%csv%, Separator="comma"); variable.set(Name=%parts%, Value=%!data%)""", context);

        await Assert.That(result.Error?.Message ?? "").DoesNotContain("is in the step but not in your answer");
    }

    // One quoted text can give a name and its value: a dict holds it as the entry of that name, whose value holds the
    // rest. Another name, a value that lost a word and a name with nothing after it hold no such text.
    [Test]
    [Arguments("header \"Authorization: Bearer %password%\"", "Header={Authorization: \"Bearer %password%\"}", true)]
    [Arguments("header \"X-Plain: mine\"", "Header={\"X-Plain\": \"mine\"}", true)]
    [Arguments("header \"X-Count: 5\"", "Header={\"X-Count\": 5}", true)]
    [Arguments("header \"X-Plain=%password%\"", "Header={\"X-Plain\": %password%}", true)]
    [Arguments("header \"X-At: 10:30\"", "Header={\"X-Other\": \"a\", \"X-At\": \"10:30\"}", true)]
    [Arguments("header \"Authorization: Bearer %password%\"", "Header={Authorisation: \"Bearer %password%\"}", false)]
    [Arguments("header \"Authorization: Bearer %password%\"", "Header={Authorization: %password%}", false)]
    [Arguments("header \"X-Plain: mine and yours\"", "Header={\"X-Plain\": \"mine yours\"}", false)]
    [Arguments("header \"X-Plain:\"", "Header={\"X-Plain\": \"mine\"}", false)]
    [Arguments("header \"X-Plain mine\"", "Header={\"X-Plain\": \"mine\"}", false)]
    public async Task ANameAndItsValueInOneQuotedText_IsHeldByTheDictsEntry(string words, string header, bool isHeld)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step($"post to \"http://127.0.0.1:8765/login\", {words}, write to %response%"));
        await Picked(goal, app.actor.list.System.Context, (0, "http.request"), (0, "variable.set"));

        var result = await Match(goal, $"[0] http.request(Url=\"http://127.0.0.1:8765/login\", Method=\"POST\", {header}); variable.set(Name=%response%, Value=%!data%)", app.actor.list.System.Context);

        var message = result.Error?.Message ?? "";
        if (isHeld) await Assert.That(message).DoesNotContain("in the step but not in your answer");
        else await Assert.That(message).Contains(words[words.IndexOf('"')..] + " is in the step but not in your answer");
    }

    // A row answers as it is written: what a variable in it holds is never read, for a text or for a number. A digit the
    // rows write is held.
    [Test]
    [Arguments("""{"p": "%x%", "n": 5}""")]
    [Arguments("""["%x%", 5]""")]
    [Arguments("""{"p": "id %x%", "n": 5}""")]
    [Arguments("""{"p": {"q": "%x%"}, "n": 5}""")]
    public async Task WhatAVariableInARowHolds_IsNotHeld(string value)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("x", "41");
        var action = await context.Action($"output.write(Data={value})");
        var written = action["Data"]!.Data(context).Peek();
        var opened = written is global::app.type.item.source source ? source.Read(context) : written;

        await Assert.That(await opened.Holds((global::app.type.item.number.@this)41, context)).IsFalse();
        await Assert.That(await opened.Holds("41", context)).IsFalse();
        await Assert.That(await opened.Holds((global::app.type.item.number.@this)5, context)).IsTrue();
    }

    // the step as the tester wrote it, and the answer the llm gives it first
    [Test]
    public async Task AHeaderWithASecretInItsText_IsBuiltAsItsNameAndValue()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("""post to "http://127.0.0.1:8765/login", header "Authorization: Bearer %password%", body {"user": "anna", "password": %password%}, write to %response%"""));
        await Picked(goal, app.actor.list.System.Context, (0, "http.request"), (0, "variable.set"));

        var result = await Match(goal, """[0] http.request(Url="http://127.0.0.1:8765/login", Method="POST", Header={Authorization: "Bearer %password%"}, Body={user: "anna", password: %password%}); variable.set(Name=%response%, Value=%!data%)""", app.actor.list.System.Context);

        await result.IsSuccess();
    }

    [Test]
    public async Task ANumberTheStepWrites_HeldByTheAnswer_IsTaken()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("""if %itemCount% is 0, write out "Your cart is empty" """.TrimEnd()));
        await Picked(goal, app.actor.list.System.Context, (0, "condition.if"), (0, "output.write"));

        var result = await Match(goal, """[0] condition.if(Left=%itemCount%, Operator="==", Right=0) { output.write(Data="Your cart is empty") }""", app.actor.list.System.Context);

        await result.IsSuccess();
    }

    // An answer that escapes the escape (\\n: a backslash and an n, not a line break) doesn't hold what the
    // step's words say — refused, and the refusal shows what the answer wrote instead.
    [Test]
    public async Task AQuotedTextWithEscapes_WrittenDoublyEscaped_IsRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("""set %messages% = [{"Role":"user", "Content":"%why%\n\nThe goal:\n%goal%"}]"""));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"));

        var result = await Match(goal, """[0] variable.set(Name=%messages%, Value=[{"Role":"user", "Content":"%why%\\n\\nThe goal:\\n%goal%"}])""", app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("your answer doubles its backslashes");
    }

    // A single-quoted text holding " is held by its characters, never by the form formal writes it in (\"), with variables
    // in it or without; an answer that drops the quotes round a variable drops what the step says.
    [Test]
    [Arguments("""ask user 'Allow "%path%"? The app in "%folder%" asks.', write to %answer%""",
        """output.ask(Question="Allow \"%path%\"? The app in \"%folder%\" asks.")""", null)]
    [Arguments("""ask user 'Allow "%path%"? The app in "%folder%" asks.', write to %answer%""",
        """output.ask(Question="Allow %path%? The app in \"%folder%\" asks.")""", "is in the step but not in your answer")]
    [Arguments("""ask user 'Allow "it"?', write to %answer%""", """output.ask(Question="Allow \"it\"?")""", null)]
    // an escape beside a variable is the step's when it is written once: doubled, it is a backslash the step never said
    [Arguments("""ask user "Allow it?\n%path%", write to %answer%""", """output.ask(Question="Allow it?\n%path%")""", null)]
    [Arguments("""ask user "Allow it?\n%path%", write to %answer%""", """output.ask(Question="Allow it?\\n%path%")""", "your answer doubles its backslashes")]
    public async Task AQuotedTextHoldingAQuote_IsHeldByItsCharacters(string step, string ask, string? refusal)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step(step));
        await Picked(goal, app.actor.list.System.Context, (0, "output.ask"), (0, "variable.set"));

        var result = await Match(goal, $"[0] {ask}; variable.set(Name=%answer%, Value=%!data%)", app.actor.list.System.Context);

        if (refusal == null) await result.IsSuccess();
        else await Assert.That(result.Error?.Message ?? "").Contains(refusal);
    }

    [Test]
    public async Task OneLinePerStep_EachStepTakesItsCode()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = MenuModule(app.actor.list.User.Context);
        await Picked(goal, app.actor.list.System.Context, MenuModulePicks);

        var result = await Match(goal, NanoAnswer, app.actor.list.System.Context);

        await result.IsSuccess();
        await Assert.That(goal.Step.Items().All(s => s.Code.Count > 0)).IsTrue();
    }

    [Test]
    public async Task AStepWithNoLine_IsRefusedByName_AndStaysOpen()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = MenuModule(app.actor.list.User.Context);
        await Picked(goal, app.actor.list.System.Context, MenuModulePicks);

        // the merged else is asked about first
        var result = await Match(goal, MiniMergedAnswer, app.actor.list.System.Context, Confirm("s2_@main.condition.else", 0.03));

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("StepsRefused");
        await Assert.That(result.Error.Message).Contains("step 3 (\"if %module.Action.Count% is more than 1");
        await Assert.That(result.Error.Message).Contains("has no entry");
        await Assert.That(goal.Step[3].Code.Count).IsEqualTo(0);
        await Assert.That(goal.Step[0].Code.Count).IsGreaterThan(0);
    }

    [Test]
    public async Task AnEmptyLine_IsRefusedAsNotReading()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("write out \"a\""), Make.Step("write out \"b\""));
        await Picked(goal, app.actor.list.System.Context, (0, "output.write"), (1, "output.write"));

        var result = await Match(goal, "[0] output.write(Data=\"a\")\n[1] ", app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("— does not parse, in: [1]");
        await Assert.That(result.Error!.Message).Contains("a step holds at least one action");
    }

    [Test]
    public async Task AnExtraLine_AndATwiceAnsweredStep_AreRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("write out \"a\""));
        await Picked(goal, app.actor.list.System.Context, (0, "output.write"));

        var result = await Match(goal, "[0] output.write(Data=\"a\")\n[0] output.write(Data=\"a\")\n[1] output.write(Data=\"b\")", app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("entry 1 is extra: the goal has 1 steps");
        await Assert.That(result.Error.Message).Contains("step [0] is answered twice");
    }

    // A lone `- if %count% > 0` with two steps indented under it: nano copied step 1 into step 0's body.
    private static Goal MaybeProcess(global::app.actor.context.@this context) => Make.Goal(context, "MaybeProcess",
        Make.Step("if %count% > 0"),
        Make.Step("call ProcessItems", 1),
        Make.Step("write out \"done\"", 1));

    private const string NanoChildOverIndentAnswer = """
        [0] condition.if(Left=%count%, Operator=">", Right=0) { goal.call(Name="ProcessItems") }
        [1] goal.call(Name="ProcessItems")
        [2] output.write(Data="done")
        """;

    // The copy is the builder's to drop: build.fold places the indented steps as the body anyway.
    [Test]
    public async Task ABodyCopyingTheIndentedSteps_IsDropped()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = MaybeProcess(app.actor.list.User.Context);
        await Picked(goal, app.actor.list.System.Context, (0, "condition.if"), (1, "goal.call"), (2, "output.write"));

        var result = await Match(goal, NanoChildOverIndentAnswer, app.actor.list.System.Context);

        await result.IsSuccess();
        await Assert.That(goal.Step[0].Code[0].Child.Count).IsEqualTo(0);
    }

    [Test]
    public async Task ABodyTheIndentedStepsDontHold_IsRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = MaybeProcess(app.actor.list.User.Context);
        await Picked(goal, app.actor.list.System.Context, (0, "condition.if"), (0, "variable.set"), (1, "goal.call"), (2, "output.write"));

        var answer = NanoChildOverIndentAnswer.Replace("{ goal.call(Name=\"ProcessItems\") }", "{ variable.set(Name=%x%, Value=1) }");
        // its number is asked first; the confirmed read refuses the body
        var asked = await Match(goal, answer, app.actor.list.System.Context);
        await Assert.That(await Asked(asked)).IsEquivalentTo(new[] { "s0_variable.set.Value=1" });
        var result = await Match(goal, answer, app.actor.list.System.Context, Confirm("s0_variable.set.Value=1", 0.03));

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains(
            "step 0's body is the steps indented under it (1, 2); the builder places them — write step 0 without { } and each indented step on its own line");
    }

    // A retry answers only the refused steps: the others keep the code they took.
    [Test]
    public async Task ARetry_AnswersOnlyTheRefusedSteps()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = MenuModule(app.actor.list.User.Context);
        await Picked(goal, app.actor.list.System.Context, MenuModulePicks);
        await Match(goal, MiniMergedAnswer, app.actor.list.System.Context);
        var kept = goal.Step[0].Code;

        var retry = await Match(goal,
            "[3] condition.if(Left=%module.Action.Count%, Operator=\">\", Right=1) { list.add(ListName=%choices%, Value=\"%module.Name%.%actionAnswer[key].choice%\") }",
            app.actor.list.System.Context);

        await Assert.That(goal.Step[0].Code).IsSameReferenceAs(kept);
        await Assert.That(goal.Step[3].Code.Count).IsGreaterThan(0);
        await Assert.That(retry.Error?.Message ?? "").DoesNotContain("step 3");
    }

    // checkout[4], round 9: an inverted `if … { }` and a condition.else the step never had — one
    // refusal, every problem in it (the eval's checkout[4] check, formal_check.py).
    [Test]
    public async Task ARefusedStep_ReportsEveryProblemAtOnce()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Checkout",
            Make.Step("read file 'orders/%orderId%.json', write to %order%", Make.Action(app.actor.list.User.Context, "file", "read", ("Path", "x"))),
            Make.Step("count %order.items%, write to %itemCount%", Make.Action(app.actor.list.User.Context, "list", "count", ("ListName", "%order.items%"))),
            Make.Step("write out \"a\"", Make.Action(app.actor.list.User.Context, "output", "write", ("Data", "a"))),
            Make.Step("write out \"b\"", Make.Action(app.actor.list.User.Context, "output", "write", ("Data", "b"))),
            Make.Step("if %order.coupon% is not empty, call ApplyCoupon code=%order.coupon%, order=%order%"));
        await Picked(goal, app.actor.list.System.Context, (4, "condition.if"), (4, "goal.call"));

        var result = await Match(goal,
            "[4] condition.if(Left=%order.coupon%, Operator=isempty, Right=null) { } ; condition.else() { goal.call(Name=\"ApplyCoupon\", Parameter=[{code: %order.coupon%}, {order: %order%}]) }",
            app.actor.list.System.Context, Confirm("s4_@main.condition.else", 0.03));

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains(
            "the if runs nothing: write what it runs in the step itself, or as a step indented below it (in formal, inside the if's `{ }`)");
        await Assert.That(result.Error.Message).Contains("condition.else isn't one of step 4's actions (condition.if, goal.call)");
    }

    // Cover's inverse check (a text the answer writes must be the step's) reads the step's quoted
    // literals as the step means them: an escaped-quote json literal in the step is held by the answer's
    // unescaped value, so the step is not refused. The invented-text negative stays (ScopeTests).
    [Test]
    public async Task AnEscapedQuoteJsonLiteral_IsHeldByTheAnswer_NotRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Start", Make.Step("set %x% = \"{\\\"port\\\":8080}\""));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"));

        var result = await Match(goal, """
            [0] variable.set(Name=%x%, Value="{\"port\":8080}")
            """, app.actor.list.System.Context);

        await result.IsSuccess();
    }

    // An on.error must do something when it takes the failure (retry, recover, or carry on). An empty
    // on.error is refused — this catches the common mis-build where the recovery is hoisted to a
    // top-level action AFTER the clause instead of inside Recovery. Structural, reads no words.
    [Test]
    public async Task AnOnErrorThatDoesNothing_IsRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step("call Flaky, on error"));
        await Picked(goal, app.actor.list.System.Context, (0, "goal.call"), (0, "on.error"));

        var result = await Match(goal, "[0] goal.call(Name=\"Flaky\"); on.error()", app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("on.error does nothing");
    }

    // A step's on.error belongs to the action that fails, not to the set that keeps that action's answer — however
    // the set came to stand between them: appended by the build's write-back (a destination-less query), or written
    // before the clause (`set %sum% = %a% + %b%, on error …`). Built, written as the .pr, read back and run, as a
    // built app runs it: the failing action's error is caught.
    [Test]
    [Arguments("sort %people%, on error set %caught% = true",
        "[1] list.query(List=%people%, Query={order: {}}); on.error(Recovery=[variable.set(Name=%caught%, Value=true)])",
        "list.query")]
    [Arguments("set %sum% = %people% + 1, on error set %caught% = true",
        "[1] math.add(A=%people%, B=1); variable.set(Name=%sum%, Value=%!data%); on.error(Recovery=[variable.set(Name=%caught%, Value=true)])",
        "math.add")]
    public async Task AnOnErrorAfterTheKeptAnswer_CatchesTheActionThatFails(string text, string answer, string action)
    {
        var root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang_keptclause_" + Guid.NewGuid().ToString("N")[..8])).FullName;
        await using var app = global::PLang.Tests.Parent.App(root).Testing().Building();
        var user = app.actor.list.User.Context;
        var goal = Make.Goal(user, "Start", "/Start.goal",
            Make.Step("set %people% = [{\"name\": \"b\"}, {\"name\": \"a\"}]"),
            Make.Step(text));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"), (1, action), (1, "on.error"), (1, "variable.set"));

        var built = await Match(goal, "[0] variable.set(Name=%people%, Value=[{\"name\": \"b\"}, {\"name\": \"a\"}])\n" + answer,
            app.actor.list.System.Context);
        await built.IsSuccess();

        var loaded = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(app, goal);
        await loaded.Start(user);

        await Assert.That((await user.Variable.Get("caught")).IsInitialized).IsTrue();
    }

    [Test]
    public async Task AnOnErrorThatRetriesIgnoresOrRecovers_IsNotRefusedForDoingNothing()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        foreach (var (text, answer) in new[]
        {
            ("call Flaky, on error ignore", "[0] goal.call(Name=\"Flaky\"); on.error(Ignore=true)"),
            ("call Flaky, on error retry 2 times", "[0] goal.call(Name=\"Flaky\"); on.error(RetryCount=2)"),
            ("call Flaky, on error call Rollback", "[0] goal.call(Name=\"Flaky\"); on.error(Recovery=[goal.call(Name=\"Rollback\")])"),
        })
        {
            var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step(text));
            await Picked(goal, app.actor.list.System.Context, (0, "goal.call"), (0, "on.error"));
            var result = await Match(goal, answer, app.actor.list.System.Context);
            await result.IsSuccess();
        }
    }

    [Test]
    [Arguments("call Make, on error call Noted", "goal.call(Name=\"Make\"); on.error(Recovery=[goal.call(Name=\"Noted\")])", "goal.call", true)]
    [Arguments("read a.txt, on error read b.txt", "file.read(Path=\"a.txt\"); on.error(Recovery=[file.read(Path=\"b.txt\")])", "file.read", true)]
    [Arguments("read a.txt, on error read a.txt", "file.read(Path=\"a.txt\"); on.error(Recovery=[file.read(Path=\"a.txt\")])", "file.read", false)]
    public async Task ARecovery_IsRefusedOnlyWhenItIsWrittenAsTheActionItStandsOn(string text, string answer, string action, bool builds)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "G", Make.Step(text));
        await Picked(goal, app.actor.list.System.Context, (0, action), (0, "on.error"));

        var result = await Match(goal, "[0] " + answer, app.actor.list.System.Context);

        if (builds) await result.IsSuccess();
        else await Assert.That(result.Error?.Message ?? "").Contains("the action it is a clause of");
    }
}
