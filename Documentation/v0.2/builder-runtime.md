# Builder & Runtime Notes

> Part of the App architecture notes — index in [`good_to_know.md`](good_to_know.md).

How a build answer is judged is in [`build-checks.md`](build-checks.md), how a program runs in [`execution-flow.md`](execution-flow.md).

## Clauses

Error handling, caching and timeouts are not step settings: they are **clauses**, the actions `on.error`, `on.cache` and `on.timeout`, each an `IClause` (`app/module/IClause.cs`). The writer writes a clause after the action it belongs to. When the program is read, the clause is bound on that action's own moments (`action.list.Attach`) and is never started as a step of the chain. A new kind of clause is a module action implementing `IClause`: `Event` answers what runs at a moment, `Bind` adds it. See `architecture.md` "Clauses".

A clause never passes the action's dispatch, so its event asks for itself (`event/clause/this.cs`): before its moment, a variable its options name that was never set stops it, and a new clause gets this with nothing to write. Before a start the missing variable is the answer and the action doesn't run; on a failure it joins that failure's list and the failure stands. After the moment nothing is asked, since what the clause began is ended whatever the action removed. A clause's own failure is recorded on the action's frame, so `%!error%` in the recovery is it. A clause that needs a typed option opens it in its `Begin` and answers the slot when its type refused it (`Duration.Use`, `After.Use`), so nothing runs.

## The order of retry and recovery

`on.error` (`app/module/on/error.cs`) takes a failure its filters match (`Status`, `Key`, `Message`); of several clauses the first that takes it answers.

- `RetryFirst` (the default): the retries run, then the recovery only if every retry failed.
- `GoalFirst` is **fix, then retry**: the recovery runs, then the retries, and the first retry that succeeds is the answer. With no success the recovery's own success stands.
- `Ignore` is the last fallback in both.

A recovery that fails leaves the first error standing; its own error joins that error's `list`.

## Error reporting

A method that can return a result answers its error (`Fail`, `FromError`) with the error's own key, so the caller can tell "not found" from "depth exceeded" or "permission denied". Only where no result can be returned does it throw, an `AppException` carrying its `Error` whole (`bans.md`, the repo `CLAUDE.md`).

## Per-action LLM teaching lives in markdown, not attributes

An action's **shape** (parameters, types, defaults) is declared in C# attributes on its class. Its **prose** (Description, Notes, Examples) is markdown under `os/system/modules/<module>/{module,<action>}.{description,notes,examples}.md`, read from disk at each build.

- Tuning the teaching needs no C# rebuild.
- An action's notes reach the writer only for the steps the decider listed it for. `os/system/builder/llm/Properties.llm` keeps only what holds across actions.
- What holds for a whole module is written once, in `module.<facet>.md`.

Full guide: `os/system/modules/catalog.md`.

## Build(): what an action settles at build time

`IClass.Build()` (`app/module/IClass.cs`) lets a handler look at its own properties while the build runs; `Validate()` judges them first. What it answers is `%!buildData%`, which the next action's `Build()` reads; a failure is refused like any other (`build-checks.md`). `file.read` answers the type of a literal path there, and `variable.set` takes `%!buildData%` as its `Type` when the step wrote none (`write to %x%(json)` writes one, which stays).

A **warning** is not a failure: `action.Warn` writes it to the build's `builder` channel, when there is one, and the build goes on.

## Known limits

- **Retry counts are not bounded.** `on.error`'s `RetryCount` is applied as given, so a huge value taken from outside input makes the action effectively hang. The pause between retries honours cancellation; with no `RetryOver` there is no pause.
- **Negative durations are not checked.** A negative `on.timeout` or `timer.sleep` duration is not refused at build.
