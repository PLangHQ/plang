namespace PLang.Tests.App.Modules.modifier;

/// <summary>
/// Tests for the on.error modifier handler.
/// Wraps an action with error matching, retry logic, and error goal calls.
/// </summary>
public class ErrorHandleTests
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

    // An error.throw with its on.error clauses after it (bound on it, as a program's read binds them).
    private PrAction Throw(string message, int? status = null, string? key = null,
        PrAction[]? modifiers = null)
    {
        var parameters = new List<global::app.data.@this> { new("message", message, context: _app.actor.list.User.Context) };
        if (status != null) parameters.Add(new("status", status.Value, context: _app.actor.list.User.Context));
        if (key != null) parameters.Add(new("key", key, context: _app.actor.list.User.Context));
        return global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("error"), Name = "throw",
            Property = global::PLang.Tests.Shared.Make.Properties(parameters),
        }, modifiers ?? []);
    }

    // An on.error clause with these properties.
    private PrAction ErrorHandler(params (string name, object? value)[] parameters)
        => global::PLang.Tests.Shared.Make.Action(Ctx, "on", "error", parameters);

    /// <summary>An on.error clause whose Recovery calls <paramref name="goalName"/>.</summary>
    private PrAction ErrorHandlerCalling(string goalName, params (string name, object? value)[] parameters)
        => global::PLang.Tests.Shared.Make.Action(Ctx, "on", "error",
            [.. parameters, global::PLang.Tests.Shared.Make.Recovery(Ctx, CallGoal(goalName))]);

    /// <summary>One recovery action: a call to <paramref name="goalName"/>.</summary>
    private PrAction CallGoal(string goalName) => new(_app.type.list)
    {
        Module = _app.actor.list.User.Context.App.Module("goal"), Name = "call",
        Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
        {
            new("Name", goalName, context: _app.actor.list.User.Context)
        })
    };

    [Test]
    public async Task Handle_ActionSucceeds_PassesThrough()
    {
        var action = global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("variable"), Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
            {
                new("name", "%ok%", new global::app.type.@this("variable"), context: _app.actor.list.User.Context), new("value", "v", context: _app.actor.list.User.Context)
            })
        }, ErrorHandler(("ignore", true)));

        var result = await action.Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await Ctx.Variable.GetValue("ok"))).IsEqualTo("v");
    }

    [Test]
    public async Task Handle_Ignore_SwallowsErrorReturnsOk()
    {
        var action = Throw("boom",
            modifiers: new PrAction[] { ErrorHandler(("ignore", true)) });

        var result = await action.Start(Ctx);

        await result.IsSuccess();
    }

    private global::app.channel.type.stream.@this CaptureDebug()
    {
        _app.actor.list.System.Channel.Register(global::app.channel.type.stream.@this.Memory(_app.actor.list.System.Channel, global::app.channel.list.@this.Debug));
        return (global::app.channel.type.stream.@this)_app.actor.list.System.Channel.Get(global::app.channel.list.@this.Debug)!;
    }

    private string Read(global::app.channel.type.stream.@this capture)
    {
        capture.Stream.Position = 0;
        using var reader = new StreamReader(capture.Stream, leaveOpen: true);
        return reader.ReadToEnd();
    }

    [Test]
    public async Task Handle_Ignore_StaysInAudit_PrintedUnderDebug()
    {
        var capture = CaptureDebug();
        _app.debug = new global::app.module.debug.@this(_app.type.list[typeof(global::app.module.debug.@this)]);
        var action = Throw("boom", key: "Oops",
            modifiers: new PrAction[] { ErrorHandler(("ignore", true)) });

        var result = await action.Start(Ctx);

        await result.IsSuccess();
        await Assert.That(Ctx.call.Audit.Any(e => e.Message == "boom")).IsTrue();
        var written = Read(capture);
        await Assert.That(written).Contains("Oops");
        await Assert.That(written).Contains("boom");
    }

    [Test]
    public async Task Handle_Ignore_WithoutDebug_PrintsNothing()
    {
        var capture = CaptureDebug();
        var action = Throw("boom", key: "Oops",
            modifiers: new PrAction[] { ErrorHandler(("ignore", true)) });

        var result = await action.Start(Ctx);

        await result.IsSuccess();
        await Assert.That(Ctx.call.Audit.Any(e => e.Message == "boom")).IsTrue();
        await Assert.That(Read(capture)).IsEmpty();
    }

    [Test]
    public async Task Handle_FilterByStatus_MatchHandles()
    {
        var action = Throw("not found", status: 404,
            modifiers: new PrAction[]
            {
                ErrorHandler(("status", 404), ("ignore", true))
            });

        var result = await action.Start(Ctx);

        await result.IsSuccess();
    }

    [Test]
    public async Task Handle_FilterByStatus_NoMatchPropagates()
    {
        var action = Throw("server error", status: 500,
            modifiers: new PrAction[]
            {
                ErrorHandler(("status", 404), ("ignore", true))
            });

        var result = await action.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(500);
    }

    [Test]
    public async Task Handle_FilterByKey_CaseInsensitiveMatch()
    {
        var action = Throw("broken", key: "NotFound",
            modifiers: new PrAction[]
            {
                ErrorHandler(("key", "notfound"), ("ignore", true))
            });

        var result = await action.Start(Ctx);

        await result.IsSuccess();
    }

    [Test]
    public async Task Handle_FilterByMessage_SubstringMatch()
    {
        var action = Throw("connection refused on port 443",
            modifiers: new PrAction[]
            {
                ErrorHandler(("message", "connection"), ("ignore", true))
            });

        var result = await action.Start(Ctx);

        await result.IsSuccess();
    }

    [Test]
    public async Task Handle_FilterByKey_Mismatch_PropagatesError()
    {
        var action = Throw("broken", key: "Timeout",
            modifiers: new PrAction[]
            {
                ErrorHandler(("key", "NotFound"), ("ignore", true))
            });

        var result = await action.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Timeout");
    }

    [Test]
    public async Task Handle_FilterByMessage_Mismatch_PropagatesError()
    {
        var action = Throw("disk full",
            modifiers: new PrAction[]
            {
                ErrorHandler(("message", "connection"), ("ignore", true))
            });

        var result = await action.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).IsEqualTo("disk full");
    }

    [Test]
    public async Task Handle_NoFilter_MatchesAllErrors()
    {
        var action = Throw("anything", status: 418,
            modifiers: new PrAction[] { ErrorHandler(("ignore", true)) });

        var result = await action.Start(Ctx);

        await result.IsSuccess();
    }

    // A filter the step gave that reads to no value (its variable isn't there, holds nothing, or holds what is no
    // status) matches nothing: the error goes on as if there were no clause.
    [Test]
    [Arguments("Status", "missing")]
    [Arguments("Status", "nothing")]
    [Arguments("Status", "not a status")]
    [Arguments("Key", "missing")]
    [Arguments("Key", "nothing")]
    [Arguments("Message", "missing")]
    [Arguments("Message", "nothing")]
    [Arguments("Status", "")]
    [Arguments("Key", "")]
    [Arguments("Message", "")]
    public async Task Handle_AFilterThatReadsToNoValue_MatchesNothing(string filter, string wanted)
    {
        if (wanted == "nothing") await Ctx.Variable.Set("wanted", new global::app.data.@this("wanted", (object?)null, context: Ctx));
        else if (wanted != "missing") await Ctx.Variable.Set("wanted", wanted);
        var action = Throw("boom", status: 500, key: "Oops", modifiers: [ErrorHandler((filter, "%wanted%"), ("Ignore", true))]);

        var result = await action.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Oops");
    }

    // An action whose every attempt is `attempt`: a binding before its start answers in the dispatch's place
    // (a success cancels the dispatch; a failure is the attempt's) — each retry is another attempt.
    private async Task<PrAction> Attempting(Func<Task<global::app.data.@this>> attempt, params PrAction[] clauses)
    {
        var action = new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("variable"), Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>()),
        };
        // an action's list is its catalog action's: the mock is bound there, for this action alone
        await _app.actor.list.User.@event.Add(new global::app.@event.code.@this(action.Module[action.Name]!, "start", global::app.@event.When.before, async (_, _, _) =>
        {
            var answer = await attempt();
            if (answer.Success) answer.Handled = true;
            return answer;
        }, _app.actor.list.User, (fired, _) => fired == action));
        return global::PLang.Tests.Shared.Make.With(action, clauses);
    }

    [Test]
    public async Task Handle_RetryFirst_NoGoal_ExhaustsRetriesAndFails()
    {
        // RetryCount=2, no goal, persistent failure → retries exhaust, error propagates.
        // Stateful lambda counts calls so a regression in the retry loop fails this test.
        int callCount = 0;
        Func<Task<global::app.data.@this>> persistentlyFailing = () =>
        {
            callCount++;
            return Task.FromResult(global::app.data.@this.FromError(
                new global::app.error.ServiceError("persistent failure", "TransientError", 503), Ctx));
        };

        var result = await (await Attempting(persistentlyFailing, ErrorHandler(("retryCount", 2), ("order", "RetryFirst")))).Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Message).IsEqualTo("persistent failure");
        await Assert.That(callCount).IsEqualTo(3); // 1 initial + 2 retries
    }

    [Test]
    public async Task Handle_GoalFirst_NoGoal_ExhaustsRetriesAndFails()
    {
        // Order=GoalFirst, no goal + retryCount=1, persistent failure → 1 initial + 1 retry.
        int callCount = 0;
        Func<Task<global::app.data.@this>> persistentlyFailing = () =>
        {
            callCount++;
            return Task.FromResult(global::app.data.@this.FromError(
                new global::app.error.ServiceError("failure", "TransientError", 503), Ctx));
        };

        var result = await (await Attempting(persistentlyFailing, ErrorHandler(("retryCount", 1), ("order", "GoalFirst")))).Start(Ctx);

        await result.IsFailure();
        await Assert.That(callCount).IsEqualTo(2); // 1 initial + 1 retry
    }

    // Order=GoalFirst: a retry that still fails falls through — it never pre-empts Ignore, as in RetryFirst.
    [Test]
    public async Task Handle_GoalFirst_RetriesThenIgnore_SwallowsTheError()
    {
        int callCount = 0;
        Func<Task<global::app.data.@this>> persistentlyFailing = () =>
        {
            callCount++;
            return Task.FromResult(global::app.data.@this.FromError(
                new global::app.error.ServiceError("intentional failure", "TransientError", 503), Ctx));
        };

        var result = await (await Attempting(persistentlyFailing,
            ErrorHandler(("retryCount", 2), ("order", "GoalFirst"), ("ignore", true)))).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(callCount).IsEqualTo(3); // 1 initial + 2 retries, then ignored
    }

    // Order=GoalFirst: the recovery runs, the retry still fails — the recovery's own success is the answer.
    [Test]
    public async Task Handle_GoalFirst_RecoveryThenAFailedRetry_TheRecoveryStands()
    {
        Func<Task<global::app.data.@this>> persistentlyFailing = () => Task.FromResult(global::app.data.@this.FromError(
            new global::app.error.ServiceError("always fails", "TransientError", 503), Ctx));
        var fix = global::PLang.Tests.Shared.Make.Action(Ctx, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(Ctx, "Name", "fixed", "variable"), ("Value", true));

        var result = await (await Attempting(persistentlyFailing, global::PLang.Tests.Shared.Make.Action(Ctx, "on", "error",
            ("retryCount", 1), ("order", "GoalFirst"), global::PLang.Tests.Shared.Make.Recovery(Ctx, fix)))).Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await Ctx.Variable.Get("fixed")).IsInitialized).IsTrue();
    }

    [Test]
    public async Task Handle_RetryFirst_PersistentFailure_AllRetriesFail()
    {
        // RetryCount=3, persistent failure → 1 initial + 3 retries = 4 calls total.
        int callCount = 0;
        Func<Task<global::app.data.@this>> persistentlyFailing = () =>
        {
            callCount++;
            return Task.FromResult(global::app.data.@this.FromError(
                new global::app.error.ServiceError("always fails", "TransientError", 503), Ctx));
        };

        var result = await (await Attempting(persistentlyFailing, ErrorHandler(("retryCount", 3)))).Start(Ctx);

        await result.IsFailure();
        await Assert.That(callCount).IsEqualTo(4); // 1 initial + 3 retries
    }

    [Test]
    public async Task Handle_RetrySucceedsOnSecondAttempt_ReturnsSuccess()
    {
        // Stateful lambda: fails on first call, succeeds on second.
        // Tests the retry-success path that error.throw can't cover.
        int callCount = 0;
        Func<Task<global::app.data.@this>> statefulNext = () =>
        {
            callCount++;
            if (callCount == 1)
                return Task.FromResult(global::app.data.@this.FromError(
                    new global::app.error.ServiceError("transient failure", "TransientError", 503), Ctx));
            return Task.FromResult(Ctx.Ok());
        };

        var result = await (await Attempting(statefulNext, ErrorHandler(("retryCount", 3)))).Start(Ctx);

        await result.IsSuccess();
        await Assert.That(callCount).IsEqualTo(2);
    }

    // --- Goal path tests (CallErrorGoal coverage) ---

    /// <summary>
    /// Creates an in-memory goal with a single action step and registers it in app.goal.
    /// </summary>
    private Goal RegisterGoal(string name, string module, string actionName,
        params (string name, object? value)[] parameters)
    {
        var prAction = new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module(module), Name = actionName,
            Property = global::PLang.Tests.Shared.Make.Properties(parameters.Select(p => new global::app.data.@this(p.name, p.value,
                PrParam.IsVarNameSlot(module, actionName, p.name) ? new global::app.type.@this("variable") : null, context: _app.actor.list.User.Context)).ToList())
        };
        var step = new Step(_app.type.list) { Text = $"test step for {name}" };
        step.Code.Add(prAction);
        var goal = new Goal(_app.type.list) { Name = name, Path = global::app.type.item.path.@this.Resolve($"/{name}.goal", _app.actor.list.User.Context) };
        goal.Step.Add(step);
        _app.goal.list.Add(goal);
        return goal;
    }

    [Test]
    public async Task Handle_GoalFirst_GoalSucceeds_ReturnsGoalResult()
    {
        RegisterGoal("SuccessGoal", "variable", "set", ("name", "%marker%"), ("value", "handled"));

        var action = Throw("boom",
            modifiers: new PrAction[]
            {
                ErrorHandlerCalling("SuccessGoal", ("order", "GoalFirst"))
            });

        var result = await action.Start(Ctx);

        await result.IsSuccess();
    }

    // GoalFirst is fix, then retry: the goal runs first, then the step retries and gets the
    // retry's result — here the goal sets what the step needs, so the retry succeeds.
    [Test]
    public async Task Handle_GoalFirst_WithRetry_FixesThenRetries_StepGetsTheRetrysResult()
    {
        RegisterGoal("Fix", "variable", "set", ("name", "%fixed%"), ("value", "yes"));
        int callCount = 0;
        Func<Task<global::app.data.@this>> needsFix = async () =>
        {
            callCount++;
            var fixedFlag = await Ctx.Variable.Get("fixed");
            return fixedFlag.IsInitialized
                ? Ctx.Ok("done after fix")
                : global::app.data.@this.FromError(new global::app.error.ServiceError("not fixed yet", "NotFixed", 404), Ctx);
        };

        var result = await (await Attempting(needsFix, ErrorHandlerCalling("Fix", ("order", "GoalFirst"), ("retryCount", 1)))).Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("done after fix");
        await Assert.That(callCount).IsEqualTo(2);   // the failing run, then the retry after the fix
    }

    // `on error key "FileNotFound" call A, on error call B` — the clauses of one step answer the error outcome
    // in the order written: the first whose filter matches handles, the other never sees it.
    private PrAction ThrowCaughtByAThenB(string key)
    {
        RegisterGoal("A", "variable", "set", ("name", "%ranA%"), ("value", "yes"));
        RegisterGoal("B", "variable", "set", ("name", "%ranB%"), ("value", "yes"));
        return Throw("boom", key: key, modifiers: new PrAction[]
        {
            ErrorHandlerCalling("A", ("key", "FileNotFound")),
            ErrorHandlerCalling("B")
        });
    }

    [Test]
    public async Task OnErrorClauses_KeyedError_GoesToTheFirstMatchOnly()
    {
        var result = await ThrowCaughtByAThenB("FileNotFound").Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await Ctx.Variable.Get("ranA")).IsInitialized).IsTrue();
        await Assert.That((await Ctx.Variable.Get("ranB")).IsInitialized).IsFalse();
    }

    [Test]
    public async Task OnErrorClauses_OtherError_SkipsTheKeyedClause_GoesToTheNext()
    {
        var result = await ThrowCaughtByAThenB("SomethingElse").Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await Ctx.Variable.Get("ranA")).IsInitialized).IsFalse();
        await Assert.That((await Ctx.Variable.Get("ranB")).IsInitialized).IsTrue();
    }

    [Test]
    public async Task OnErrorClauses_ThrowFromTheMatchingHandler_EscapesTheOthers()
    {
        RegisterGoal("A", "error", "throw", ("message", "thrown by A"), ("key", "FromA"));
        RegisterGoal("B", "variable", "set", ("name", "%ranB%"), ("value", "yes"));
        var action = Throw("boom", key: "FileNotFound", modifiers: new PrAction[]
        {
            ErrorHandlerCalling("A", ("key", "FileNotFound")),
            ErrorHandlerCalling("B")
        });

        var result = await action.Start(Ctx);

        await result.IsFailure();
        await Assert.That((await Ctx.Variable.Get("ranB")).IsInitialized).IsFalse();
    }

    [Test]
    public async Task Handle_GoalFirst_GoalFails_ErrorChains()
    {
        RegisterGoal("FailGoal", "error", "throw", ("message", "goal failed"));

        var action = Throw("original error",
            modifiers: new PrAction[]
            {
                ErrorHandlerCalling("FailGoal", ("order", "GoalFirst"))
            });

        var result = await action.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.list.Count).IsGreaterThan(0);
        await Assert.That(result.Error.list[0].Message).IsEqualTo("goal failed");
    }

    [Test]
    public async Task Handle_RetryFirst_GoalSucceeds_ReturnsOk()
    {
        RegisterGoal("SuccessGoal2", "variable", "set", ("name", "%marker2%"), ("value", "ok"));

        var action = Throw("persistent",
            modifiers: new PrAction[]
            {
                ErrorHandlerCalling("SuccessGoal2", ("order", "RetryFirst"))
            });

        var result = await action.Start(Ctx);

        await result.IsSuccess();
    }

    [Test]
    public async Task Handle_RetryFirst_GoalFails_ErrorChains()
    {
        RegisterGoal("FailGoal2", "error", "throw", ("message", "goal also failed"));

        var action = Throw("persistent",
            modifiers: new PrAction[]
            {
                ErrorHandlerCalling("FailGoal2", ("order", "RetryFirst"))
            });

        var result = await action.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.list.Count).IsGreaterThan(0);
        await Assert.That(result.Error.list[0].Message).IsEqualTo("goal also failed");
    }
}
