using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests.App.SingularNamespaces.BuilderSchemaTests;

/// <summary>The build's walk over a scratch store (<c>goal.step.list.Scope</c>): no action runs; each
/// leaves its return's empty value as %!data%, variable.set and loop.foreach bind into the store, and
/// each step is left the known types of the variables it reads (<c>step.Typed</c>). After the parse,
/// each property holding a known variable opens it through its own typed view — a decline refuses the
/// step.</summary>
public class ScopeTests
{
    // BuildGoal's opening: the goals found, announced, then built one by one.
    private static Goal Build(global::app.actor.context.@this context) => Make.Goal(context, "Build",
        Make.Step("build.goals path=%path%, write to %goals%"),
        Make.Step("call EmitBuildEvent kind=\"goals-found\", goals=%goals%"),
        Make.Step("foreach %goals%, call BuildGoal goal=%item%"));

    private static readonly (int, string)[] BuildPicks =
    [
        (0, "build.goals"), (0, "variable.set"), (1, "goal.call"), (2, "goal.call"), (2, "loop.foreach"),
    ];

    // Each step's certain picks, taken as the decider's answer would give them.
    private static Task Picked(Goal goal, global::app.actor.context.@this context, params (int Step, string Action)[] picks)
        => Picked(goal, context, System.Array.Empty<(int, string, string)>(), picks);

    // The same, with the option answers a capture needs: a variable.set keeping another module's result is
    // asked which variable (Name) it keeps it in — the walk types that variable from the Name answer.
    private static async Task Picked(Goal goal, global::app.actor.context.@this context,
        (int Step, string Key, string Choice)[] options, params (int Step, string Action)[] picks)
    {
        var answer = new Dictionary<string, object?>();
        foreach (var (step, action) in picks)
            answer[$"s{step}_{action}"] = new Dictionary<string, object?> { ["type"] = "noul", ["noul"] = 0.99 };
        foreach (var (step, key, choice) in options)
            answer[$"s{step}_@option.{key}"] = new Dictionary<string, object?> { ["choice"] = choice };
        var dict = Make.Dict(answer, context);
        foreach (var step in goal.Step.Items()) await step.Pick.Take(dict, [], context);
    }

    private static async Task<global::app.data.@this> Match(Goal goal, string answer, global::app.actor.context.@this context)
    {
        var action = new global::app.module.build.match(context)
        {
            Goal = context.Ok<Goal>(goal),
            Answer = context.Ok<global::app.type.item.text.@this>(answer),
        };
        return await new global::app.module.build.code.Default().Match(action);
    }

    private static string Shown(global::app.goal.step.@this step) =>
        string.Join(", ", step.Typed.Select(v => $"%{v.Name}% {v.Type}"));

    [Test]
    public async Task TheEmptyListOfAKind_AnswersItsKind()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var type = app.actor.list.System.Context.App.type.list[typeof(global::app.type.item.list.@this<Goal>)];

        var empty = new global::app.data.@this("goals", type.Empty(app.actor.list.System.Context), context: app.actor.list.System.Context);

