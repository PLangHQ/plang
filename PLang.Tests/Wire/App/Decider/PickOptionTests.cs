namespace PLang.Tests.App.Decider;

// The pick's options: what a property's type offers for a step (a closed set its options, any other the step's own
// variables, as written), the chosen options riding the starting line, and an action's chosen options carried whether
// the decider is certain of it or not.
public class PickOptionTests : System.IAsyncDisposable
{
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(Fixture.Root(), "os")).Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await _app.DisposeAsync();

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    private global::app.goal.step.@this Step(string text)
        => Make.Goal(Ctx, "G", "/G.goal", Make.Step(text, 0)).Step[0];

    private global::app.type.item.dict.@this Answer(params (string Id, object Value)[] answers)
        => Make.Dict(answers.ToDictionary(a => a.Id, a => a.Value), Ctx);

    private static Dictionary<string, object?> Choice(string choice, double confidence = 0.95, Dictionary<string, object?>? probabilities = null)
        => new() { ["type"] = "choice", ["choice"] = choice, ["confidence"] = confidence, ["probabilities"] = probabilities };

    private static Dictionary<string, object?> Yes(double score) => new() { ["type"] = "noul", ["noul"] = score };

    // each offer as it writes itself into a formal line
    private async Task<List<string>> Formal(IReadOnlyList<global::app.type.item.@this> offers)
    {
        var lines = new List<string>();
        foreach (var o in offers)
        {
            var writer = new global::app.goal.step.action.formal.Writer(_app.actor.list.System.Context);
            await o.Output(writer);
            lines.Add(writer.ToString());
        }
        return lines;
    }

    // what a type offers for a step: a closed set its options (each a choice); any other the step's own variables, each once
    [Test]
    public async Task AChoiceOffersItsOptions_AnyOtherTypeTheStepsVariables()
    {
        var step = Step("foreach %person% as %value% with key %field%, read 'x.md' into %value%");
        var template = _app.Module("file")["read"]!["Template"]!.Type;
        var item = _app.Module("loop")["foreach"]!["Item"]!.Type;

        var options = await template.Offers(step);
        await Assert.That(options.All(o => o is global::app.type.item.choice.IChoice)).IsTrue();
        await Assert.That(await Formal(options)).Contains("\"plang\"");
        await Assert.That(await Formal(await item.Offers(step))).IsEquivalentTo(new[] { "%person%", "%value%", "%field%" });
    }

    // a goal is offered what any open type is — the step's variables; never the goals it could call, which goal.call
    // finds itself
    [Test]
    public async Task AGoal_IsOfferedTheStepsVariables_NeverTheGoals()
    {
        var goal = Make.Goal(Ctx, "Modules", "/docs/Modules.goal", Make.Step("call goal Page module=%m%", 0));
        goal.Child.Add(Make.Goal(Ctx, "Page", "/docs/Modules.goal"));

        var offers = await _app.Module("goal")["call"]!["Name"]!.Type.Offers(goal.Step[0]);

        await Assert.That(await Formal(offers)).IsEquivalentTo(new[] { "%m%" });
    }

    // a conversation is offered only what can continue one: a variable the build's walk knows as a list is left out (no
    // candidates — only none); an earlier query's answer, which the walk can't type, stays
    [Test]
    public async Task AConversationIsOfferedOnlyWhatCanContinueOne()
    {
        var conversation = _app.Module("llm")["query"]!["Conversation"]!.Type;
        var listed = Make.Goal(Ctx, "D6", "/D6.goal",
            Make.Step("set %items% = [\"b\", \"a\"]", Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "items", "variable"),
                ("Value", new List<object?> { "b", "a" }))),
            Make.Step("ask llm \"Sort these: %items%\", write to %answer%", 0));
        var answered = Make.Goal(Ctx, "Chat", "/Chat.goal",
            Make.Step("ask llm \"hi\", write to %a%", Make.Action(Ctx, "llm", "query", ("Message", "hi")),
                Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "a", "variable"), ("Value", "%!data%"))),
            Make.Step("ask llm \"more\", continue %a%", 0));

        await listed.Step.Scope(Ctx);
        await answered.Step.Scope(Ctx);

        // the step's own write-to is all that's left, and the pick never offers where the answer goes: only none
        await Assert.That(await Formal(await conversation.Offers(listed.Step[1]))).IsEquivalentTo(new[] { "%answer%" });
        await Assert.That(await Formal(await conversation.Offers(answered.Step[1]))).IsEquivalentTo(new[] { "%a%" });

        // a dict can be a conversation (its members), so one set from a dict is offered
        var dicted = Make.Goal(Ctx, "Dict", "/Dict.goal",
            Make.Step("set %c% = {continue: %a%}", Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "c", "variable"),
                ("Value", new Dictionary<string, object?> { ["mood"] = "calm" }))),
            Make.Step("ask llm \"go on\", conversation %c%", 0));
        await dicted.Step.Scope(Ctx);
        await Assert.That(await Formal(await conversation.Offers(dicted.Step[1]))).IsEquivalentTo(new[] { "%c%" });
    }

    // a bool is a closed pair: offered true and false, never the step's variable; a formal true still reads
    [Test]
    public async Task ABoolIsOfferedTrueAndFalse_NeverAVariable()
    {
        var step = Step("set default %flag% = true");

        var offers = await Formal(await _app.Module("variable")["set"]!["Default"]!.Type.Offers(step));
        var read = await new global::app.goal.step.action.formal.Reader(step, _app.module)
            .Read("variable.set(Name=%flag%, Value=true, Default=true)", Ctx);

        await Assert.That(offers).IsEquivalentTo(new[] { "true", "false" });
        await read.IsSuccess();
    }

    // a type is offered by the plang type names, never one plang keeps for itself
    [Test]
    public async Task ATypeOffersThePlangTypeNames()
    {
        var offers = await Formal(await _app.Module("variable")["set"]!["Type"]!.Type.Offers(Step("set %p% = \"a.txt\" as path")));

        await Assert.That(offers).Contains("\"path\"");
        await Assert.That(offers).Contains("\"text\"");
        await Assert.That(offers).DoesNotContain("\"wire\"");
    }

    // a type the decider picked rides the starting line in quotes — and it reads, once the writer fills the slots and
    // leaves out the optional properties the step doesn't name
    [Test]
    public async Task APickedType_RidesTheStartingLine_AndReads()
    {
        var set = Step("set %p% = \"a.txt\" as path");
        await set.Pick.Take(Answer(
            ("s0_variable.set", Yes(0.99)),
            ("s0_@option.variable.set.Type", Choice("path"))), [], Ctx);

        await Assert.That(set.Pick.Formal!).Contains("variable.set(Name, Value, Type=\"path\", Default?)");
        var written = System.Text.RegularExpressions.Regex.Replace(set.Pick.Formal!, @", \w+\?", "")
            .Replace("Name, Value", "Name=%p%, Value=\"a.txt\"");
        var read = await new global::app.goal.step.action.formal.Reader(set, _app.module).Read(written, Ctx);
        await read.IsSuccess();
    }

    // whether a type's offers are all it can be is the type's own answer: a choice's options and a bool's pair are; a
    // goal's, the step's variables and a separator's named kinds beside variables are not
    [Test]
    public async Task AChoiceAndABoolAreClosed_AGoalAVariableAndASeparatorAreNot()
    {
        await Assert.That(_app.Module("on")["error"]!["Order"]!.Type.IsClosed).IsTrue();
        await Assert.That(_app.Module("variable")["set"]!["Default"]!.Type.IsClosed).IsTrue();
        await Assert.That(_app.Module("goal")["call"]!["Name"]!.Type.IsClosed).IsFalse();
        await Assert.That(_app.Module("loop")["foreach"]!["Item"]!.Type.IsClosed).IsFalse();
        await Assert.That(_app.Module("list")["join"]!["Separator"]!.Type.IsClosed).IsFalse();
    }

    // an option of a closed set the decider answered none for, written by the code, is invented — refused with the hint
    // to leave it out; one the decider chose stays the code's; an option of an open set answered none (a goal no offer
    // names, the step's variables, a separator) is the decider's guess and never refuses the writer
    [Test]
    public async Task AClosedOptionAnsweredNone_WrittenAnyway_IsRefused_AnOpenOneIsNot()
    {
        async Task<List<string>> Refused(string text, string[] actions, (string, object)[] options, string formal)
        {
            var step = Step(text);
            await step.Pick.Take(Answer(actions.Select(a => ($"s0_{a}", (object)Yes(0.99))).ToArray()), [], Ctx);
            await step.Pick.Take(Answer(options), [], Ctx);
            var read = await new global::app.goal.step.action.formal.Reader(step, _app.module).Read(formal, Ctx);
            await read.IsSuccess();
            return (await step.Pick.Agree((global::app.goal.step.action.list.@this)read.Peek()!, formal, Ctx)).Refused;
        }
        const string retry = "read 'x.txt', on error retry 2 times, then call Rollback";
        string[] readAndRetry = ["file.read", "on.error"];

        var invented = await Refused(retry, readAndRetry, [("s0_@option.on.error.Order", Choice("none"))],
            """file.read(Path="x.txt"); on.error(RetryCount=2, Order=GoalFirst, Recovery=[goal.call(Name="Rollback")])""");
        var left = await Refused(retry, readAndRetry, [("s0_@option.on.error.Order", Choice("none"))],
            """file.read(Path="x.txt"); on.error(RetryCount=2, Recovery=[goal.call(Name="Rollback")])""");
        var chosen = await Refused("read 'x.txt', on error call Fallback then retry", readAndRetry,
            [("s0_@option.on.error.Order", Choice("GoalFirst"))],
            """file.read(Path="x.txt"); on.error(RetryCount=1, Order=GoalFirst, Recovery=[goal.call(Name="Fallback")])""");
        var unoffered = await Refused("call Finalize", ["goal.call"], [("s0_@option.goal.call.Name", Choice("none"))],
            """goal.call(Name="Finalize")""");
        var guessed = await Refused("foreach %products% as %product%, call Ship", ["loop.foreach", "goal.call"],
            [("s0_@option.loop.foreach.Item", Choice("none"))],
            """loop.foreach(Collection=%products%, Item=%product%); goal.call(Name="Ship")""");
        var separated = await Refused("join %names% with ';'", ["list.join"], [("s0_@option.list.join.Separator", Choice("none"))],
            """list.join(ListName=%names%, Separator=";")""");

        await Assert.That(invented).Contains("step 0's on.error writes Order, which the step doesn't give: leave Order out");
        await Assert.That(left.Any(r => r.Contains("writes Order"))).IsFalse();
        await Assert.That(chosen.Any(r => r.Contains("writes Order"))).IsFalse();
        await Assert.That(unoffered.Any(r => r.Contains("writes Name"))).IsFalse();
        await Assert.That(guessed.Any(r => r.Contains("writes Item"))).IsFalse();
        await Assert.That(separated.Any(r => r.Contains("writes Separator"))).IsFalse();
    }

    // a property written on an action that doesn't have it, when another action the decider offered for the step does,
    // is refused naming that action — the retry writes it there; a property no offered action has keeps the plain refusal
    [Test]
    public async Task APropertyOnTheWrongAction_IsRefusedNamingTheOfferedActionThatTakesIt()
    {
        var step = Step("call Show with the file at 'x.txt'");
        await step.Pick.Take(Answer(("s0_goal.call", Yes(0.93)), ("s0_file.read", Yes(0.81))), [], Ctx);
        var reader = new global::app.goal.step.action.formal.Reader(step, _app.module);

        var named = await reader.Read("""goal.call(Name="Show", Path="x.txt")""", Ctx);
        var plain = await reader.Read("""goal.call(Name="Show", Window="w")""", Ctx);
        var retried = await reader.Read("""file.read(Path="x.txt"); goal.call(Name="Show")""", Ctx);

        await named.IsFailure();
        await Assert.That(named.Error!.Message).Contains("`goal.call` has no property `Path`");
        await Assert.That(named.Error!.Message).Contains("`file.read` takes `Path`");
        await plain.IsFailure();
        await Assert.That(plain.Error!.Message).DoesNotContain("takes `Window`");
        await retried.IsSuccess();
    }

    // a `write to %x%` capture writes %!data% as it is: when the step's main work is another module's, its variable.set
    // isn't asked for options (a Type), so none is held to it; a step whose main work is variable's own still is
    [Test]
    public async Task ACapturesVariableSet_IsNotAskedItsType_ASetsOwnStillIs()
    {
        var capture = Step("get random number between 1 and 100, write to %rand%");
        await capture.Pick.Take(Answer(
            ("s0_@module", Choice("math", 0.9, new Dictionary<string, object?> { ["math"] = 0.9, ["variable"] = 0.1 })),
            ("s0_variable.set", Yes(0.99))), [], Ctx);
        var set = Step("set %x% = \"5\" as number");
        await set.Pick.Take(Answer(
            ("s0_@module", Choice("variable", 0.95, new Dictionary<string, object?> { ["variable"] = 0.95, ["math"] = 0.05 })),
            ("s0_variable.set", Yes(0.99))), [], Ctx);

        await Assert.That(capture.Pick.Question.Any(q => q.Id.EndsWith("@option.variable.set.Type"))).IsFalse();
        await Assert.That(set.Pick.Question.Any(q => q.Id.EndsWith("@option.variable.set.Type"))).IsTrue();

        // an answer for the capture's Type, had one come back, holds nothing: the Type-less capture is agreed
        await capture.Pick.Take(Answer(("s0_@option.variable.set.Type", Choice("number"))), [], Ctx);
        var read = await new global::app.goal.step.action.formal.Reader(capture, _app.module)
            .Read("""math.random(Min=1, Max=100); variable.set(Name=%rand%, Value=%!data%)""", Ctx);
        await read.IsSuccess();
        var refused = (await capture.Pick.Agree((global::app.goal.step.action.list.@this)read.Peek()!, "", Ctx)).Refused;
        await Assert.That(refused.Any(r => r.Contains("Type"))).IsFalse();

        // a set's own Type, answered, is held: left out, it is refused
        await set.Pick.Take(Answer(("s0_@option.variable.set.Type", Choice("number"))), [], Ctx);
        var typeless = await new global::app.goal.step.action.formal.Reader(set, _app.module)
            .Read("""variable.set(Name=%x%, Value="5")""", Ctx);
        await typeless.IsSuccess();
        var held = (await set.Pick.Agree((global::app.goal.step.action.list.@this)typeless.Peek()!, "", Ctx)).Refused;
        await Assert.That(held.Any(r => r.Contains("leaves out Type"))).IsTrue();
    }

    // the starting line names a certain action's optional properties after its required ones, each marked `?`, as its
    // signature does: the writer writes one the step names, and leaves the rest out
    [Test]
    public async Task TheStartingLine_NamesTheOptionalProperties_Marked()
    {
        var read = Step("read file 'c.plang', ignore nonce");
        await read.Pick.Take(Answer(("s0_file.read", Yes(0.99))), [], Ctx);
        var test = Step("if %files% is a list, write out 'yes'");
        await test.Pick.Take(Answer(("s0_condition.if", Yes(0.99)), ("s0_output.write", Yes(0.99))), [], Ctx);

        await Assert.That(read.Pick.Formal!).Contains("file.read(Path, Template?, Type?, Signature?)");
        await Assert.That(test.Pick.Formal!).Contains("condition.if(Left, Operator?, Right?)");
    }

    // an option the decider chose a value of stays written with it; the other optional properties follow it, marked
    [Test]
    public async Task AChosenOption_StaysFilled_TheOthersFollowMarked()
    {
        var read = Step("read file 'c.plang', load vars");
        await read.Pick.Take(Answer(("s0_file.read", Yes(0.99)), ("s0_@option.file.read.Template", Choice("plang"))), [], Ctx);

        await Assert.That(read.Pick.Formal!).Contains("file.read(Path, Template=\"plang\", Type?, Signature?)");
    }

    // a pick no offer shows (a goal the step can't reach) chooses nothing: the slot stays to fill
    [Test]
    public async Task APickNoOfferShows_ChoosesNothing()
    {
        var call = Step("call goal Page module=%m%");
        await call.Pick.Take(Answer(
            ("s0_goal.call", Yes(0.99)),
            ("s0_@option.goal.call.Name", Choice("Page"))), [], Ctx);

        await Assert.That(call.Pick.Formal!).Contains("goal.call(Name, Allow?, Parameter?, Actor?, Parallel?)");
    }

    // issue 36: the variable an action binds when the step names none (foreach's %item%) is never offered — choosing it
    // is choosing none — and a pick of it chooses nothing
    [Test]
    public async Task TheVariableAnActionBindsByDefault_IsNeverOffered()
    {
        var step = Step("foreach %x%, call Y y=%item%");
        await step.Pick.Take(Answer(("s0_loop.foreach", Yes(0.99))), [], Ctx);

        var key = step.Pick.Question.Single(q => q.Property?.Name == "Key");
        await Assert.That(key.Values).Contains("%x%");
        await Assert.That(key.Values).DoesNotContain("%item%");

        await step.Pick.Take(Answer(("s0_@option.loop.foreach.Key", Choice("%item%"))), [], Ctx);
        await Assert.That(step.Pick.Formal!).DoesNotContain("Key=");
    }


    // issue 40: a common action named weakly at stage 1 (goal.call 0.46) that stage 2 confirms through its module (also
    // 0.98, its choice "call") is picked on stage 2's answer — one pick, the stronger evidence; unconfirmed, the stage-1
    // score stands (under Possible: not listed)
    [Test]
    [Arguments(0.98, true)]
    [Arguments(0.2, false)]
    public async Task ACommonActionStage2Confirms_IsPickedOnTheStrongerEvidence(double also, bool listed)
    {
        var step = Step("call /system/builder/EmitBuildEvent kind=\"properties\"");
        await step.Pick.Take(Answer(
            ("s0_goal.call", Yes(0.46)),
            ("s0_@module", Choice("goal", 0.87, new Dictionary<string, object?> { ["goal"] = 0.87, ["variable"] = 0.13 }))), [], Ctx);
        await step.Pick.Take(Answer(
            ("s0_@also.goal", Yes(also)),
            ("s0_goal", Choice("call", 1.0))), [], Ctx);

        await Assert.That(step.Pick.Listed.Any(l => l.Name == "goal.call")).IsEqualTo(listed);
    }

    // stage 2 asks two modules, and one a certain common action has answered takes neither place: the next one still open
    // is asked, when it has a tenth of the work and a fifth of what the settled ones leave
    [Test]
    [Arguments(0.6, 0.25, 0.12, 0.03, "math")]
    [Arguments(0.6, 0.31, 0.08, 0.01, "")]
    [Arguments(0.3, 0.02, 0.12, 0.56, "file")]
    [Arguments(0.3, 0.02, 0.2, 0.48, "file,math")]
    [Arguments(0.02, 0.9, 0.05, 0.03, "")]
    public async Task ASettledModule_GivesItsPlaceToTheNext(double condition, double variable, double math, double file, string asked)
    {
        var step = Step("if %ready%, set %tally% = %tally% + 1");
        await step.Pick.Take(Answer(
            ("s0_condition.if", Yes(0.99)), ("s0_variable.set", Yes(0.97)),
            ("s0_@module", Choice("condition", condition, new Dictionary<string, object?>
                { ["condition"] = condition, ["variable"] = variable, ["math"] = math, ["file"] = file }))), [], Ctx);

        await Assert.That(string.Join(",", step.Pick.Module.Select(m => m.Name))).IsEqualTo(asked);
        // each is asked whether the step uses it, and which of its actions
        foreach (var module in step.Pick.Module)
            await Assert.That(step.Pick.Question.Select(q => q.Id)).Contains($"s0_@also.{module.Name}").And.Contains($"s0_{module.Name}");
    }

    // a certain clause is never its step's main work: it settles nothing, so which action of `on` it is about is asked
    [Test]
    [Arguments("on.cache")]
    [Arguments("on.timeout")]
    [Arguments("on.error")]
    public async Task ACertainClause_LeavesItsModuleAsked(string clause)
    {
        var step = Step("before each file.read, cache for 10 minutes");
        await step.Pick.Take(Answer(
            ($"s0_{clause}", Yes(0.97)),
            ("s0_@module", Choice("on", 0.9, new Dictionary<string, object?> { ["on"] = 0.9, ["file"] = 0.05 }))), [], Ctx);

        await Assert.That(string.Join(",", step.Pick.Module.Select(m => m.Name))).IsEqualTo("on");
        await Assert.That(step.Pick.Question.Select(q => q.Id)).Contains("s0_on");
    }

    // the step's main module is asked whatever its share
    [Test]
    public async Task TheMainModule_IsAskedWhateverItsShare()
    {
        var step = Step("do it");
        await step.Pick.Take(Answer(("s0_@module", Choice("math", 0.09, new Dictionary<string, object?>
            { ["math"] = 0.09, ["file"] = 0.08 }))), [], Ctx);

        await Assert.That(step.Pick.Module.Select(m => m.Name)).IsEquivalentTo(new[] { "math" });
    }

    // a common action certain on its own stands, whatever stage 2 says through a module the decider is unsure of
    [Test]
    public async Task ACommonActionCertainOnItsOwn_StaysCertain()
    {
        var step = Step("call /system/builder/EmitBuildEvent kind=\"properties\"");
        await step.Pick.Take(Answer(
            ("s0_goal.call", Yes(0.95)),
            ("s0_@module", Choice("goal", 0.87, new Dictionary<string, object?> { ["goal"] = 0.87, ["variable"] = 0.13 }))), [], Ctx);
        await step.Pick.Take(Answer(
            ("s0_@also.goal", Yes(0.98)),
            ("s0_goal", Choice("call", 1.0))), [], Ctx);

        await Assert.That(step.Pick.Listed.Single(l => l.Name == "goal.call").Mark).IsEqualTo(global::app.goal.step.pick.listed.Mark.Certain);
    }

    // issue 2 at the writer: the option picks ride the starting line as the step's variables
    [Test]
    public async Task ItemAndKey_RideTheStartingLine()
    {
        var step = Step("foreach %person% as %value% with key %field%, call ShowEntry field=%field% value=%value%");
        await step.Pick.Take(Answer(
            ("s0_loop.foreach", Yes(0.99)),
            ("s0_@option.loop.foreach.Item", Choice("%value%")),
            ("s0_@option.loop.foreach.Key", Choice("%field%"))), [], Ctx);

        await Assert.That(step.Pick.Formal!).Contains("Item=%value%, Key=%field%");
    }

    // issue 25: a listed action the decider is unsure of still carries the options chosen for it
    [Test]
    public async Task AListedButUncertainFileRead_CarriesItsTemplate()
    {
        var step = Step("read 'notes.md' and fill in its variables, write to %text%");
        await step.Pick.Take(Answer(("s0_@module", Choice("file", 0.72,
            new Dictionary<string, object?> { ["file"] = 0.72, ["variable"] = 0.28 }))), [], Ctx);
        await step.Pick.Take(Answer(
            ("s0_file", Choice("read")),
            ("s0_@also.file", Yes(0.8)),
            ("s0_@option.file.read.Template", Choice("plang"))), [], Ctx);

        var read = step.Pick.Listed.Single(l => l.Name == "file.read");
        await Assert.That(read.Mark).IsEqualTo(global::app.goal.step.pick.listed.Mark.Possible);
        await Assert.That(read.Option).Contains("Template=\"plang\"");
    }
}
