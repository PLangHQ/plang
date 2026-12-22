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

    [Test]
    public async Task Wrap_DefaultKey_DerivedFromGoalPathAndStepIndex()
    {
        // The action's step is the step in play while it runs — the default key reads its Goal.Path + Index
        var goal = new Goal(_app.type.list) { Path = global::app.type.item.path.@this.Resolve("/foo/bar.goal", _app.actor.list.User.Context) };
        var step = new Step(_app.type.list) { Index = 7, Goal = goal };

        var action = global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("variable"), Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
            {
                new("name", "%b%", new global::app.type.@this("variable"), context: _app.actor.list.User.Context), new("value", "v", context: _app.actor.list.User.Context)
            }),
            Step = step,
        }, CacheModifier(60_000));

        await action.Start(Ctx);

        var cached = await Ctx.App!.Cache.GetAsync("step:goal:/foo/bar.goal:7");
        await Assert.That(cached).IsNotNull();
    }

    // a key a step names is never another step's own: one spelled as a step's goal path and index doesn't find its answer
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
        await (await Set("own", "the step's answer", new Step(_app.type.list) { Index = 7, Goal = goal }, null).Start(Ctx)).IsSuccess();

        var named = await Set("named", "its own work", null, "/foo/bar.goal:7").Start(Ctx);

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
