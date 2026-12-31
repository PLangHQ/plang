namespace PLang.Tests.App.actions.EventTests;

/// <summary><c>cancel it</c>: every goal up to the event ends, and what the event came before doesn't happen.</summary>
public class CancelTests : PLang.Tests.App.Modules.webserver.ServerFixture
{
    // the step that calls the goal `goal` for the event at `path`
    private static string Bound(string path, string goal, string when = "before") => Holding(path, $"goal.call(Name=\"{goal}\")", when);

    private static string Holding(string path, string action, string when = "before")
        => $"on.event(Event=%!{path}%, When={when}, Action={action})";

    // the step that says `name` was reached
    private static string Mark(string name) => $"variable.set(Name=%{name}%, Value=\"yes\")";

    private const string Cancel = "on.cancel(Value=\"instead\")";
    private const string Target = "app.goal[\"Target\"].on.start";
    private const string CallTarget = "goal.call(Name=\"Target\"); variable.set(Name=%answer%, Value=%!data%)";

    // none of the names was reached
    private async Task None(params string[] names)
    {
        foreach (var name in names) await Assert.That(await IsSet(name)).IsFalse().Because($"%{name}% was reached");
    }

    // nothing after it runs, in any goal up to the event, and what the event came before doesn't happen
    [Test]
    [Arguments("a step after it")]
    [Arguments("three goals down")]
    [Arguments("in a foreach")]
    [Arguments("in an if")]
    [Arguments("in an on error goal")]
    public async Task ACancel_EndsEveryGoalUpToTheEvent(string where)
    {
        await Goal("Target", Mark("happened"));
        await Goal("Third", Cancel, Mark("third"));
        await Goal("Second", $"goal.call(Name=\"Third\"); {Mark("chain")}", Mark("second"));
        await Goal("First", "goal.call(Name=\"Second\")", Mark("first"));
        await Goal("Guard", where switch
        {
            "a step after it" => Cancel,
            "three goals down" => "goal.call(Name=\"First\")",
            "in a foreach" => $"loop.foreach(Collection=[1, 2], Item=%i%); variable.set(Name=%item%, Value=%i%); goal.call(Name=\"Third\"); {Mark("body")}",
            "in an if" => $"condition.if(Left=1, Operator=\"==\", Right=1) {{ {Cancel}; {Mark("body")} }}",
            _ => $"error.throw(Message=\"no\"); on.error(Recovery=[goal.call(Name=\"Third\"), {Mark("body")}])",
        }, Mark("guard"));

        var result = await Run(Bound(Target, "Guard"), CallTarget, Mark("wentOn"));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await None("happened", "guard", "first", "second", "third", "chain", "body");
        if (where == "in a foreach") await Assert.That(await Held("item")).IsEqualTo("1");
        await Assert.That(await Held("answer")).IsEqualTo("instead");
        await Assert.That(await Held("wentOn")).IsEqualTo("yes");
    }

