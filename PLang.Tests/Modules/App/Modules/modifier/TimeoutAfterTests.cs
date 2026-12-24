
namespace PLang.Tests.App.Modules.modifier;

/// <summary>
/// Tests for the on.timeout clause: each attempt of the action before it gets a deadline, After from its start.
/// </summary>
public class TimeoutAfterTests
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

    // An on.timeout clause: a deadline of ms per attempt.
    private PrAction TimeoutModifier(int ms)
        => global::PLang.Tests.Shared.Make.Action(Ctx, "on", "timeout", ("After", System.TimeSpan.FromMilliseconds(ms)));

    // An action only its deadline can end: a sleep far longer than any deadline here, honouring the attempt's
    // cancellation — so "the deadline fires first" is arranged, not raced. With no deadline it sleeps it out.
    private PrAction Held()
        => new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("timer"),
            Name = "sleep",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this> { new("Duration", "30s", context: Ctx) })
        };

    [Test]
    public async Task After_ActionCompletesBefore_PassesThroughResult()
    {
        var action = global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("variable"),
            Name = "set",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this>
            {
                new("name", "%fast%", new global::app.type.@this("variable"), context: Ctx), new("value", "done", context: Ctx)
            })
        }, TimeoutModifier(5000));

        var result = await action.Start(Ctx);

        await result.IsSuccess();
        await Assert.That((await Ctx.Variable.GetValue("fast"))).IsEqualTo("done");
    }

    [Test]
    public async Task After_ActionExceedsTimeout_Returns408Error()
    {
        // held far past the timeout, so a loaded machine can't let the action win the race
        var action = global::PLang.Tests.Shared.Make.With(Held(), TimeoutModifier(50));

        var result = await action.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Timeout");
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(408);
    }

    [Test]
    public async Task After_CancellationTokenPropagatedToAction()
    {
        // Token did propagate: the held sleep was cut short, nowhere near its own end
        var action = global::PLang.Tests.Shared.Make.With(Held(), TimeoutModifier(30));

        var start = DateTimeOffset.UtcNow;
        var result = await action.Start(Ctx);
        var elapsed = DateTimeOffset.UtcNow - start;

        await Assert.That(elapsed.TotalMilliseconds).IsLessThan(20_000);
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Timeout");
    }

    [Test]
    public async Task After_ParentCancellation_PropagatesException()
    {
        // Parent cancellation (not the timeout) bubbles up as OperationCanceledException.
        var action = global::PLang.Tests.Shared.Make.With(Held(), TimeoutModifier(5000));
        // the actor's events load on their first ask: asked here, under a live token, not under the cancelled one
        await Ctx.Actor!.@event.On(action);

        using var parentCts = new CancellationTokenSource();
        Ctx.PushCancellation(parentCts);
        parentCts.Cancel();

        await Assert.That(async () => await action.Start(Ctx))
            .Throws<OperationCanceledException>();

        Ctx.PopCancellation();
    }

    [Test]
    public async Task After_ZeroMsTimeout_ImmediateTimeout()
    {
        var action = global::PLang.Tests.Shared.Make.With(Held(), TimeoutModifier(0));

        var result = await action.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Timeout");
    }

    [Test]
    public async Task After_WithAnOnError_TimeoutIsAnIgnorableError()
    {
        // timer.sleep(5000); on.error(ignore); on.timeout(50): the sleep exceeds the deadline, so the attempt's
        // verdict is a 408 — and the error outcome, after the attempt, ignores it like any other error → Ok.
        var action = global::PLang.Tests.Shared.Make.With(new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("timer"),
            Name = "sleep",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<global::app.data.@this> { new("Duration", "5s", context: Ctx) })
        }, global::PLang.Tests.Shared.Make.Action(Ctx, "on", "error", ("Ignore", true)),
                TimeoutModifier(50));

        var result = await action.Start(Ctx);

        await result.IsSuccess();
    }

    [Test]
    public async Task After_EachRetry_IsAFreshAttempt_WithAFreshDeadline()
    {
        // a held sleep; on.timeout(300); on.error(RetryCount=2): three attempts, each cut by its own deadline. A
        // deadline shared across the attempts would be spent by the first, and the retries would fail at once.
        var action = global::PLang.Tests.Shared.Make.With(Held(),
            TimeoutModifier(300), global::PLang.Tests.Shared.Make.Action(Ctx, "on", "error", ("RetryCount", 2)));

        var start = DateTimeOffset.UtcNow;
        var result = await action.Start(Ctx);
        var elapsed = DateTimeOffset.UtcNow - start;

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Timeout");
        // three fresh deadlines each ran out: at least 3 × 300ms (a lower bound load can only raise). And the sleep
        // was cut, never slept out (one full sleep is 30s).
        await Assert.That(elapsed.TotalMilliseconds).IsGreaterThanOrEqualTo(880);
        await Assert.That(elapsed.TotalMilliseconds).IsLessThan(25000);
    }
}
