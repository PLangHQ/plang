namespace app.error;

/// <summary>
/// The answer when something may not be done: the gate refusing a path verb outside the app's own folder
/// (<c>%!error.path%</c>, <c>%!error.verb%</c>), or the actor saying no to a consent it was asked
/// (<c>%!error.question%</c>).
/// </summary>
public class PermissionDenied : Error
{
    /// <summary>The path the gate refused; null for a consent said no to.</summary>
    [global::app.LlmBuilder]
    public global::app.type.item.path.@this? Path { get; }

    /// <summary>What was asked to be done to <see cref="Path"/>; null for a consent said no to.</summary>
    [global::app.LlmBuilder]
    public global::app.type.item.path.verb? Verb { get; }

    /// <summary>The question the actor said no to; null for the gate's refusal.</summary>
    [global::app.LlmBuilder]
    public global::app.type.item.text.@this? Question { get; }

    /// <summary>The gate's refusal: this app was given no access to <paramref name="verb"/> <paramref name="path"/>. One
    /// nobody is asked for says why (<see cref="global::app.type.item.path.@this.Unasked"/>).</summary>
    public PermissionDenied(global::app.type.item.path.@this path, global::app.type.item.path.verb verb)
        : this(path, verb, $"Permission denied: {verb} {path.Absolute}" + (path.Unasked is { } why ? $": {why}" : ""))
    {
    }

    /// <summary>The gate's refusal of <paramref name="verb"/> <paramref name="path"/>, saying why in <paramref name="message"/>.</summary>
    protected PermissionDenied(global::app.type.item.path.@this path, global::app.type.item.path.verb verb, string message)
        : base(message, "PermissionDenied", 403)
    {
        Path = path;
        Verb = verb;
    }

    /// <summary>The actor said no to <paramref name="question"/>, or nobody could answer it.</summary>
    public PermissionDenied(global::app.type.item.text.@this question)
        : base($"Permission denied: {question}", "PermissionDenied", 403)
    {
        Question = question;
    }

    /// <summary>Asks <paramref name="permission"/> for what was refused: the gate's refusal asks for its path and verb;
    /// a consent said no to asks for nothing, and answers itself, as does a path nobody is asked for
    /// (<see cref="global::app.type.item.path.@this.Unasked"/>). The question shows the folder the asking app is in too, so
    /// an app in a folder that isn't legible asks for nothing either: it is refused the same, saying so.</summary>
    internal virtual async System.Threading.Tasks.Task<global::app.data.@this> Request(
        global::app.module.permission.code.IPermission permission, global::app.actor.context.@this context)
    {
        if (Path is not { Unasked: null } path || Verb is not { } verb) return context.Error(this);
        if (!context.App.filesystem.root.Full.IsLegible)
            return context.Error(new PermissionDenied(path, verb, $"Permission denied: {verb} {path.Absolute}: nobody is asked for an app"
                + " in a folder whose path holds a \" or a character that changes how the text around it shows"));
        return await permission.Request(context.Ok(path),
            context.Ok(new global::app.type.item.choice.@this<global::app.type.item.path.verb>(verb,
                context.App.type.list[typeof(global::app.type.item.choice.@this<global::app.type.item.path.verb>)])), context);
    }
}
