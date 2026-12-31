namespace app.actor.permission;

/// <summary>
/// The actor's consent — <c>actor.Permission.Ask</c>: a question the actor answers itself, y or n. It gives no access
/// (access follows the app: <c>give permission</c>); it is asked where code needs the actor's own yes: build, before it
/// creates a new app.
/// </summary>
public sealed class @this
{
    /// <summary>
    /// Asks this actor's consent to <paramref name="question"/> — the one consent door. <c>y</c> is Ok; <c>n</c>, no
    /// answer, or nobody able to answer (a closed, non-interactive input: the channel failure is the denial's cause) is
    /// PermissionDenied, carrying the question, and so is an answer that is a secret. An ask that suspends the goal is the
    /// answer as it is; any other failed ask surfaces as itself; any other answer asks again, saying why.
    /// </summary>
    public async Task<global::app.data.@this> Ask(global::app.type.item.text.@this question, global::app.actor.context.@this context)
    {
        // Loop, not recursion: a channel that keeps returning garbage would grow the async state machine
        // without bound under recursion.
        var prefix = "";
        // Asked of the actor's own input itself — the question written on its output, the answer read off its input —
        // never through output.ask or the input's ask event: nothing a step can set (%!ask.answer%) or bind (on ask)
        // answers for the actor. A consent can be watched on the output, never answered but by the actor's input.
        if (context.Actor.Channel.Get(global::app.channel.list.@this.Input) is not { } input)
            return context.Error(new global::app.error.PermissionDenied(question));
        while (true)
        {
            global::app.data.@this asked;
            try
            {
                asked = await input.Ask(new global::app.module.output.ask(context)
                {
                    Question = new global::app.data.@this<global::app.type.item.text.@this>("",
                        new global::app.type.item.text.@this(prefix + question, question.Type), context: context),
                }, context.CancellationToken);
            }
            // an input that couldn't answer (cancelled, its stream closed or its transport broken, or one that says so):
            // nobody answered, so no
            catch (System.Exception ex) when (ex is OperationCanceledException or IOException or ObjectDisposedException
                                              || ex is global::app.error.AppException { Error.Unanswered: true })
            {
                return context.Error(new global::app.error.PermissionDenied(question) { list = [global::app.error.@this.FromException(ex)] });
            }
            // anything else is a bug inside the ask, never a "no": it answers as itself
            catch (System.Exception ex) when (ex is not (OutOfMemoryException or StackOverflowException))
            {
                return context.Error(global::app.error.@this.FromException(ex));
            }
            // decided before the exit check, which would otherwise hand the failed ask back as itself
            if (!asked.Success && asked.Error!.Unanswered)
                return context.Error(new global::app.error.PermissionDenied(question) { list = [asked.Error] });
            if (asked.ShouldExit() || !asked.Success) return asked;

            // an answered ask is the user's answer itself — its text; null is none, as from a goal that returns nothing
            var said = await asked.Value();
            string? answer;
            try { answer = said is { IsNull: false } ? (await said.Letters(context)).Trim() : null; }
            // a secret doesn't say what it holds, so it is no yes, and it is never shown
            catch (global::app.error.AppException ex)
            {
                return context.Error(new global::app.error.PermissionDenied(question) { list = [ex.Error] });
            }
            switch (answer)
            {
                case "y": return context.Ok();
                case "n" or null or "": return context.Error(new global::app.error.PermissionDenied(question));
                default:
                    prefix = $"Invalid answer '{answer}'. ";
                    continue;
            }
        }
    }
}
