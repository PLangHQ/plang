# option-read

An option that the step gave and that can't be read stops the step, at the moment the action reads it. No action has to check for it.

**Status:** a plan, nothing built (2026-12-26). Ingi has said yes to it as a small branch of its own, after `schema`. The trial behind it: `.bot/schema/codeanalyzer/v15/trial-read-throws.md`. Everything counted here is counted on `schema` and is counted again when the branch starts.

## Why

```plang
- start timer %user.timer%
```

`%user%` has no `timer`. The variable gives its error, the error is left on the option, and the option's read answers nothing. That looks the same as a step that named no timer, so the timer is called "default" and the program goes on. About 30 options do this today, each in its own action: `call X in parallel=%p%` runs in sequence, `on error ignore=%t%` ignores.

It was fixed one action at a time on `cleanup-errors`, `never-set` and `schema`, and each new action can forget it again. Ingi: "Why would you need to fix it in more the one place, isn't it the variable that gives the error?"

## What the developer sees

| `start timer %user.timer%` | |
|---|---|
| `%user%` has no `timer`, and no schema says it may | the step stops with the variable's error |
| `timer` is there and empty, or a schema has it and it wasn't sent | "default", as when the step names none |
| `timer` is "work" | "work" |

| `call Report in parallel=%p%`, `%p%` is "banana" | the step stops: "banana" is no bool |
|---|---|
| `on error status=%s%, …`, `%s%` can't be read | the step's own error stands, and why the clause couldn't be read is in its list |
| `if variable %user.timer% exists`, `set default %user.timer% to "work"` | as today: they ask, so nothing stops |

## How it works

**The type.** `data.option<T>` is a `data<T>` that an action was given by a step or a setting. A failed read ends in `data.Fail(error)`, whatever the value's type. On an option, `Fail` keeps the error as today and then throws it (`AppException`). The action's dispatch already answers a thrown plang error whole (`goal/step/action/this.cs:368`).

**Who makes it.** Only the generated code, where it makes an action's options today (`PLang.Generators/Emission/Property/Data/this.cs:169`, and `:177` for a setting's). It still reads nothing. An option nobody gave stays what it is today, and so does an action that C# puts together itself.

**Who reads it.** The action, as before: `await Name.Value()`, `await Name.Clr<string>("default")`. An action's property is still declared `data<T>`.

**Who asks without stopping.** Whoever checks a step instead of running it uses `Given()`, which exists: it answers the option, and the option's `Success` says whether it could be read. The option knows nothing of a build.

**Why not `data<T>` itself.** Tried: a `data<T>` is also what holds the reason when a conversion fails, and code goes on from there. About 50 C# tests went red, and http showed the secret in a url, because the line that puts `****` in its place was skipped.

**Why not quiet while building.** Tried both ways. Quiet in the whole build leaves the builder's own steps silent, and the builder is a plang program. Quiet only where steps are checked broke a kept step that the build opens again.

## What the locked core gets

| New | Ingi |
|---|---|
| `data.option<T>` | yes, 2026-12-26: "Yes on . option" |
| `virtual` on `data.Fail` | the type can't work without it. Shown to him with the code; named here so the re-pin says it |

Nothing else. If the coder finds that more is needed on `data`, it comes back first.

## The stages

**1. The type, and those who ask quietly.** The first test is that a step naming a variable nobody has set yet still builds. Then the places the trial found, each fixed at its owner:

| Place | What holds |
|---|---|
| the generated `Check` and `Parse` | they gather every problem, so they ask with `Given()`. "Rebuild the goal" (`Stale`) is still what an old `.pr` answers, and a kept step is still opened again |
| an action's own `Validate` and `Build` | the same. `on.error` reads three options there |
| a clause's options (`on.timeout`, `on.cache`, `on.error`'s filters) | the step's own `on error` still takes a refused clause. When the action has failed, the clause's trouble is one more error in that failure's list, as a missing variable is today (`event/clause/this.cs`) |
| `on.cache`'s key | it still says in its own words that the key can't be read, with the reason in its list |

**2. The reads that don't read.** `ToBooleanAsync` asks whether the raw value is something, and never makes it the option's type, so "abc" is a yes. The 12 lines that ask an option that way read its value: `error/throw`, `file/read`, `goal/call`, `loop/foreach`, `on/error` (2), `output/ask`, `variable/set` (2), `llm/code/OpenAi` (3). `timer/end` looks with `Peek()` and reads instead.

**3. Read before acting.** A step that stops halfway has done half its work. Each action in the second table of `.bot/schema/coder/v1/late-options.md` reads all its options before it starts anything: `terminal.open`, `llm.query`, `output.ask`, `http.request`, `http.upload`, `http.download`, `on.error`, `on.cache`, `module.add`, `snapshot.resume`, `loop.foreach`, `list.add`.

## What goes

- Each check of an option's `Success` after its read: `archive` (6), `http` (2), `output.ask`, `variable.set` (2), and the ones the count finds.
- `Name == null ? … :` in every file the branch touches. An option is never null.
- `Refusal(given)` in the action's dispatch, which looks for an unreadable option after a C# fault, if nothing reaches it any more.

## Tests

Each plang test is in words, built by the builder, at the path of what it tests.

| # | Step | Expected | Kind |
|---|---|---|---|
| 1 | a goal whose steps name a variable a later goal sets | builds | plang |
| 2 | `start timer %user.timer%`: not there; empty; "work" | stops, naming `%user.timer%`; "default"; "work" | plang |
| 3 | `call X in parallel=%p%`, `foreach … in parallel=%p%`, `on error ignore=%t%`, "banana" in each | each stops, saying what can't be a bool | plang |
| 4 | `on error status=%s%` with an `%s%` that can't be read, and a step that fails | the step's own error, the clause's in its list | plang |
| 5 | a step with `timeout after %t%`, "soon", and its own `on error` | the `on error` takes it | plang |
| 6 | `if … exists`, `set default`, `is empty` on the same variables | as today | plang |
| 7 | the builder's own step with an option that can't be read, while it builds | stops | C# |
| 8 | an old `.pr` with an option of another type | "rebuild the goal", as today | C# |
| 9 | an http error on a url with a secret | shows `****` | C# |
| 10 | every option of every action, given something its type can't read | the step stops with that error, or the row says why not. Walked over the catalog, so a new action is in it from its first day | C# |
| 11 | each action of stage 3, its last option unreadable | nothing was started: no process, no request, no question to the person | C# |
| 12 | what stops and what the app does where no action is around: its start, an event, a task in the background | the error is said; the app doesn't end in silence | C# |

Row 10 is the one that keeps the fault from coming back. Row 12 is what the trial couldn't answer.

## Cost

A step that works throws nothing. The one that fails by the throw took 7.8 KB in the trial, beside 15.6 KB for one that goes on and fails later. A loop where every row fails is no reason against it (Ingi: "some just program badly, we can never prevent that").

## Decided

| # | Decision | Whose |
|---|---|---|
| 1 | The generated code never reads an option. The action reads it when it needs it, and the error belongs there | Ingi: "very important because plang is lazy and should only read when needed" |
| 2 | The read stops the step, by an exception | Ingi: "Yes let's do this" |
| 3 | A type of its own, `data.option<T>` | Ingi, after the trial |
| 4 | Whoever checks a step asks quietly; the option doesn't ask whether it's in a build | the architect, on the trial of Ingi's idea |
| 5 | `ToBooleanAsync` on an option becomes a read of its value (corrects what the architect first told Ingi) | the architect, on the trial |
