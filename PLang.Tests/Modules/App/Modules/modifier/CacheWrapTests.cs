using PLang.Tests.App.Types.PathTests.Http;

namespace PLang.Tests.App.Modules.modifier;

/// <summary>
/// Tests for the on.cache clause: a cache lookup before the action starts, a store after.
/// </summary>
public class CacheWrapTests
{
    private global::app.@this _app = null!;
    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    [Before(Test)]
    public void Setup()
    {
        _app = global::PLang.Tests.Parent.App("/app").Testing();
    }

    [After(Test)]
    public async Task Cleanup() => await _app.DisposeAsync();

    // An on.cache clause keeping a result for durationMs.
    private PrAction CacheModifier(long durationMs, string? key = null, bool sliding = false)
    {
        var parameters = new List<(string, object?)>
        {
            ("Duration", System.TimeSpan.FromMilliseconds(durationMs)),
            ("Sliding", sliding),
        };
        if (key != null) parameters.Add(("Key", key));
        return global::PLang.Tests.Shared.Make.Action(Ctx, "on", "cache", [.. parameters]);
    }

    [Test]
    public async Task Wrap_CacheMiss_RunsActionAndStoresResult()
    {
        var action = global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("variable"), Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
            {
                new("name", "%x%", new global::app.type.@this("variable"), context: _app.actor.list.User.Context), new("value", "first", context: _app.actor.list.User.Context)
            })
        }, CacheModifier(60_000, "miss-key"));

        var result = await action.Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await Ctx.Variable.GetValue("x"))).IsEqualTo("first");

        // Cache was populated on miss
        var cached = await Ctx.App!.Cache.GetAsync("step:key:miss-key");
        await Assert.That(cached).IsNotNull();
    }

    [Test]
    public async Task Wrap_CacheHit_ReturnsCachedSkipsAction()
    {
        // Pre-populate the cache with a known Data value
        var stashed = Ctx.Ok("cached-value");
        await Ctx.App!.Cache.SetAsync("step:key:hit-key", stashed,
            new CacheSettings { DurationMs = 60_000, Sliding = false });

        // variable.set would put "fresh-value" but the cache hit bypasses dispatch.
        var action = global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("variable"), Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
            {
                new("name", "%y%", new global::app.type.@this("variable"), context: _app.actor.list.User.Context), new("value", "fresh-value", context: _app.actor.list.User.Context)
            })
        }, CacheModifier(60_000, "hit-key"));

        var result = await action.Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("cached-value");
        // The underlying action did NOT run (no %y%)
        await Assert.That((await (await Ctx.Variable.Get("y")).Value())!.IsTruthy()).IsFalse();
    }

    // a step's cached result is found by its next run: the second run answers the first's value, its work skipped
    [Test]
    public async Task AStepsCachedResult_IsFoundByItsNextRun()
    {
        PrAction Run(string value) => global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("variable"), Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
            {
                new("name", "%z%", new global::app.type.@this("variable"), context: Ctx), new("value", value, context: Ctx)
            })
        }, CacheModifier(60_000, "next-run"));
        await (await Run("first").Start(Ctx)).IsSuccess();

        var next = await Run("second").Start(Ctx);

        await next.IsSuccess();
        await Assert.That((await next.Value())?.ToString()).IsEqualTo("first");
        await Assert.That((await Ctx.Variable.GetValue("z"))).IsEqualTo("first");
    }

    // The actor's before events run before an action's own clauses (decision 11): a policy check runs even when the
    // cache holds the answer, and the actor's after events see the cached answer once the cache has had its turn.
    [Test]
    public async Task Wrap_CacheHit_StillRanTheAppsBeforeEvent_AndItsAfterSeesTheCachedAnswer()
    {
        await Ctx.App!.Cache.SetAsync("step:key:policy-key", Ctx.Ok("cached-value"),
            new CacheSettings { DurationMs = 60_000, Sliding = false });
        var ran = new List<string>();
        var user = _app.actor.list.User;
        await user.@event.Add(new global::app.@event.code.@this(_app.type.list["action"], "start", global::app.@event.When.before,
            (_, result, ctx) => { ran.Add("policy"); return Task.FromResult(ctx.Ok()); }, user, global::app.@event.code.@this.Always));
        await user.@event.Add(new global::app.@event.code.@this(_app.type.list["action"], "start", global::app.@event.When.after,
            async (_, result, ctx) => { ran.Add($"after {await result.Value()}"); return result; }, user, global::app.@event.code.@this.Always));
        var action = global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("variable"), Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
            {
                new("name", "%z%", new global::app.type.@this("variable"), context: _app.actor.list.User.Context), new("value", "fresh-value", context: _app.actor.list.User.Context)
            })
        }, CacheModifier(60_000, "policy-key"));

        var result = await action.Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("cached-value");
        await Assert.That(ran).IsEquivalentTo(new[] { "policy", "after cached-value" }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task Wrap_ActionFailure_DoesNotCache()
    {
        var action = global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("error"), Name = "throw",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this> { new("message", "boom", context: _app.actor.list.User.Context) })
        }, CacheModifier(60_000, "fail-key"));

        var result = await action.Start(Ctx);

        await result.IsFailure();

        // Nothing was cached for that key
        var cached = await Ctx.App!.Cache.GetAsync("step:key:fail-key");
        await Assert.That(cached).IsNull();
    }

    [Test]
    public async Task Wrap_CustomKey_UsedWhenProvided()
    {
        var action = global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("variable"), Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
            {
                new("name", "%a%", new global::app.type.@this("variable"), context: _app.actor.list.User.Context), new("value", "v", context: _app.actor.list.User.Context)
            })
        }, CacheModifier(60_000, "my-custom-key"));

        await action.Start(Ctx);

        var underCustomKey = await Ctx.App!.Cache.GetAsync("step:key:my-custom-key");
        await Assert.That(underCustomKey).IsNotNull();
    }

    // `add %n% and 1, cache for 1 minute` with no key, an action of `step`
    private PrAction Added(Step step, object a)
        => global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = Ctx.App.Module("math"), Name = "add", Step = step,
            Property = global::PLang.Tests.Shared.Make.Action(Ctx, "math", "add", ("A", a), ("B", 1)).Property,
        }, CacheModifier(60_000));

    private Goal At(string name, Goal? parent = null)
        => new(_app.type.list) { Name = name, Parent = parent, Path = global::app.type.item.path.@this.Resolve("/foo/bar.goal", Ctx) };

    private async Task<string?> Answer(PrAction action)
    {
        var result = await action.Start(Ctx);
        await result.IsSuccess();
        return (await result.Value())?.ToString();
    }

    // one cached step run with two values: each has its own answer, and the first value again finds its own
    [Test]
    public async Task WithNoKey_ASecondValue_HasItsOwnAnswer()
    {
        var action = Added(new Step(_app.type.list) { Index = 1, Goal = At("bar") }, "%n%");

        await Ctx.Variable.Set("n", 1L);
        await Assert.That(await Answer(action)).IsEqualTo("2");
        await Ctx.Variable.Set("n", 10L);
        await Assert.That(await Answer(action)).IsEqualTo("11");
    }

    // two goals of one file, a cached step at the same index in each
    [Test]
    public async Task WithNoKey_TwoGoalsInOneFile_HaveTheirOwnAnswers()
    {
        var parent = At("bar");

        await Assert.That(await Answer(Added(new Step(_app.type.list) { Index = 1, Goal = parent }, 1))).IsEqualTo("2");
        await Assert.That(await Answer(Added(new Step(_app.type.list) { Index = 1, Goal = At("other", parent) }, 5))).IsEqualTo("6");
    }

    // two cached actions of one step
    [Test]
    public async Task WithNoKey_TwoActionsOfOneStep_HaveTheirOwnAnswers()
    {
        var step = new Step(_app.type.list) { Index = 1, Goal = At("bar") };

        await Assert.That(await Answer(Added(step, 1))).IsEqualTo("2");
        await Assert.That(await Answer(Added(step, 5))).IsEqualTo("6");
    }

    // `set %z% = <value>, cache for 1 minute` with no key, step 1 of /foo/bar.goal
    private PrAction Kept(object value)
        => global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = Ctx.App.Module("variable"), Name = "set", Step = new Step(_app.type.list) { Index = 1, Goal = At("bar") },
            Property = global::PLang.Tests.Shared.Make.Action(Ctx, "variable", "set",
                global::PLang.Tests.Shared.Make.Param(Ctx, "Name", "%z%", "variable"), ("Value", value)).Property,
        }, CacheModifier(60_000));

    // whether running it does its work: %z% is put aside first, and only the work sets it again
    private async Task<bool> Works(PrAction action, global::app.actor.context.@this context)
    {
        await context.Variable.Set("z", "put aside");
        await (await action.Start(context)).IsSuccess();
        return (await context.Variable.GetValue("z"))?.ToString() != "put aside";
    }

    [Test]
    public async Task WithNoKey_TheSameValue_FindsItsAnswer()
    {
        var action = Kept("%n%");

        await Ctx.Variable.Set("n", 1L);
        await Assert.That(await Works(action, Ctx)).IsTrue();
        await Ctx.Variable.Set("n", 2L);
        await Assert.That(await Works(action, Ctx)).IsTrue();
        await Ctx.Variable.Set("n", 1L);
        await Assert.That(await Works(action, Ctx)).IsFalse();
    }

    // a file given unread is what it holds: changed under the same name, its answer is another
    [Test]
    public async Task WithNoKey_AFileThatChanged_HasItsOwnAnswer()
    {
        var path = global::app.type.item.path.@this.Resolve("/orders.txt", Ctx);
        var action = Kept("%orders%");
        async Task<bool> Holding(string characters)
        {
            await (await path.WriteText(characters, Ctx)).IsSuccess();
            await Ctx.Variable.Set("orders", await path.Read(Ctx));
            return await Works(action, Ctx);
        }

        await Assert.That(await Holding("first")).IsTrue();
        await Assert.That(await Holding("second")).IsTrue();
        await Assert.That(await Holding("first")).IsFalse();
    }

    // an answer is its actor's: one made for the User is never the System's
    [Test]
    public async Task WithNoKey_AnotherActor_HasItsOwnAnswer()
    {
        var action = Kept("v");

        await Assert.That(await Works(action, Ctx)).IsTrue();
        await Assert.That(await Works(action, _app.actor.list.System.Context)).IsTrue();
        await Assert.That(await Works(action, Ctx)).IsFalse();
    }

    // an option the step leaves to its setting counts as the setting has it now
    [Test]
    public async Task WithNoKey_AChangedSetting_HasItsOwnAnswer()
    {
        var action = global::PLang.Tests.Shared.Make.With(
            global::PLang.Tests.Shared.Make.Action(Ctx, "list", "split", ("Value", "a,,b"), ("Separator", ",")), CacheModifier(60_000));
        async Task<int> Pieces()
        {
            var split = await action.Start(Ctx);
            await split.IsSuccess();
            return ((global::app.type.item.list.@this)(await split.Value())!).CountRaw;
        }

        await Assert.That(await Pieces()).IsEqualTo(3);
        Ctx.Setting.Set("app.module.list.split.setting.empty", "drop");
        await Assert.That(await Pieces()).IsEqualTo(2);
    }

    // what a call passes, and what a call held in an option passes, count as they are now; one that isn't there hides
    // no other
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ItsKey_ReadsTheVariablesOfACall(bool held)
    {
        var call = global::PLang.Tests.Shared.Make.Call(Ctx, "Show", ("a", "%missing%"), ("b", "%n%"));
        var action = held ? global::PLang.Tests.Shared.Make.Action(Ctx, "http", "request", ("Url", "https://example.com"), ("OnStream", call)) : call;
        async Task<string> With(long n)
        {
            await Ctx.Variable.Set("n", n);
            return (await action.Fingerprint(Ctx)).Peek().ToString()!;
        }

        var one = await With(1);
        await Assert.That(await With(2)).IsNotEqualTo(one);
        await Assert.That(await With(1)).IsEqualTo(one);
    }

    // <formal> as a run has it: a step's action written to its .pr and read from that text, nothing of it opened yet
    private async Task<PrAction> Loaded(string formal)
    {
        var goal = At("bar");
        var step = new Step(_app.type.list) { Goal = goal, List = goal.Step, Index = 0, Text = "loaded" };
        step.Code.Add((await Ctx.Action(formal)).In(step));
        goal.Step.Add(step);
        return (await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(_app, goal)).Step[0].Code[0];
    }

    // a variable counts wherever a built option holds it: in a call's argument, a message, a header, a list inside a
    // dict, a call held in an option
    [Test]
    [Arguments("goal.call(Name=\"Find\", Parameter=[{id: %n%}])")]
    [Arguments("goal.call(Name=\"Find\", Parameter=[{id: \"user %n%\"}])")]
    [Arguments("llm.query(Message=[{Role: \"user\", Content: \"%n%\"}])")]
    [Arguments("http.request(Url=\"https://example.com\", Header={\"Authorization\": \"Bearer %n%\"})")]
    [Arguments("http.request(Url=\"https://example.com\", Body={\"ids\": [1, [\"%n%\"]]})")]
    [Arguments("http.request(Url=\"https://example.com\", OnStream=goal.call(Name=\"Show\", Parameter=[{id: %n%}]))")]
    [Arguments("http.request(Url=\"https://example.com\", Header={\"a\": \"%missing%\", \"b\": \"%n%\"})")]
    [Arguments("math.add(A=%n%, B=1)")]
    public async Task ItsKey_ReadsTheVariablesOfABuiltOption(string formal)
    {
        var action = await Loaded(formal);
        async Task<string> With(long n)
        {
            await Ctx.Variable.Set("n", n);
            var key = await action.Fingerprint(Ctx);
            await key.IsSuccess();
            return key.Peek().ToString()!;
        }

        var one = await With(1);
        await Assert.That(await With(2)).IsNotEqualTo(one);
        await Assert.That(await With(1)).IsEqualTo(one);
    }

    // two built steps that differ only in an argument's value are two
    [Test]
    public async Task ItsKey_ReadsTheValuesOfABuiltCall()
    {
        var one = await (await Loaded("goal.call(Name=\"Find\", Parameter=[{id: 1}])")).Fingerprint(Ctx);
        var two = await (await Loaded("goal.call(Name=\"Find\", Parameter=[{id: 2}])")).Fingerprint(Ctx);
        var other = await (await Loaded("goal.call(Name=\"Look\", Parameter=[{id: 1}])")).Fingerprint(Ctx);

        await Assert.That(two.Peek().ToString()).IsNotEqualTo(one.Peek().ToString());
        await Assert.That(other.Peek().ToString()).IsNotEqualTo(one.Peek().ToString());
    }

    private async Task<string> Key(PrAction action) => (await action.Fingerprint(Ctx)).Peek().ToString()!;

    // where a run stands, and what it is, tell two apart that run with the same: each differs here in only one thing
    [Test]
    [Arguments("other", 1, 0, "add")]
    [Arguments(null, 2, 0, "add")]
    [Arguments(null, 1, 1, "add")]
    [Arguments(null, 1, 0, "subtract")]
    public async Task ItsKey_IsItsPlaceAndItsAction(string? child, int step, int before, string name)
    {
        PrAction Run(string? child = null, int step = 1, int before = 0, string name = "add")
        {
            var at = new Step(_app.type.list) { Index = step, Goal = child == null ? At("bar") : At(child, At("bar")) };
            PrAction action = null!;
            for (var i = 0; i <= before; i++)
            {
                action = new PrAction(_app.type.list)
                {
                    Module = Ctx.App.Module("math"), Name = name, Step = at,
                    Property = global::PLang.Tests.Shared.Make.Action(Ctx, "math", name, ("A", 2), ("B", 3)).Property,
                };
                at.Code.Add(action);
            }
            return action;
        }
        var key = await Key(Run());

        await Assert.That(await Key(Run())).IsEqualTo(key);
        await Assert.That(await Key(Run(child, step, before, name))).IsNotEqualTo(key);
    }

    // an option the build froze counts: a step built with another default is another
    [Test]
    public async Task ItsKey_ReadsTheFrozenDefaults()
    {
        PrAction Frozen(string empty) => new(_app.type.list)
        {
            Module = Ctx.App.Module("list"), Name = "split",
            Property = global::PLang.Tests.Shared.Make.Action(Ctx, "list", "split", ("Value", "a,,b")).Property,
            Default = global::PLang.Tests.Shared.Make.Properties([new("Empty", empty, context: Ctx)]),
        };

        await Assert.That(await Key(Frozen("drop"))).IsNotEqualTo(await Key(Frozen("keep")));
    }

    // an action C# composed counts what C# gave it
    [Test]
    public async Task ItsKey_ReadsWhatCSharpGave()
    {
        PrAction Composed(long a) => new global::app.goal.step.action.composed.@this(
            new global::app.module.math.Add(Ctx) { A = Ctx.Ok<global::app.type.item.number.@this>(a), B = Ctx.Ok<global::app.type.item.number.@this>(1L) }, Ctx);

        await Assert.That(await Key(Composed(1))).IsNotEqualTo(await Key(Composed(2)));
    }

    // an argument is told apart by its name, and a variable an option names by its name, whatever it holds
    [Test]
    [Arguments("goal.call(Name=\"Find\", Parameter=[{min: 5}])", "goal.call(Name=\"Find\", Parameter=[{max: 5}])")]
    [Arguments("variable.set(Name=%x%, Value=1)", "variable.set(Name=%y%, Value=1)")]
    public async Task ItsKey_ReadsNames(string one, string other)
        => await Assert.That(await Key(await Loaded(one))).IsNotEqualTo(await Key(await Loaded(other)));

    // what is written around a variable counts: a step edited at its place, its variable holding the same, is another
    [Test]
    public async Task ItsKey_ReadsTheTextAroundAVariable()
    {
        await Ctx.Variable.Set("n", 1L);

        var a = await Key(await Loaded("variable.set(Name=%x%, Value=\"a %n%\")"));

        await Assert.That(await Key(await Loaded("variable.set(Name=%x%, Value=\"a %n%\")"))).IsEqualTo(a);
        await Assert.That(await Key(await Loaded("variable.set(Name=%x%, Value=\"b %n%\")"))).IsNotEqualTo(a);
    }

    // the variable a step writes is its name: what it held before the run is not what the step runs with
    [Test]
    public async Task ItsKey_LeavesOutWhatTheWrittenVariableHeld()
    {
        var action = await Loaded("variable.set(Name=%x%, Value=1)");
        await Ctx.Variable.Set("x", "before");
        var key = await Key(action);

        await Ctx.Variable.Set("x", "after");

        await Assert.That(await Key(action)).IsEqualTo(key);
    }

    // `call Find id=%x%` as built, its key once %x% holds <value>
    private async Task<string> Handing(object? value, string formal = "goal.call(Name=\"Find\", Parameter=[{id: %x%}])")
    {
        await Ctx.Variable.Set("x", value);
        return await Key(await Loaded(formal));
    }

    // an action that names a variable reads what it holds: its name and its value both count
    [Test]
    [Arguments("list.join(ListName=%x%)")]
    [Arguments("list.first(ListName=%x%)")]
    [Arguments("list.last(ListName=%x%)")]
    [Arguments("list.count(ListName=%x%)")]
    [Arguments("list.get(ListName=%x%, Index=0)")]
    [Arguments("list.contains(ListName=%x%, Value=1)")]
    [Arguments("list.indexof(ListName=%x%, Value=1)")]
    [Arguments("list.any(ListName=%x%)")]
    [Arguments("list.flatten(ListName=%x%)")]
    [Arguments("variable.get(Name=%x%)")]
    [Arguments("variable.exists(Name=%x%)")]
    public async Task ItsKey_ReadsWhatANamedVariableHolds(string formal)
    {
        await Ctx.Variable.Set("y", new List<object?> { 1L });
        var one = await Handing(new List<object?> { 1L }, formal);

        await Assert.That(await Handing(new List<object?> { 2L }, formal)).IsNotEqualTo(one);
        await Assert.That(await Handing(new List<object?> { 1L }, formal)).IsEqualTo(one);
        await Assert.That(await Key(await Loaded(formal.Replace("%x%", "%y%")))).IsNotEqualTo(one);
    }

    // the answer itself: a joined list that changed is joined again
    [Test]
    public async Task WithNoKey_AJoinedListThatChanged_HasItsOwnAnswer()
    {
        var action = await Cached("list.join(ListName=%x%, Separator=\",\")");

        await Ctx.Variable.Set("x", new List<object?> { "a", "b" });
        var joined = await action.Start(Ctx);
        await Assert.That((await joined.Value())?.ToString()).IsEqualTo("a,b");
        // kept: the same list is not joined again, its answer is the value kept
        await Assert.That((await action.Start(Ctx)).Peek()).IsSameReferenceAs(joined.Peek());
        await Ctx.Variable.Set("x", new List<object?> { "a", "c" });
        await Assert.That(await Answer(action)).IsEqualTo("a,c");
    }

    // <formal> as a run has it, `cache for 1 minute` after it
    private async Task<PrAction> Cached(string formal)
        => global::PLang.Tests.Shared.Make.With(await Loaded(formal), CacheModifier(60_000));

    // a value's type and its kind count, not only its characters; one not there is not one that is null
    [Test]
    public async Task ItsKey_ReadsAValuesType()
    {
        var types = _app.type.list;
        var keys = new HashSet<string>
        {
            await Handing("5"), await Handing(5L), await Handing(5.0), await Handing((object?)null),
            await Handing(new Data("x", Ctx.Text("5"), new global::app.type.@this("text", "md"), context: Ctx)),
        };
        await Ctx.Variable.Remove("x");
        keys.Add(await Key(await Loaded("goal.call(Name=\"Find\", Parameter=[{id: %x%}])")));

        await Assert.That(keys.Count).IsEqualTo(6);
    }

    // where a value that holds others keeps the one a test hands over: alone, a list's second row, a dict's entry, a
    // property a program added
    private async Task<string> Handing(Data data, string at)
    {
        if (at == "alone") return await Handing(data);
        if (at == "row") return await Handing(new List<object?> { data.Peek(), data });
        if (at == "entry") return await Handing(new Dictionary<string, object?> { ["of"] = data });
        await Ctx.Variable.Set("x", "holder");
        await (await Ctx.Variable.Get("x")).Set("of", isIndex: false, data, keeps: true);
        return await Key(await Loaded("goal.call(Name=\"Find\", Parameter=[{id: %x%}])"));
    }

    // a property (`%x!note%`) and one a program added (`%x.lang%`) are read beside the value
    [Test]
    [Arguments("alone")]
    [Arguments("row")]
    [Arguments("entry")]
    [Arguments("added")]
    public async Task ItsKey_ReadsTheProperties(string at)
    {
        async Task<string> With(string? note, string? lang)
        {
            var data = Ctx.Ok("v").Copy("held");
            if (note != null) data.Properties["note"] = note;
            if (lang != null) await data.Set("lang", isIndex: false, lang, keeps: true);
            return await Handing(data, at);
        }

        var keys = new HashSet<string> { await With(null, null), await With("a", null), await With("b", null), await With(null, "a"), await With(null, "b") };

        await Assert.That(keys.Count).IsEqualTo(5);
        await Assert.That(keys.Contains(await With("a", null))).IsTrue();
    }

    // who signed a value is read with it (`%x!signature.identity%`): another signer, or none, is another run, and the same
    // signer signing again (a new nonce) is the same one
    [Test]
    [Arguments("alone")]
    [Arguments("row")]
    [Arguments("entry")]
    [Arguments("added")]
    public async Task ItsKey_ReadsWhoSigned(string at)
    {
        var a = (await new global::PLang.Tests.Shared.OneIdentity("a").Default(Ctx)).Peek() as global::app.module.identity.Identity;
        var b = (await new global::PLang.Tests.Shared.OneIdentity("b").Default(Ctx)).Peek() as global::app.module.identity.Identity;
        async Task<string> By(global::app.module.identity.Identity signer)
        {
            var signed = await signer.Sign(Ctx.Ok("v").Copy("held"), null, null, null, Ctx);
            await signed.IsSuccess();
            return await Handing(signed, at);
        }

        var one = await By(a!);

        await Assert.That(await By(b!)).IsNotEqualTo(one);
        await Assert.That(await Handing(Ctx.Ok("v").Copy("held"), at)).IsNotEqualTo(one);
        await Assert.That(await By(a!)).IsEqualTo(one);
    }

    // what a signature asserts is what a `verify` further in asks (`contracts ["admin"]`): the same signer over the same
    // content, asserting something else or nothing, is another run. A verify takes contracts in any order and any case,
    // so those are the same run
    [Test]
    [Arguments("alone")]
    [Arguments("row")]
    [Arguments("entry")]
    [Arguments("added")]
    public async Task ItsKey_ReadsWhatASignatureAsserts(string at)
    {
        var signer = (await new global::PLang.Tests.Shared.OneIdentity("a").Default(Ctx)).Peek() as global::app.module.identity.Identity;
        async Task<string> Asserting(params string[] contracts)
        {
            var asserted = contracts.Length == 0 ? null : new global::app.data.@this<global::app.type.item.list.@this>("",
                global::PLang.Tests.Shared.Make.List(contracts.ToList(), Ctx), context: Ctx);
            var signed = await signer!.Sign(Ctx.Ok("v").Copy("held"), null, null, asserted, Ctx);
            await signed.IsSuccess();
            return await Handing(signed, at);
        }

        var keys = new HashSet<string> { await Asserting(), await Asserting("user"), await Asserting("admin"), await Asserting("admin", "user") };

        await Assert.That(keys.Count).IsEqualTo(4);
        await Assert.That(await Asserting("User", "admin")).IsEqualTo(await Asserting("admin", "user"));
        // one asserted twice is asserted once
        await Assert.That(await Asserting("a", "A")).IsEqualTo(await Asserting("a"));
    }

    // which row was signed counts: the same rows, another of them signed, is another run
    [Test]
    public async Task ItsKey_ReadsWhichRowWasSigned()
    {
        var signer = (await new global::PLang.Tests.Shared.OneIdentity("a").Default(Ctx)).Peek() as global::app.module.identity.Identity;
        async Task<Data> Signed() => await signer!.Sign(Ctx.Ok("v").Copy("held"), null, null, null, Ctx);

        var first = await Handing(new List<object?> { await Signed(), Ctx.Ok("v").Copy("held") });
        var second = await Handing(new List<object?> { Ctx.Ok("v").Copy("held"), await Signed() });

        await Assert.That(second).IsNotEqualTo(first);
    }

    // a file is where it is as well as what it holds (`%x!path%`), and is so once it was read into what it holds
    [Test]
    [Arguments("a.txt", "b.txt", "same", false)]
    [Arguments("a.txt", "b.txt", "same", true)]
    [Arguments("a.json", "b.json", "{\"id\": 1}", false)]
    [Arguments("a.json", "b.json", "{\"id\": 1}", true)]
    public async Task ItsKey_ReadsWhereAFileIs(string one, string other, string characters, bool read)
    {
        async Task<Data> At(string name)
        {
            // the cases share the app's folder: each writes in its own
            var path = global::app.type.item.path.@this.Resolve($"/where-{read}/{name}", Ctx);
            await (await path.WriteText(characters, Ctx)).IsSuccess();
            var file = await path.Read(Ctx);
            if (read) await file.Value();
            return file;
        }

        foreach (var at in new[] { "alone", "row", "entry" })
        {
            var key = await Handing(await At(one), at);
            await Assert.That(await Handing(await At(other), at)).IsNotEqualTo(key);
            await Assert.That(await Handing(await At(one), at)).IsEqualTo(key);
        }
    }

    // reading a file changes what holds it, never what it is: the key is the same before and after
    [Test]
    public async Task ItsKey_OfAFile_IsTheSameOnceItWasRead()
    {
        var path = global::app.type.item.path.@this.Resolve("/read.json", Ctx);
        await (await path.WriteText("{\"id\": 1}", Ctx)).IsSuccess();
        var before = await Handing(await path.Read(Ctx));

        await (await Ctx.Variable.Get("x")).Value();

        await Assert.That(await Key(await Loaded("goal.call(Name=\"Find\", Parameter=[{id: %x%}])"))).IsEqualTo(before);
    }

    // a file's bytes are read as they are (`%x!bytes%`), so two that parse to the same are two
    [Test]
    public async Task ItsKey_ReadsAFilesBytes()
    {
        var path = global::app.type.item.path.@this.Resolve("/spaced.json", Ctx);
        await (await path.WriteText("{\"id\":1}", Ctx)).IsSuccess();
        var one = await Handing(await path.Read(Ctx));

        await (await path.WriteText("{ \"id\": 1 }", Ctx)).IsSuccess();

        await Assert.That(await Handing(await path.Read(Ctx))).IsNotEqualTo(one);
    }

    // a property may hold a file not read yet (`%x!of%`): it is what the file holds
    [Test]
    public async Task ItsKey_ReadsAFileAPropertyHolds()
    {
        var path = global::app.type.item.path.@this.Resolve("/property.txt", Ctx);
        async Task<string> Holding(string characters)
        {
            await (await path.WriteText(characters, Ctx)).IsSuccess();
            var data = Ctx.Ok("v").Copy("held");
            data.Properties["of"] = (await path.Read(Ctx)).Peek();
            return await Handing(data);
        }

        var first = await Holding("first");

        await Assert.That(await Holding("second")).IsNotEqualTo(first);
        await Assert.That(await Holding("first")).IsEqualTo(first);
    }

    // a value that failed is its failure: its key, its message and its status each tell it from another
    [Test]
    [Arguments("Other", "why", 400)]
    [Arguments("Gone", "other", 400)]
    [Arguments("Gone", "why", 404)]
    public async Task ItsKey_ReadsWhyAValueFailed(string key, string message, int status)
    {
        async Task<string> Failed(string key, string message, int status)
            => await Handing(Ctx.Error(new global::app.error.@this(message, key, status)));
        var one = await Failed("Gone", "why", 400);

        await Assert.That(await Failed(key, message, status)).IsNotEqualTo(one);
        await Assert.That(await Failed("Gone", "why", 400)).IsEqualTo(one);
    }

    // a url is what it holds: changed, it is another; its content is asked for once per reference, however often it is keyed
    [Test]
    public async Task ItsKey_ReadsWhatAUrlHolds_AskedOncePerReference()
    {
        _app.TestSigning();
        using var server = new HttpTestServer();
        var url = Ctx.Url(server.NewResourceUrl());
        await _app.Give(url);
        int Reads() => server.Requests.Count(request => request.Method == "GET");
        await (await url.WriteText("first", Ctx)).IsSuccess();

        var page = await url.Read(Ctx);
        var first = await Handing(page);
        await Assert.That(await Handing(page)).IsEqualTo(first);
        await Assert.That(Reads()).IsEqualTo(1);

        await (await url.WriteText("second", Ctx)).IsSuccess();
        await Assert.That(await Handing(await url.Read(Ctx))).IsNotEqualTo(first);
        await Assert.That(Reads()).IsEqualTo(2);
    }

    // a cached read of a url, then a cached step that takes the page, both run twice: the page is asked for once
    [Test]
    public async Task ACachedRead_AndACachedStepThatTakesIt_AskOnce()
    {
        _app.TestSigning();
        using var server = new HttpTestServer();
        var url = server.NewResourceUrl();
        await _app.Give(Ctx.Url(url));
        await (await Ctx.Url(url).WriteText("page", Ctx)).IsSuccess();
        var read = await Cached($"file.read(Path=\"{url}\")");
        var take = await Cached("list.split(Value=%page%, Separator=\"a\")");
        async Task<(object Page, object Pieces)> Run()
        {
            var page = await read.Start(Ctx);
            await page.IsSuccess();
            await Ctx.Variable.Set("page", page.Copy("page"));
            var pieces = await take.Start(Ctx);
            await pieces.IsSuccess();
            return (page.Peek(), pieces.Peek());
        }

        var first = await Run();
        var second = await Run();

        // each answer is the value kept, never made again
        await Assert.That(second.Page).IsSameReferenceAs(first.Page);
        await Assert.That(second.Pieces).IsSameReferenceAs(first.Pieces);

        await Assert.That(server.Requests.Count(request => request.Method == "GET")).IsEqualTo(1);
    }

    // an image and a folder are where they are too: the same bytes, or the same empty listing, elsewhere is another
    [Test]
    [Arguments("image")]
    [Arguments("bytes")]
    [Arguments("directory")]
    public async Task ItsKey_ReadsWhereAnImageAndAFolderAre(string what)
    {
        async Task<string> At(string name)
        {
            // the cases share the app's folder: each writes in its own
            var folder = global::app.type.item.path.@this.Resolve($"/{what}-{name}", Ctx);
            var path = global::app.type.item.path.@this.Resolve($"/{what}-{name}/i.png", Ctx);
            await (await path.WriteBytes(new byte[] { 1, 2, 3 }, true, Ctx)).IsSuccess();
            if (what == "image") return await Handing(new Data("x", Ctx.Image(path), context: Ctx));
            if (what == "bytes") return await Handing(new Data("x", Ctx.Image(path, [1, 2, 3]), context: Ctx));
            await (await path.Delete(Ctx)).IsSuccess();
            return await Handing(await folder.Read(Ctx));
        }

        var one = await At("one");

        await Assert.That(await At("two")).IsNotEqualTo(one);
        await Assert.That(await At("one")).IsEqualTo(one);
    }

    // a file read with its variables filled is what they hold now
    [Test]
    public async Task ItsKey_ReadsTheVariablesOfAFileThatHoldsThem()
    {
        var path = global::app.type.item.path.@this.Resolve("/letter.txt", Ctx);
        await (await path.WriteText("Hi %n%", Ctx)).IsSuccess();
        async Task<string> With(string n)
        {
            await Ctx.Variable.Set("n", n);
            await (await (await Ctx.Action("file.read(Path=\"/letter.txt\", Template=\"plang\")")).Start(Ctx)).IsSuccess();
            return await Handing(await (await Ctx.Action("file.read(Path=\"/letter.txt\", Template=\"plang\")")).Start(Ctx));
        }

        var one = await With("Ann");

        await Assert.That(await With("Bo")).IsNotEqualTo(one);
        await Assert.That(await With("Ann")).IsEqualTo(one);
    }

    // words are told apart by where each ends
    [Test]
    public async Task ADigestOfWords_IsOfEachWord()
    {
        string Of(params string[] words)
        {
            var digest = ((global::app.module.crypto.type.hash.kind.@this)_app.type.list["hash"].kind["sha256"]!).Digest();
            digest.Add(words);
            return digest.Hash.ToBase64();
        }

        await Assert.That(Of("ab", "c")).IsNotEqualTo(Of("a", "bc"));
    }

    // a file in a list a variable holds is what it holds, as one standing alone is
    [Test]
    public async Task ItsKey_ReadsAFileInAList()
    {
        var path = global::app.type.item.path.@this.Resolve("/listed.txt", Ctx);
        var action = Kept("%orders%");
        async Task<string> Holding(string characters)
        {
            await (await path.WriteText(characters, Ctx)).IsSuccess();
            await Ctx.Variable.Set("orders", new List<object?> { 1L, (await path.Read(Ctx)).Peek() });
            return await Key(action);
        }

        var first = await Holding("first");
        await Assert.That(await Holding("second")).IsNotEqualTo(first);
        await Assert.That(await Holding("first")).IsEqualTo(first);
    }

    // a call a variable holds is what it would run with
    [Test]
    public async Task ItsKey_ReadsTheVariablesOfACallAVariableHolds()
    {
        await Ctx.Variable.Set("n", 1L);
        await Ctx.Variable.Set("call", new Data("call", global::PLang.Tests.Shared.Make.Call(Ctx, "Show", ("b", "%n%")), context: Ctx));
        var action = Kept("%call%");

        var one = await Key(action);
        await Ctx.Variable.Set("n", 2L);
        await Assert.That(await Key(action)).IsNotEqualTo(one);
    }

    // what a variable holds is written once, whole: a key over many rows takes 2.0 digests of them (one, and the walk that
    // opens the rows), where a digest of each row beside it takes 3.1. The bound is halfway
    [Test]
    public async Task ItsKey_TakesOneDigestOfWhatAVariableHolds()
    {
        var rows = new List<object?>();
        for (var i = 0; i < 1_000; i++) rows.Add(new Dictionary<string, object?> { ["id"] = (long)i, ["name"] = $"user {i}" });
        await Ctx.Variable.Set("rows", rows);
        var action = Kept("%rows%");
        var held = await Ctx.Variable.Get("rows");
        var sha256 = (global::app.module.crypto.type.hash.kind.@this)_app.type.list["hash"].kind["sha256"]!;
        // counted on this thread, so what runs beside it isn't: the work must end on it, never waiting
        (long Bytes, bool Here) Taken(Func<Task> work)
        {
            work().GetAwaiter().GetResult();
            var start = System.GC.GetAllocatedBytesForCurrentThread();
            var done = work();
            var here = done.IsCompletedSuccessfully;
            return (System.GC.GetAllocatedBytesForCurrentThread() - start, here);
        }

        var one = Taken(async () =>
        {
            var digest = sha256.Digest();
            await digest.Add(held, global::app.View.Store, Ctx);
            _ = digest.Hash;
        });
        var key = Taken(async () => await Key(action));

        await Assert.That(one.Here && key.Here).IsTrue();
        await Assert.That(key.Bytes).IsLessThan(one.Bytes * 5 / 2);
    }

    // the values themselves are never in the key
    [Test]
    public async Task ItsKey_HoldsNoValue()
    {
        await Ctx.Variable.Set("n", "hunter2");

        await Assert.That((await Kept("%n%").Fingerprint(Ctx)).Peek().ToString()).DoesNotContain("hunter2");
    }

    // a value with no written form can't be told from another: the step fails and says to name a key
    [Test]
    public async Task WithNoKey_AValueThatCantBeWritten_AsksForAKey()
    {
        await Ctx.Variable.Set("live", new global::app.data.@this("live", new System.IO.MemoryStream(), context: Ctx));

        var result = await Kept("%live%").Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("CacheKeyNeeded");
        await Assert.That(result.Error.Message).Contains("Value");
    }

    // a key the step names that holds nothing is the step's error, never its own key
    [Test]
    [Arguments("missing")]
    [Arguments("nothing")]
    [Arguments("")]
    public async Task ANamedKey_ThatHoldsNothing_IsTheStepsError(string holds)
    {
        if (holds == "nothing") await Ctx.Variable.Set("id", new global::app.data.@this("id", (object?)null, context: Ctx));
        else if (holds != "missing") await Ctx.Variable.Set("id", holds);
        var action = global::PLang.Tests.Shared.Make.With(
            global::PLang.Tests.Shared.Make.Action(Ctx, "math", "add", ("A", 1), ("B", 1)), CacheModifier(60_000, "%id%"));

        var result = await action.Start(Ctx);

        await result.IsFailure();
        // a key naming a variable never set stops on the variable itself
        await Assert.That(result.Error!.Key).IsEqualTo(holds == "missing" ? "VariableNotFound" : "CacheKeyEmpty");
    }

    // a key a step names is never another step's own: one spelled as a step's own key doesn't find its answer
    [Test]
    public async Task ANamedKey_SpelledAsAStepsOwn_DoesNotFindItsAnswer()
    {
        var goal = new Goal(_app.type.list) { Path = global::app.type.item.path.@this.Resolve("/foo/bar.goal", Ctx) };
        PrAction Set(string variable, string value, Step? step, string? key) => global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = Ctx.App.Module("variable"), Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
            {
                new("name", $"%{variable}%", new global::app.type.@this("variable"), context: Ctx), new("value", value, context: Ctx)
            }),
            Step = step,
        }, CacheModifier(60_000, key));
        var unnamed = Set("unnamed", "the step's answer", new Step(_app.type.list) { Index = 7, Goal = goal }, null);
        await (await unnamed.Start(Ctx)).IsSuccess();

        var named = await Set("named", "its own work", null, (await unnamed.Fingerprint(Ctx)).Peek().ToString()).Start(Ctx);

        await named.IsSuccess();
        await Assert.That((await named.Value())?.ToString()).IsEqualTo("its own work");
        await Assert.That(await Ctx.Variable.GetValue("named")).IsEqualTo("its own work");
    }

    [Test]
    public async Task Wrap_SlidingExpiration_PassedToCache()
    {
        // We can't introspect the stored CacheSettings from ICache directly, so
        // this asserts by behavior: sliding=true should still populate the cache
        // and cached values should be retrievable. The handler plumbs Sliding through
        // to CacheSettings; if it didn't, this entry wouldn't be stored at all.
        var action = global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("variable"), Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
            {
                new("name", "%c%", new global::app.type.@this("variable"), context: _app.actor.list.User.Context), new("value", "slide", context: _app.actor.list.User.Context)
            })
        }, CacheModifier(60_000, "slide-key", sliding: true));

        await action.Start(Ctx);

        var cached = await Ctx.App!.Cache.GetAsync("step:key:slide-key");
        await Assert.That(cached).IsNotNull();
    }

    [Test]
    public async Task Wrap_CachedResult_RestoredAsDataVariable()
    {
        // Pre-cache a value, then execute — a hit is the action's result, so %!data% is the cached value.
        var stashed = Ctx.Ok("restored");
        await Ctx.App!.Cache.SetAsync("step:key:restore-key", stashed,
            new CacheSettings { DurationMs = 60_000, Sliding = false });

        var action = global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("variable"), Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
            {
                new("name", "%d%", new global::app.type.@this("variable"), context: _app.actor.list.User.Context), new("value", "fresh", context: _app.actor.list.User.Context)
            })
        }, CacheModifier(60_000, "restore-key"));

        await action.Start(Ctx);

        var dataVar = await Ctx.Variable.Get("!data");
        await Assert.That(dataVar).IsNotNull();
        await Assert.That((await dataVar.Value())?.ToString()).IsEqualTo("restored");
    }

    [Test]
    public async Task ARecoverysResult_IsNeverCached()
    {
        // error.throw; on.error(Recovery=[set %r%]); on.cache: recovery answers on the error outcome, after the
        // attempt's after-start — the store sees only the failed work.
        var action = global::PLang.Tests.Shared.Make.With(
            global::PLang.Tests.Shared.Make.Action(Ctx, "error", "throw", ("Message", "boom")),
            global::PLang.Tests.Shared.Make.Action(Ctx, "on", "error", global::PLang.Tests.Shared.Make.Recovery(Ctx, 
                global::PLang.Tests.Shared.Make.Action(Ctx, "variable", "set",
                    global::PLang.Tests.Shared.Make.Param(Ctx, "Name", "r", "variable"), ("Value", "recovered")))),
            CacheModifier(60_000, "recovery-key"));

        var result = await action.Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await Ctx.Variable.GetValue("r"))).IsEqualTo("recovered");
        await Assert.That(await Ctx.App!.Cache.GetAsync("step:key:recovery-key")).IsNull();
    }

    [Test]
    public async Task AClause_IsNotAStep_DataAfterItIsTheActionsResult()
    {
        // math.add(1, 2); on.cache(…); variable.set(%sum%, %!data%) — the clause was bound at read and never
        // starts, so %!data% is still the add's result when the set reads it.
        var code = new global::app.goal.step.action.list.@this(_app.type.list[typeof(global::app.goal.step.action.list.@this)]);
        code.Add(global::PLang.Tests.Shared.Make.Action(Ctx, "math", "add", ("A", 1), ("B", 2)));
        code.Add(CacheModifier(60_000, "sum-key"));
        code.Add(global::PLang.Tests.Shared.Make.Action(Ctx, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(Ctx, "Name", "sum", "variable"), ("Value", "%!data%")));
        code.Attach();

        var result = await code.Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await Ctx.Variable.GetValue("sum"))?.ToString()).IsEqualTo("3");
        await Assert.That(await Ctx.App!.Cache.GetAsync("step:key:sum-key")).IsNotNull();
    }
}
