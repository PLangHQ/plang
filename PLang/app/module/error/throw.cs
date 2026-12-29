using app.error;
using List = global::app.type.item.list.@this;

namespace app.module.error;

[Action("throw", Cacheable = false)]
public partial class Throw : IContext
{
    /// <summary>
    /// Human-readable message — a quoted string literal: <c>- throw "checkout failed"</c>.
    /// The builder routes a bare literal here; <see cref="Data"/> takes the variables.
    /// </summary>
    public partial data.@this<global::app.type.item.text.@this>? Message { get; init; }

    /// <summary>
    /// Typed value(s) attached to the error — variables: <c>- throw %order%, %item%</c>.
    /// Stored on the error as a plang <c>list</c> (1..N), navigable via <c>%!error.data%</c>.
    /// A single thrown existing error re-raises intact (Key/Message/Status/chain kept).
    /// </summary>
    public partial data.@this? Data { get; init; }

    /// <summary>The error's status — <c>throw "x", status 404</c>: made from its code, its text the code's standard
    /// reason. Default: 400.</summary>
    [Default(400)]
    public partial data.@this<global::app.type.item.status.@this> Status { get; init; }

    [Default("error")]
    public partial data.@this<global::app.type.item.text.@this> Key { get; init; }

    /// <summary>The errors that caused this one — <c>- throw "x", cause %errors%</c>. The thrown error holds them whole
    /// as its causes (its <c>list</c>): the same errors, not copies. An item that is not an error is refused. A
    /// re-raise (<c>throw %!error%</c>) keeps its own causes.</summary>
    public partial data.@this<global::app.type.item.list.@this<global::app.error.@this>>? Cause { get; init; }

    /// <summary>How the programmer fixes it — <c>- throw %!error%, fix suggestion %fix%</c>. A re-raised
    /// error keeps its identity and gains the suggestion; a new error is born with it.</summary>
    public partial data.@this<global::app.type.item.text.@this>? FixSuggestion { get; init; }

    public async Task<data.@this> Start()
    {
        // An error is a point-in-time capture (like the callstack snapshot), so the
        // attached values bind at throw, not at display.
        global::app.type.item.@this? thrown = Data == null ? null : await Data.Value();
        if (Data is { Success: false }) return Data;
        // A fix left out, or empty, is none — asked through its truthiness, so an error thrown without a
        // fix gets none rather than "".
        string? fix = await Read(FixSuggestion) is { } suggestion && suggestion.IsTruthy() ? await Shown(suggestion) : null;

        // Re-raise: `- throw %!error%` hands an existing error straight through rather
        // than wrapping it as a new error's payload. A first-class, intended pattern.
        if (thrown is global::app.error.@this existing)
        {
            if (fix != null) existing.FixSuggestion = fix;
            return Error(existing);
        }

        // `- throw %!error%` lands the error in the (text) Message slot, not Data. Re-raise
        // it from there too — resolve Message as the apex value (NOT text, which would choke
        // coercing the error object) and hand the existing error straight through.
        var message = await Read(Message);
        if (message is global::app.error.@this error)
        {
            if (fix != null) error.FixSuggestion = fix;
            return Error(error);
        }

        // Key carries its own [Default] — the unset case is answered there, once, where the
        // builder can also read it. A second fallback here would be the default stored twice.
        string key = (await Key.Value())!.Clr<string>()!;
        var status = (await Status.Value())!;
        string text = await Shown(message);

        // Normalize the attached values to a list so 1..N is uniform: an already-list
        // value rides as-is, a single value wraps as a list of one. The error never
        // sees a bare value, and never a stringified one.
        global::app.data.@this<List>? attached = null;
        if (Data != null)
        {
            List list = thrown as List ?? new List(new[] { Data }, Context.App.type.list["list"]);
            attached = Context.Ok<List>(list);
        }

        // The errors that caused this one are held whole as its causes — the same errors, never rebuilt from their
        // messages. A cause list holds errors only: anything else is refused, naming what it is.
        var causes = new List<global::app.error.@this>();
        if (Cause != null && await Cause.Value() is { } errors)
        {
            var at = 0;
            foreach (var (_, row) in errors.EnumerateItems(Context))
            {
                if (row.Peek() is not global::app.error.@this cause)
                    return Error(new global::app.error.ActionError(
                        $"a cause is an error: item {at} is a {row.Peek()?.Type.Name ?? "null"}, not an error", "CauseNotAnError", 400));
                causes.Add(cause);
                at++;
            }
        }

        return Error(new ServiceError(text, key, status) { Data = attached, FixSuggestion = fix, list = causes });
    }

    // What an option the error shows holds, as the value it is: a text with a secret in it is no plain text, and an error
    // none at all. One that holds nothing is its setting.
    private async Task<global::app.type.item.@this?> Read(data.@this<global::app.type.item.text.@this> option)
        => await option.Value<global::app.type.item.@this>() is { IsNull: false } value ? value : await option.Value();

    // What the error says is only shown, so a value writes itself as text for others: a secret in it is masked.
    private async Task<string> Shown(global::app.type.item.@this? value)
    {
        if (value == null) return "";
        using var stream = new System.IO.MemoryStream();
        var written = await Context.App.type.list["text"].kind.Encode(stream, Context.Ok(value), Context, View.Out);
        if (!written.Success) throw new AppException(written.Error!);
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }
}
