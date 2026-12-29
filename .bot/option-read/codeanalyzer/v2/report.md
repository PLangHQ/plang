# option-read v2: part 2, `3bc7b6274..2978ec510`

**Verdict: FAIL.** One wrong behaviour the branch brought (F1), and places where "an empty option is as one left out" doesn't hold (F2, F3). The rest is tests and small shape.

## Which hash each run was on

| Run | Hash |
|---|---|
| Bench birth and request; the 12 plang tests; the probes behind F1, F3, F4; part 2's code taken out (Q4); the `Given()` mutations (file.read, llm.query, variable.set, give, generator Parse and Check, terminal) | `71ffec8a5` |
| `OptionEmpty` 28, `OptionAsked` 7, `PermissionTests` 31, `CreateEvent` 11, `OptionStops`, `OptionBuild`, `OptionFirst` 24, all green; the clean-start mutation; the actor `Given()` mutation; the F2 probe; F1's half fix | `2978ec510` (tree at `08a7d425d`, same code) |

Bench on planghost (i5-11300H): sub birth 39 KB, root birth 2186 KB, sub request 208 KB, root request 3642 KB. Against this branch's base rows (39, 2195-2196, 210, 3636-3645) and v1's: the branch adds nothing. Plang: 12 of 12. The full sweep was the coder's and was not repeated.

## Findings, by pattern

### F1. `permission.give`: an empty `Expires` with a saved setting gives a run-only permission that has an end, and `Always` with an end (the value answers; branch)

`give.cs:34`, `HasEnd` asks `Expires.Held()`, which never asks the setting. The signer reads `Expires` through `Value()`, which now does.

| Step, setting `expires` = 1h | Signature's end | `run` | Should be |
|---|---|---|---|
| `Expires` left out | 1h | False | |
| `Expires=%n%`, `%n%` null | 1h | **True** | as left out |
| `Expires=%n%, Always=true` | 1h | False, **accepted** | `AlwaysAndExpires` |

Fix, two places: `HasEnd` asks `await Expires.Value() is { IsNull: false }`, and `Give` passes `ends ? Expires : null` to `Sign`. I ran the first half: the setting then gives `run=False` and `Always` is refused. With no setting it still ends `ValueRequired`, which the second half is for (not run). Test: the three rows above.

### F2. An empty optional option that is handed to `.Use` is refused, not read as left out (one question, one answer)

With `%n%` null and no setting, each of these fails `ValueRequired`; the same step without the option succeeds:

| Step | Error |
|---|---|
| `channel.set(…, Actor=%n%)`, and so any action through `actor.list.Use` | `'actor' has no value` |
| `file.read(Path, Template=%n%)` | `'template' has no value` |
| `file.read(Path, Signature=%n%)` | `'signature' has no value` |
| `permission.give(…, Verbs=%n%)` | `'verbs' has no value` |
| `permission.give(…, Expires=%n%)` | `'expires' has no value` |

Older code, not new refusals (the line in `actor/list/this.cs:40` is the same on `d26355f4e`), but the plan's table promises "as when the step names none", and part 2 touches `file.read` and `permission.give`. The shape: `IsInitialized` (or a typed `Given()`, which answers the option itself for any given one) is taken to mean "has a value". Each asks its value first. For the actor: `named == null || await named.Value() is null`; with that line swapped in, the option tests stay green and none covers an empty actor. Test: each row of the table, run.

### F3. `terminal.start`: an empty `Input` is not its setting (branch's rule, not met)

`this.Run.cs` judges `new data("input", step.Input.Peek())`, a plain copy, so the setting is never asked. With `terminal.start.setting.input` saved: left out, `cat` answers `from-setting`; `Input=%n%`, it answers nothing. The same `HasValue` test refuses a start as administrator with `Input=%n%` ("gets no Input").

Fix as `Environment` is read: `View.Send.Option`, and `View.Send.Given` for a trusted or clean start. The second matters: `Input` isn't in `named`'s list, so an os goal writing `Input=%x%` must not come to take the actor's setting unasked.

### F4. The person is asked, and then the step stops on an option (question 1)

No process, request or write starts before an option that can't be read. A question does, run for each:

| Action | Asked first | Then stops on |
|---|---|---|
| `http.upload` | read the content's file | `Method`, `MaxResponseSize` (by reading also `OnProgress`) |
| `http.request` | read the body's file | `Method`, `StreamAs`, `MaxResponseSize` (by reading also `MaxSSEBufferSize`) |
| `terminal.start` | execute the program | `Interactive`, `Administrator`, `Input`, `Read` |
| `ui.render` | read the template | `Parameter` |

By reading: `terminal.open`'s `Read`/`Write`/`Delete` (`Sandbox.Hold`, after `Authorize`), and `llm.query`'s options after `Shape` has read a schema file. Test 11 says "no question to the person" and misses these: its files are inside the app, its program needs no question, and `terminal.start` isn't in its list. Answering `a` to the question is stored.

### F5. Tests (question 4)

Part 2's code taken out, its tests kept:

- **Test 10** (`OptionStops`) goes red: the plain `data` rows (`math`, `on.cancel`, `error.throw` Data, `crypto.verify`, `callback.start`, `output.ask` Variable, the channel), `Clean`, `Parallel` on resume, `timer.end`, `ui.render` IsFile.
- **Test 11** (`OptionFirst`): 11 of its 12 actions go red. **`llm.query` stays green.** What it read late were `OnToolCall` and `OnValidateResponse`, and the test skips options of type `action`. A step can't put a variable there (the `.pr` doesn't read), so only a refused setting row could show it. That move has no test.
- **`ATimersEmptyName_IsTheSetting_AtItsStartAndItsEnd` stays green.** The old `start` stored the timer as `default`, so the last line, `timer.end(Name="work")` failing, passes for the wrong reason. Assert that `start(Name=%n%)` started `work`: end it by name and expect success.

