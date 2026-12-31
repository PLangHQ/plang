using app.type.item.variable;
using List = global::app.type.item.list.@this;

namespace PLang.Tests.App.VariablesTests;

/// <summary>
/// The store's one-step writes: Ensure (what the name holds, or a new value stored at once) and
/// Replace (a write-back that happens only if the name still holds what the caller read).
/// </summary>
public class AtomicStepTests : System.IAsyncDisposable
{
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/tmp/atomic-" + System.Guid.NewGuid().ToString("N")[..6]).Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await _app.DisposeAsync();

    [Test]
    public async Task Replace_NameReplacedInBetween_LeavesTheNewerValue()
    {
        var store = new Variables(_app.actor.list.User.Context);
        await store.Set("l", new List(_app.type.list["list"]));
        var data = await store.Get("l");
        var newer = new List(_app.type.list["list"]);
        await store.Set("l", newer);

        var answer = await store.Replace("l", data, new global::app.data.@this("l", new List(_app.type.list["list"]), context: _app.actor.list.User.Context));

        // the newer value is left alone, and it is the answer
        await Assert.That(ReferenceEquals(await answer.Value(), newer)).IsTrue();
        await Assert.That(ReferenceEquals(await (await store.Get("l")).Value(), newer)).IsTrue();
    }

    [Test]
    public async Task Replace_WhatIsBoundOnTheSetRefusing_IsTheAnswer_NothingWritten()
    {
        var store = _app.actor.list.User.Context.Variable;
        await store.Set("l", new List(_app.type.list["list"]));
        var data = await store.Get("l");
        await _app.actor.list.User.@event.Add(new global::app.@event.code.@this(_app.variable.type, "set", global::app.@event.When.before, (_, _, c) => System.Threading.Tasks.Task.FromResult(c.Error(new global::app.error.@this("not today", "Refused", 403))), _app.actor.list.User, global::app.@event.code.@this.Always));

        var answer = await store.Replace("l", data, new global::app.data.@this("l", new List(_app.type.list["list"]), context: _app.actor.list.User.Context));

        await answer.IsFailure();
        await Assert.That(answer.Error!.Key).IsEqualTo("Refused");
        await Assert.That(ReferenceEquals(await store.Get("l"), data)).IsTrue();
    }

    [Test]
    public async Task Replace_NameStillHeld_WritesTheValue()
    {
        var store = new Variables(_app.actor.list.User.Context);
        await store.Set("l", new List(_app.type.list["list"]));
        var data = await store.Get("l");
        var value = new List(_app.type.list["list"]);

        var written = await store.Replace("l", data, new global::app.data.@this("l", value, context: _app.actor.list.User.Context));

        await written.IsSuccess();
        await Assert.That(ReferenceEquals(await written.Value(), value)).IsTrue();
        await Assert.That(ReferenceEquals(await (await store.Get("l")).Value(), value)).IsTrue();
    }

    [Test]
    public async Task Ensure_NameHoldsAValue_AnswersIt()
    {
        var store = new Variables(_app.actor.list.User.Context);
        var existing = new List(_app.type.list["list"]);
        await store.Set("l", existing);

        var data = await store.Ensure("l", () => _app.type.list["list"].Create(System.Array.Empty<object?>(), _app.actor.list.User.Context));

        await Assert.That(ReferenceEquals(await data.Value(), existing)).IsTrue();
    }

    [Test]
    public async Task Ensure_ManyAtOnce_AllAnswerOneValue()
    {
        var store = new Variables(_app.actor.list.User.Context);

        var data = await Task.WhenAll(Enumerable.Range(0, 200)
            .Select(_ => Task.Run(async () => await (await store.Ensure("l",
                () => _app.type.list["list"].Create(System.Array.Empty<object?>(), _app.actor.list.User.Context))).Value())));

        await Assert.That(data.Distinct(ReferenceEqualityComparer.Instance).Count()).IsEqualTo(1);
    }
}
