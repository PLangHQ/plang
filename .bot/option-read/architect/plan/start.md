# option-read

An option that the step gave and that can't be read stops the step, at the moment the action reads it. No action has to check for it.

**Status:** ready to build, 2026-12-28, on runtime2 d26355f4e. Corrected the same day on planghost after a reading against the code (decisions 11 to 21). Ingi said yes to the branch on 2026-12-26, and to building it on planghost on 2026-12-28 ("sure on the option-read"). The trial behind it: `.bot/schema/codeanalyzer/v15/trial-read-throws.md`. The places below were found again by reading runtime2 on 2026-12-28. The coder counts once more before changing them.

## How it is worked

In two parts on planghost, since every action's options go through what part 1 makes. The coder works in an open session, and the architect there talks to it directly:

| Part | What | Review |
|---|---|---|
| 1 | stage 1: the type, and those who ask quietly | codeanalyzer. The architect reads it whole before part 2 starts |
| 2 | stages 2 and 3 | codeanalyzer, security, docs |

Tests first. Which are red before the change and which are guards stands under Tests. The builder builds the plang tests. The coder's full run comes once, on the last commit of each part. The llm tests run live at the architect's gate before the merge. The architect merges.

## Why

```plang
- start timer %user.timer%
```

`%user%` has no `timer`. The variable gives its error, the error is left on the option, and the option's read answers nothing. That looks the same as a step that named no timer, so the timer is called "default" and the program goes on. About 30 options do this today, each in its own action: `call X in parallel=%p%` runs in sequence, `on error ignore=%t%` ignores.

It was fixed one action at a time on `cleanup-errors`, `never-set` and `schema`, and each new action can forget it again. Ingi: "Why would you need to fix it in more the one place, isn't it the variable that gives the error?"

## What the developer sees

| Step | What happens |
|---|---|
| `start timer %user.timer%`, `%user%` has no `timer`, and no schema says it may | the step stops with the variable's error |
| the same, `timer` is there and holds nothing (null), or a schema has it and it wasn't sent | "default", as when the step names none. A `""` is a text, and names the timer `""` as today |
| the same, `timer` is "work" | "work" |
| `call Report in parallel=%p%`, `%p%` is "banana" | the step stops: "banana" is no bool |
| `on error status=%s%, …`, `%s%` can't be read | the step's own error stands, and why the clause couldn't be read is in its list |
| `if variable %user.timer% exists`, `set default %user.timer% to "work"` | as today: they ask, so nothing stops |

## How it works

**The type.** `data.option<T>` is a `data<T>` that an action was given by a step or a setting. A failed read ends in `data.Fail(error)` (`PLang/app/data/this.Result.cs:53`), whatever the value's type. On an option, `Fail` keeps the error as today and then throws it (`AppException`). The action's dispatch already answers a thrown plang error whole (`PLang/app/goal/step/action/this.cs:383`).

**Who makes it.** Only the generated code, where it makes an action's options today (`PLang.Generators/Emission/Property/Data/this.cs:169`, and `:177` for a setting's). It still reads nothing. It is the same binding as today's typed face: it shares the value, what it carries and its result. An option nobody gave stays what it is today, and so does an action that C# puts together itself.

**Who reads it.** The action, as before: `await Name.Value()`, `await Name.Clr<string>("default")`, `Name.Use(…)`. An action's property is still declared `data<T>`.

**Who asks without stopping.** Whoever checks a step instead of running it uses `Given()`: it answers the option, and the option's `Success` says whether it could be read. `data<T>.Given()` reads the value itself (`PLang/app/data/this.cs:847`), so the option overrides it, takes its own stop there and keeps the error. The option knows nothing of a build.

