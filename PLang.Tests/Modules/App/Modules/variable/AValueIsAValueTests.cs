namespace PLang.Tests.App.Modules.variable;

/// <summary>
/// A value is a value: a variable set from another binds its own copy, so a write through one never changes the other;
/// a run's Data over a step's literal holds its own copy, so a run's write never changes the program. Each runs the
/// actions a built step runs (variable.set, a variable's read).
/// </summary>
public class AValueIsAValueTests
{
    private global::app.@this _app = null!;
    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    [Before(Test)]
    public void Setup() => _app = global::PLang.Tests.Parent.App("/tmp/valueisavalue-" + Guid.NewGuid().ToString("N")[..8]).Testing().TestIdentity();

    [After(Test)]
    public async Task Cleanup() => await _app.DisposeAsync();

    private global::app.goal.step.action.@this Setting(string name, object? value)
        => global::PLang.Tests.Shared.Make.Action(Ctx, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(Ctx, "Name", name, "variable"), ("Value", value));

    private async Task Set(string name, object? value) => await (await Setting(name, value).Start(Ctx)).IsSuccess();

    private async Task<string?> Read(string path)
        => (await (await new global::app.type.item.variable.@this(path, _app.type.list).Start(Ctx)).Value())?.ToString();

    private static Dictionary<string, object?> Order() => new() { ["total"] = 5L };

    // set %y% = %x%, set %y.total% = 9: %x.total% stays 5
    [Test]
    public async Task AWriteThroughACopy_LeavesTheOriginal()
    {
        await Ctx.Variable.Set("x", Order());
        await Set("y", "%x%");
        await Set("y.total", 9L);

        await Assert.That(await Read("x.total")).IsEqualTo("5");
        await Assert.That(await Read("y.total")).IsEqualTo("9");
    }

    // set %y% = %x%, set %y.a.b% = 2: %x.a.b% stays 1
    [Test]
    public async Task ANestedWriteThroughACopy_LeavesTheOriginalsInnerValue()
    {
        await Ctx.Variable.Set("x", new Dictionary<string, object?> { ["a"] = new Dictionary<string, object?> { ["b"] = 1L } });
        await Set("y", "%x%");
        await Set("y.a.b", 2L);

        await Assert.That(await Read("x.a.b")).IsEqualTo("1");
        await Assert.That(await Read("y.a.b")).IsEqualTo("2");
    }

    // set %y% = %x.a%, set %x.a.b% = 2: %y.b% stays 1
    [Test]
    public async Task AWriteThroughTheOriginal_LeavesACopyOfItsMember()
    {
        await Ctx.Variable.Set("x", new Dictionary<string, object?> { ["a"] = new Dictionary<string, object?> { ["b"] = 1L } });
        await Set("y", "%x.a%");
        await Set("x.a.b", 2L);

        await Assert.That(await Read("y.b")).IsEqualTo("1");
        await Assert.That(await Read("x.a.b")).IsEqualTo("2");
    }

    // a signed %x%, %y% set from it and written: %x% still verifies — its value is the one its signature covers
    [Test]
    public async Task ASignedValue_StillVerifies_AfterACopyOfItIsWritten()
    {
        await Ctx.Variable.Set("order", Order());
        var signed = await global::PLang.Tests.Shared.Make.Action(Ctx, "signing", "sign", ("Data", "%order%")).Start(Ctx);
        await signed.IsSuccess();
        await Ctx.Variable.Set("x", signed);
        await Set("y", "%x%");
        await Set("y.total", 9L);

        await Assert.That(await Read("x.total")).IsEqualTo("5");
        await (await global::PLang.Tests.Shared.Make.Action(Ctx, "signing", "verify", ("Data", "%x%")).Start(Ctx)).IsSuccess();
    }

    // a step that sets %x% to its literal, run twice, a write into %x.total% between: the second run starts at 5
    [Test]
    public async Task AStepsLiteral_IsNeverChangedByARun()
    {
        var literal = Setting("x", Order());

        await (await literal.Start(Ctx)).IsSuccess();
        await Set("x.total", 9L);
        await (await literal.Start(Ctx)).IsSuccess();

        await Assert.That(await Read("x.total")).IsEqualTo("5");
    }

    // a reference bound straight into memory (a goal call's `place=%x%`) binds its own copy too
    [Test]
    public async Task AReferenceBoundInMemory_IsItsOwnCopy()
    {
        await Ctx.Variable.Set("x", Order());
        var reference = new global::app.data.@this("place", new global::app.type.item.variable.@this("x", _app.type.list), context: Ctx);
        await Assert.That(reference.HasVariable).IsTrue();
        await (await Ctx.Variable.Set("y", reference)).IsSuccess();
        await Set("y.total", 9L);

        await Assert.That(await Read("x.total")).IsEqualTo("5");
        await Assert.That(await Read("y.total")).IsEqualTo("9");
    }
}
