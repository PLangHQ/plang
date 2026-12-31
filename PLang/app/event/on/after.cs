namespace app.@event.on;

/// <summary>
/// What starts after a moment: every event, whatever the others answer — what ran can't be cancelled. An event that
/// fails makes the result its error, and the ones after it start on that; so does one whose return goes on out of the
/// event's goal (a redirect's), and an error it leaves behind goes to the <c>error</c> channel. Any other success says nothing; the result passes on as is.
/// </summary>
public sealed class after : side
{
    /// <summary>A moment's after: it takes events.</summary>
    internal after(@this on) : base(on) { }

    private after() : base(null) { }

    /// <summary>The after of the shared empty moments: closed, it never holds an event.</summary>
    internal static readonly after None = new();

    internal override When When => When.after;

    /// <summary>Starts each event, in the order bound, for <paramref name="item"/> on <paramref name="result"/> as it
    /// stands; answers the result. With nothing bound it answers <paramref name="result"/> as is, nothing made.</summary>
    public System.Threading.Tasks.ValueTask<global::app.data.@this> Start(global::app.type.item.@this item,
        global::app.data.@this result, global::app.actor.context.@this context)
    {
        var events = Events;
        return events.Length == 0 ? new(result) : Run(events, item, result, context);
    }

    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Run(global::app.@event.@this[] events,
        global::app.type.item.@this item, global::app.data.@this result, global::app.actor.context.@this context)
    {
        foreach (var @event in await Running(events, context))
        {
            using var run = context.Enter(@event);
            if (run == null) continue;
            var answer = await @event.Start(item, result, context);
            // the failure a return leaves behind has nobody else to tell it
            if (answer.Returned && !result.Success) await context.Actor!.Channel.Report(result);
            if (!answer.Success || answer.Returned) result = answer;
        }
        return result;
    }
}
