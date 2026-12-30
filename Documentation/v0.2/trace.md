# Trace

`Context.Trace` is a per-execution identity used to correlate diagnostic output
(trace JSON files, LLM debug files) with one run of an operation — typically a
build invocation, but conceptually any single PLang execution.

## Ownership

C# owns Trace. It is **not** a PLang variable that scripts hand-roll.

- Owned by `app.actor.context.@this` as the property `Trace`, and made at its first ask.
- One Trace per Context instance. Sub-goal calls share the parent Context, and therefore share its Trace. Another Context (e.g. another actor's) has its own.

The builder reads `%!trace.id%`.

## Shape

```csharp
public sealed class @this    // app.actor.context.trace.@this
{
    public text Id { get; }           // {ticks}_{guid8}
    public datetime Started { get; }  // when its Context was made
}
```

`Id` is sortable + unique:
- The leading ticks are the Context's, so file listings sort by when the run began, not by when the id was first asked for.
- The trailing 8-char guid prevents collisions when two Contexts are made in the same tick.

Example: `639128355356621271_6f1c8e2a`.

## Access from PLang

`%!trace%` is a `!` name the app answers, as `%!call%` and `%!event%` are
([architecture.md](architecture.md#context-variables-lazy)).

In `.goal` source:

```plang
- save %trace% to file '/.build/traces/%!trace.id%/%goal.Name%.json'
```

`%!trace.id%` resolves to `Trace.Id`. Case-insensitive (`%!trace.Id%` works
too).

## Trace file layout

One folder per Context (per build invocation), one file per goal built within
it:

```
.build/
└── traces/
    └── {trace.id}/
        ├── manifest.json           ← list of goal names built in this run
        ├── Start.json              ← per-goal trace JSON
        └── DoStuff.json
```

Each per-goal `<goal>.json` holds `{id, timestamp, goal, subGoals, durationMs}`
(plus a `buildError` block when that goal failed) — identity and timing, **not**
the LLM exchange. To see what the LLM received or returned, use
`--debug.setting={"llm":{...}}` (see [debug.md](debug.md)), not the trace.

The folder layout makes it cheap to delete one build's traces (`rm -rf
.build/traces/{trace.id}/`) and groups everything from one execution together.

## Why on Context, not Debug

Trace files are written by the builder PLang **regardless of whether
`--debug` is on**. Trace identity exists independently of debug. Debug merely
*consumes* it for filename composition.

If you need a runtime diagnostic id (correlating logs to a build), use
`%!trace.id%` — it is the trace-folder name, so the trace files all line up
under one id. For what the LLM actually saw or returned, use
`--debug.setting={"llm":{...}}` (see [debug.md](debug.md)).

## Extension

`Trace.@this` is a class so it can grow. Future fields could include:

- `ParentId` — for distributed/nested trace correlation.
- `Tags` — caller-supplied labels (`{"build": "incremental"}`).
- `Spans` — nested timing entries inside one Trace.

When extending, only add what's used by a real consumer. Trace is a single
source of truth — it should not accumulate fields that nobody reads.