        await Assert.That(empty.Type.ToString()).IsEqualTo("list<goal>");
        await Assert.That(await empty.ToBooleanAsync()).IsFalse();
    }

    [Test]
    public async Task BeforeTheLlm_EachStepKnowsTheTypesItReads()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Build(app.actor.list.User.Context);
        // step 0's capture keeps build.goals' result in %goals% — the decider's Name answer
        await Picked(goal, app.actor.list.System.Context, [(0, "variable.set.Name", "%goals%")], BuildPicks);

        await goal.Step.Scope(app.actor.list.System.Context);

        // step 0 reads only %path%, a parameter nobody set; %goals% is what it writes
        await Assert.That(Shown(goal.Step[0])).IsEqualTo("");
        await Assert.That(Shown(goal.Step[1])).IsEqualTo("%goals% list<goal>");
        // step 1 is a call, which may change %goals% (200): after it the list isn't known, nor an item of it
        await Assert.That(Shown(goal.Step[2])).IsEqualTo("");
    }

    // Each step below follows one that answers a number, and one that sets %x% to a text.
    [Test]
    [Arguments("set %x% = [\"x\"]", true, "")]       // what it is set to isn't known: neither the text nor the count before
    [Arguments("set %x% = [\"x\"]", false, "")]      // the same, the decider choosing no name
    [Arguments("set %x% = 5", true, "%x% number<long>")]
    public async Task BeforeTheLlm_ASetWithNothingBeforeIt_TakesNoAnswerOfTheStepBefore(string set, bool named, string shown)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Build", Make.Step("set %x% = \"a\""),
            Make.Step("count %list%, write to %n%"), Make.Step(set), Make.Step("write out %x%"));
        (int, string, string)[] names = [(1, "variable.set.Name", "%n%")];
        await Picked(goal, app.actor.list.System.Context, named ? [.. names, (2, "variable.set.Name", "%x%")] : names,
            (0, "variable.set"), (1, "list.count"), (1, "variable.set"), (2, "variable.set"), (3, "output.write"));

        await goal.Step.Scope(app.actor.list.System.Context);

        await Assert.That(Shown(goal.Step[3])).IsEqualTo(shown);
    }

    // What %x% holds is the run's to know: only its type is known, so no option that may take a value of it stops the step.
    [Test]
    [Arguments("number", "list.range(From=1, To=%x%)")]
    [Arguments("path", "file.read(Path=%x%)")]
    [Arguments("duration", "http.request(Url=\"http://a.is\", Timeout=%x%)")]
    [Arguments("text", "list.split(Value=\"a,b\", Separator=\",\", Empty=%x%)")]
    [Arguments("text", "list.range(From=1, To=%x%)")]
    [Arguments("text", "http.request(Url=\"http://a.is\", Timeout=%x%)")]
    [Arguments("text", "file.read(Path=%x%)")]
    [Arguments("number", "output.write(Data=\"a\", Channel=%x%)")]
    [Arguments("list", "loop.foreach(Collection=%x%); output.write(Data=%item%)")]
    public async Task AVariableSetAsAType_StopsNoOptionThatMayTakeIt(string type, string use)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Build",
            Make.Step($"variable.set(Name=%x%, Value=%y%, Type=\"{type}\")"), Make.Step(use));

        await (await Match(goal, "", app.actor.list.System.Context)).IsSuccess();

        await Assert.That(goal.Step[1].Typed.Select(known => known.Type.Name)).Contains(type);
    }

    // What is set as a type is known as it: a literal as the run makes it, any other as the type the step declares.
    [Test]
    [Arguments("Value=\"data.txt\", Type=\"path\"", "%x% path<file>")]
    [Arguments("Value=\"PT5M\", Type=\"duration\"", "%x% duration<iso>")]
    [Arguments("Value=\"5\", Type=\"number\"", "%x% number<long>")]
    [Arguments("Value=\"data.txt\"", "%x% text")]
    [Arguments("Value=\"data.txt\", Type=%type%", "")]     // which type isn't known
    [Arguments("Value=%y%, Type=\"path\"", "%x% path")]
    [Arguments("Value=\"%y%.txt\", Type=\"path\"", "%x% path")]
    [Arguments("Value=%y%, Type=%type%", "")]
    public async Task WhatIsSetAsAType_IsKnownAsThatType(string set, string shown)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Build",
            Make.Step($"variable.set(Name=%x%, {set})"), Make.Step("output.write(Data=%x%)"));
        await (await Match(goal, "", app.actor.list.System.Context)).IsSuccess();

        await Assert.That(Shown(goal.Step[1])).IsEqualTo(shown);
    }

    // A default may set nothing, so %x% is still the text the step before made it.
    [Test]
    [Arguments("set default %x% = 5", true, "%x% text")]
    [Arguments("set default %x% = [1]", true, "%x% text")]
    [Arguments("set %x% = 5", false, "%x% number<long>")]
    public async Task BeforeTheLlm_ASetTheDeciderCallsADefault_LeavesTheTypeKnownBefore(string set, bool isDefault, string shown)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Build",
            Make.Step("set %x% = \"a\""), Make.Step(set), Make.Step("write out %x%"));
        await Picked(goal, app.actor.list.System.Context,
            isDefault ? [(1, "variable.set.Name", "%x%"), (1, "variable.set.Default", "true")] : [(1, "variable.set.Name", "%x%")],
            (0, "variable.set"), (1, "variable.set"), (2, "output.write"));

        await goal.Step.Scope(app.actor.list.System.Context);

        await Assert.That(Shown(goal.Step[2])).IsEqualTo(shown);
    }

    [Test]
    [Arguments("list.count", "variable.set")]
    [Arguments("variable.set", "list.count")]
    public async Task BeforeTheLlm_ACapture_KeepsItsOwnStepsAnswer_WhicheverIsSurer(string first, string second)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Build",
            Make.Step("read a.txt"), Make.Step("count %list%, write to %n%"), Make.Step("write out %n%"));
        await Picked(goal, app.actor.list.System.Context, [(1, "variable.set.Name", "%n%")],
            (0, "file.read"), (1, first), (1, second), (2, "output.write"));

        await goal.Step.Scope(app.actor.list.System.Context);

        await Assert.That(Shown(goal.Step[2])).StartsWith("%n% number");
    }

    [Test]
    public async Task TheScratchStore_IsSilent_AndNeverTheBuilders()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Build(app.actor.list.User.Context);
        await Picked(goal, app.actor.list.System.Context, BuildPicks);
        var heard = new List<string>();
        // every set made in the builder's own stores (the actors' contexts): the variable type's after-set, for the app
        await app.actor.list.User.@event.Add(new global::app.@event.code.@this(app.variable.type, "set", global::app.@event.When.after, (item, _, ctx) =>
        {
            if (ReferenceEquals(ctx, app.actor.list.System.Context) || ReferenceEquals(ctx, app.actor.list.User.Context))
                lock (heard) heard.Add(((global::app.type.item.variable.@this)item).Name);
            return Task.FromResult(ctx.Ok());
        }, app.actor.list.User, global::app.@event.code.@this.Always));

        await goal.Step.Scope(app.actor.list.System.Context);

        await Assert.That(heard).IsEmpty();
        await Assert.That((await app.actor.list.System.Context.Variable.Get("goals")).IsInitialized).IsFalse();
        await Assert.That((await app.actor.list.User.Context.Variable.Get("item")).IsInitialized).IsFalse();
    }

    [Test]
    public async Task AKnownVariableOfTheWrongType_RefusesTheStep()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Build",
            Make.Step("build.goals path=%path%, write to %goals%"),
            Make.Step("list.range from 1 to %goals%, write to %r%"));
        await Picked(goal, app.actor.list.System.Context, (0, "build.goals"), (0, "variable.set"), (1, "list.range"), (1, "variable.set"));

        var result = await Match(goal, """
            [0] build.goals(Path=%path%); variable.set(Name=%goals%, Value=%!data%)
            [1] list.range(From=1, To=%goals%); variable.set(Name=%r%, Value=%!data%)
            """, app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("step 1 (\"list.range from 1 to %goals%, write to %r%\") — property 'To' is %goals% (list<goal>)");
        await Assert.That(goal.Step[0].Code.Count).IsGreaterThan(0);
        await Assert.That(goal.Step[1].Code.Count).IsEqualTo(0);
    }

    [Test]
    public async Task AnLlmAnswerWithoutSchema_IsNotTypedJson()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Properties",
            Make.Step("llm.query Message=%messages%, Model=\"gpt-5.4-nano\", write to %answer%"));
        await Picked(goal, app.actor.list.System.Context, (0, "llm.query"), (0, "variable.set"));

        var result = await Match(goal, """
            [0] llm.query(Message=%messages%, Model="gpt-5.4-nano"); variable.set(Name=%answer%, Value=%!data%)
            """, app.actor.list.System.Context);

        // no Schema: llm.query's Build answers no type, so the write-to adopts none — the formal text
        // answer reaches build.match as the text it is
        await result.IsSuccess();
        var set = goal.Step[0].Code.Items().Single(a => a.Name == "set");
        await Assert.That(set["Type"]).IsNull();
    }

    [Test]
    public async Task AStepTakingItsCode_FreezesItsDefaults_AsTheSlotsType()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Build",
            Make.Step("set %goals% = \"a\""),
            Make.Step("foreach %goals%, call BuildGoal"));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"), (1, "loop.foreach"), (1, "goal.call"));

        var result = await Match(goal, """
            [0] variable.set(Name=%goals%, Value="a")
            [1] loop.foreach(Collection=%goals%); goal.call(Name="BuildGoal")
            """, app.actor.list.System.Context);

        await result.IsSuccess();
        var loop = goal.Step[1].Code.Items().First();
        var item = loop.Default["item"];
        await Assert.That(item).IsNotNull();
        await Assert.That(item!.Type.Name).IsEqualTo("variable");
        await Assert.That(loop.Default["default"]).IsNull();
        await Assert.That(goal.Step[0].Code.Items().Single().Default["default"]?.Type.Name).IsEqualTo("bool");
    }

    [Test]
    public async Task AWriteToAChannelTheAppRegistersLater_Builds_AndFailsAtRunOnlyIfNeverRegistered()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Emit", Make.Step("write out \"hi\" channel: \"later\""));
        await Picked(goal, app.actor.list.System.Context, (0, "output.write"));

        var built = await Match(goal, """
            [0] output.write(Data="hi", Channel="later")
            """, app.actor.list.System.Context);

        // the build looks up nothing live: the channel is the app's to register while it runs
        await built.IsSuccess();
        var ran = await goal.Start(app.actor.list.User.Context);
        await ran.IsFailure();
        await Assert.That(ran.Error!.Key).IsEqualTo("ChannelNotFound");
    }

    [Test]
    public async Task AListOfMessages_ReadAsLlmMessages_RendersItsVariables()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Properties",
            Make.Step("set %sys% = \"hello\""),
            Make.Step("set %messages% = [{\"Role\":\"system\", \"Content\":\"%sys%\"}]"));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"), (1, "variable.set"));
        var built = await Match(goal, """
            [0] variable.set(Name=%sys%, Value="hello")
            [1] variable.set(Name=%messages%, Value=[{Role:"system", Content:%sys%}])
            """, app.actor.list.System.Context);
        await built.IsSuccess();

        await (await goal.Start(app.actor.list.User.Context)).IsSuccess();

        // as llm.query reads its Message: the typed view, then lowered — the %sys% rendered
        var messages = (await app.actor.list.User.Context.Variable.Get("messages"))
            .As<global::app.type.item.list.@this<global::app.module.llm.type.message.@this>>();
        var lowered = (await messages.Value()).Clr<List<global::app.module.llm.type.message.@this>>();
        await Assert.That(lowered![0].Content?.ToString()).IsEqualTo("hello");
    }

    [Test]
    public async Task AnActionHeldInAValueSlot_IsRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "AddItem", Make.Step("set %total% = %a% + %b%"));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"), (0, "math.add"));

        var result = await Match(goal, """
            [0] variable.set(Name=%total%, Value=math.add(A=%a%, B=%b%))
            """, app.actor.list.System.Context);

        // variable.set's Value takes a value: holding math.add there would store the action, not the sum
        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("variable.set's Value holds an action (math.add), but Value takes a value");
        await Assert.That(goal.Step[0].Code.Count).IsEqualTo(0);
    }

    [Test]
    public async Task AStepThatSetsAVariable_MustWriteIt()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "AddItem", Make.Step("set %total% = %total% + %item%"));
        await Picked(goal, app.actor.list.System.Context, (0, "math.add"));

        var result = await Match(goal, """
            [0] math.add(A=%total%, B=%item%)
            """, app.actor.list.System.Context);

        // the sum would be computed and never kept
        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("step 0 says it writes %total%, but no action writes it");
    }

    [Test]
    public async Task AVariableTheStepDoesNotName_IsRefused_ATypedSetIsItsType()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var invented = Make.Goal(app.actor.list.User.Context, "Start", Make.Step("set %iso%(duration) = \"PT5M\""));
        await Picked(invented, app.actor.list.System.Context, (0, "variable.set"));

        var refused = await Match(invented, """
            [0] variable.set(Name=%iso%, Value="PT5M", Type=%duration%)
            """, app.actor.list.System.Context);

        await refused.IsFailure();
        await Assert.That(refused.Error!.Message).Contains("%duration% isn't in the step");

        var typed = Make.Goal(app.actor.list.User.Context, "Start", Make.Step("set %iso%(duration) = \"PT5M\""));
        await Picked(typed, app.actor.list.System.Context, (0, "variable.set"));
        var accepted = await Match(typed, """
            [0] variable.set(Name=%iso%, Value="PT5M", Type="duration")
            """, app.actor.list.System.Context);

        await accepted.IsSuccess();
        await (await typed.Start(app.actor.list.User.Context)).IsSuccess();
        await Assert.That((await app.actor.list.User.Context.Variable.Get("iso")).Type.Name).IsEqualTo("duration");
    }

    // SQL is written from the step's words, so it isn't refused for not being in them.
    [Test]
    [Arguments("select * from users where id=%id%", "select", """db.select(Sql="select * from users where id = @id", Value={"id": %id%})""")]
    [Arguments("insert into users, name=%name%", "insert", """db.insert(Sql="insert into users(id, name) values (@id, @name)", Value={"name": %name%})""")]
    [Arguments("create table users, columns: name(text)", "create", """db.create(Sql="create table users(id integer primary key, name text)")""")]
    public async Task SqlTheStepSaysInOtherWords_IsTaken(string text, string action, string formal)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Start", Make.Step(text));
        await Picked(goal, app.actor.list.System.Context, (0, $"db.{action}"));

        await (await Match(goal, $"[0] {formal}", app.actor.list.System.Context)).IsSuccess();
    }

    // A text the answer writes that the step doesn't hold is invented: the channel it didn't name.
    [Test]
    public async Task ATextTheStepDoesNotHold_IsRefused()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Start", Make.Step("write out %message%"));
        await Picked(goal, app.actor.list.System.Context, (0, "output.write"));

        var refused = await Match(goal, """
            [0] output.write(Data=%message%, Channel="BuilderChannel")
            """, app.actor.list.System.Context);

        await refused.IsFailure();
        await Assert.That(refused.Error!.Message).Contains("your answer writes \"BuilderChannel\"");
    }

    // A text the step's words hold passes, quoted or not: the file a step reads.
    [Test]
    public async Task ATextTheStepHolds_Passes()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Start", Make.Step("write out 'hello' to builder"));
        await Picked(goal, app.actor.list.System.Context, (0, "output.write"));

        var accepted = await Match(goal, """
            [0] output.write(Data="hello", Channel="builder")
            """, app.actor.list.System.Context);

        await accepted.IsSuccess();

        var read = Make.Goal(app.actor.list.User.Context, "Start", Make.Step("read file.txt, write to %c%"));
        await Picked(read, app.actor.list.System.Context, (0, "file.read"), (0, "variable.set"));
        var taken = await Match(read, """
            [0] file.read(Path="file.txt"); variable.set(Name=%c%, Value=%!data%)
            """, app.actor.list.System.Context);

        await taken.IsSuccess();
    }

    [Test]
    public async Task AKnownVariableOfTheRightType_Passes()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Build",
            Make.Step("set %n% = 5"),
            Make.Step("list.range from 1 to %n%, write to %r%"));
        await Picked(goal, app.actor.list.System.Context, (0, "variable.set"), (1, "list.range"), (1, "variable.set"));

        var result = await Match(goal, """
            [0] variable.set(Name=%n%, Value=5)
            [1] list.range(From=1, To=%n%); variable.set(Name=%r%, Value=%!data%)
            """, app.actor.list.System.Context);

        await result.IsSuccess();
        await Assert.That(Shown(goal.Step[1])).IsEqualTo("%n% number<long>");
    }

    // %x% is a text that is no number, and the last step takes only a number: whether it stops says what the walk
    // knows of %x% there. Each step is its own code, indented by the spaces it starts with.
    private static async Task<global::app.data.@this> Between(global::app.@this app, params string[] steps)
    {
        string[] all = ["variable.set(Name=%x%, Value=\"abc\")", .. steps, "list.range(From=1, To=%x%)"];
        var goal = Make.Goal(app.actor.list.User.Context, "Build",
            [.. all.Select(step => Make.Step(step.Trim(), step.Length - step.TrimStart().Length))]);
        return await Match(goal, "", app.actor.list.System.Context);
    }

    [Test]
    [Arguments("goal.call(Name=\"Load\")")]
    [Arguments("output.write(Data=\"a\"); on.error(Recovery=[goal.call(Name=\"Load\")])")]
    [Arguments("output.write(Data=\"a\"); on.error(Recovery=[variable.set(Name=%x%, Value=5)])")]
    [Arguments("loop.foreach(Collection=%rows%); goal.call(Name=\"Load\")")]
    [Arguments("loop.foreach(Collection=%rows%); variable.set(Name=%x%, Value=5)")]
    [Arguments("llm.query(Message=[{role: \"user\", content: \"hi\"}], OnToolCall=goal.call(Name=\"Load\"))")]
    [Arguments("http.request(Url=\"http://a.is\", OnStream=goal.call(Name=\"Load\"))")]
    [Arguments("variable.set(Name=%x%, Value=%other%)")]
    [Arguments("variable.set(Name=%x%, Value=\"%other% and more\")")]
    [Arguments("condition.if(Left=%a%) { variable.set(Name=%x%, Value=5) }")]
    [Arguments("condition.if(Left=%a%) { goal.call(Name=\"Load\") }")]
    [Arguments("condition.if(Left=%a%)", " variable.set(Name=%x%, Value=5)")]
    [Arguments("condition.if(Left=%a%)", " condition.if(Left=%b%)", "  variable.set(Name=%x%, Value=5)")]
    public async Task WhatMayHaveChanged_IsNotKnown(params string[] steps)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        await (await Between(app, steps)).IsSuccess();
    }

    [Test]
    [Arguments("\"abc\"", false)]
    [Arguments("5", true)]
    public async Task AStepThatKeepsItsCode_IsRefused_WhenAStepAboveItChangedAType(string value, bool builds)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        const string kept = "list.range(From=1, To=%x%)";
        var context = app.actor.list.User.Context;
        var goal = Make.Goal(context, "Build", Make.Step($"variable.set(Name=%x%, Value={value})"), Make.Step(kept, await context.Action(kept)));

        var result = await Match(goal, "", app.actor.list.System.Context);

        await Assert.That(result.Success).IsEqualTo(builds);
        // refused, it is open again
        await Assert.That(goal.Step[1].Code.Count > 0).IsEqualTo(builds);
        if (!builds) await Assert.That(result.Error!.Message).Contains($"step 1 (\"{kept}\") — property 'To' is %x%");
    }

    // The text a body sets is known in the body, and neither in the other side nor after it.
    [Test]
    [Arguments("variable.set(Name=%x%, Value=5)", "condition.if(Left=%a%) { variable.set(Name=%x%, Value=\"abc\") }")]
    [Arguments("variable.set(Name=%x%, Value=5)", "condition.if(Left=%a%)", " variable.set(Name=%x%, Value=\"abc\")", "output.write(Data=\"b\")")]
    [Arguments("variable.set(Name=%x%, Value=5)", "loop.foreach(Collection=%rows%); variable.set(Name=%x%, Value=\"abc\")")]
    [Arguments("variable.set(Name=%x%, Value=5)", "condition.if(Left=%a%) { variable.set(Name=%x%, Value=\"abc\") }; condition.else() { list.range(From=1, To=%x%); output.write(Data=%!data%) }")]
    public async Task WhatABodySets_IsNotKnownAfterIt(params string[] steps)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        await (await Between(app, steps)).IsSuccess();
    }

    [Test]
    [Arguments()]
    [Arguments("output.write(Data=\"a\"); on.error(Ignore=true)")]
    [Arguments("variable.set(Name=%y%, Value=%other%)")]
    [Arguments("condition.if(Left=%a%) { variable.set(Name=%y%, Value=5) }")]
    [Arguments("condition.if(Left=%a%)", " variable.set(Name=%y%, Value=5)")]
    [Arguments("loop.foreach(Collection=%rows%); output.write(Data=%item%)")]
    public async Task WhatNothingMayHaveChanged_IsKnown(params string[] steps)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var result = await Between(app, steps);
        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("property 'To' is %x%");
    }

    // row 30 (213): `if %country% is "IS", set %vat% = 0.24, else set %vat% = 0.25` on one line, walked from the
    // decider's picks, as before the writer has answered: the line's actions stand one after another. Whether a side
    // ran isn't known, so %vat% isn't; %x%, which the line doesn't set, still is
    [Test]
    public async Task AfterAnIfAndElseOnOneLine_WhatTheySetIsNotKnown_AndTheRestIs()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var context = app.actor.list.User.Context;
        const string vat = "variable.set(Name=%vat%, Value=\"keep\")";
        const string x = "variable.set(Name=%x%, Value=\"abc\")";
        var goal = Make.Goal(context, "Build",
            Make.Step(vat, await context.Action(vat)),
            Make.Step(x, await context.Action(x)),
            Make.Step("if %country% is \"IS\", set %vat% = 0.24, else set %vat% = 0.25"),
            Make.Step("write out %vat% and %x%"));
        await Picked(goal, app.actor.list.System.Context, [(2, "variable.set.Name", "%vat%")],
            (2, "condition.if"), (2, "variable.set"), (2, "condition.else"), (3, "output.write"));

        await goal.Step.Scope(app.actor.list.System.Context);

        await Assert.That(Shown(goal.Step[3])).IsEqualTo("%x% text");
    }

    // row 36 (220): a set from what the build can't follow builds, and the variable isn't known after it. Each was a
    // text before, so what is left of that would show
    [Test]
    [Arguments("row", "%rows[%i%]%", "[1, 2]")]                             // the list is known, the key isn't
    [Arguments("row", "%rows[%i%]%", null)]                                 // neither is
    [Arguments("listed", "%!app.actor.current.task[%task.id%]%", null)]
    [Arguments("x", "%rows[9]%", "[1, 2]")]                                 // past the two rows written above
    public async Task ASetFromWhatTheBuildCantFollow_Builds_AndLeavesItUnknown(string name, string from, string? rows)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        string[] steps =
        [
            $"variable.set(Name=%{name}%, Value=\"abc\")",
            .. rows is null ? System.Array.Empty<string>() : [$"variable.set(Name=%rows%, Value={rows})"],
            $"variable.set(Name=%{name}%, Value={from})",
            $"output.write(Data=%{name}%)",
        ];
        var goal = Make.Goal(app.actor.list.User.Context, "Build", [.. steps.Select(step => Make.Step(step))]);

        await (await Match(goal, "", app.actor.list.System.Context)).IsSuccess();

        await Assert.That(Shown(goal.Step[steps.Length - 1])).IsEqualTo("");
    }

    [Test] // beside them: what is written out is judged
    public async Task ATextSetAsANumber_StillStops()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        const string step = "variable.set(Name=%n%, Value=\"abc\", Type=\"number\")";
        var goal = Make.Goal(app.actor.list.User.Context, "Build", Make.Step(step));

        var result = await Match(goal, "", app.actor.list.System.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).Contains("abc");
    }

    [Test]
    [Arguments("condition.if(Left=%a%) { variable.set(Name=%x%, Value=\"abc\"); list.range(From=1, To=%x%) }")]
    public async Task InABody_WhatItSetIsKnown(string step)
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing().Building();
        var goal = Make.Goal(app.actor.list.User.Context, "Build", Make.Step(step));
        await (await Match(goal, "", app.actor.list.System.Context)).IsFailure();
    }
}