### F6. Each `Given()` (question 3)

| Site | Red without it |
|---|---|
| `variable.set` Type, Default; `file.read` Type; `llm.query` Format | yes, `OptionBuild` |
| generator `Parse` and `Check` | yes, `OptionBuild` |
| `View.Given` (terminal, trusted or clean) | yes, `OptionEmpty` and now `OptionAsked` |
| `permission.give.Validate` `Always.Given()` | **no, and nothing reaches it**: a bad literal (`"banana"`, `5`, a dict) is refused by `Check` first, a variable returns before it. By decision 37 it goes back to `(await Always.Value())` |
| `actor.list.Use` `named.Given()` | no; see F2, where it goes |

`list.add`'s and `variable.set` Value's `Given` are on plain `data`, not an option's quiet ask.

### Question 2, the rest

Plain `data` excepted, the empty options that don't give setting then default are F1, F2, F3. By reading, two more, small: a tool's `goal.call` `Parallel` is read in `ToolsOf` while the running action is `llm.query`, so no `goal.call` setting is found; `goal.call` `Parameter` is read by `Follow`, which asks no setting.

### Smaller

1. `error/throw.cs`: `if (Data != null)` is always true, so `throw "x"` gives `%!error.data%` = `[null]` (run). Older. Decision 54 takes the last null checks on options: `Data.IsInitialized`.
2. `permission.give` `Expires is { Exits: true }` and `HasEnd`'s `IsInitialized`: go with F1.
3. `OpenAi.cs`, the renames: `Message(List<LlmMessage>…)` answers all the messages; `Set(data, name, value)` is one line over `data.Properties[name] = value`, 31 calls (middleman).
4. `View.Given` and `data.Given()` are one word with two meanings: "without the settings" and "ask without stopping" (second answer).
5. Boy scout: `http/code/Default.cs` is touched and keeps 9 verb+noun private helpers (ObpScan: `ReadLimitedBytes`, `ParseResponse`, `ReadErrorResponse`, `BuildProperties`, `HandleStreaming`, `RunCallback`, `DetectStreamFormat`, `ResolveUploadContent`, `CreateFileContent`/`CreateBase64Content`). Older. Decision 40 covered `OpenAi.cs` only; fix or backlog is the architect's.

## The two late commits

- `channel.set`: right. `Create` takes a null entry as not there, so absent options keep the channel's defaults. The action's option names are written a second time in the dict; that shape is decision 47's.
- The generated `Given()` and its 17 golden lines are gone, nothing added. Its one test went with it (no runtime code for tests).
- `terminal` `Environment=null` on a clean start: the old `isStep` line put back turns `AnOsGoalsCleanStart_…(null, False)` red.

## Passes

- **Locked core:** `data/this.cs` adds no member; `View.Given` and `View.Read` are internal; the surface only shrinks.
- **Shape smells on the diff:** glued name no new; creative name no; naked collection no; middleman yes (smaller 3); cross-file lock no; stored twice no; split lifecycle no; flat copy no; raw hand-off no; stray helper no new; broken seal no; opened box no; clr leak no; late stamp no; envelope no; fork no new; eager placement no (`Tool.Parallel` is read ahead on purpose); second answer yes (smaller 4, and F1's `Held` beside `Value`); verb+noun yes (smaller 5).
- **ObpScan:** run on `View`, `terminal.type.program`, `http.code.Default`, `llm.code.OpenAi`, `error.Throw`, `permission.give`. No shape flags.
- **Root cause:** F1 and F2 are the same root: an option's "was it given" is asked apart from "does it hold something".

---

# The fixes, `bc129dfcc..0280b0c75`: **PASS**

Only this diff, against decisions 56 to 58. Run on `0280b0c75` (tree at `e2bdd85ca`, same code). The coder's sweep (11,598, 1 baseline red) was not repeated.

| Finding | Now |
|---|---|
| F1 `Expires` | closed. `GiveOptionTests` 3 red without it. An unreadable end, with and without `Always`, still fails the give (run) |
| F2 | closed as 56: `Template` as left out (red without it); six refusals have a row (they keep behaviour, so they pass before too) |
| F3 `Input` | closed. The empty-input row red without it; the trusted guard taken out alone turns `AnOsGoalsStart_WithAnEmptyInput` red. An os goal that leaves `Input` out while a setting holds one is asked, not run unasked (run) |
| F4 | closed as 58: test 11's `http.request` and `http.upload`, now with a file outside the app, red without it |
| F5 timer | closed: red with part 2's timer change taken out. Test 11's `llm.query` row is unchanged: the `OnToolCall` / `OnValidateResponse` move still has no test |
| F6 | `Always.Given()` gone; `Always=%bad%` fails `BoolParseFailed` (run) |
| `error.throw` | `[null]` gone, red without it |

The extra fix, an unreadable `Input` stops the step: right, red without it. `0280b0c75` is names only (word diff). Beside the fixes: 12 of 12 plang tests. Bench not re-run: the goals it runs use none of the touched actions.

Not blocking: `terminal.start` as administrator with an empty `Input` is still refused ("gets no Input"), which 56 allows.