    // each is stopped, with the value cancel it gave as its answer; the goal around it goes on
    [Test]
    [Arguments("a request")]
    [Arguments("a goal")]
    [Arguments("a goal being loaded")]
    [Arguments("a step")]
    [Arguments("an action")]
    [Arguments("a variable is set")]
    [Arguments("an item is added to a list")]
    [Arguments("a channel is written to")]
    [Arguments("a channel is read")]
    [Arguments("a channel asks")]
    [Arguments("the app starts")]
    [Arguments("a value is made")]
    [Arguments("a variable is removed")]
    [Arguments("an action's error is answered")]
    public async Task ACancel_StopsWhatItCameBefore_AndGivesItsValue(string before)
    {
        await Goal("Refuse", Cancel, Mark("refuse"));
        await Goal("Guard", "goal.call(Name=\"Refuse\")", Mark("guard"));
        await Goal("Target", Mark("happened"));
        const string answer = "; variable.set(Name=%answer%, Value=%!data%)";
        global::app.data.@this result;
        switch (before)
        {
            case "a request":
                await Saved("Refuse", Cancel, "file.save(Path=\"refuse.txt\", Value=\"x\")");
                await Saved("Guard", "goal.call(Name=\"Refuse\")", "file.save(Path=\"guard.txt\", Value=\"x\")");
                await Saved("Page", "file.save(Path=\"page.txt\", Value=\"x\")", "output.write(Data=\"page\")");
                var server = await Serve(Route("/page", "Page"), On("before", "Guard"));
                // a request's answer is what is written: the value is nobody's
                await Assert.That(await Get(server, "/page")).IsEqualTo((200, ""));
                await Assert.That(IsThere("refuse.txt") || IsThere("guard.txt") || IsThere("page.txt")).IsFalse();
                return;

            case "a goal being loaded":
                await Saved("OnDisk", Mark("happened"));
                var system = App.actor.list.System.Context;
                await (await (await Goal("Bind", Bound("app.type.goal.on.load", "Guard"))).Start(system)).IsSuccess();
                result = await App.goal.Load("/OnDisk.goal");
                await Assert.That((await result.Value())?.ToString()).IsEqualTo("instead");
                await Assert.That((await system.Variable.Get("guard")).IsInitialized).IsFalse();
                await Assert.That((await system.Variable.Get("refuse")).IsInitialized).IsFalse();
                return;

            case "a channel is read":
                var user = App.actor.list.User;
                using (var typed = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes("typed")))
                {
                    user.Channel.Register(new global::app.channel.type.stream.@this(user.Channel, "input", typed,
                        global::app.channel.ChannelDirection.Input, ownsStream: false) { Mime = "text/plain" });
                    await (await Run(Bound("channel.input.on.read", "Guard"))).IsSuccess();
                    result = await user.Channel["input"].ReadAsync();
                    await Assert.That((await result.Value())?.ToString()).IsEqualTo("instead");
                    await Assert.That(typed.Position).IsEqualTo(0);
                }
                await None("guard", "refuse");
                return;

            case "the app starts":
                await (await Run(Bound("app.on.start", "Guard"))).IsSuccess();
                await Saved("Entry", Mark("happened"));
                App.test!.Enabled = false;
                result = await App.Start(new global::app.type.item.text.@this("Entry", App.type.list[typeof(global::app.type.item.text.@this)]));
                await Assert.That((await result.Value())?.ToString()).IsEqualTo("instead");
                await None("happened", "guard", "refuse");
                return;

            case "a goal":
                result = await Run(Bound(Target, "Guard"), CallTarget, Mark("wentOn"));
                break;

            case "a step":
                // each step but the one that is stopped is let be
                await Goal("Guard", "condition.if(Left=%!event!item.text%, Operator=\"contains\", Right=\"math.add\") { goal.call(Name=\"Refuse\") }");
                await Goal("Program", $"math.add(A=1, B=2); {Mark("happened")}", Mark("wentOn"));
                // a goal's answer is its last step's
                await Goal("Last", $"math.add(A=1, B=2); {Mark("happened")}");
                result = await Run(Bound("app.type.step.on.start", "Guard"), "goal.call(Name=\"Program\")", $"goal.call(Name=\"Last\"){answer}");
                break;

            case "an action":
                result = await Run(Bound("app.module.math.add.on.start", "Guard"), $"math.add(A=1, B=2){answer}", Mark("wentOn"));
                break;

            case "a variable is set":
                result = await Run("variable.set(Name=%x%, Value=\"old\")", Bound("app.variable[\"x\"].on.set", "Guard"),
                    $"variable.set(Name=%x%, Value=\"new\"){answer}", Mark("wentOn"));
                await Assert.That(await Held("x")).IsEqualTo("old");
                break;

            case "a value is made":
                result = await Run(Bound("app.type.guid.on.create", "Guard"),
                    $"variable.set(Name=%x%, Value=\"11111111-1111-1111-1111-111111111111\", Type=\"guid\"){answer}", Mark("wentOn"));
                await None("x");
                break;

            case "a variable is removed":
                result = await Run("variable.set(Name=%x%, Value=\"old\")", Bound("app.variable[\"x\"].on.remove", "Guard"),
                    $"variable.remove(Name=%x%){answer}", Mark("wentOn"));
                await Assert.That(await Held("x")).IsEqualTo("old");
                break;

            case "an action's error is answered":
                result = await Run(Bound("app.type.action.on.error", "Guard"), $"error.throw(Message=\"no\"){answer}", Mark("wentOn"));
                break;

            case "an item is added to a list":
                result = await Run("variable.set(Name=%list%, Value=[1])", Bound("app.variable[\"list\"].on.set", "Guard"),
                    $"list.add(ListName=%list%, Value=2){answer}", "list.count(ListName=%list%); variable.set(Name=%count%, Value=%!data%)", Mark("wentOn"));
                await Assert.That(await Held("count")).IsEqualTo("1");
                break;

            case "a channel is written to":
                Listen();
                result = await Run(Bound("channel.output.on.write", "Guard"), $"output.write(Data=\"written\"){answer}", Mark("wentOn"));
                await Assert.That(Output).IsEqualTo("");
                break;

            default:
                result = await Run(Bound("channel.input.on.ask", "Guard"), $"output.ask(Question=\"who?\"){answer}", Mark("wentOn"));
                break;
        }

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await None("happened", "guard", "refuse");
        await Assert.That(await Held("answer")).IsEqualTo("instead");
        await Assert.That(await Held("wentOn")).IsEqualTo("yes");
    }

    // bound straight on the event, with no goal: the same
    [Test]
    public async Task ACancelBoundWithNoGoal_StopsTheSame()
    {
        await Goal("Target", Mark("happened"));

        var result = await Run(Holding(Target, Cancel), CallTarget, Mark("wentOn"));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await None("happened");
        await Assert.That(await Held("answer")).IsEqualTo("instead");
        await Assert.That(await Held("wentOn")).IsEqualTo("yes");
    }

    // what it gives is stored as it is: the type a `write to` was built with is the one the action's own answer would have had
    [Test]
    [Arguments("app.module.file.read.on.start", "{0}", "\"instead\"", "instead", "text")]
    [Arguments("app.module.file.read.on.start", "{0}", "5", "5", "number")]
    [Arguments("app.module.file.read.on.start", "condition.if(Left=true) {{ {0} }}", "\"instead\"", "instead", "text")]
    [Arguments("app.module.file.read.on.error", "{0}", "\"instead\"", "instead", "text")]
    public async Task WhatACancelGives_IsStoredAsItIs(string path, string step, string value, string held, string type)
    {
        await Goal("Guard", $"on.cancel(Value={value})");

        var result = await Run(Bound(path, "Guard"),
            string.Format(step, "file.read(Path=\"none.txt\"); variable.set(Name=%content%, Value=%!data%, Type=\"file\")"), Mark("wentOn"));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("content")).IsEqualTo(held);
        await Assert.That((await Ctx.Variable.Get("content")).Type!.Name).IsEqualTo(type);
        await Assert.That(await Held("wentOn")).IsEqualTo("yes");
    }

    // only there: what the action itself answers, a cached answer, and another step's set are made as the type they say
    [Test]
    public async Task ASetThatKeepsNoCancelledAnswer_MakesItsType()
    {
        await Goal("Guard", "on.cancel(Value=\"5\")");
        const string cached = "math.add(A=1, B=2); on.cache(Duration=\"1m\"); variable.set(Name=%sum%, Value=%!data%, Type=\"text\")";

        var result = await Run(cached, cached, Bound("app.module.file.read.on.start", "Guard"),
            "file.read(Path=\"none.txt\"); variable.set(Name=%given%, Value=%!data%); variable.set(Name=%same%, Value=%given%, Type=\"number\")",
            "variable.set(Name=%next%, Value=%given%, Type=\"number\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That((await Ctx.Variable.Get("sum")).Type!.Name).IsEqualTo("text");
        await Assert.That((await Ctx.Variable.Get("given")).Type!.Name).IsEqualTo("text");
        await Assert.That((await Ctx.Variable.Get("same")).Type!.Name).IsEqualTo("number");
        await Assert.That((await Ctx.Variable.Get("next")).Type!.Name).IsEqualTo("number");
    }

    // any other action bound with no goal is refused where the event comes, one a variable holds too: only a goal call is
    // held to the goals its step may call
    [Test]
    [Arguments("output.write(Data=\"ran\")")]
    [Arguments("variable.set(Name=%ran%, Value=1)")]
    [Arguments("on.unbind(Event=%x%)")]
    public async Task AnyOtherActionBoundWithNoGoal_IsRefused(string action)
    {
        await Goal("Target", Mark("happened"));
        Listen();

        var result = await Run(Holding(Target, action), CallTarget);

        await Assert.That(result.Error?.Status.Code.ToInt32()).IsEqualTo(400);
        await None("ran", "happened");
        await Assert.That(Output).IsEqualTo("");
    }

    // two events before one thing and the first cancels: the second doesn't start
    [Test]
    public async Task TheFirstEventCancels_TheSecondDoesntStart()
    {
        await Goal("Target", Mark("happened"));
        await Goal("Guard", Cancel, Mark("guard"));
        await Goal("Second", Mark("second"));

        var result = await Run(Bound(Target, "Guard"), Bound(Target, "Second"), CallTarget);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await None("happened", "guard", "second");
        await Assert.That(await Held("answer")).IsEqualTo("instead");
    }

    // in an after event: the event's goals end there; what happened stays, and so does its result
    [Test]
    public async Task ACancelAfter_EndsTheEventsGoals_AndKeepsWhatHappened()
    {
        await Goal("Target", Mark("happened"), "goal.return(Data=\"done\")");
        await Goal("Refuse", Cancel, Mark("refuse"));
        await Goal("Guard", "goal.call(Name=\"Refuse\")", Mark("guard"));

        var result = await Run(Bound(Target, "Guard", "after"), CallTarget, Mark("wentOn"));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await None("refuse", "guard");
        await Assert.That(await Held("happened")).IsEqualTo("yes");
        await Assert.That(await Held("answer")).IsEqualTo("done");
        await Assert.That(await Held("wentOn")).IsEqualTo("yes");
    }

    // an event inside an event: a guard's own file.read has a before that cancels; the read is cancelled, the guard goes on
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ACancelInAnEventInsideAnEvent_EndsOnlyTheInnerOne(bool isLast)
    {
        Put("a.txt", "the file");
        await Goal("Target", Mark("happened"));
        await Goal("Inner", Cancel, Mark("inner"));
        // the read that is cancelled may be the last the guard does
        string[] read = ["file.read(Path=\"a.txt\"); variable.set(Name=%read%, Value=%!data%)", Mark("guard")];
        await Goal("Guard", isLast ? [.. read, "file.read(Path=\"a.txt\")"] : read);

        var result = await Run(Bound(Target, "Guard"), Bound("app.module.file.read.on.start", "Inner"), CallTarget);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await None("inner");
        await Assert.That(await Held("read")).IsEqualTo("instead");
        await Assert.That(await Held("guard")).IsEqualTo("yes");
        await Assert.That(await Held("happened")).IsEqualTo("yes");
    }

    // what an inner event cancels as the last thing a guard does is the guard's own business: the outer event cancels nothing
    [Test]
    [Arguments("a goal")]
    [Arguments("a step")]
    [Arguments("a variable is set")]
    [Arguments("an item is added to a list")]
    public async Task WhatAnInnerEventCancels_LastInAGuard_CancelsNothingFurtherOut(string before)
    {
        await Goal("Target", Mark("happened"));
        await Goal("Inner", Cancel);
        await Goal("Other", Mark("other"));
        await Goal("InnerStep", "condition.if(Left=%!event!item.text%, Operator=\"contains\", Right=\"math.add\") { on.cancel() }");
        await Ctx.Variable.Set("list", new List<object?> { 1 });
        var (@event, last) = before switch
        {
            "a goal" => (Bound("app.goal[\"Other\"].on.start", "Inner"), "goal.call(Name=\"Other\")"),
            "a step" => (Bound("app.type.step.on.start", "InnerStep"), $"math.add(A=1, B=2); {Mark("other")}"),
            "a variable is set" => (Bound("app.variable[\"other\"].on.set", "Inner"), Mark("other")),
            _ => (Bound("app.variable[\"list\"].on.set", "Inner"), "list.add(ListName=%list%, Value=2)"),
        };
        await Goal("Guard", last);

        var result = await Run(Bound(Target, "Guard"), @event, "goal.call(Name=\"Target\")", Mark("wentOn"));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await None("other");
        await Assert.That(await Held("happened")).IsEqualTo("yes");
        await Assert.That(await Held("wentOn")).IsEqualTo("yes");
    }

    // with no event running: an error that says there is nothing to cancel, 400
    [Test]
    [Arguments("in a goal")]
    [Arguments("in an on error clause")]
    [Arguments("in a goal an event started in parallel")]
    public async Task ACancelWithNoEventRunning_IsRefused(string where)
    {
        var failed = await (where switch
        {
            "in a goal" => Run(Cancel, Mark("after")),
            "in an on error clause" => Run($"error.throw(Message=\"no\", Key=\"First\"); on.error(Recovery=[{Cancel}])", Mark("after")),
            _ => InParallel(),
        });

        await Assert.That(failed.Success).IsFalse();
        // the clause's own failure stands beside the error it was to answer
        var error = where == "in an on error clause" ? failed.Error!.list.Single() : failed.Error!;
        await Assert.That(error.Message).Contains("nothing to cancel");
        await Assert.That(error.Status.Code.ToInt32()).IsEqualTo(400);
        await None("after");

        async Task<global::app.data.@this> InParallel()
        {
            await Goal("Target", Mark("happened"));
            await Goal("Alone", Cancel, Mark("after"));
            await Goal("Guard", "goal.call(Name=\"Alone\", Parallel=true); variable.set(Name=%task%, Value=%!data%)");
            await (await Run(Bound(Target, "Guard"), CallTarget)).IsSuccess();
            await Assert.That(await Held("happened")).IsEqualTo("yes");
            return await ((global::app.task.@this)(await (await Ctx.Variable.Get("task")).Value())!).Wait();
        }
    }

    // a goal called as another actor has calls of its own, with no event in them: the error, and what the event came before
    // doesn't happen
    [Test]
    public async Task ACancelAsAnotherActor_IsRefused_AndStopsWhatItCameBefore()
    {
        await Goal("Target", Mark("happened"));
        await Goal("Refuse", Cancel);
        await Goal("Guard", "goal.call(Name=\"Refuse\", Actor=\"system\")", Mark("guard"));

        var result = await Run(Bound(Target, "Guard"), CallTarget);

        await Assert.That(result.Error?.Key).IsEqualTo("NothingToCancel");
        await None("happened", "guard");
    }

    // a value that can't be read: that error, and nothing is cancelled
    [Test]
    public async Task AValueThatCantBeRead_IsItsError_AndCancelsNothing()
    {
        await Goal("Target", Mark("happened"));
        await Goal("Guard", "on.cancel(Value=%unset%); on.error(Ignore=true)", Mark("guard"));

        var result = await Run(Bound(Target, "Guard"), CallTarget);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("guard")).IsEqualTo("yes");
        await Assert.That(await Held("happened")).IsEqualTo("yes");
        await Stops(await Run("on.cancel(Value=%unset%)"), "%unset%");
    }

    // a return whose levels end inside the event's goals: the event says nothing, and what it came before happens
    [Test]
    public async Task AReturnThatEndsInsideTheEvent_CancelsNothing()
    {
        await Goal("Target", Mark("happened"));
        await Goal("Refuse", "goal.return(Data=\"no\", Depth=1)", Mark("refuse"));
        await Goal("Guard", "goal.call(Name=\"Refuse\")", Mark("guard"));

        var result = await Run(Bound(Target, "Guard"), "goal.call(Name=\"Target\")", Mark("wentOn"));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await None("refuse", "guard");
        await Assert.That(await Held("happened")).IsEqualTo("yes");
        await Assert.That(await Held("wentOn")).IsEqualTo("yes");
    }

    // a return with levels to pass the event cancels as cancel it does; the goal it came before counts as one level, and
    // what is left goes on up
    [Test]
    [Arguments("before a goal", Target, "math.add(A=1, B=2)")]
    [Arguments("before a step", "app.type.step.on.start", "math.add(A=1, B=2)")]
    [Arguments("before an action", "app.module.math.add.on.start", "math.add(A=1, B=2)")]
    [Arguments("before a variable is set", "app.variable[\"x\"].on.set", "variable.set(Name=%x%, Value=\"new\")")]
    [Arguments("before a variable is removed", "app.variable[\"list\"].on.remove", "variable.remove(Name=%list%)")]
    [Arguments("before an item is added to a list", "app.variable[\"list\"].on.set", "list.add(ListName=%list%, Value=2)")]
    [Arguments("before a value is made", "app.type.guid.on.create", "variable.set(Name=%x%, Value=\"11111111-1111-1111-1111-111111111111\", Type=\"guid\")")]
    [Arguments("before a channel is written to", "channel.output.on.write", "output.write(Data=\"written\")")]
    [Arguments("before a channel asks", "channel.input.on.ask", "output.ask(Question=\"who?\")")]
    [Arguments("before an error is answered", "app.type.action.on.error", "error.throw(Message=\"no\")")]
    public async Task AReturnThatPassesTheEvent_Cancels_AndGoesOnUp(string before, string path, string action)
    {
        for (var depth = 1; depth <= 2; depth++)
        {
            await using var each = new CancelTests();
            each.Listen();
            await each.Ctx.Variable.Set("list", new List<object?> { 1 });
            var stops = $"goal.return(Data=\"instead\", Depth={depth})";
            await each.Goal("Guard", before != "before a step" ? stops
                : $"condition.if(Left=%!event!item.text%, Operator=\"contains\", Right=\"math.add\") {{ {stops} }}");
            await each.Goal("Target", $"{action}; {Mark("happened")}", Mark("target"));
            await each.Goal("Middle", "goal.call(Name=\"Target\")", Mark("middle"));

            var result = await each.Run(Bound(path, "Guard"), "goal.call(Name=\"Middle\")", Mark("wentOn"));

            await Assert.That(result.Success).IsTrue().Because(Why(result));
            await each.None("happened", "target", "x");
            await Assert.That(await each.IsSet("list")).IsTrue();
            await Assert.That(each.Output).IsEqualTo("");
            // one level up is the goal the event came before, or what it came before is in; the second the one that called it
            await Assert.That(await each.IsSet("middle")).IsEqualTo(depth == 1).Because($"{depth} levels up");
            await Assert.That(await each.Held("wentOn")).IsEqualTo("yes");
        }
    }

    // the same in an after event: goes on up
    [Test]
    public async Task AReturnThatPassesAnAfterEvent_GoesOnUp()
    {
        await Goal("Target", Mark("happened"));
        await Goal("Guard", "goal.return(Data=\"instead\", Depth=1)", Mark("guard"));
        await Goal("Middle", "goal.call(Name=\"Target\")", Mark("middle"));

        var result = await Run(Bound(Target, "Guard", "after"), "goal.call(Name=\"Middle\"); variable.set(Name=%answer%, Value=%!data%)", Mark("wentOn"));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await None("guard", "middle");
        await Assert.That(await Held("happened")).IsEqualTo("yes");
        await Assert.That(await Held("answer")).IsEqualTo("instead");
        await Assert.That(await Held("wentOn")).IsEqualTo("yes");
    }

    // a redirect inside an event inside a request: ends the whole request
    [Test]
    [Arguments("before")]
    [Arguments("after")]
    public async Task ARedirectInAnEventInARequest_EndsTheRequest(string when)
    {
        await Saved("Login", "response.redirect(Url=\"/login\")", "file.save(Path=\"login.txt\", Value=\"x\")");
        await Saved("Inner", "variable.set(Name=%x%, Value=1)");
        await Saved("Guard", "goal.call(Name=\"Inner\")", "file.save(Path=\"guard.txt\", Value=\"x\")");
        await Saved("Second", "file.save(Path=\"second.txt\", Value=\"x\")");
        await Saved("Page", "file.save(Path=\"page.txt\", Value=\"x\")", "output.write(Data=\"page\")");
        var server = await Serve(Route("/page", "Page"), On("before", "Guard"), On("before", "Second"), Bound("app.goal[\"Inner\"].on.start", "Login", when));

        using var answer = await Ask(server, "/page");

        await Assert.That((int)answer.StatusCode).IsEqualTo(302);
        await Assert.That(Header(answer, "Location")).IsEqualTo("/login");
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo("");
        foreach (var file in new[] { "login.txt", "guard.txt", "second.txt", "page.txt" })
            await Assert.That(IsThere(file)).IsFalse().Because(file);
    }
}
