namespace PLang.Tests.App.Modules.goal;

/// <summary>A step that calls a goal by a name in a variable lists the goals it may call (<c>goal.call</c>'s
/// <c>Allow</c>). The name picks from the list: no other goal is looked at. A goal named in the step's own words needs
/// no list. Each target goal here marks that it ran, so a refusal is read as "it stopped, and the goal didn't run".</summary>
public class AllowListTests : variable.NeverSetFixture
{
    // A goal at <paramref name="path"/> that sets %mark% when it runs.
    private async Task<global::app.goal.@this> Target(string path, string mark)
    {
        var name = System.IO.Path.GetFileNameWithoutExtension(path);
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(App, Make.Goal(Ctx, name, path,
            Make.Step("mark", Make.Action(Ctx, "variable", "set",
                Make.Param(Ctx, "Name", mark, "variable"), ("Value", true)))));
        App.goal.list.Add(goal);
        return goal;
    }

    private async Task Shop()
    {
        await Target("/shop/ShowPrice.goal", "ranPrice");
        await Target("/shop/sub/Deep.goal", "ranDeep");
        await Target("/DeleteDatabase.goal", "ranDelete");
    }

    private static string Text(string value) => "\"" + value + "\"";

    private Task<global::app.data.@this> Set(string variable, string value)
        => Run($"variable.set(Name=%{variable}%, Value={Text(value)})");

    // what an error says: its message and its causes'
    private static string Said(global::app.error.@this? error)
        => error == null ? "" : error.Message + " " + string.Join(" ", error.list.Select(cause => Said(cause)));

    // the step stopped, saying <paramref name="words"/>, and no goal marked <paramref name="mark"/> ran
    private async Task Refused(global::app.data.@this result, string words, string mark)
    {
        await Assert.That(result.Success).IsFalse().Because($"the step should stop, saying '{words}'");
        await Assert.That(Said(result.Error).ToLowerInvariant()).Contains(words.ToLowerInvariant());
        await Assert.That(await IsSet(mark)).IsFalse().Because("the goal didn't run");
    }

