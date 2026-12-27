# Trial: `data<T>.Fail` throws

On 173aedec4, one binary with a switch, four runs of the C# sweep and `plang --test`. Nothing kept; the tree is clean.
The change: `Fail` virtual, `data<T>` records as today then throws `AppException`. B throws only when `app.build` is
null. C throws unless the context (or a parent) is `check` or `scratch` of `goal/step/list`.

## Answer
Your reading holds for handlers that ask `Success`. It misses the other reader: **`ICreate.Create(..., data)` answers
null and leaves the reason on `data`**, and places hand it a `data<T>` only to hold that reason, then go on (try
another thing, reword it, gather it). A throwing `data<T>` changes every one of those. So it can't be the override
alone: those places need a plain `data` to hold the reason.

| run | C# new reds | `plang --test` |
|---|---|---|
| unchanged | (106 red on this commit) | 376 pass, 2 fail, 6 stale, 1 skipped |
| A always | 53 | the same, the same two |
| B not while building | 49 | the same |
| C not while checking | 51 | the same |

## Real faults (a place needs a quiet read)
| place | what happens when it throws | reds |
|---|---|---|
| `module/http/IAddressed.cs:37` | **a secret is shown.** The url's error is made with the characters and reworded with `****` at :26-28, which is skipped | `AnErrorAboutAUrl_ShowsTheMask(ftp…)` |
| a clause's option (`on.timeout` After, `on.cache` Duration) | the step's own `on.error` no longer takes it | `K6` x2, `K7` |
| `Parse()` for `Stale` at run (`goal/step/action/this.cs:444`) | "rebuild" is lost: `CreateItemDeclined` instead of `Stale` | `ADefaultFrozen…`, `ALiteralTheStepSet…` |
| `action.Validate` → `Parse` (`this.Validate.cs:80`), a kept step opened by the build | the build throws; it should open the step again. **A and C only** | `AKeptStep…` x2 |
| `on.cache`'s key | the cache's own error around the read is lost (`error.list` empty) | `ACacheKeyHoldingASecret…` |
| the check's gathering | stops at the first, the step's refusal says less. **A only** | `AKnownVariableOfTheWrongType…` |

## Tests that ask for the old silence
| cause | reds |
|---|---|
| C# calls a handler, a provider, a serializer or `Value()` itself, no action around it, and looks at `Success`: choices (hash, provider, actor, verb, enum, template), number, text, null, image strict kind and missing file, identity, hash, goal not built, `test.start` | 34: `Types` 11, `Modules` 11, `Wire` 5, `Runtime` 3, `Data` 2, `Generator` 2 |
| `on.error`'s filter that reads to nothing "matches nothing" (`on/error.cs:144`): it now replaces the step's error. Ruled behaviour or not is yours | `Handle_AFilterThatReadsToNoValue…` x5 |
| expects the action to go on past the option and fail itself | `K1` (the C# fault it recorded is gone, better), `K3` (`ParallelInvalid` instead of the action's `Boom`) |

The serializer's typed read (`DeserializeAsync_*`, `Deserialize_*`) is in the first row by how the test reads. Whether
a production caller of it relies on null I did not check.

Not the trial: `S219` timed out in A's sweep and passes alone; `S813_AStepInAGoalNothingCalls` fails alone with and
without the change (it passed in the unchanged sweep, failed in the earlier gate). Three tests red unchanged were green
in a trial run (`AQuerysSchema…`, `S217b`, `S801`): load.

## B against C: one step
`app.build` set, a step run as the builder's own are:
`goal.call(Name="Nope", Parallel="banana")`: unchanged and **B** answer `GoalNotFound` (it went on without
`Parallel`); **C** stops at `MaterializeFailed`. C is also the one that reaches the kept-step reds above.

## Late options under A, no edit in the action
21 rows of `coder/v1/late-options.md` tried. Two (`math` Precision, Overflow) don't read as a step at all.

| of the other 19 | |
|---|---|
| already stop, unchanged | 11: `variable.set` Default, `goal.call` Parameter, `timer` Name x2, `on.cache` Key, `crypto.verify` Hash, `error.throw` Data and Message, `list.add` At, `terminal.start` Clean and WorkingDirectory |
| A makes them say the option | 5: `goal.call` Parallel, `loop.foreach` Parallel, `on.cache` Sliding, `on.error` RetryCount, `on.error` Status |
| still silent | 3: `file.read` Type, `on.error` Ignore (with and without a failure) |

`http`, `llm`, `output.ask`, `screen`, `browser`, `ui` rows: not tried.

## Cost of a step (Release, TieredPGO=0, load 22-36: trust bytes, not time)
| `list.add(At="banana")` | bytes | `AppException` thrown |
|---|---|---|
| fails by an answer (unchanged) | 15,561 | 0 |
| fails by the throw (A) | 7,824 | 1 |

The thrown one is cheaper: the action doesn't go on. Both times were lower under A in both rounds. A divide by zero
already costs one `AppException` and 16,4k B, the same in all four.

## Not answered
No red came from the app's start, events or background tasks, and I built no probe for them; nor for a `data<T>`
answer first read after its step ended. `app/this.cs:442` catches only JSON, format, cast and invalid-operation, so
an `AppException` there would go up.
