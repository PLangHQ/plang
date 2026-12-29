using System.Threading.Tasks;
using app.error;
using Operator = global::app.data.Operator;

namespace app.module.assert.code;

/// <summary>
/// plang's own assertion: what an <c>if</c> with these words answers, asked of the operator itself. Each side is read
/// once, and the failure shows what that read gave.
/// </summary>
public class Default : IAssert
{
    public string Name => "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    /// <summary>True, the operator's error, or the failure showing both sides.</summary>
    public async Task<data.@this<global::app.type.item.@bool.@this>> Compare(Compare action)
    {
        // the Data a variable names, never a copy: what the operator opens stays opened, as in an if. Settled, so a text
        // that holds variables is rendered once and the failure shows what the operator read
        var left = await (await action.Left.Follow(action.Context)).Settle();
        var right = action.Right == null ? null : await (await action.Right.Follow(action.Context)).Settle();
        if (action.Operator is not { IsInitialized: true } written)
            return await Answer(await Operator.Truth(left, action.Context), null, left, right, action);
        return data.@this<global::app.type.item.@bool.@this>.From(await written.Use(async choice =>
        {
            Operator @operator = choice!;
            return await Answer(await @operator.Evaluate(left, right, action.Context), @operator, left, right, action);
        }));
    }

    // An operator's answer as the assertion's: true and an error as they are; false is the failure, which expected what
    // the operator asked (`>= 0`, `isempty`; true when the step gave no operator).
    private async Task<data.@this<global::app.type.item.@bool.@this>> Answer(data.@this<global::app.type.item.@bool.@this> holds,
        Operator? @operator, data.@this left, data.@this? right, Compare action)
    {
        if (!holds.Success || holds.ToBoolean()) return holds;
        var expected = @operator == null ? "true"
            : @operator.IsUnary || right == null ? @operator.Value
            : $"{@operator.Value} {await Shown(right, action.Context)}";
        return action.Context.Error<global::app.type.item.@bool.@this>(
            await Failure(expected, await Shown(left, action.Context), action.Message, action.Context));
    }

    // A failed assertion's error: what it expected and what it got, as they are shown, after the step's own message. One
    // that can't be written is left out, and its error is the failure's cause. A message is only shown, so it writes
    // itself as text for others: its variables filled in, a secret in it masked. The error keeps them all as shown, so a
    // report written elsewhere never fills a template again.
    private async Task<AssertionError> Failure(string expected, string actual, data.@this? message, actor.context.@this context)
    {
        var shown = $"Expected: {expected}, Actual: {actual}";
        using var stream = new System.IO.MemoryStream();
        var written = message is { HasValue: true }
            ? await context.App.type.list["text"].kind.Encode(stream, message, context, View.Out) : null;
        var text = written is { Success: true } ? System.Text.Encoding.UTF8.GetString(stream.ToArray()) : null;
        return new AssertionError(string.IsNullOrEmpty(text) ? shown : $"{text} — {shown}", expected, actual, text)
            { list = written?.Error is { } error ? [error] : [] };
    }

    // A side as a diagnostic shows it in the test's own context: its value's own debug face, a secret masked. Read from a
    // copy, so what the operator left unopened (`%x% isnot file`) stays so.
    private async Task<string> Shown(data.@this side, actor.context.@this context)
        => await (await side.Copy().Held()).Debug(context);
}