**Every read stops, not only the first.** A `data` that has failed answers nothing when it is read again, and doesn't call `Fail` (`PLang/app/data/this.cs:374`). So the read of a failed `data` goes through `Fail` again, with the error it holds, before it answers nothing; the same in `Held()` (`:695`), which answers what a failed `data` holds without going through `Value()`. On a plain `data` the error is already there, so it answers as today. On an option it throws, whichever way it is read, `Clr("default")` too. Every action's first run needs this. `Stale` judges the step's literals quietly on the same handler that then runs (`PLang/app/goal/step/action/this.cs:379`), and leaves the error on the option. `set %!llm.setting.temperature% = "warm"` is such a value. A module's setting keeps it unjudged (`PLang/app/type/item/setting/module/this.cs:38`) and `llm.query` takes no temperature for none given (`llm/code/OpenAi.cs:149`), so the first run would go on without it and the second would stop.

```csharp
// data.Value(), PLang/app/data/this.cs:374
if (Error is { } error) { Fail(error); return Empty; }
// data.Held(), :695
if (Error is { } error) { Fail(error); return Peek(); }
```

So the option is two overrides, `Fail` and `Given()`. It can't override `Value()`: `data<T>` hides the virtual one with its own that isn't (`:798`).

**An empty variable.** `Timeout.Value()` answers the default by itself (Ingi: "Timeout should have the default value, so .Value() should return it, obp style"). A data has its context, and the context reaches everything, so the option is handed neither the setting nor the default: it finds them (Ingi: "data contains the value already or not the value, if no value the setting", and with no setting the default).

1. The generated code makes the option over its variable, unread, as today. **It never calls `.Value()` to find out whether the option is empty** (Ingi: "most important").
2. The action asks for `Timeout.Value()`, and only then is the variable read.
3. When it holds nothing, the same read asks the setting, through the option's own context: `Context.Setting.Get(action, Name)`, the call `Resolve` makes today.
4. With no setting, it is the action's own default for that option: `Property[Name].Default` of the catalog's action, made through the property's type.

This is what `%!http.request.setting.timeout%` answers already (`PLang/app/type/item/setting/action/this.cs`, `Next`). A default frozen in the `.pr` can't stand beside an option the step wrote (`Unfrozen` in `goal/step/action/this.Build.cs`); it matters only for an option a setting gave.

`Value()` reads as those three steps, and in their own words: a setting is `Setting`, a default is `Default`, never a new name for either (Ingi: "it is called Setting").

**Whose option it is.** A setting's path has the action in it (`http.request.setting.timeout`), so the option knows its action. `Resolve` makes the option from that action, and that is where it learns it. It is never found through `context.call.Current.Action`: for a clause (`on.cache`'s `Sliding`, `on.error`'s `Ignore`) that is the action the clause follows, not the clause.

One that has neither setting nor default answers null with no error. Nothing is refused for being null in `data`'s typed read any more: a read that answers null makes no `T`, as it does today for a `data` that holds null itself. A required option marked `[IsNotNull]` is refused as today, before the action starts. One without the mark (`list.split`'s `Value`) falls back on the refusal a step naming none gets, "Required property 'value' is missing or null", and stops with it.

It goes in the body of `data<T>.Value()`, with the action as one private reference in `data<T>`, set only on an option: no `virtual`, nothing on the surface. The reference costs every `data<T>` 8 bytes.

**Why not `data<T>` itself.** Tried: a `data<T>` is also what holds the reason when a conversion fails, and code goes on from there. About 50 C# tests went red, and http showed the secret in a url, because the line that puts `****` in its place was skipped.

**Why not quiet while building.** Tried both ways. Quiet in the whole build leaves the builder's own steps silent, and the builder is a plang program. Quiet only where steps are checked broke a kept step that the build opens again.

## What the locked core gets

| New | Ingi |
|---|---|
| `data.option<T>`, public, since a module in its own DLL has options too | yes, 2026-12-26: "Yes on . option" |
| `virtual` on `data.Fail` | the type can't work without it. Shown to him with the code; named here so the re-pin says it |

Nothing else on the surface. `Given()` is virtual today, so overriding it adds nothing, and the lines in `Value()` and `Held()` are inside their bodies. If more is needed on `data`, the coder stops and asks with a `question` verdict. The surface golden is re-pinned with this table as its reason.

