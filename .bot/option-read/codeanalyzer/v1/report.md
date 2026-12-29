**Verdict: FAIL**

**Next bot: architect** (rules on each finding and passes it on; F1 is code, so it is the coder's)

# option-read part 1, d26355f4e..3bc7b6274

The code does what the plan says, and no run here found an option that is read wrongly from a `.goal`. It fails on F1: the lines that keep the build walk quiet can be reverted with every test still green.

Patterns in play (`obp-patterns.md`): 12 (a question several members answer) for all findings; 2 (a class behaves differently by case) is answered well by `data.option<T>` and `call.clause`.

## The two questions, each answered by a run

**Q1. Can `Setting.Get` answer a refused saved setting as not initialized, so its error is lost?** No. A saved row that can't be parsed, the action's row or the module's, comes back initialized with `SettingsUnreadable`. A step with an empty `%n%` fails with it, the same as a step that names none. (An unreadable whole store answers null on both paths, as before the branch.)

**Q2. On a plain `data<T>`, does `Value()` answer the default with the error still on it?** Yes. It answered `,` with `Success == false` (`SettingsUnreadable`). See F2.

## Findings

### F1 (pattern 12) Blocking. The build walk's quiet asks are guarded by no test
Whoever checks a step asks with `Given()`. Six consumers were reverted to the reading form (mutation, reverted) and the full C# sweep run: only `ARetry` (x2) and `ACacheKeyHoldingASecret_SaysItCantBeRead` went red, besides the baseline's one. With the same reverts, these throw `AppException` out of the build walk:

- `variable.set(Name=%x%, Value=1, Default=%unknown%)` (`module/variable/set.cs:31`, the `Scope` path)
- `file.read(Path="a.txt", Type=%unknown%)` (`module/file/read.cs`, `Type.Given`)

The plan's test `AVariableALaterGoalSetsBuilds` runs its built `.pr`, so it never walks the build. `goal/call` `Validate` and `loop/foreach` `Scope` were reverted in the same run with nothing red; the probe's inputs didn't make those two throw.

Fix: a C# test that walks the build (`Parse`, `Check`, `Validate`, `Scope`, `Build`) over steps whose options name variables nothing has set, red with each revert. Part 2 changes exactly these lines.

My sweep of 374 variants (148 actions, every option `=%unset%`) on the unmutated code threw nothing, so the code itself is right today.

### F2 (pattern 12) Not blocking, recommended. A plain `data<T>` goes on past a setting it couldn't read
`data/this.cs`, `data<T>.Value()`: `Read` calls `Fail`, which stops an option but only records on a plain Data. `Value()` then asks the default and answers it, against its own contract that a failed Data gives nothing. Only a C#-composed action seeded with an empty `data<T>` gets there; by reading, none in the repo does.

Fix (not run): `if (!Success) return null;` after each of the two `Read`s. An option still throws first.

### F3 (pattern 12) Not blocking, part 2. An empty option has two answers
`Value()` answers the setting or default; `Peek()` still answers null. By reading, not run:

- The generated `Given()` puts `Peek()` in its dict (`PLang.Generators/Emission/Action/this.cs:204`), and `channel/set.cs:40` builds the channel from that dict. `buffer=%b%`, empty, with a setting for it, gives a channel without it.
- `on/cache.cs` reads `Key` off a copy, a plain Data, so an empty key asks no setting.

Neither is a regression, and neither is on the plan's list for part 2 (decision 28). Add them or rule them out.

### F4 Not blocking. Small
- `OptionEmptyTests`, above `ASettingThatCantBeRead_BehindAnEmptyVariable_StopsTheStep`: the comment says "a default that can't be read"; the test is of a setting.
- `data<T>.Value()`: the local `option` is the catalog's property, beside the new type `data.option<T>`. `property` and `default` would say what each holds.

### F5 Older, in touched files (boy scout; not blocking)
| What | Where | From |
|---|---|---|
| Private helpers named verb+noun (`BuildParamSchema`, `ComputeCacheKey`, `ResolveImage`, `ParseToolCalls`, `RestoreFromCache`, `CloneMessages`, …) | `llm/code/OpenAi.cs` | 564c49936 and later |
| `Async` in names: `ToBooleanAsync` | `data/this.cs:693` | f014aedcd9 |
| `Cache.GetAsync` / `SetAsync`, `AskAsync` as called | `on/cache.cs`, `output/ask.cs` | 564c49936, 55a38d846 |
| A comment that points at the backlog ("Temporary: … until the backlog's …") | `data/this.cs:536-539` | fd722dda5f |
| `ObpScan` name flags: `SetValue`, `SetValueDirect`, `WireSchemaData` | `data/this*.cs` | not traced |

`OpenAi.cs` is touched by one line, and `ToBooleanAsync` is a public member of `data`, so neither rename belongs here by my reading; both are yours to rule. The `Name == null ? … :` checks on options (`on/error.cs:71,72,168,173` and others) are the plan's "What goes".

## Shape smells, on the branch's new and changed code

| Smell | Hit | Smell | Hit |
|---|---|---|---|
| glued name | no | broken seal | no |
| creative name | F4 | opened box | no |
| naked collection | no | clr leak | no |
| middleman | no | late stamp | no |
| cross-file lock | no | envelope | no |
| stored twice | no | fork | no |
| split lifecycle | no | eager placement | no |
| flat copy | no | second answer | F2, F3 |
| raw hand-off | no | verb+noun | older only, F5 |
| stray helper | no | | |

`ObpScan`: `data.option` and `call.clause` are clean. `obp-cleanup.md` parks nothing that these findings repeat.

## Locked core: added members

| Member | Visibility | Yes |
|---|---|---|
| `data.option<T>`, with its `Fail` and `Given` overrides | public | Ingi, 2026-12-26 |
| `data.Fail` made virtual | public | the plan's surface table, shown with the re-pin |
| `call.clause` type (`Create`, `Internal`, `Action`, `Goal`, `Step`) | public | Ingi, 2026-12-29 |
| `call.list.Clause` | internal | part of the same |
| `action.clause` `Frame` override | internal | part of the same |
| `data.Option<T>(name)` | internal | decision 18 (architect) |
| `data.Face<T>` private → internal | internal | **not in the decisions** |
| `data<T>.Made<T>` | private protected | **not in the decisions** |
| `action.Refusal(name)` | internal | **not in the decisions** |

The last three are outside the surface golden. Listed so you see them.

## Deletion test
| Reverted | Red |
|---|---|
| `option.Fail` no longer throws | 11 option tests, 2 `NeverSetClauseTests` |
| `data<T>.Value()` back to `Value<T>()` | 15 option tests |
| The clause action's `Frame` override | `ARunSavedUnderAClause` |
| The clause frame's push | 6 |
| `Value()` / `Held()` fail again on a failed Data | 2 |
| Six quiet asks and copies | 3 (F1) |

Not mutated: `code/this.Snapshot` `Unread`, `llm.query`'s `Shape(format)`, the `Given` override alone, `variable.set`'s failure-list check.

## Files
Behaviour is clean in: `call/clause`, `call/list`, `event/clause`, `goal/step/action/clause`, `data/option.cs`, the generator, `on/error`, `on/timeout`, `archive/code/Default.cs`, `module/code/this.Snapshot.cs`, `llm/query.cs`. `data/this.cs`: F2, F4. `on/cache.cs`, `channel/set.cs` (not touched): F3.

## Bench
planghost (i5-11300H, 8 cpus), Release birth and request parts, `d26355f4e` and `3bc7b6274` run base, branch, base, branch. **This branch adds nothing.**

| | Base | Branch |
|---|---|---|
| Sub app birth | 0.07 ms, 39 KB | 0.07 ms, 39 KB |
| Root birth | 9.97 / 10.38 ms, 2195 / 2196 KB | 10.02 / 9.80 ms, 2187 / 2192 KB |
| Sub request | 0.65 / 0.67 ms, 210 KB | 0.66 / 0.66 ms, 210 KB |
| Root request | 15.22 / 15.52 ms, 3645 / 3636 KB | 15.35 / 15.57 ms, 3635 / 3633 KB |
| Held after 3,000 | 2.1 MB | 2.1 MB |

Against the lowest rows on record, request bytes are higher: sub 206 → 210 KB (band ±3), root 3588 → 3635 KB. The base shows the same, so it grew on runtime2 before this branch left it. I didn't break that growth into its parts.
