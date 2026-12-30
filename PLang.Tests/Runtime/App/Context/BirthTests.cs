namespace PLang.Tests.App.Context;

/// <summary>An actor's and a context's birth makes only what is asked for: what is never used is never made.</summary>
public class BirthTests
{
    // the bytes one birth of what make makes allocates, the JIT and statics paid first
    private static long Bytes(System.Func<object> make)
    {
        make();
        var from = System.GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20; i++) make();
        return (System.GC.GetAllocatedBytesForCurrentThread() - from) / 20;
    }

    [Test]
    public async Task AnActorsTasksAndPermission_AreMadeWhenFirstAsked()
    {
        var app = global::PLang.Tests.Parent.Actor.App;

        var born = Bytes(() => new global::app.actor.@this(new global::app.actor.role.user(), app));

        await Assert.That(born).IsLessThan(23 * 1024L).Because("an actor's tasks and permission view are made when first asked");
    }

    [Test]
    public async Task AContextsSystemVariables_AreMadeWhenFirstAsked()
    {
        var actor = global::PLang.Tests.Parent.Actor.App.actor.list.User;

        var born = Bytes(() => new global::app.actor.context.@this(actor.App, actor));

        await Assert.That(born).IsLessThan(17 * 1024L).Because("a memory's system variables are made when first asked");
    }

    [Test]
    public async Task AMemorysTable_IsMadeAtItsFirstWrite()
    {
        var actor = global::PLang.Tests.Parent.Actor.App.actor.list.User;

        var born = Bytes(() => new global::app.actor.context.@this(actor.App, actor));

        await Assert.That(born).IsLessThan(10_800L).Because("a memory's table is made at its first write");
    }

    [Test]
    public async Task AContextsCalls_FindTheirTypesAtTheFirstPush_AndTheirAuditAtTheFirstError()
    {
        var actor = global::PLang.Tests.Parent.Actor.App.actor.list.User;

        var born = Bytes(() => new global::app.actor.context.@this(actor.App, actor));

        await Assert.That(born).IsLessThan(9_700L).Because("a context's calls make their frame types and audit when first used");
    }

    [Test]
    public async Task ASystemVariable_IsReadUnderTheMemory_AndShadowedByASet()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var memory = app.actor.list.User.Context.Variable;

        await Assert.That((await memory.Get("GUID")).IsInitialized).IsTrue();
        await memory.Set("Now", "set");
        await Assert.That((await memory.Value("Now")).ToString()).IsEqualTo("set").Because("a name set in the memory shadows its system variable");
        await Assert.That((await memory.Value("now")).ToString()).IsEqualTo("set").Because("whatever its case");
    }

    [Test]
    public async Task ASubAppsNodes_AreMadeWhenFirstUsed()
    {
        var born = Bytes(() =>
        {
            var app = global::PLang.Tests.Parent.App("/birth");
            _ = app.DisposeAsync();
            return app;
        });

        await Assert.That(born).IsLessThan(156_000L).Because("a node finds its type, its list and its setting class when first used");
    }

    // bytes measured on Linux: another OS makes a different number of them
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task ASubAppsCodeProviders_AreMadeAtTheirFirstUse()
    {
        var born = Bytes(() =>
        {
            var app = global::PLang.Tests.Parent.App("/birth");
            _ = app.DisposeAsync();
            return app;
        });

        await Assert.That(born).IsLessThan(130_000L).Because("an app's code providers are made at its registry's first use");
    }

    // bytes measured on Linux: another OS makes a different number of them
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task ASubAppsSystemPermissionView_IsMadeAtItsFirstAsk()
    {
        var born = Bytes(() =>
        {
            var app = global::PLang.Tests.Parent.App("/birth");
            _ = app.DisposeAsync();
            return app;
        });

        await Assert.That(born).IsLessThan(97_000L).Because("the system's standing grants are its view's, made at its first ask");
    }

    [Test]
    public async Task AValuesKeptList_IsMadeWhenAProgramAddsAMember()
    {
        var context = global::PLang.Tests.Parent.Actor.Context;
        var text = context.App.type.list["text"];

        var born = Bytes(() => new global::app.data.@this("x", new global::app.type.item.text.@this("v", text), context: context));

        await Assert.That(born).IsLessThan(600L).Because("a value's kept list is made when a program adds a member");
    }

    [Test]
    public async Task AValuesAttachment_AndItsPropertiesBag_AreMadeWhenAsked()
    {
        var context = global::PLang.Tests.Parent.Actor.Context;
        var text = context.App.type.list["text"];

        var born = Bytes(() => new global::app.data.@this("x", new global::app.type.item.text.@this("v", text), context: context));

        await Assert.That(born).IsLessThan(250L).Because("a value's attachment and its properties bag are made when asked");
    }

    [Test]
    public async Task AFaceOfAValue_SharesItsProperties_AndACopyTakesItsOwn()
    {
        var context = global::PLang.Tests.Parent.Actor.Context;
        var value = new global::app.data.@this("x", new global::app.type.item.text.@this("v", context.App.type.list["text"]), context: context);

        value.Properties["tag"] = "one";
        var copy = value.Copy("y");
        copy.Properties["tag"] = "two";

        await Assert.That(await value.Opened("tag")).IsEqualTo("one");
        await Assert.That(await copy.Opened("tag")).IsEqualTo("two");
    }

    // alone: the bytes are the process's, and a test beside it would add its own
    // bytes measured on Linux: another OS makes a different number of them
    [Test, NotInParallel, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task ARequestReadsItsSettingClassesFacts_OncePerCode()
    {
        var root = System.IO.Path.Combine(Fixture.Root(), "test");
        async Task Request()
        {
            await using var app = global::PLang.Tests.Parent.App(root).Testing();
            var loaded = await app.goal.Load("/module/condition/if/basic/Condition.test.goal");
            await (await ((await loaded.Value()) as global::app.goal.@this)!.Start(app.actor.list.User.Context)).IsSuccess();
        }
        for (var i = 0; i < 5; i++) await Request();
        var from = System.GC.GetTotalAllocatedBytes(true);
        for (var i = 0; i < 20; i++) await Request();
        var born = (System.GC.GetTotalAllocatedBytes(true) - from) / 20;

        await Assert.That(born).IsLessThan(1_475_000L).Because("a setting class's path and members are its code's facts, read once per code");
    }

    // a sub app that never caches makes no step cache (a .NET MemoryCache, ~47 KB): it is made at its first ask
    [Test]
    public async Task ASubAppsStepCache_IsMadeAtItsFirstAsk()
    {
        var born = Bytes(() =>
        {
            var app = global::PLang.Tests.Parent.App("/birth");
            _ = app.DisposeAsync();
            return app;
        });

        // 38,912 bytes on this machine; 86,036 with the cache made at birth
        await Assert.That(born).IsLessThan(60_000L).Because("the step cache is made at its first ask");
    }

    // a frame pushed and popped that nothing writes to makes no variable store, tags or errors
    [Test]
    public async Task AFrameNothingWritesTo_MakesNoStoreTagsOrErrors()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var context = app.actor.list.User.Context;
        var setting = await context.call.Setting();
        var goal = Make.Goal(global::PLang.Tests.Parent.Actor.Context, "Frame");

        var born = Bytes(() =>
        {
            var frame = context.call.Push(goal, setting);
            _ = frame.DisposeAsync();
            return frame;
        });

        // 680 bytes on this machine; 1,544 with its children and property made at the push, 2,592 with all five
        await Assert.That(born).IsLessThan(1_100L).Because("a frame's store, tags and errors are made at their first write");
    }

    // a goal started again judges no broken steps again: it was judged at its first start
    [Test]
    public async Task AGoalStartedAgain_JudgesItsStepsOnce()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var context = app.actor.list.User.Context;
        var goal = Make.Goal(global::PLang.Tests.Parent.Actor.Context, "Again");
        for (var i = 0; i < 3; i++) await (await goal.Start(context)).IsSuccess();

        var from = System.GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20; i++) await goal.Start(context);
        var born = (System.GC.GetAllocatedBytesForCurrentThread() - from) / 20;

        // 2,776 bytes on this machine; 3,016 with its steps judged at every start
        await Assert.That(born).IsLessThan(2_900L).Because("a goal's broken steps are judged once, at its first start");
    }

    // a step's Error written after a start (the build refusing it) is heard: the goal judges its steps again
    [Test]
    public async Task AGoalWhoseStepIsRefusedAfterAStart_AnswersBrokenAtItsNextStart()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var context = app.actor.list.User.Context;
        var parent = global::PLang.Tests.Parent.Actor.Context;
        var goal = Make.Goal(parent, "Refused", Make.Step("set %x% = 1",
            Make.Action(parent, "variable", "set", Make.Param(parent, "Name", "x", "variable"), ("Value", "1"))));
        await (await goal.Start(context)).IsSuccess();

        goal.Step.Items().First().Error = new global::app.error.@this("refused", "Refused", 400);

        await Assert.That((await goal.Start(context)).Error?.Key).IsEqualTo("GoalBroken");
    }

    // a goal run again makes no number type per count or depth: the app's number type answers its kinded type, kept
    [Test]
    public async Task AGoalRunAgain_FindsItsNumberTypes()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var context = app.actor.list.User.Context;
        var parent = global::PLang.Tests.Parent.Actor.Context;
        var goal = Make.Goal(parent, "Counted", Enumerable.Range(0, 8).Select(i => Make.Step($"set %x{i}% = 1",
            Make.Action(parent, "variable", "set", Make.Param(parent, "Name", $"x{i}", "variable"), ("Value", "1")))).ToArray());
        for (var i = 0; i < 3; i++) await (await goal.Start(context)).IsSuccess();

        var from = System.GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20; i++) await goal.Start(context);
        var born = (System.GC.GetAllocatedBytesForCurrentThread() - from) / 20;

        // 101,512 bytes on this machine (stages 3 and 4 since); 103,672 with a type's empty and an action's unknown check
        // making their closures per ask, 107,528 with a property found by a Func and every copy's attachment made;
        // 227,552 with a number type made per count and depth
        await Assert.That(born).IsLessThan(164_000L).Because("a count and a depth are of the app's number types, found, not made");
    }

    // an option the step didn't give is answered once and kept, by the scope that answers: asked again, or first asked
    // in a fresh child context (a goal call's), nothing is worked out again
    [Test]
    public async Task AnUnsetOption_IsAnsweredOnce_EvenInAFreshChildContext()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var context = app.actor.list.User.Context;
        var parent = global::PLang.Tests.Parent.Actor.Context;
        var action = Make.Action(parent, "variable", "set", Make.Param(parent, "Name", "x", "variable"), ("Value", "1"));
        await Assert.That((await context.Setting.Get(action, "type")).IsInitialized).IsFalse();
        await Assert.That(await context.Setting.Get(action, "type")).IsSameReferenceAs(await context.Setting.Get(action, "type"));
        for (var i = 0; i < 200; i++) await context.Setting.Get(action, "type");

        var from = System.GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 200; i++) await context.Setting.Get(action, "type");
        var again = (System.GC.GetAllocatedBytesForCurrentThread() - from) / 200;

        var children = Enumerable.Range(0, 20).Select(_ => context.Child(app.actor.list.User, System.Threading.CancellationToken.None)).ToList();
        foreach (var child in children) _ = child.Setting;
        from = System.GC.GetAllocatedBytesForCurrentThread();
        foreach (var child in children) await child.Setting.Get(action, "type");
        var fresh = (System.GC.GetAllocatedBytesForCurrentThread() - from) / 20;
        foreach (var child in children) child.Dispose();

        await Assert.That(again).IsLessThan(1_000L).Because("an unset option is kept by the scope that answered it");
        await Assert.That(fresh).IsLessThan(1_000L).Because("a child layer with nothing of its own reads through to the kept answer");
    }

    // a kept answer holds only while nothing changes: an option set elsewhere in the chain (the actor's layer) is the
    // next answer, from the context and from a child of it
    [Test]
    public async Task AKeptOption_IsAnsweredAgain_AfterASetElsewhereInTheChain()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var user = app.actor.list.User;
        var context = user.Context;
        var child = context.Child(user, System.Threading.CancellationToken.None);
        var parent = global::PLang.Tests.Parent.Actor.Context;
        var action = Make.Action(parent, "variable", "set", Make.Param(parent, "Name", "x", "variable"), ("Value", "1"));
        await Assert.That((await child.Setting.Get(action, "type")).IsInitialized).IsFalse();

        user.Setting.Set($"{action.Address}.type", "text");

        await Assert.That((await context.Setting.Get(action, "type")).IsInitialized).IsTrue();
        await Assert.That((await child.Setting.Get(action, "type")).IsInitialized).IsTrue();
        child.Dispose();
    }

    // an action started again makes its run's handler once: the catalog keeps the one that resolves, and the run's
    // handler is born with what Resolve worked out (no fallback made for it, nothing made for an absent row)
    [Test]
    public async Task AnActionStartedAgain_BirthsItsHandlerOnce()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var context = app.actor.list.User.Context;
        var parent = global::PLang.Tests.Parent.Actor.Context;
        var action = Make.Action(parent, "math", "add", ("A", "1"), ("B", "2"));
        for (var i = 0; i < 20; i++) await (await action.Start(context)).IsSuccess();

        var from = System.GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++) await action.Start(context);
        var born = (System.GC.GetAllocatedBytesForCurrentThread() - from) / 100;

        // 10,744 bytes on this machine; 10,960 with the closures per ask, 11,272 with a property found by a Func;
        // 13,560 with a shell made per run, 14,272 with the initializers run twice
        await Assert.That(born).IsLessThan(12_150L).Because("an action's run births one handler, from what Resolve worked out");
    }

    // a shortcut's name is its file's, kept at its birth: matching a key reads it, making nothing
    [Test]
    public async Task AShortcutsMatch_MakesNothing()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var shortcut = new global::app.shortcut.@this(
            global::app.type.item.path.@this.Resolve("/system/shortcut/goal.goal", app.actor.list.System.Context),
            app.type.list[typeof(global::app.shortcut.@this)]);
        await Assert.That(await shortcut.Match("goal")).IsSameReferenceAs(shortcut);

        var from = System.GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 200; i++) await shortcut.Match("other");
        var born = (System.GC.GetAllocatedBytesForCurrentThread() - from) / 200;

        // 0 bytes on this machine; 5,520 with its name made at every match
        await Assert.That(born).IsLessThan(2_700L).Because("a shortcut's name is a birth fact");
    }

    // a name found among the goals read reads the list this one keeps, made once after the last goal came in
    [Test]
    public async Task AGoalFoundAgain_ReadsTheKeptGoals()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var parent = global::PLang.Tests.Parent.Actor.Context;
        foreach (var name in new[] { "One", "Two", "Three", "Four", "Five", "Six" })
            app.goal.list.Add(Make.Goal(parent, name, $"/area/{name}.goal"));
        var caller = Make.Goal(parent, "Caller", "/area/Caller.goal");
        app.goal.list.Add(caller);
        for (var i = 0; i < 3; i++) await (await app.goal.list.Find("Four", caller)).IsSuccess();

        var from = System.GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 50; i++) await app.goal.list.Find("Four", caller);
        var born = (System.GC.GetAllocatedBytesForCurrentThread() - from) / 50;

        // 1,152 bytes on this machine; 3,048 with the goals' lists made at every find
        await Assert.That(born).IsLessThan(2_100L).Because("the goals a name may be are kept until a goal comes in");
    }

    // a code's types are made at their first ask: a code made and never asked scans nothing
    [Test]
    public async Task ACodeNeverAsked_ScansNothing()
    {
        var born = Bytes(() => global::PLang.Tests.Root.Code(global::app.Wiring.none));

        // 64 bytes on this machine; 1,711,930 with the scan made at the code's birth
        await Assert.That(born).IsLessThan(850_000L).Because("the scan is made at the first ask of the code's types");
    }

    [Test]
    public async Task AnActorsPermissionView_IsOneView()
    {
        var actor = new global::app.actor.@this(new global::app.actor.role.user(), global::PLang.Tests.Parent.Actor.App);

        await Assert.That(actor.Permission).IsSameReferenceAs(actor.Permission);
        await Assert.That(actor.Task).IsSameReferenceAs(actor.Task);
    }

    // a kept answer is asked for with nothing made: the bytes one ask allocates, the first ask made
    private static long Asked(System.Action ask)
    {
        ask();
        var from = System.GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 200; i++) ask();
        return (System.GC.GetAllocatedBytesForCurrentThread() - from) / 200;
    }

    // a type's kept empty value (a shared one) is answered with no closure
    [Test]
    public async Task ATypesKeptEmpty_IsAnsweredWithNothingMade()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var context = app.actor.list.User.Context;
        var number = app.type.list[typeof(global::app.type.item.number.@this)];

        // 0 bytes on this machine; 48 with its closure made before the kept answer
        await Assert.That(Asked(() => number.Empty(context))).IsLessThan(24L).Because("a type's kept empty is answered with no closure");
    }

    // an action's unknown properties are judged once: asked again, with no closure
    [Test]
    public async Task AnActionsUnknownProperties_AreAskedWithNothingMade()
    {
        var parent = global::PLang.Tests.Parent.Actor.Context;
        var action = Make.Action(parent, "math", "add", ("A", "1"), ("B", "2"));

        // 0 bytes on this machine; 24 with a closure per unknown-property check
        await Assert.That(Asked(() => action.Instance(parent))).IsLessThan(12L).Because("an action's unknown properties are judged once, asked with no closure");
    }

    // a property is found by name with a walk, no function made
    [Test]
    public async Task APropertyFoundByName_MakesNothing()
    {
        var parent = global::PLang.Tests.Parent.Actor.Context;
        var action = Make.Action(parent, "math", "add", ("A", "1"), ("B", "2"));

        // 0 bytes on this machine; 88 with a closure and a function per property found
        await Assert.That(Asked(() => _ = action.Property["a"])).IsLessThan(44L).Because("a property is found by a walk, no function");
    }

    private sealed class Nobody { }

    // whether a type owns a C# class is asked of each type with nothing made
    [Test]
    public async Task ATypeAskedWhetherItOwnsAClass_MakesNothing()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var type = app.type.list["goal"];
        var clr = typeof(Nobody);

        await Assert.That(Asked(() => _ = type.Owns(clr))).IsLessThan(40L).Because("a type answers what it owns with no function made");
    }

    // a context's values, its stack of deadlines and its trace are each made at their first ask
    [Test]
    public async Task AContextsValuesDeadlinesAndTrace_AreMadeWhenFirstAsked()
    {
        var actor = global::PLang.Tests.Parent.Actor.App.actor.list.User;

        var born = Bytes(() => new global::app.actor.context.@this(actor.App, actor));

        await Assert.That(born).IsLessThan(1_100L).Because("a context's values, deadlines and trace are made when first asked");
    }

    [Test]
    public async Task ATraceAskedForLater_SaysItsContextsTime()
    {
        var actor = global::PLang.Tests.Parent.Actor.App.actor.list.User;
        using var context = new global::app.actor.context.@this(actor.App, actor);
        await Task.Delay(200);

        var trace = context.Trace;

        var late = trace.Started.Value.UtcDateTime - context.CreatedAt;
        await Assert.That(late.Duration()).IsLessThan(System.TimeSpan.FromMilliseconds(100));
        await Assert.That(trace.Id.ToString()).StartsWith($"{trace.Started.Value.UtcTicks}_");
        await Assert.That(context.Trace).IsSameReferenceAs(trace);
    }

    [Test]
    public async Task ASettingReadAgain_MakesNoCarrierForAnError()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var context = app.actor.list.User.Context;

        var read = Asked(() => _ = context.Setting.Get<global::app.goal.list.setting.@this>().Result);

        await Assert.That(read).IsLessThan(530L).Because("a setting that opens is read with no Data made to carry an error");
    }

    [Test]
    public async Task AFrameWithNoArguments_MakesNoSetOfNames()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var context = app.actor.list.User.Context;
        var setting = await context.call.Setting();
        var goal = Make.Goal(global::PLang.Tests.Parent.Actor.Context, "Frame");

        var born = Bytes(() =>
        {
            var frame = context.call.Push(goal, setting);
            _ = frame.DisposeAsync();
            return frame;
        });

        await Assert.That(born).IsLessThan(660L).Because("a frame's set of names is made at its first name");
    }

    [Test]
    public async Task ParallelBranchesTaggingOneFrame_KeepEveryTag()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var context = app.actor.list.User.Context;
        var dict = app.type.list[typeof(global::app.type.item.dict.@this)];
        var goal = Make.Goal(global::PLang.Tests.Parent.Actor.Context, "Tagged");
        for (var round = 0; round < 20; round++)
        {
            await using var frame = context.call.Push(goal, await context.call.Setting());
            using var together = new System.Threading.Barrier(8);

            await Task.WhenAll(Enumerable.Range(0, 8).Select(branch => Task.Factory.StartNew(() =>
            {
                var tags = new global::app.type.item.dict.@this(
                    new System.Collections.Generic.Dictionary<string, object?> { [$"branch{branch}"] = branch }, dict);
                together.SignalAndWait();
                frame.Tag(tags, context);
            }, TaskCreationOptions.LongRunning)));

            await Assert.That(frame.Tags.KeyNames.Count()).IsEqualTo(8);
        }
    }

    // an action's moments, child steps and defaults are made when first asked: a catalog action and a program's one are
    // born by the same door
    [Test]
    public async Task AnActionsBirth_MakesNoMomentsChildOrDefaults()
    {
        await using var app = global::PLang.Tests.Parent.App("/birth").Testing();
        var types = app.type.list;
        var module = app.Module("math");

        var program = Bytes(() => new global::app.goal.step.action.@this(types));
        var catalog = Bytes(() => new global::app.goal.step.action.@this(types) { Module = module, Name = "add" });

        await Assert.That(program).IsLessThan(250L).Because("a program action is born with nothing nobody asked for");
        await Assert.That(catalog).IsLessThan(250L).Because("a catalog action is born with nothing nobody asked for");
    }

    [Test]
    public async Task ATypeWithNoKindOfItsOwn_IsAskedItsFactsWithNoKindMade()
    {
        var born = Bytes(() =>
        {
            var type = new global::app.type.@this("thing");
            _ = type.Alias;
            _ = type.Internal;
            _ = type.IsNested;
            _ = type.Values;
            return type;
        });

        await Assert.That(born).IsLessThan(300L).Because("a type answers what it has of its own with no empty kind made to ask");
    }
}