**The name.** `goal/step/action/option.cs`, the internal class that holds all the options of one run (`%!data%` in a `before` event), stays as it is. As `option.list` it would be a folder's `@this`, and every one of those is a type of the app: it came into the core's surface and among the types the decider sends to the LLM (the coder's run, decision 15).

## The stages

**1. The type, and those who ask quietly.** The first test is that a step naming a variable nobody has set yet still builds. Then the places the trial found, each fixed at its owner:

| Place | What holds |
|---|---|
| the generated `Check` and `Parse` | they gather every problem, so they ask with `Given()`. "Rebuild the goal" (`Stale`) is still what an old `.pr` answers, and a kept step is still opened again |
| `Parse` of an option whose value is selected (a goal by its name) | it opens the option through the untyped door, so that nothing is selected (`EmitParse` in the generator). `Given()` would select, so that read is asked of the option's `Copy()`, a plain `data`, which is quiet |
| an action's own `Validate`, `Build` and `Scope` (the build's walk) | the same as `Check`. By reading, these may hold a variable the build doesn't know: `on.error` Recovery, RetryCount, Ignore; `goal.call` Parameter (`call X name=%name%`); `file.read` Type; and in `Scope`, `variable.set` Type and Default, `llm.query` Format, `loop.foreach` Item. The coder counts once more |
| a clause's options (`on.timeout`, `on.cache`, `on.error`'s filters) | the step's own `on error` still takes a refused clause. When the action has failed, the clause's trouble is one more error in that failure's list, as a missing variable is today. Both end the same way, so they end in one place: `Answer` in `PLang/app/event/clause/this.cs` |
| `on.cache`'s key | it still says in its own words that the key can't be read, with the reason in its list |
| `%!data%` in a `before` event | one option that can't be read holds why, and the others are read as today. By reading, nothing has to change there: each option is settled, which reads a copy. Test 13 guards it |

A filter that holds something empty still matches nothing (`on.error`, `Matches`). Only one that can't be read is new.

**2. The reads that don't read.** `ToBooleanAsync` asks whether the raw value is something, and never makes it the option's type, so "abc" is a yes. The 19 places that ask an option that way read its value instead:

