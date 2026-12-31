using Call = global::app.goal.step.action.@this;
using Goal = global::app.goal.@this;

namespace app.module.webserver.type.setup;

/// <summary>
/// One run of a web server's <c>on start</c> goal, and all it made: the app it ran in, whose events and settings are the
/// server's, its routes, and the goals that ran in it. The server holds the one it answers by, and a request the one it
/// came to, from its birth to its end; when the last of them lets it go, its app goes too, and what the goal started on
/// its own with it.
/// </summary>
internal sealed class @this
{
    private readonly object _gate = new();
    private readonly global::app.actor.@this _actor;
    private readonly System.Threading.CancellationToken _life;

    // how many hold it, the server the first
    private int _held = 1;

    // the goals it stands on, each as it was when it ran, the one the server calls first
    private IReadOnlyList<goal.@this> _goal = [];

    /// <summary>A setup of <paramref name="webserver"/>, which <paramref name="actor"/> started, not yet run:
    /// <paramref name="life"/> is the server's.</summary>
    internal @this(webserver.@this webserver, global::app.actor.@this actor, System.Threading.CancellationToken life)
    {
        (Webserver, _actor, _life, Route) = (webserver, actor, life, new(webserver));
        App = new global::app.@this(actor.App.filesystem.root, new global::app.origin.server(actor, life));
        var system = App.actor.list.System.Context;
        App.property.Add("webserver", new global::app.data.@this("webserver", webserver, context: system));
        system.GetModuleStatic("webserver")["setup"] = this;
    }

    /// <summary>The setup <paramref name="context"/> runs in: the <c>on start</c> goal does, and what it started; null for
    /// any other, a page's goal too.</summary>
    internal static @this? Here(global::app.actor.context.@this context)
        => context.App.actor.list.System.Context.GetModuleStatic("webserver").GetValueOrDefault("setup") as @this;

    /// <summary>The server it sets up.</summary>
    internal webserver.@this Webserver { get; }

    /// <summary>The app its goal runs in.</summary>
    internal global::app.@this App { get; }

    /// <summary>The routes its goal added.</summary>
    internal route.list.@this Route { get; }

    /// <summary>Whoever is given it holds it, until they let it go (<see cref="Release"/>); false when nobody does any
    /// more.</summary>
    internal bool Hold()
    {
        lock (_gate)
        {
            if (_held == 0) return false;
            _held++;
            return true;
        }
    }

    /// <summary>One who held it lets it go: the last ends it.</summary>
    internal async System.Threading.Tasks.Task Release()
    {
        lock (_gate)
            if (--_held > 0) return;
        await App.DisposeAsync();
    }

    /// <summary>Runs the goal <paramref name="call"/> calls from <paramref name="caller"/>, as the user of its app, what the
    /// call gives it read in <paramref name="given"/>; and knows from then on which goals ran.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Start(Call call, global::app.actor.context.@this given, Goal caller)
    {
        var goals = _actor.App.goal.list;
        var called = await call.Pick(given, goals, caller);
        var ran = new List<Goal>();
        // one with a step that couldn't be built never starts
        if (called.Success && called.Peek() is Goal picked) Ran(picked);
        var actors = new[] { App.actor.list.User, App.actor.list.System };
        var watch = new List<(global::app.actor.@this Actor, global::app.@event.@this Event)>();
        global::app.data.@this result;
        try
        {
            foreach (var actor in actors)
                watch.Add((actor, await actor.@event.Add(new global::app.@event.code.@this(App.type.list["goal"], "start", global::app.@event.When.before,
                    (item, result, _) =>
                    {
                        if (item is Goal goal) Ran(goal);
                        return System.Threading.Tasks.Task.FromResult(result);
                    }, actor, global::app.@event.code.@this.Always))));
            result = await call.Start(called, given, App.actor.list.User.Context);
        }
        // a request's app would take it in from here
        finally { foreach (var (actor, @event) in watch) actor.@event.Remove(@event); }

        List<Goal> all;
        lock (ran) all = [.. ran];
        _goal = [.. all.Where(goal => goal.Pr is { } pr && goals[pr] != null).Select(goal => new goal.file.@this(goal, goals))];
        if (!result.Success) _goal = [.. _goal, .. await Unreached(all, goals)];
        return result;

        // a goal's file is what changes; the runtime's own goals are no app's
        void Ran(Goal goal)
        {
            while (goal.Parent is { } parent) goal = parent;
            if (goal.App == null || goal.Path == null) return;
            lock (ran)
                if (!ran.Contains(goal)) ran.Add(goal);
        }
    }

    // What the goals that `ran` call, and didn't come to: one of them may be why it failed.
    private async System.Threading.Tasks.Task<IReadOnlyList<goal.@this>> Unreached(List<Goal> ran, global::app.goal.list.@this goals)
    {
        var context = App.actor.list.System.Context;
        var unreached = new List<goal.@this>();
        foreach (var goal in ran.SelectMany(root => root.Child.Items().Prepend(root)))
            foreach (var action in goal.Step.Items().SelectMany(step => step.Code.Items()))
                await foreach (var (name, found) in action.Called(context))
                {
                    if (!found.Success) unreached.Add(new goal.name.@this(name, goal, goals, found.Error!));
                    else if (found.Peek() is Goal { Parent: null, App: not null, Path: not null } other && !ran.Contains(other))
                        unreached.Add(new goal.file.@this(other, goals));
                }
        return unreached;
    }

    /// <summary>Whether a goal it stands on is another than it was; from then on each is as it is now.</summary>
    internal async System.Threading.Tasks.Task<bool> IsChanged()
    {
        var isChanged = false;
        // each is asked, so what runs next has them all as they are
        foreach (var goal in _goal) isChanged |= await goal.IsChanged();
        return isChanged;
    }

    /// <summary>Why the goal the server calls can't be read, as <see cref="IsChanged"/> found it; null when it can.</summary>
    internal global::app.error.@this? Unread => _goal.Count == 0 ? null : _goal[0].Unread;

    /// <summary>It stays, since <paramref name="next"/> failed: it waits for a change in what either stands on.</summary>
    internal void Stay(@this next) => _goal = [.. next._goal, .. _goal.Where(goal => !next._goal.Contains(goal))];

    /// <summary>The app one request runs in, made over its app: its user the caller, nobody while no signature is taken, its
    /// output <paramref name="answer"/>.</summary>
    internal global::app.@this Make(answer.@this answer)
    {
        var app = new global::app.@this(App.filesystem.root, new global::app.origin.request(App.actor.list.User, _life,
            new global::app.actor.role.user(), answer, _actor.App));
        app.property.Add("webserver", new global::app.data.@this("webserver", Webserver, context: app.actor.list.System.Context));
        return app;
    }
}
