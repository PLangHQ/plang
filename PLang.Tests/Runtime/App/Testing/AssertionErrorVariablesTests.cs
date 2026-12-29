using PLang.Tests.Shared;
using app.error;

namespace PLang.Tests.App.Tester;

/// <summary>
/// A failed assertion keeps the variables as they were when it failed; the runner's failure report reads them from the
/// <see cref="AssertionError"/>.
/// </summary>
public class AssertionErrorVariablesTests
{
    private global::app.@this _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _app = global::PLang.Tests.Parent.App("/test").Testing();
    }

    // New AssertionError has Variables == null. Only the frame that records it populates it; unrelated error
    // construction paths leave it null.
    [Test]
    public async Task AssertionError_Variables_DefaultNull()
    {
        var err = new AssertionError("expected x, got y");
        await Assert.That(err.Variables).IsNull();

        var err2 = new AssertionError("Expected: 42, Actual: 99", "42", "99", "msg");
        await Assert.That(err2.Variables).IsNull();
    }

    // Property is settable and gettable: the frame assigns a snapshot on failure; readers (renderer, JSON export) pull
    // the values back out.
    [Test]
    public async Task AssertionError_Variables_PropertyRoundtrip()
    {
        var err = new AssertionError("Expected: 1, Actual: 2", "1", "2", null);
        await _app.actor.list.User.Context.Variable.Set("x", 1);
        var captured = _app.actor.list.User.Context.Variable.Snapshot();
        err.Variables = captured;
        await Assert.That(err.Variables).IsNotNull();
        await Assert.That(err.Variables!.Held("x")?.ToString()).IsEqualTo("1");
    }

    // Canonical failure path: the assert fails → returned Data.Error is AssertionError, and the frame that records it
    // keeps the variables as they are (an assertion always keeps them).
    [Test]
    public async Task AFailedCompare_KeepsTheVariables()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set("score", 42);
        await context.Variable.Set("label", "foo");

        var result = await (await context.Action("assert.compare(Left=%score%, Operator=\"==\", Right=1)")).Start(context);

        await result.IsFailure();
        var err = result.Error as AssertionError;
        await Assert.That(err).IsNotNull();
        await Assert.That(err!.Variables).IsNotNull();
        await Assert.That(err.Variables!.Held("score")?.ToString()).IsEqualTo("42");
        await Assert.That((err.Variables!.Held("label"))?.ToString()).IsEqualTo("foo");
    }

    // Any other error keeps no variables unless --debug is on (variables can hold secrets); an assertion
    // always keeps them.
    [Test]
    public async Task APlainError_WithoutDebug_KeepsNoVariables_AnAssertionDoes()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set("secret", "s3cr3t");
        await using var frame = context.call.Push(global::PLang.Tests.App.CallStackTests.CallStackTestHelpers.MakeAction(context, "Goal"), await context.call.Setting());

        var plain = new global::app.error.@this("boom", "Boom", 500);
        frame.Record(plain, context);
        var assertion = new AssertionError("Expected: 1, Actual: 2", "1", "2", null);
        frame.Record(assertion, context);

        await Assert.That(plain.Variables).IsNull();
        await Assert.That(assertion.Variables).IsNotNull();
        await Assert.That(assertion.Variables!.Held("secret")?.ToString()).IsEqualTo("s3cr3t");
    }

    // Guard: no snapshot cost on a passing assertion. A compare that holds answers with no error to keep them on.
    [Test]
    public async Task ACompareThatHolds_HasNoError()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set("x", 5);

        var result = await (await context.Action("assert.compare(Left=%x%, Operator=\"==\", Right=5)")).Start(context);

        await result.IsSuccess();
        await Assert.That(result.Error).IsNull();
    }

    // whatever was asked, the failure keeps them
    [Test]
    [Arguments("Left=%watched%, Operator=\"==\", Right=\"other\"")]
    [Arguments("Left=%watched%, Operator=\"!=\", Right=\"sentinel\"")]
    [Arguments("Left=%watched%, Operator=\"isempty\"")]
    [Arguments("Left=%watched%, Operator=\"contains\", Right=\"zzz\"")]
    [Arguments("Left=%watched%, Operator=\"notcontains\", Right=\"sent\"")]
    [Arguments("Left=%no%")]
    [Arguments("Left=%one%, Operator=\">\", Right=5")]
    [Arguments("Left=%one%, Operator=\"<\", Right=0")]
    public async Task EveryFailedCompare_KeepsTheVariables(string properties)
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set("watched", "sentinel");
        await context.Variable.Set("no", false);
        await context.Variable.Set("one", 1);

        var result = await (await context.Action($"assert.compare({properties})")).Start(context);

        await result.IsFailure();
        var err = result.Error as AssertionError;
        await Assert.That(err).IsNotNull();
        await Assert.That(err!.Variables).IsNotNull();
        await Assert.That((err.Variables!.Held("watched"))?.ToString()).IsEqualTo("sentinel");
    }
}
