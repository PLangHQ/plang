using app.type;
using app.Utils;
using app.data;
using Verb = global::app.type.item.path.verb;

namespace app.type.item.path;

/// <summary>
/// The path gate: every path verb asks whether the app may act on the path before any I/O. The path is judged where the
/// OS lands for it (its <see cref="Location"/>: each link on the way followed), against the filesystem's folders, each
/// landed once and kept: in the app's own folder (its stores' folder excepted) it may, every verb; in the os folder it may
/// read and run; anywhere else the permission module answers — a permission this app was given by the app the path is in,
/// or PermissionDenied. Whatever the actor. An event of the app's may see the check, ask for a permission, have the check
/// tried again, and refuse; it never turns a no into a yes.
/// </summary>
public partial class @this
{
    /// <summary>The app may <paramref name="verb"/> this path: in its own folder it may; else a permission it was given.
    /// <paramref name="named"/>: the asking step names this path itself — written in the step, no %ref%, nothing its
    /// caller gave — and then a step of a goal that ships with plang (under the os folder, <c>/system/</c>) is trusted by
    /// its origin. The trust is the asking step's own goal's, never a goal further up the call: a user goal an os goal
    /// calls stays the user's, and a path an os goal was handed (a parameter, a variable) is judged as any other.
    /// <para>Answers the place that was judged, for the asker to open (<c>Use</c>) and act on, and on nothing else; or the
    /// answer to hand back whole: a refusal, or a question that waits for its answer.</para></summary>
    // where the OS lands for this path when it opens it, worked out once for the whole call (a link can change between
    // calls)
    public Task<data.@this> Authorize(Verb verb, actor.context.@this context, bool named = false)
        => Authorize(verb, Location(context.Filesystem), context, named);

    /// <summary>The app may <paramref name="verb"/> this path where the OS acts for it, <paramref name="place"/> — the
    /// door's own fact: where an open lands (<see cref="Location"/>), or the entry an unlink or a rename acts on
    /// (<see cref="Spot"/>). The permission asked for is on that place; one that lands nowhere the gate can tell (null)
    /// is refused. Answers the place, or the answer to hand back.</summary>
    private protected virtual async Task<data.@this> Authorize(Verb verb, @this? place, actor.context.@this context, bool named = false)
    {
        if (place is null) return context.Error(Loop);
        if (place.Standing(verb, context.Filesystem)) return context.Ok<@this>(place);

        // An app's stores — any app's, where its identities' keys are kept — are plang's alone: refused before any trust
        // or permission, and never asked for
        if (place.IsStore(context.Filesystem)) return context.Error(new global::app.error.StoreDenied(place, verb));

        // What ships with plang is trusted for what it names itself
        if (named && AskedByOs(context)) return context.Ok<@this>(place);

        // the check is an action, so the app's events run around it: they may ask for a permission and have the check tried
        // again, and what they leave it answering can only refuse
        var answer = await new global::app.goal.step.action.composed.@this(Check(), context).Start(context);
        if (!answer.Success || answer.Exits) return answer;

        // what opens the place is the permission module's own answer, asked here with no action started, so no event
        // stands in for it: a permission this app was given by the app the path is in, the one just asked for included
        var (permission, missing) = context.App.Code.Get<global::app.module.permission.code.IPermission>();
        if (permission is null) return context.Error(missing!);
        var given = await permission.Check(Check());
        return given.Success && !given.Exits ? context.Ok<@this>(place) : given;

        // the question, on the place and the verb the gate itself holds; each ask its own
        global::app.module.permission.check Check() => new(context)
        {
            Path = context.Ok(place),
            Verb = context.Ok(new global::app.type.item.choice.@this<Verb>(verb, context.App.type.list[typeof(global::app.type.item.choice.@this<Verb>)])),
        };
    }

    /// <summary>Whether the app may <paramref name="verb"/> this place with no permission asked, whatever the actor: never
    /// in an app's stores; else in its own folder, every verb, the os folder too when it lies inside (a dev checkout, the
    /// builder writing os .pr files); the os folder anywhere else, read and run. Asked of a place — a path's
    /// <see cref="Location"/>.</summary>
    internal virtual bool Standing(Verb verb, file.filesystem.@this filesystem)
        => !IsStore(filesystem)
           && (IsUnder(filesystem.root).Value || IsUnder(filesystem.os).Value && verb is Verb.read or Verb.execute);

    /// <summary>In an app's stores, where its stores and its identities' keys are kept — any app's, the asker's, its
    /// maker's, a sub app's, a sibling's or the os's — as the app whose <paramref name="filesystem"/> it is sees it. A
    /// path of a scheme that holds no app's folder (a URL) is in none.</summary>
    internal virtual bool IsStore(file.filesystem.@this filesystem) => false;

    // The running app's anchors: the only variables a goal that ships with plang may hold in what it names itself and
    // still be trusted — each a fact no caller can set (pinned). Every other variable, any other %!…% included
    // (settings are the asker's view, %!data% what the caller's steps left, a goal sets its own %!x%), is the caller's.
    private static readonly HashSet<string> Anchors = new(StringComparer.OrdinalIgnoreCase)
    {
        "%!app.filesystem.root%",
        "%!app.filesystem.os%",
    };

    /// <summary>A variable a step may hold and still name what it starts itself: one of the running app's anchors.</summary>
    internal static bool IsAnchor(global::app.type.item.variable.@this variable) => Anchors.Contains(variable.Text);

    /// <summary>The step asking runs in a goal under the runtime's os folder — what ships with plang. Its own goal (the
    /// call frame running the step), never one further up. A start trusted so takes nothing of the actor's settings
    /// that changes what runs (the terminal's environment).</summary>
    internal static bool AskedByOs(actor.context.@this context)
        => context.call.Goal?.Folder is { } folder && folder.Location(context.Filesystem) is { } place
           && place.IsUnder(context.Filesystem.os).Value;

    /// <summary>Where the gate finds this path, read in <paramref name="filesystem"/>: the place the OS opens for it — the
    /// path itself, unless a scheme reads it otherwise (a file: each link on the way followed). Null when it lands
    /// nowhere the gate can tell (a file: its links loop, or run past 40) — every door refuses it (<see cref="Loop"/>).</summary>
    internal virtual @this? Location(file.filesystem.@this filesystem) => this;

    /// <summary>Where the gate finds this path's entry itself, read in <paramref name="filesystem"/>: the place an unlink
    /// or a rename acts on — the path itself, unless a scheme reads it otherwise (a file: its folder's landing, and its own
    /// name, never followed). Null when its folder lands nowhere the gate can tell.</summary>
    internal virtual @this? Spot(file.filesystem.@this filesystem) => this;

    /// <summary>What the gate refuses this path with when it lands nowhere it can tell.</summary>
    internal global::app.error.@this Loop
        => new($"{Absolute} leads through links that loop or run past 40 — where it lands can't be told, so it is refused", "LinkLoop", 403);
}