| Option | Where |
|---|---|
| `Parallel` | `goal/call`, `loop/foreach`, `snapshot/this.Resume`, `llm/code/OpenAi` (a tool's call) |
| `Ignore` | `on/error` (2) |
| `Default`, `Type` | `variable/set` (2 and 1) |
| `Schema`, `Format` | `llm/query` (2 and 1) |
| `Tool` | `llm/code/OpenAi` |
| `Type` | `file/read` |
| `FixSuggestion` | `error/throw` |
| `Sensitive` | `output/ask` |
| `Always` | `permission/give` |
| `Clean` | `terminal/type/program` |
| `IsFile` | `ui/code/Fluid` |

`timer/end` looks with `Peek()` and reads instead. `timer/start` reads its name with `Name.Clr<string>("default")`, which goes past the typed `Value()`, so a setting for the name isn't seen when its variable is empty; it reads through `Value()` instead.

Part 1 did five of the 19 already, since an empty option finds its setting only through `Value()`: `Parallel` in `goal/call` and `loop/foreach`, one `Ignore` in `on/error`, one `Default` in `variable/set`, `Sensitive` in `output/ask`. For the same reason these change too (the coder's count, by reading): `View.Option` (http's headers, a program's arguments and environment), `error.throw`'s `Message`, and `math`'s numbers (`Value<number>()`). None of them has a `[Default]`, so only a setting is missed today.

**3. Read before acting.** A step that stops halfway has done half its work. Each action in the second table of `.bot/schema/coder/v1/late-options.md` reads all its options before it starts anything: `terminal.open`, `llm.query`, `output.ask`, `http.request`, `http.upload`, `http.download`, `on.error`, `on.cache`, `module.add`, `snapshot.resume`, `loop.foreach`, `list.add`.

## What goes

- Each check of an option's `Success` after its read: `archive` (6), `http` (2), `llm.query`, `output.ask`, `variable.set`, `setting.save`, `setting.remove`, and any other the count finds.
- `Name == null ? … :` for an option, in every file the branch touches. An option is never null.
- `Refusal(given)` in the action's dispatch, which looks for an unreadable option after a C# fault, if nothing reaches it any more.

## Tests

Each plang test is in words, built by the builder, under `test/plan/option-read/` at the path of what it tests, with its line in `test/plan/option-read/start.goal`.

| # | Part | Step | Expected | Kind |
|---|---|---|---|---|
| 1 | 1 | a goal whose steps name a variable a later goal sets | builds | plang |
| 2 | 1 | `start timer %user.timer%`: not there; empty; "work" | stops, naming `%user.timer%`; "default"; "work" | plang |
| 3 | 2 | `call X in parallel=%p%`, `foreach … in parallel=%p%`, `on error ignore=%t%`, "banana" in each | each stops, saying what can't be a bool | plang |
| 4 | 1 | `on error status=%s%` with an `%s%` that can't be read, and a step that fails | the step's own error, the clause's in its list | plang |
| 5 | 1 | a step with `timeout after %t%`, "soon", and its own `on error` | the `on error` takes it | plang |
| 6 | 1 | `if … exists`, `set default`, `is empty` on the same variables | as today | plang |
| 7 | 1 | the builder's own step with an option that can't be read, while it builds | stops | C# |
| 8 | 1 | an old `.pr` with an option of another type | "rebuild the goal", as today | C# |
| 9 | 1 | an http error on a url with a secret | shows `****` | C# |
| 10 | 2 | every option of every action, given something its type can't read | the step stops with that error, or the row says why not. Walked over the catalog, so a new action is in it from its first day | C# |
| 11 | 2 | each action of stage 3, its last option unreadable | nothing was started: no process, no request, no question to the person | C# |
| 12 | 1 | what stops and what the app does where no action is around: its start, an event, a task in the background | the error is said; the app doesn't end in silence | C# |
| 13 | 1 | a `before` event reads `%!data%` of a step with one option that can't be read | the others are there; only a read of that one fails | C# |
| 14 | 1 | an option naming a file the app has to ask the person about | the question goes out, and the answer lets the step go on, as today | C# |
| 15 | 1 | a module's setting holds what the option's type can't read (`set %!llm.setting.temperature% = "warm"`), and the same action runs twice | both runs stop, with the same error, and no call is made. Not with an http timeout: that one ends in a C# fault today, which already answers the read's error | C# |

| 16 | 1 | `split %line% by %by%` with an empty `%by%` | split at the comma, as when the step names none | plang |
| 17 | 1 | an option with a default, its variable empty: with nothing set; with a setting saved for it; with a field a schema has and that wasn't sent | the default; the setting; the default | C# |
| 18 | 1 | `llm.query Temperature=%n%`, empty, and the same with a field that wasn't sent | the request goes out with no temperature, as on runtime2 | C# |
| 19 | 1 | an option given a variable, and an action that never reads it | nothing was read and no default was made | C# |
| 20 | 1 | a clause's option with a default (`on.error`'s `Ignore`, `on.cache`'s `Sliding`), its variable empty, on an action that has a setting saved for an option of the same name | the clause's own setting or default, never the other action's | C# |

**Red before the change:** 2 (its first case), 4, 7, 15, and 12 where it is silent today. 16 and 17 are red on runtime2, by reading; 18 is red on 31ef8dc6d.

**Guards,** which pass today: 1, 5, 6, 8, 9, 13, 14. Each is run once against the bare type, when the option throws and nobody asks with `Given()` yet, and the report says which went red there. 9 and 13 are expected to stay green: http makes the url in a `data<T>` of its own, and `%!data%` reads a copy.

Row 10 keeps the fault from coming back. Row 12 is what the trial couldn't answer: `PLang/app/this.cs` catches only some C# errors at the app's start.

## Cost

A step that works throws nothing. The one that fails by the throw took 7.8 KB in the trial, beside 15.6 KB for one that goes on and fails later. A loop where every row fails is no reason against it (Ingi: "some just program badly, we can never prevent that"). A step that works allocates what it does today, and 8 bytes for each typed `data` it makes (the option's action): the option is made in place of the typed face, not beside it. A byte pin says so.
