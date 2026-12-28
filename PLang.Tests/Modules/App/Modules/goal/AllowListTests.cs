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
