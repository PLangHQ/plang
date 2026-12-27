using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests;

/// <summary>
/// Test ergonomics for <see cref="global::app.data.@this"/> result assertions.
/// <c>Assert.That(result.Success).IsTrue()</c> reports only "expected true,
/// found false" — useless when a handler failed. <c>await result.IsSuccess()</c>
/// surfaces <c>Error.Key</c> + <c>Error.Message</c> in the failure text so the
/// root cause is visible without a debugger or a Console probe.
/// </summary>
public static class DataAssertions
{
    /// <summary>Assert the Data succeeded; on failure show the error key + message, and the stack of the exception it
    /// holds, so an exception caught into an error names its line.</summary>
    public static async Task IsSuccess(this global::app.data.@this data)
    {
        var stack = data.Error?.Exception is { } ex ? $"\n{ex.GetType().Name}: {ex.StackTrace}" : "";
        await Assert.That(data.Success).IsTrue()
            .Because($"Data failed: [{data.Error?.Key}] {data.Error?.Message}{stack}");
    }

    /// <summary>Whether the path gate's answer is a yes: <c>Authorize</c> answers the path the app may act on.</summary>
    public static bool IsYes(this global::app.data.@this answer)
        => answer.Success && !answer.Exits && answer.Peek() is global::app.type.item.path.@this;

    /// <summary>Assert the path gate's answer is a yes. On failure show what it handed back instead: a refusal's error, or
    /// a question that waits for its answer.</summary>
    public static async Task IsAllowed(this global::app.data.@this? answer)
    {
        await Assert.That(answer != null && answer.IsYes()).IsTrue()
            .Because($"the gate answered: [{answer?.Error?.Key}] {answer?.Error?.Message ?? (answer?.Exits == true ? "a question that waits" : "not a yes")}");
    }

    /// <summary>Assert the Data failed; on failure show the value that leaked through.</summary>
    public static async Task IsFailure(this global::app.data.@this data)
    {
        await Assert.That(data.Success).IsFalse()
            .Because($"Expected failure but Data succeeded with value: {data.Peek()}");
    }
}
