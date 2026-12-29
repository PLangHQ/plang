using System.Threading.Tasks;
using app.error;
using Operator = global::app.data.Operator;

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

    /// <summary>What an <c>if</c> with these words answers, asked of the operator itself: true, its error, or the failure
    /// showing both sides.</summary>
    public async Task<data.@this<global::app.type.item.@bool.@this>> Compare(Compare action)
    {
        var left = await Side(action.Left, action.Context);
        var right = action.Right == null ? null : await Side(action.Right, action.Context);
        if (action.Operator is not { IsInitialized: true } written)
            return await Answer(await Operator.Truth(left, action.Context), null, left, right, action);
        return data.@this<global::app.type.item.@bool.@this>.From(await written.Use(async choice =>
        {
            Operator @operator = choice!;
            return await Answer(await @operator.Evaluate(left, right, action.Context), @operator, left, right, action);
        }));
    }

    // A side as the operator is asked of it: the Data its variable names, never a copy, so what the operator opens stays
    // opened, as in an if. A computed value (%now%) is taken as it is now, and a text holding one is rendered, so the
    // failure shows what the operator read.
    private async Task<data.@this> Side(data.@this written, actor.context.@this context)
    {
        var named = await written.Follow(context);
        return named.Item is global::app.type.item.computed ? named.Copy() : await named.Settle();
    }

    // An operator's answer as the assertion's: true and an error as they are; false is the failure, which expected what
    // the operator asked (`>= 0`, `isempty`; true when the step gave no operator).
    private async Task<data.@this<global::app.type.item.@bool.@this>> Answer(data.@this<global::app.type.item.@bool.@this> holds,
        Operator? @operator, data.@this left, data.@this? right, Compare action)
    {
        if (!holds.Success || holds.ToBoolean()) return holds;
        // shown from a copy: what the operator left unopened (`%x% isnot file`) stays so
        var expected = @operator == null ? "true"
            : @operator.IsUnary ? @operator.Value
            : $"{@operator.Value} {await Shown(await Held(right?.Copy()), action.Context)}";
        return action.Context.Error<global::app.type.item.@bool.@this>(await Error(
            expected, await Shown(await left.Copy().Held(), action.Context), action.Message, null, action.Context));
    }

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
            expected, actual, action.Message, "Values should not be equal", action.Context));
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
            action.Message, "Expected truthy value", action.Context));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> IsFalse(IsFalse action)
    {
        var value = await Held(action.Value);
        if (Unread(action.Context, action.Value) is { } unread) return unread;
        if (value == null || !await value.AsBooleanAsync(action.Context))
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure(false, value,
            action.Message, "Expected falsy value", action.Context));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> IsNull(IsNull action)
    {
        var value = await Held(action.Value);
        if (Unread(action.Context, action.Value) is { } unread) return unread;
        if (global::app.type.item.@null.@this.IsNullValue(value))
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure(null, value,
            action.Message, "Expected null", action.Context));
    }

    public async Task<data.@this<global::app.type.item.@bool.@this>> IsNotNull(IsNotNull action)
    {
        var value = await Held(action.Value);
        if (Unread(action.Context, action.Value) is { } unread) return unread;
        if (!global::app.type.item.@null.@this.IsNullValue(value))
            return action.Context.Ok<global::app.type.item.@bool.@this>(true);

        return action.Context.Error<global::app.type.item.@bool.@this>(await Failure("(not null)", null,
            action.Message, "Expected non-null value", action.Context));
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
            action.Message, "Container does not contain value", action.Context));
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
            action.Message, "Container contains value but should not", action.Context));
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
            action.Message, $"Expected {await Shown(a, action.Context)} > {bound}", action.Context));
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
            action.Message, $"Expected {await Shown(a, action.Context)} < {bound}", action.Context));
    }

    // Order through the value's own comparison. A missing operand never orders (NotEqual: the assertion fails with its
    // own message).
    private static async Task<global::app.data.Comparison> Ordered(global::app.type.item.@this? a, global::app.type.item.@this? b,
        actor.context.@this context)
        => a == null || b == null ? global::app.data.Comparison.NotEqual : await a.Compare(b, context);

    // The failure of an assertion of two values, each shown as a diagnostic shows it (a secret masked) in the test's own
    // context.
    private async Task<AssertionError> Failure(object? expected, object? actual, data.@this? message, string? otherwise,
        actor.context.@this context)
        => await Error(await Shown(expected, context), await Shown(actual, context), message, otherwise, context);

    // A failed assertion's error: what it expected and what it got, as they are shown, after the step's own message, else
    // `otherwise` when the step gave none or one that can't be written, whose error is then the failure's cause. A message
    // is only shown, so it writes itself as text for others: its variables filled in, a secret in it masked. The error
    // keeps them all as shown, so a report written elsewhere never fills a template again.
    private async Task<AssertionError> Error(string expected, string actual, data.@this? message, string? otherwise,
        actor.context.@this context)
    {
        var shown = $"Expected: {expected}, Actual: {actual}";
        using var stream = new System.IO.MemoryStream();
        var written = message is { HasValue: true }
            ? await context.App.type.list["text"].kind.Encode(stream, message, context, View.Out) : null;
        var text = written is { Success: true } ? System.Text.Encoding.UTF8.GetString(stream.ToArray()) : otherwise;
        return new AssertionError(string.IsNullOrEmpty(text) ? shown : $"{text} — {shown}", expected, actual, text)
            { list = written?.Error is { } error ? [error] : [] };
    }

    // A compared value as a diagnostic shows it — its own debug face (a raw value taken as its plang value).
    private ValueTask<string> Shown(object? value, actor.context.@this context)
        => global::app.type.item.@this.Create(value, context).Debug(context);
}
