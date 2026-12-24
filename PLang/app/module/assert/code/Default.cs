using System.Threading.Tasks;
using app.error;

namespace app.module.assert.code;

/// <summary>
/// plang's own assertions. Each reads its operands once, as a question does (<see cref="data.@this.Held"/>: a variable
/// that isn't set is null), and judges and shows what that read gave; an operand that can't be read is the answer, never
/// a verdict on nothing.
/// </summary>
public class Default : IAssert
{
    public string Name => "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public async Task<data.@this<global::app.type.item.@bool.@this>> Equals(Equals action)
    {
        var expected = await Held(action.Expected);
        var actual = await Held(action.Actual);
        if (Unread(action.Context, action.Expected, action.Actual) is { } unread) return unread;
        if (await IsEqual(expected, actual, action.Context))
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        // the failure shows each operand's value (a %variable% shows what it holds, a sensitive value masked)
        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure(
            expected, actual, action.Message, null, action.Context));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> NotEquals(NotEquals action)
    {
        var expected = await Held(action.Expected);
        var actual = await Held(action.Actual);
        if (Unread(action.Context, action.Expected, action.Actual) is { } unread) return unread;
        if (!await IsEqual(expected, actual, action.Context))
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure(
            expected, actual, action.Message,"Values should not be equal", action.Context));
    }

    // Equality through the value's own comparison. A missing operand equals only a missing operand.
    private static async Task<bool> IsEqual(global::app.type.item.@this? expected, global::app.type.item.@this? actual,
        actor.context.@this context)
    {
        if (expected == null || actual == null) return expected == null && actual == null;
        return await expected.Compare(actual, context) == global::app.data.Comparison.Equal;
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> IsTrue(IsTrue action)
    {
        var value = await Held(action.Value);
        if (Unread(action.Context, action.Value) is { } unread) return unread;
        if (value != null && await value.AsBooleanAsync(action.Context))
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure(true, value,
            action.Message,"Expected truthy value", action.Context));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> IsFalse(IsFalse action)
    {
        var value = await Held(action.Value);
        if (Unread(action.Context, action.Value) is { } unread) return unread;
        if (value == null || !await value.AsBooleanAsync(action.Context))
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure(false, value,
            action.Message,"Expected falsy value", action.Context));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> IsNull(IsNull action)
    {
        var value = await Held(action.Value);
        if (Unread(action.Context, action.Value) is { } unread) return unread;
        if (global::app.type.item.@null.@this.IsNullValue(value))
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure(null, value,
            action.Message,"Expected null", action.Context));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> IsNotNull(IsNotNull action)
    {
        var value = await Held(action.Value);
        if (Unread(action.Context, action.Value) is { } unread) return unread;
        if (!global::app.type.item.@null.@this.IsNullValue(value))
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure("(not null)", null,
            action.Message,"Expected non-null value", action.Context));
    }

    // What an operand holds, read; null when the step gave none. A read that fails is the operand's own failure.
    private static async Task<global::app.type.item.@this?> Held(data.@this? operand)
        => operand == null ? null : await operand.Held();

    // The answer when an operand, asked for what it holds, couldn't be read: the first such read's own error. Null when
    // each was.
    private static data.@this<global::app.type.item.@bool.@this>? Unread(actor.context.@this context, params data.@this?[] operands)
        => operands.FirstOrDefault(operand => operand is { Success: false }) is { } unread
            ? context.Error<global::app.type.item.@bool.@this>(unread.Error!) : null;

    // Whether either side holds the other: the names don't match how it reads ("X contains Y"), so a step's two sides
    // come in either order. A missing side holds nothing and is in nothing.
    private static async Task<bool> IsHeld(global::app.type.item.@this? value, global::app.type.item.@this? container,
        actor.context.@this context)
        => value != null && container != null
           && (await value.Contains(context.Ok(container)) || await container.Contains(context.Ok(value)));

    public async Task<data.@this<global::app.type.item.@bool.@this>> Contains(Contains action)
    {
        var value = await Held(action.Value);
        var container = await Held(action.Container);
        if (Unread(action.Context, action.Value, action.Container) is { } unread) return unread;
        if (await IsHeld(value, container, action.Context))
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure(
            await Shown(container, action.Context), value,
            action.Message,"Container does not contain value", action.Context));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> NotContains(NotContains action)
    {
        var value = await Held(action.Value);
        var container = await Held(action.Container);
        if (Unread(action.Context, action.Value, action.Container) is { } unread) return unread;
        if (!await IsHeld(value, container, action.Context))
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure(
            $"absent: {await Shown(container, action.Context)}", value,
            action.Message,"Container contains value but should not", action.Context));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> GreaterThan(GreaterThan action)
    {
        var a = await Held(action.A);
        var b = await Held(action.B);
        if (Unread(action.Context, action.A, action.B) is { } unread) return unread;
        if (await Ordered(a, b, action.Context) == global::app.data.Comparison.Greater)
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        var bound = await Shown(b, action.Context);
        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure($"> {bound}", a,
            action.Message,$"Expected {await Shown(a, action.Context)} > {bound}", action.Context));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> LessThan(LessThan action)
    {
        var a = await Held(action.A);
        var b = await Held(action.B);
        if (Unread(action.Context, action.A, action.B) is { } unread) return unread;
        if (await Ordered(a, b, action.Context) == global::app.data.Comparison.Less)
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        var bound = await Shown(b, action.Context);
        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure($"< {bound}", a,
            action.Message,$"Expected {await Shown(a, action.Context)} < {bound}", action.Context));
    }

    // Order through the value's own comparison. A missing operand never orders (NotEqual: the assertion fails with its
    // own message).
    private static async Task<global::app.data.Comparison> Ordered(global::app.type.item.@this? a, global::app.type.item.@this? b,
        actor.context.@this context)
        => a == null || b == null ? global::app.data.Comparison.NotEqual : await a.Compare(b, context);

    // The failure of an assertion: what it expected and what it got, each shown as a diagnostic shows it (a
    // secret masked) in the test's own context, after the step's own message, else `otherwise` when the step gave none (or
    // one that can't be read). The error keeps them as shown, so a report written elsewhere never fills a template again.
    private async Task<AssertionError> Failure(object? expected, object? actual, data.@this? message, string? otherwise,
        actor.context.@this context)
    {
        var wanted = await Shown(expected, context);
        var got = await Shown(actual, context);
        var shown = $"Expected: {wanted}, Actual: {got}";
        var said = await Said(message, context) ?? otherwise;
        return new AssertionError(string.IsNullOrEmpty(said) ? shown : $"{said} — {shown}", wanted, got, said);
    }

    // A message is only shown, so it writes itself as text for others: its variables filled in, a secret in it masked.
    // Null when there is none, or it can't be read.
    private static async Task<string?> Said(data.@this? message, actor.context.@this context)
    {
        if (message is not { HasValue: true }) return null;
        using var stream = new System.IO.MemoryStream();
        var written = await context.App.type.list["text"].kind.Encode(stream, message, context, View.Out);
        return written.Success ? System.Text.Encoding.UTF8.GetString(stream.ToArray()) : null;
    }

    // A compared value as a diagnostic shows it — its own debug face (a raw value taken as its plang value).
    private ValueTask<string> Shown(object? value, actor.context.@this context)
        => global::app.type.item.@this.Create(value, context).Debug(context);
}