    private async Task Ran(global::app.data.@this result, string mark)
    {
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await IsSet(mark)).IsTrue();
    }

    // ── 7: the list, at build ──

    [Test]
    public async Task AListedNameThatFindsNoGoal_IsSaidAtBuild_AndAGoalOnTheListIsReached()
    {
        using var warnings = new System.IO.MemoryStream();
        App.actor.list.User.Channel.Register(new global::app.channel.type.stream.@this(App.actor.list.User.Channel,
            "builder", warnings, global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });

        global::app.goal.@this Sub(string name) => Make.Goal(Ctx, name, "/Main.goal",
            Make.Step("write " + name, Make.Action(Ctx, "output", "write", ("Data", name))));
        var main = Make.Goal(Ctx, "Main", "/Main.goal", Make.Step("call it", Make.Action(Ctx, "goal", "call",
            ("Name", "%which%"), ("Allow", new List<object> { "Listed", "Nowhere" }))));
        main.Child.Add(Sub("Listed"));
        main.Child.Add(Sub("Lonely"));
        var file = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(App, main);
        App.goal.list.Add(file);

        await Assert.That((await file.Unreached(Ctx)).Select(unreached => unreached.Goal.Name)).IsEquivalentTo(["Lonely"]);

        await (await Make.Action(Ctx, "build", "unreached").Start(Ctx)).IsSuccess();
        var written = System.Text.Encoding.UTF8.GetString(warnings.ToArray());
        await Assert.That(written).Contains("GoalNotFound");
        await Assert.That(written).Contains("Nowhere");
    }

    // ── 8: what needs the list. Each: refused without one ──

    [Test]
    public async Task AGoalPickedFromTheAppsGoalsByAVariable_NeedsTheList()
    {
        await Target("/Target.goal", "ran");
        await Set("name", "Target");

        await Refused(await Run("goal.call(Name=\"%!app.goal[%name%]%\")"), "allow", "ran");
        await Ran(await Run("goal.call(Name=\"%!app.goal[%name%]%\", Allow=[\"Target\"])"), "ran");
    }

    [Test]
    public async Task TheLastAnswerAsAName_NeedsTheList()
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "a.txt"), "Target");
        await Target("/Target.goal", "ran");

        await Refused(await Run("file.read(Path=\"a.txt\")", "goal.call(Name=\"%!data%\")"), "allow", "ran");
        await Ran(await Run("file.read(Path=\"a.txt\")", "goal.call(Name=\"%!data%\", Allow=[\"Target\"])"), "ran");
    }

    [Test]
    public async Task ANameWithAVariableInIt_NeedsTheList()
    {
        await Target("/ShowPrice.goal", "ran");
        await Set("suffix", "Price");

        await Refused(await Run("goal.call(Name=\"Show%suffix%\")"), "allow", "ran");
        await Ran(await Run("goal.call(Name=\"Show%suffix%\", Allow=[\"ShowPrice\"])"), "ran");
    }

    [Test]
    public async Task AParentsGoalPickedByAVariable_NeedsTheList_AndOneWrittenOutNeedsNone()
    {
        var up = new List<string>();
        App.parent.Link = json =>
        {
            up.Add(json);
            var id = System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("call").GetProperty("id").GetString();
            App.parent.Answered(System.Text.Json.JsonDocument.Parse("{\"id\":\"" + id + "\",\"result\":\"ok\"}").RootElement.Clone());
            return Task.CompletedTask;
        };
        await Set("name", "Claude");

        var result = await Run("goal.call(Name=\"%!app.parent.goal[%name%]%\")");

        await Assert.That(result.Success).IsFalse().Because("a parent's goal picked by a variable needs the list");
        await Assert.That(Said(result.Error).ToLowerInvariant()).Contains("allow");
        await Assert.That(up).IsEmpty();

        // 9: written out, it needs none
        var written = await Run("goal.call(Name=\"%!app.parent.goal[\\\"Claude\\\"]%\")");

        await Assert.That(written.Success).IsTrue().Because(Why(written));
        await Assert.That(up.Single()).Contains("Claude");
    }

    // a name with a variable in it, alone or as a key: filled in once and picked from the list. What the variable holds is
    // never filled in again, and what is refused is the name it became
    [Test]
    [Arguments("Show%s%")]
    [Arguments("%!app.goal[\\\"Show%s%\\\"]%")]
    public async Task ANameWithAVariableInIt_IsFilledInOnce_AndPicksFromTheList(string written)
    {
        await Target("/ShowPrice.goal", "ran");
        await Target("/ShowStock.goal", "ranStock");
        await Set("other", "Price");

        await Set("s", "Price");
        await Refused(await Run($"goal.call(Name=\"{written}\")"), "allow", "ran");

        await Set("s", "Stock");
        await Refused(await Run($"goal.call(Name=\"{written}\", Allow=[\"ShowPrice\"])"), "'ShowStock'", "ranStock");

        await Ctx.Variable.Set("s", "%other%");
        await Refused(await Run($"goal.call(Name=\"{written}\", Allow=[\"ShowPrice\"])"), "'Show%other%'", "ran");

        await Set("s", "Price");
        await Ran(await Run($"goal.call(Name=\"{written}\", Allow=[\"ShowPrice\"])"), "ran");
    }

    // whoever sends the name can't learn which goals the app has: one that is there and one that isn't answer the same
    [Test]
    [Arguments("%name%")]
    [Arguments("%!app.goal[%name%]%")]
    public async Task ANameOffTheList_AnswersTheSame_WhetherItsGoalIsThereOrNot(string written)
    {
        await Target("/Target.goal", "ran");
        await Target("/DeleteDatabase.goal", "ranDelete");

        foreach (var name in new[] { "DeleteDatabase", "NoSuchGoal" })
        {
            await Set("name", name);
            var result = await Run($"goal.call(Name=\"{written}\", Allow=[\"Target\"])");
            await Assert.That(result.Error?.Key).IsEqualTo("GoalNotAllowed").Because(Why(result));
        }
        await Assert.That(await IsSet("ranDelete")).IsFalse();
    }

    // a list names this app's goals, so it can't help here: the step says to write the parent's goal by name, with a list
    // or without
    [Test]
    [Arguments("")]
    [Arguments(", Allow=[\"Claude\"]")]
    public async Task AParentsGoalPickedByAVariable_IsToldToWriteItsName(string list)
    {
        await Set("name", "Claude");

        var result = await Run($"goal.call(Name=\"%!app.parent.goal[%name%]%\"{list})");

        await Assert.That(result.Error?.Key).IsEqualTo("ParentGoalNotWritten").Because(Why(result));
        await Assert.That(Said(result.Error)).Contains("%!app.parent.goal[\"Claude\"]%");
        await Assert.That(Said(result.Error)).DoesNotContain("add `allow`");
    }

    // a goal of a plang this app started: its name written, it runs there with no list. What stands there decides, so the
    // build says nothing; by a variable it stops, and a list, which names this app's goals, holds it out
    [Test]
    [Arguments("%container.goal[\\\"Question\\\"]%", "", null)]
    [Arguments("%container.goal[\\\"Question\\\"]%", ", Allow=[\"Question\"]", "GoalNotAllowed")]
    [Arguments("%container.goal[%name%]%", "", "ParentGoalNotWritten")]
    [Arguments("%container.goal[%name%]%", ", Allow=[\"Question\"]", "ParentGoalNotWritten")]
    [Arguments("%container.goal[\\\"Quest%end%\\\"]%", "", "ParentGoalNotWritten")]
    [Arguments("%held%", "", "AllowMissing")]
    [Arguments("%sent.goal[\\\"Question\\\"]%", "", "AllowMissing")]
    [Arguments("%ours.goal[\\\"Question\\\"]%", "", "AllowMissing")]
    public async Task AGoalOfAStartedPlang_RunsThereByItsWrittenName(string name, string list, string? refusal)
    {
        var ours = await Target("/Question.goal", "ran");
        var process = new global::app.module.terminal.type.process.@this(App.type.list[typeof(global::app.module.terminal.type.process.@this)]);
        var down = new List<string>();
        process.Remote.Link = json =>
        {
            down.Add(json);
            var id = System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("call").GetProperty("id").GetString();
            process.Remote.Answered(System.Text.Json.JsonDocument.Parse("{\"id\":\"" + id + "\",\"result\":\"ok\"}").RootElement.Clone());
            return Task.CompletedTask;
        };
        await Ctx.Variable.Set("container", process);
        await Set("name", "Question");
        await Set("end", "ion");
        await Run("variable.set(Name=%held%, Value=%container.goal[\"Question\"]%)");
        await Run("variable.set(Name=%sent%, Value={goal: {Question: \"Question\"}})");
        await Ctx.Variable.Set("ours", Make.Dict(new Dictionary<string, object?>
            { ["goal"] = Make.Dict(new Dictionary<string, object?> { ["Question"] = ours }, Ctx) }, Ctx));
        var step = await Goal("Calls", $"goal.call(Name=\"{name}\"{list})");

        var warned = new List<string>();
        await foreach (var missed in step.Missed(Ctx)) warned.Add(missed.Key);
        var result = await step.Start(Ctx);

        await Assert.That(result.Error?.Key).IsEqualTo(refusal).Because(Why(result));
        await Assert.That(down.Count).IsEqualTo(refusal == null ? 1 : 0);
        await Assert.That(await IsSet("ran")).IsFalse();
        // a written key is never warned about: what it picks is known only when the step runs
        if (name.Contains("Question") && list == "") await Assert.That(warned).IsEmpty();
        if (name == "%held%") await Assert.That(warned).Contains("AllowMissing");
    }

    [Test]
    public async Task AGoalHeldInAVariable_NeedsTheList()
    {
        await Ctx.Variable.Set("g", await Target("/Target.goal", "ran"));

        await Refused(await Run("goal.call(Name=%g%)"), "allow", "ran");
    }

    [Test]
    public async Task AGoalInsteadOfAName_HasToBeOneOnTheListItself()
    {
        var listed = await Target("/Target.goal", "ran");
        // another goal under the listed name, as a sender would hand one over
        var sent = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(App, Make.Goal(Ctx, "Target", "/sent/Target.goal",
            Make.Step("mark", Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "ranSent", "variable"), ("Value", true)))));

        await Ctx.Variable.Set("g", sent);
        await Refused(await Run("goal.call(Name=%g%, Allow=[\"Target\"])"), "Target", "ranSent");
        await Assert.That(await IsSet("ran")).IsFalse().Because("the listed goal isn't run in its place");

        await Ctx.Variable.Set("g", listed);
        await Ran(await Run("goal.call(Name=%g%, Allow=[\"Target\"])"), "ran");
    }

    // ── a goal of a plang this app started: written in the step it needs no list, since it runs over there ──

    // %container% holding a started plang that answers every call; what was sent down to it
    private async Task<List<string>> Started()
    {
        var process = new global::app.module.terminal.type.process.@this(App.type.list[typeof(global::app.module.terminal.type.process.@this)]);
        var down = new List<string>();
        process.Remote.Link = json =>
        {
            down.Add(json);
            var id = System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("call").GetProperty("id").GetString();
            process.Remote.Answered(System.Text.Json.JsonDocument.Parse("{\"id\":\"" + id + "\",\"result\":\"ok\"}").RootElement.Clone());
            return Task.CompletedTask;
        };
        await Ctx.Variable.Set("container", process);
        return down;
    }

    private const string Question = "goal.call(Name=\"%container.goal[\\\"Question\\\"]%\")";

    // json that was sent with the same shape is no started plang: holding a name, or a goal with steps of its own
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task JsonShapedLikeAStartedPlangsGoal_StillNeedsTheList(bool holdsAGoal)
    {
        var down = await Started();
        await Target("/Target.goal", "ran");
        var sent = await Ctx.Pr(Make.Goal(Ctx, "Target", "/Target.goal", Make.Step("mark",
            Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "ranSent", "variable"), ("Value", true)))));
        var held = holdsAGoal ? "{\"type\":{\"name\":\"goal\"},\"value\":" + sent + "}" : "\"Target\"";
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "answer.json"), "{\"goal\":{\"Target\":" + held + "}}");

        var result = await Run("file.read(Path=\"answer.json\"); variable.set(Name=%answer%, Value=%!data%)",
            "goal.call(Name=\"%answer.goal[\\\"Target\\\"]%\")");

        await Refused(result, "allow", "ran");
        await Assert.That(result.Error!.Key).IsEqualTo("AllowMissing").Because(result.Error.Message);
        await Assert.That(await IsSet("ranSent")).IsFalse();
        await Assert.That(down).IsEmpty();
    }

    [Test]
    public async Task AStartedPlangsGoalPickedByAVariable_Stops_AndSendsNothing()
    {
        var down = await Started();
        await Set("name", "Question");

        var result = await Run("goal.call(Name=\"%container.goal[%name%]%\")");

        await Assert.That(result.Success).IsFalse().Because("the name of a started plang's goal is written in the step");
        await Assert.That(Said(result.Error).ToLowerInvariant()).Contains("write");
        await Assert.That(down).IsEmpty();
    }

    [Test]
    public async Task AStartedPlangsGoalWrittenInTheStep_IsNotWarnedAboutAtBuild_AndIsSent()
    {
        var down = await Started();
        using var warnings = new System.IO.MemoryStream();
        App.actor.list.User.Channel.Register(new global::app.channel.type.stream.@this(App.actor.list.User.Channel,
            "builder", warnings, global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
        var goal = await Goal("Ask", Question);

        await (await Make.Action(Ctx, "build", "unreached").Start(Ctx)).IsSuccess();

        await Assert.That(System.Text.Encoding.UTF8.GetString(warnings.ToArray()).ToLowerInvariant()).DoesNotContain("allow");
        var result = await goal.Start(Ctx);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(down.Single()).Contains("Question");
    }

    // ── 10: the list is written in the step ──

    // never a refusal of the step (the llm would be asked again, and make a list up): a warning, and a stop at run.
    // What the variable holds would be right for the name sent, and the step stops all the same.
    [Test]
    [Arguments("Allow=%names%", "names", "[\"DeleteDatabase\"]", "DeleteDatabase")]
    [Arguments("Allow=[\"ShowPrice\", \"%names%\"]", "names", "\"DeleteDatabase\"", "DeleteDatabase")]
    [Arguments("Allow=[\"ShowPrice\", \"%names%\"]", "names", "\"DeleteDatabase\"", "ShowPrice")]
    [Arguments("Allow=[\"/%folder%/*\"]", "folder", "\"shop\"", "ShowPrice")]
    public async Task AVariableInTheList_PassesTheStepsCheck_IsWarnedAboutAfterTheBuild_AndStopsAtRun(
        string list, string variable, string holds, string name)
    {
        using var warnings = new System.IO.MemoryStream();
        App.actor.list.User.Channel.Register(new global::app.channel.type.stream.@this(App.actor.list.User.Channel,
            "builder", warnings, global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
        await Shop();
        await Run($"variable.set(Name=%{variable}%, Value={holds})");
        await Set("name", name);
        var step = await Goal("Sent", $"goal.call(Name=%name%, {list})");

        await Assert.That((await step.Validate(Ctx))?.Message).IsNull();

        await (await Make.Action(Ctx, "build", "unreached").Start(Ctx)).IsSuccess();
        await Assert.That(System.Text.Encoding.UTF8.GetString(warnings.ToArray()).ToLowerInvariant()).Contains("allow");

        var result = await step.Start(Ctx);

        await Refused(result, "allow", "ranDelete");
        await Assert.That(await IsSet("ranPrice")).IsFalse();
    }

    // ── 15, 17: a list is always held to ──

    [Test]
    public async Task AGoalWrittenOut_IsHeldToAListTheStepHas()
    {
        await Target("/ShowPrice.goal", "ran");
        await Target("/ShowStock.goal", "ranStock");

        await Refused(await Run("goal.call(Name=\"ShowPrice\", Allow=[\"ShowStock\"])"), "ShowPrice", "ran");
        await Ran(await Run("goal.call(Name=\"ShowPrice\", Allow=[\"ShowPrice\", \"ShowStock\"])"), "ran");
    }

    [Test]
    public async Task AListedNameWhoseGoalIsntThere_IsNotFound()
    {
        await Set("name", "Missing");

        var result = await Run("goal.call(Name=%name%, Allow=[\"Missing\"])");

        await Assert.That(result.Error?.Key).IsEqualTo("GoalNotFound").Because(Why(result));
    }

    // ── nothing but a text or a goal names a goal ──

    // what a type is made from, tried in turn until one makes it
    private static readonly object[] Seeds =
    [
        "Target", 7, true, "2026-01-02", "12:34:56", "00000000-0000-0000-0000-000000000001", "1h", "10kb", "en-US",
        "https://example.com/Target",
    ];

    // the value `type` makes of the first seed it takes; null when it takes none
    private async Task<global::app.type.item.@this?> Made(global::app.type.@this type)
    {
        foreach (var seed in Seeds)
        {
            try
            {
                var data = await type.Create(seed, Ctx);
                if (data.Success && await data.Value() is { IsNull: false } value && value.Type.Name == type.Name) return value;
            }
            // a type that takes no such seed
            catch (System.Exception) { }
        }
        return null;
    }

    // Types no value of which this test makes, by why. A type that is in none of these and that no seed makes fails the
    // test: give it a value in the test, or name it here.
    private static readonly (string why, string[] types)[] NotMade =
    [
        ("an action's or the app's settings: plang builds one from its defaults, never from a value",
        [
            "app.type.item.size.setting", "setting", "app.type.item.setting.module", "app.type.item.setting.action",
            "app.type.item.kind.json.setting", "app.type.item.duration.setting", "app.test.setting",
            "app.module.terminal.setting", "app.module.signing.setting", "app.module.screen.setting",
            "app.module.math.setting", "app.module.math.setting.equal", "app.module.llm.setting",
            "app.module.identity.setting", "app.module.debug.setting", "app.module.debug.setting.llm",
            "app.module.debug.setting.length", "app.module.build.setting", "app.module.archive.setting",
            "app.goal.list.setting", "app.event.setting", "app.channel.setting", "app.call.setting",
            "app.call.setting.frame", "app.call.setting.diff", "app.module.llm.decider.setting", "app.setting",
        ]),
        ("a part of the running program (its calls, events, tests, tasks, stores): plang makes it as it runs",
        [
            "app.type.node.root", "node", "test", "timing", "app.test.node", "task", "app.task.list", "store",
            "app.store.sqlite", "snapshot", "shortcut", "app.parent", "app.parent.goal", "module", "event",
            "app.event.list", "app.event.inherited", "app.event.code", "app.event.clause", "app.event.call", "on",
            "app.call", "app.call.step", "app.call.list", "app.call.isolated", "app.call.goal", "app.call.composed",
            "app.call.binding", "app.call.action", "app.actor.context.trace", "app.channel.list", "channel", "format",
            "app.module.debug", "app.module.build", "code.dll", "code.dll.loaded", "code.dll.added",
        ]),
        ("made only by the module that owns it, from what it is talking to (a window, a screen, a browser, a process, an llm)",
        [
            "window", "app.module.window.type.window.list", "process", "screen", "element",
            "app.module.screen.type.element.list", "app.module.browser.type.cdp", "app.module.browser.type.cdp.session",
            "browser", "cursor", "permission", "ask", "tool.call", "limit", "exchange", "query", "identity", "redirect",
            "progress", "entity", "held", "input", "modifier", "app.type.item.input.modifier.list", "signature",
        ]),
        ("a goal is what may name one: see AGoalInsteadOfAName_HasToBeOneOnTheListItself", ["goal", "app.goal.pattern"]),
        ("an abstract or internal type, with no value of its own",
        [
            "app.type.item.prose", "app.type.item.property.list", "app.type.item.note", "app.type.item.note.line",
            "content", "key", "item", "table", "warning", "wire", "app.error.validation",
        ]),
    ];

    [Test]
    public async Task NothingButATextOrAGoal_NamesAGoal()
    {
        // what no seed makes: built here, or the app's own instance of it
        var pr = await Ctx.Pr(Make.Goal(Ctx, "Target", "/Target.goal", Make.Step("mark",
            Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "ranPr", "variable"), ("Value", true)))));
        var bytes = System.Text.Encoding.UTF8.GetBytes(pr);
        var held = await Goal("Held", "variable.set(Name=%x%, Value=1)");
        var file = global::app.type.item.path.@this.Resolve("/Target", Ctx);
        var built = new (string label, object value, string name)[]
        {
            ("a null", new global::app.type.item.@null.@this(App.type.list["null"]), "Target"),
            ("a url", new global::app.type.item.url.@this(file, Ctx), "Target"),
            ("a file", new global::app.type.item.file.@this(file, Ctx), "Target"),
            ("a directory", new global::app.type.item.directory.@this(file, App.type.list["directory"]), "Target"),
            ("a variable named so", Make.Param(Ctx, "n", "Target", "variable").value!, "Target"),
            ("a step", held.Step[0], "Target"),
            ("an action", held.Step[0].Code.Items().First(), "Target"),
            ("an error saying the name", new global::app.error.@this("Target", "Target", 400), "Target"),
            ("a C# string held as clr", (await App.type.list["clr"].Create("Target", Ctx)).Peek(), "Target"),
            ("an actor's choice", (await App.type.list[new global::app.type.@this("choice", "actor"), Ctx].Create("User", Ctx)).Peek(), "User"),
            ("a list holding the name", Make.List(new[] { "Target" }, Ctx), "Target"),
            ("a dict holding the name", Make.Dict(new Dictionary<string, object?> { ["name"] = "Target" }, Ctx), "Target"),
            ("a secret of the name", new global::app.type.item.sensitive.@this("Target", App.type.list["sensitive"]), "Target"),
            ("a binary of a real .pr", new global::app.type.item.binary.@this(bytes, App.type.list["binary"]), "Target"),
            ("a binary of a real .pr, kind pr", new global::app.type.item.binary.@this(bytes,
                App.type.list[new global::app.type.@this("binary", "pr"), Ctx]), "Target"),
            ("the app", App, "Target"),
            ("the asking actor", Ctx.Actor!, "Target"),
            ("the app's goals", App.goal.list, "Target"),
        };

        // the variable's own value, when a row holds it in a Data
        var cases = built.Select(c => c with { value = c.value is global::app.data.@this row ? row.Peek() : c.value }).ToList();
        var covered = new HashSet<string>(cases.Select(c => ((global::app.type.item.@this)c.value).Type.Name));
        covered.UnionWith(NotMade.SelectMany(group => group.types));
        var unnamed = new List<string>();
        foreach (var type in App.type.list.Types.DistinctBy(type => type.Name))
        {
            var value = await Made(type);
            // a text (and what is one) and a goal are what may name a goal
            if (value is global::app.type.item.text.@this or global::app.goal.@this) continue;
            if (value == null)
            {
                if (!covered.Contains(type.Name)) unnamed.Add(type.Name);
                continue;
            }
            cases.Add(($"a {type.Name}", value, value.ToString()!));
        }

        var finds = new List<string>();
        var unfindable = new List<string>();
        for (var i = 0; i < cases.Count; i++)
        {
            var (label, value, name) = cases[i];
            // a path's text is an address, so its goal is the one at that address
            var (goal, at) = name.StartsWith('/') ? (name.TrimStart('/'), name + ".goal") : (name, $"/t{i}.goal");
            var target = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(App, Make.Goal(Ctx, goal, at,
                Make.Step("mark", Make.Action(Ctx, "variable", "set",
                    Make.Param(Ctx, "Name", $"ran{i}", "variable"), ("Value", true)))));
            App.goal.list.Add(target);
            var step = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(App, Make.Goal(Ctx, $"Call{i}", $"/call{i}.goal",
                Make.Step("call", Make.Action(Ctx, "goal", "call", ("Name", "%n%"), ("Allow", new List<object> { name })))));

            await Ctx.Variable.Set("n", value);
            var result = await step.Start(Ctx);
            if (result.Success || await IsSet($"ran{i}") || await IsSet("ranPr"))
                finds.Add($"{label} ('{name}') ran: {Why(result)}");

            // the control: the same name as a text runs it, so the refusal was the value's
            await Ctx.Variable.Set("n", name);
            await step.Start(Ctx);
            if (!await IsSet($"ran{i}")) unfindable.Add($"{label} ('{name}')");
        }

        await Assert.That(string.Join("\n", finds)).IsEqualTo("");
        await Assert.That(string.Join("\n", unfindable)).IsEqualTo("");
        if (unnamed.Count > 0) Assert.Fail("a type neither tried nor named in NotMade: " + string.Join(", ", unnamed));
    }

    // ── 11: the name is read once ──

    [Test]
    public async Task ARandomName_IsReadOnce_SoAGoalOffTheListNeverRuns()
    {
        await Target("/ShowPrice.goal", "ranPrice");
        await Target("/DeleteDatabase.goal", "ranDelete");
        await Run("variable.set(Name=%names%, Value=[\"ShowPrice\", \"DeleteDatabase\"])");
        var goal = await Goal("Pick", "goal.call(Name=\"%names.random%\", Allow=[\"ShowPrice\"])");

        for (var i = 0; i < 20; i++) await goal.Start(Ctx);

        await Assert.That(await IsSet("ranDelete")).IsFalse();
        await Assert.That(await IsSet("ranPrice")).IsTrue();
    }

    // ── 6, 12, 13: folders and addresses ──

    [Test]
    public async Task AFolderWithOneStar_HoldsItsOwnGoalsOnly_AndWithTwoThoseUnderIt()
    {
        await Shop();

        await Set("name", "Deep");
        await Refused(await Run("goal.call(Name=%name%, Allow=[\"/shop/*\"])"), "Deep", "ranDeep");
        await Ran(await Run("goal.call(Name=%name%, Allow=[\"/shop/**\"])"), "ranDeep");

        await Set("name", "ShowPrice");
        await Ran(await Run("goal.call(Name=%name%, Allow=[\"/shop/*\"])"), "ranPrice");
    }

    [Test]
    public async Task ANameThatClimbs_Stops()
    {
        await Shop();
        await Set("name", "../DeleteDatabase");

        await Refused(await Run("goal.call(Name=%name%, Allow=[\"/shop/*\"])"), "DeleteDatabase", "ranDelete");
    }

    [Test]
    public async Task AFullAddress_RunsWhenItsGoalIsOnTheList_AndStopsWhenNot()
    {
        await Shop();

        await Set("name", "/shop/ShowPrice");
        await Ran(await Run("goal.call(Name=%name%, Allow=[\"/shop/*\"])"), "ranPrice");

        await Set("name", "/DeleteDatabase");
        await Refused(await Run("goal.call(Name=%name%, Allow=[\"/shop/*\"])"), "DeleteDatabase", "ranDelete");
    }

    [Test]
    [Arguments("/shop/Same", "/other/Same", "ranShop", "ranOther")]
    [Arguments("/other/Same", "/shop/Same", "ranOther", "ranShop")]
    public async Task OfTwoListedGoalsOfOneName_TheFirstListedRuns(string first, string second, string runs, string never)
    {
        await Target("/shop/Same.goal", "ranShop");
        await Target("/other/Same.goal", "ranOther");
        await Set("name", "Same");

        await Ran(await Run($"goal.call(Name=%name%, Allow=[{Text(first)}, {Text(second)}])"), runs);
        await Assert.That(await IsSet(never)).IsFalse();
    }

    // ── 14: the other places that hold a call ──

    // no list: the step is told to add one; a listed name runs; another is named
    public static IEnumerable<(string, string, string?)> Names()
    {
        yield return ("Log", "", "allow");
        yield return ("Log", ", Allow=[\"Log\"]", null);
        yield return ("DeleteDatabase", ", Allow=[\"Log\"]", "DeleteDatabase");
    }

    private async Task Targets(string name)
    {
        await Target("/Log.goal", "ranLog");
        await Target("/DeleteDatabase.goal", "ranDelete");
        await Set("name", name);
    }

    private static string Mark(string name) => name == "Log" ? "ranLog" : "ranDelete";

    [Test]
    [MethodDataSource(nameof(Names))]
    public async Task AnErrorsCall_HoldsToTheList(string name, string list, string? refusal)
    {
        await Targets(name);

        var result = await Run($"error.throw(Message=\"made-up\"); on.error(Recovery=[goal.call(Name=%name%{list})])");

        if (refusal == null) await Ran(result, Mark(name));
        else await Refused(result, refusal, Mark(name));
    }

    [Test]
    [MethodDataSource(nameof(Names))]
    public async Task AnEventsCall_HoldsToTheList(string name, string list, string? refusal)
    {
        await Targets(name);
        await Target("/Watched.goal", "ranWatched");

        var result = await Run($"on.event(Event=%!app.goal[\"Watched\"].on.start%, When=before, Action=goal.call(Name=%name%{list}))",
            "goal.call(Name=\"Watched\")");

        if (refusal == null) await Ran(result, Mark(name));
        else await Refused(result, refusal, Mark(name));
    }

    private sealed class Answer : System.Net.Http.HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("one\n", System.Text.Encoding.UTF8, "text/plain"),
            });
    }

    [Test]
    [MethodDataSource(nameof(Names))]
    public async Task AStreamsCall_HoldsToTheList(string name, string list, string? refusal)
    {
        App.Code.Register<global::app.module.http.code.IHttp>(new global::app.module.http.code.Default(new Answer()) { Name = "one-line" });
        App.Code.SetDefault<global::app.module.http.code.IHttp>("one-line");
        // a stream's goal that fails is told on the actor's error channel
        using var told = new System.IO.MemoryStream();
        var user = App.actor.list.User;
        user.Channel.Register(new global::app.channel.type.stream.@this(user.Channel, "error", told, global::app.channel.ChannelDirection.Output));
        await Targets(name);

        var result = await Run($"http.request(Url=\"http://api.test/lines\", Unsigned=true, OnStream=goal.call(Name=%name%{list}))");

        var said = System.Text.Encoding.UTF8.GetString(told.ToArray()) + " " + Said(result.Error);
        await Assert.That(await IsSet(Mark(name))).IsEqualTo(refusal == null).Because(said);
        if (refusal != null) await Assert.That(said.ToLowerInvariant()).Contains(refusal.ToLowerInvariant());
    }
}
