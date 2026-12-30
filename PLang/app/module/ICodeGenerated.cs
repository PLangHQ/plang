using app.actor.context;
using app.error;
using ActionType = app.goal.step.action.@this;

namespace app.module;

/// <summary>
/// Implemented by generated partial handler classes. A handler instance is the
/// per-execution home, built fresh for each action run.
///
///   Resolve — validate + decode the .pr parameters and construct a fresh, fully
///     populated handler instance (its private constructor takes every parameter). Called on
///     the catalog element's kept handler, which never runs; returns the ready instance (or an error).
///   Attach  — set the markers on THIS instance (Context / Action / Step / Static / [Code]
///     provider, the app's from its start). Called by Resolve, and directly on prebound (inline
///     C#-composed) handlers whose params are already set. The build binds through it, so it looks
///     up nothing a step registers while the app runs.
///   Start — find what exists only at run (the Channel; a missing one fails the run), then start
///     the handler's typed Start(). What it throws is the action's Dispatch's to catch. Generated
///     handlers implement it explicitly, beside their own Start().
///
/// All handlers must implement this interface — App requires it (no fallback path).
/// </summary>
public interface ICodeGenerated
{
    // Generated handlers override Resolve/Attach with the full param-resolution + marker
    // wiring. The defaults here serve hand-written handlers (test doubles) that carry no
    // .pr parameters: Resolve just Attaches and hands back this instance.
    async Task<(ICodeGenerated? Handler, global::app.error.@this? Error)> Resolve(ActionType action, actor.context.@this context)
    {
        var err = await Attach(action, context);
        return err != null ? (null, err) : (this, null);
    }

    Task<global::app.error.@this?> Attach(ActionType? action, actor.context.@this context) => Task.FromResult<global::app.error.@this?>(null);

    Task<data.@this> Start();

    /// <summary>What the class's options are, in the order it declares them, each made with its type, default and marks:
    /// a new list at each ask, which the module's action keeps. A handler written by hand has none.</summary>
    global::app.type.property.list.@this Property => new();

    /// <summary>
    /// Per-property snapshot of pr-side and final-resolved values.
    /// Called from the call-stack catch block so the resulting Error carries
    /// enough context to diagnose "param X arrived as Y" without re-running.
    /// Default (no parameter properties) returns an empty list.
    /// </summary>
    List<ParamSnapshot> SnapshotParams() => new();
}
