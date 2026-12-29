# option-read: the log

The plan is `plan/start.md`. It says only what holds now.

## Replaced decisions

| Replaced | By | What changed |
|---|---|---|
| 8: overriding `Given()` is the one place | 13 | an option that has failed stops every read of it, not only the first |
| 9: the class of one run's options becomes `option.list` | 15 | it stays `option` |
| 10: the option overrides `Value()` | 13 | it can't: `data<T>` hides the virtual `Value()` with one that isn't. A failed `data` goes through `Fail` again instead |
| 21: the option holds what it falls back on, unread | 25 | it is handed nothing; it finds the setting and the default itself, when it is read |
| 22: the setting, the frozen default, the `[Default]` | 25 | the order stands; a frozen default can't stand beside an option the step wrote |
| 23: a private field holds what the option falls back on | 26, then 30 | there is no private field |
| 25: `context.call.Current.Action` isn't used | 30 | it is where the option gets its action. The rest of 25 stands |
| 26: the option knows its action from birth, by a private reference in `data<T>` | 30 | it asks its context for the action running |

## 2026-12-29: how an empty option finds its action, settled with Ingi

Ingi went over it with the architect after the stop. The option asks its context for the action running, so the private reference he objected to goes. That left a clause's options, since `on.error` runs in the call of the action it wraps. Ingi: "on error should know itself". A clause gets a call of its own, `call.clause`, on this same branch. He said to start again: "let's start this".

All of it is from reading; nothing has been run yet.

## 2026-12-28: the coder's question on part 1, answered

The coder stopped before it wrote any code (02225e73d, `../coder/v1/plan.md`): decision 10 doesn't compile. It compared the shapes in a small program of the same form, and its answer A stands, with the same line in `Held()`. It is a change inside two bodies of the locked core and no addition to its surface, so it is the architect's to rule. The coder now has an open session, `ph-coder-option-read`, which the architect messages directly.

## 2026-12-28: read against the code on planghost, and corrected

The architect on planghost has the branch now. Part 1's chain had just started and was stopped before the coder changed any code. The shape stands. Corrected: a second read of a failed option was silent, `Parse` opens a selected option past `Given()`, the build's `Scope` reads options too, and seven of part 1's tests are guards that can't be red first. All of it is from reading; nothing was run.

Seen beside it, not this branch's: `data.As<T>()` is internal and the generated code calls it, so by reading, a module in a DLL of its own can't be built with the generator today.

## 2026-12-28: brought up to date and sent to planghost

The plan is from 2026-12-26 and was read against runtime2 d26355f4e. Its shape holds. What moved: 19 places ask an option without reading it (12 were counted then), `Given()` needs an override on the option, `%!data%` in a `before` event reads options too, and an internal class has taken the name `option`. The work is in two parts with a review after each.

| Part | Status |
|---|---|
| 1: the type, and those who ask quietly | built (821f2103f) and read whole; an empty variable is built with a private reference to the action (66cec5b05), which goes; the 8 plang tests pass there (533cbe52a). 29 to 33 are built and read (4d568aea7; C# 11,516 tests, 1 red, the baseline's). Test 21 is built (ec643b64e). `./dev.sh full` on ec643b64e: C# 11,516 tests, 1 red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, in the baseline), plang 492 tests, 491 pass, 0 red, 1 skipped (`DurationPartsAndCompare`). The codeanalyzer's v1: FAIL on one missing test, the behaviour as planned, and the bench shows no growth from the branch. 37, 38 and 40 are built and read (9f2527f65; C# 11,521 tests, 1 red, the baseline's; the plang tests weren't run again). Done; the codeanalyzer judges the last fix with part 2 |
| 2: the reads that don't read, and reading before acting | built, read and reviewed (0280b0c75; C# 11,598 tests, 1 red, the baseline's; the plan's 12 plang tests pass). Security passed 2978ec510, the codeanalyzer 0280b0c75. The full run on 155c08d9d: C# 11,598 tests, 1 red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the baseline's); plang 495, 494 pass, 0 red, 1 skipped (`DurationPartsAndCompare`). With runtime2 5d970927a merged in, c1cfcca76: C# 11,644, the same 1 red; plang 499, 498 pass, 0 red, 1 skipped. Merged into runtime2 2026-12-29 on Ingi's word. The 12 llm tests had not run live then: Ingi has the architect on the PC run them, on runtime2. No docs pass yet (backlog) |

## Decisions

| # | Decision | Whose |
|---|---|---|
| 1 | The generated code never reads an option. The action reads it when it needs it, and the error belongs there | Ingi: "very important because plang is lazy and should only read when needed" |
| 2 | The read stops the step, by an exception | Ingi: "Yes let's do this" |
| 3 | A type of its own, `data.option<T>` | Ingi, after the trial: "Yes on . option" |
| 4 | Whoever checks a step asks quietly; the option doesn't ask whether it's in a build | the architect, on the trial of Ingi's idea |
| 5 | `ToBooleanAsync` on an option becomes a read of its value (corrects what the architect first told Ingi) | the architect, on the trial |
| 6 | It's built on planghost | Ingi, 2026-12-28: "sure on the option-read" |
| 7 | Two parts, a review after each. Every action's options go through part 1, so a mistake there would be built on | the architect, 2026-12-28 |
| 8 | The option overrides `Given()`, the one place that takes its stop | the architect, by reading, 2026-12-28 |
| 9 | The internal class that holds all the options of one run becomes `option.list`, so one name doesn't mean two things | the architect, 2026-12-28 |
| 10 | An option that holds an error throws it at every read: it overrides `Value()` beside `Fail` and `Given()`. An action's first run judges its literals on the handler that then runs, so the error can be there before the action reads | the architect, by reading, 2026-12-28 |
| 11 | `Scope` asks quietly as `Validate` and `Build` do, and `Parse` reads a selected option through its `Copy()` | the architect, by reading, 2026-12-28 |
| 12 | A test of what stays as today is a guard. It is seen red against the bare type, not against runtime2 | the architect, 2026-12-28 |
| 13 | A read of a failed `data` goes through `Fail` again with the error it holds, in `Value()` and in `Held()`. A plain `data` answers as today; an option throws at every read. The option is two overrides, `Fail` and `Given()` | the coder's proposal, ruled by the architect, 2026-12-28 |
| 14 | The coder on planghost works in an open session and the architect messages it directly | Ingi, 2026-12-28: "You should send to ph-* coder" |
| 15 | The rename of 9 is taken back: `goal/step/action/option.cs` stays. A folder's `@this` is a type of the app, so `option.list` came into the surface golden and into the decider's prompt for `variable.set`'s Type, and two PickListTests went red | the coder's run, ruled by the architect, 2026-12-29 |
| 16 | "Empty" in the plan's table is null. A `""` is a text and stays as on runtime2 | the architect, 2026-12-29 |
| 17 | A null read through a variable is as the step naming none: an option that may be left out reads null, one with a `[Default]` its default, a required one stops (as today, `Emission/Action/this.cs:378`). How: see 19 and 20. Run by the coder, `data<T>` against `option<T>`: `Timeout=%n%` stops in both; `Temperature=%n%`, and a field that wasn't sent, go on in the first and stop in the second | the architect, from the plan's table |
| 18 | Part 1's C# (821f2103f) read whole by the architect: it is as planned. An option is made through an internal `data.Option<T>()`, beside `As<T>()`, since the generated line asks it with `?.`; it is not in the surface. `Parse` of a selected option reads the copy and then the slot, so the slot holds what was read. The null checks left in the files it touched go with part 2. One thing to take: `data<T>.Use` needs no `Success ?` before its read, since a failed `data` answers for itself now | the architect, 2026-12-29 |
| 19 | An option with a default whose variable holds nothing reads as its default | Ingi, 2026-12-29: "The default" |
| 20 | Decision 1 holds for this too: the generated code hands the option over unread and never calls `.Value()` to find out whether it is empty. The architect had suggested copying the check of required options (`PLang.Generators/Emission/Action/this.cs:386`), which does call it; that is not done. `virtual` on `data<T>.Value()`: "Probably not". How: 21 | Ingi, 2026-12-29: "most important , it cannot call .Value() in the source" |
| 21 | The option holds what it falls back on, unread, and its `Value()` answers that when the variable holds nothing: the body of `data<T>.Value()` and something private in `data<T>`, with no `virtual` | Ingi, 2026-12-29: "Timeout should have the default value, so .Value() should return it, obp style" |
| 22 | What it falls back on is the setting, then the frozen default, then the `[Default]`: the order a step that names none gets today | the architect, from 17; told Ingi 2026-12-29 |
| 23 | What the option falls back on is held in one private field in `data<T>`, 8 bytes on every one, as Ingi was shown it. The coder proposed a `private protected virtual` instead, which costs a literal nothing; it is still a `virtual` in the locked core, so it isn't taken without his yes. The architect's own limit, that a literal costs what it does today, is taken back | the architect, 2026-12-29 |
| 24 | A required option without `[IsNotNull]` whose variable is empty stops with the refusal a step naming none gets | the coder's proposal, ruled by the architect, 2026-12-29 |
| 25 | The option finds what it falls back on itself, when it is read: its value; with none, the setting, through its own context; with no setting, the default. Nothing is handed to it, and `context.call.Current.Action` isn't used | Ingi, 2026-12-29: "Data has context, context had access to everything", and "you don't need to access context.call.Current.Action, data contains the value already or not the value, if no value the setting" |
| 26 | The option knows its action from birth, one private reference in `data<T>`, since a setting's path has the action in it. `Resolve` makes the option from that action, so a clause's option asks its own | the architect, 2026-12-29, without Ingi's yes. He objected ("that private variable he just added that I objected to"). Replaced by 30 |
| 27 | The option's action isn't kept as its `Parent`, which the architect had suggested to Ingi: `Parent` means what a data was read from, so a member read off an action would look like that action's option. It would also cost a data for the action at each run | the architect and the coder, both by reading, 2026-12-29 |
| 29 | A setting is called `Setting` everywhere and a default `Default`; no new word for either. `action.Option` and `action.Fallback` (66cec5b05) go. `Value()` reads as the three steps: its value; none, `Context.Setting.Get(action, Name)`; none, the default | Ingi, 2026-12-29: "it is called Setting", and "Do I have value -> no, ok, let's get it from setting, hey setting class this is the action running it is enough to find the key -> no setting, use default" |
| 28 | An option that is empty finds its setting only through `Value()`, so the reads that go another way change in part 2 | the architect, from the coder's count, 2026-12-29 |
| 30 | `Value()` gets the action from `Context.call.Current.Action`, the action running. No private reference in `data<T>` | Ingi, 2026-12-29: "Ah, yes, he can get the action from that location" |
| 31 | A clause (`on.error`, `on.cache`, `on.timeout`) runs in a call of its own, `call.clause`, under the call of the action it wraps. So the action running is the clause while it reads its options, and 30 holds for it with no special case | Ingi, 2026-12-29: "on error should know itself", and "Yes, call.clause is good" |
| 32 | 31 is done on this branch, with 30, not in one of its own as the architect suggested | Ingi, 2026-12-29: "Can't you just do it on the same branch as this all at once?" |
| 33 | `call.clause` has nothing left to run when a saved run goes on, its goal and step are its caller's, and a retry runs in the wrapped action's call, not in the clause's | the architect, by reading, 2026-12-29 |
| 34 | A run saved inside a recovery's own action can't go on: the action isn't in its step's code, so its frame saves index -1 and the resume refuses it (`ActionNotFound`). It was so before this branch, so it goes to the backlog, not here. The plan's row 24 had said it works today; that was the architect's reading, and wrong | the coder's run, ruled by the architect, 2026-12-29 |
| 35 | 4d568aea7's runtime code read whole by the architect: it is as decided (29 to 33). A clause's call costs 1.3 to 1.5 KB each time it runs, taken as the price of 31. One smell stays for now: `Value()` makes the default from the property's own members, which the property should answer; `type/property` is `no-reflection`'s file until this branch is merged | the architect, 2026-12-29 |
| 36 | `option-read` is merged before `no-reflection`, which takes it in. Until then neither touches the other's files: `type/property`, `Fingerprint` and `ICodeGenerated` are theirs | both architects, 2026-12-29, after Ingi: "sync and see if you're writing over each other code" |
| 37 | The codeanalyzer's F1 (v1, FAIL, 3bc7b6274): nothing guards the quiet asks of the build's walk, since the plan's test 1 runs a built `.pr` and never walks a build. Test 26 does. A quiet ask that no input can make stop goes back to what runtime2 has | the architect, 2026-12-29 |
| 38 | F2: a plain `data<T>` whose setting or default can't be read answers nothing, as any failed `data` does. `Value()` stops after each of the two reads. Test 27 | the architect, 2026-12-29 |
| 39 | F3, in part 2, added to 28: an empty option is its setting for `channel.set` too, which builds the channel from the generated `Given()`, and for `on.cache`'s key. A key with no setting is refused as today (`CacheKeyEmpty`), never cached under another | the architect, 2026-12-29 |
| 40 | F4 is taken, and from F5 the comment in `data/this.cs` that points at the backlog, both in part 1. The private verb+noun helpers in `OpenAi.cs` get their names in part 2, which changes that file, in a commit of its own. `ToBooleanAsync`, `SetValue` and the other names on `data` are the locked core's, and `Cache.GetAsync`, `SetAsync` and `AskAsync` belong to files this branch doesn't touch: the backlog | the architect, 2026-12-29 |
| 41 | `data.Face<T>` (private to internal), `data<T>.Made<T>` (private protected) and `action.Refusal` (internal) are the core's own insides, as `data.Option<T>` is in 18: no module's code can call them and none is in the surface golden. `Face`, not `As`, since `As` can answer the setting's own data, and a failed read would then leave its error there | the architect, 2026-12-29 |
| 42 | After 37, 38 and 40 the coder runs the C# sweep once, not `./dev.sh full` again: two lines of runtime code change, and part 2's full run is the gate before the merge. The architect reads the fix, and the codeanalyzer judges it with part 2 | the architect, 2026-12-29 |
| 43 | Four quiet asks went back to runtime2's read, since no input makes them stop in the build's walk: `goal.call` Parameter, `loop.foreach` Item, `variable.set` Name, `on.error` Recovery. Each of the others turns test 26 red when it is taken back | the coder's run, by 37, 2026-12-29 |
| 44 | A text that is no snapshot, given to an option of that type, throws .NET's json error in the build's walk. Older than the branch: the backlog. Test 26 leaves that one pair out and says so | the architect, 2026-12-29 |
| 45 | No new `.Value()` goes into the generated code in part 2 without the architect's word, since Ingi called that rule the most important (20). It bears on 39: how `channel.set` gets an empty option's setting is shown to the architect before it is built | the architect, 2026-12-29 |
| 46 | An option declared as plain `data` stays a `data`: no untyped option in the core. The action that reads one and can't answers the read's own error; the places are in the plan's table. `math`'s numbers don't become `data<number>` here, since that changes the catalog and what the LLM is sent | the architect, on the coder's question, 2026-12-29 |
| 47 | `channel.set` reads its own options and hands them to the channel's `Create`; the generated `Given()` goes, since no other action asks it. Settles 45 for this place: nothing is added to the generated code | the coder's proposal, ruled by the architect, 2026-12-29 |
| 48 | `on error ignore=%t%` that can't be read leaves the step's own error, the reason in its list, as every clause's option does. Corrects the plan's test 3, which said the step stops with that reason | the coder, by the plan's row 4, 2026-12-29 |
| 49 | An option declared as plain `data` has no setting, left out or empty, so `math`'s A and B keep "requires two numbers" when they are empty. The plan had listed them with those that find their setting | the coder's question, ruled by the architect, 2026-12-29 |
| 50 | `terminal`: a clean start, or one trusted because an os goal wrote it all, never takes an environment setting, an empty `Environment` included. An option written as null counts as not written when trust is decided, since its setting is what is read. Tests: an os goal with `WorkingDirectory=null` and `Environment=null`, read back from its `.pr`, with a setting and without | the coder's find; the tests asked by the architect, 2026-12-29 |
| 51 | `View.Option` stops when the setting it asks can't be read, as a step that leaves the option out does. In e1e70d476 the error is dropped on the way | the architect, by reading, 2026-12-29 |
| 52 | `on error ignore=%t%` and `on error retry %n% times` build when the variable isn't known yet: a variable written there is something the clause does, and only the run knows what. `on.error`'s `Validate` refused both as "does nothing", so the plan's test 3 couldn't be built. By reading it is older than the branch; it is fixed here since the plan shows the step, and the backlog's item on the retry goes | the builder's run, ruled by the architect, 2026-12-29 |
| 53 | The generated `Given()` on an action goes: 17 lines off the locked surface (`module.start` and the 16 list actions), none added. `channel.set`, its only user, reads its own options (47). The surface golden is re-pinned with this decision. The `Given()` on `data` and on the option, which asks without stopping, stays | Ingi's yes, 2026-12-29 |
| 55 | Security's v1 passed 71ffec8a5. F1 is fixed here: with `Clean=true` and `Environment=null` an os goal started unasked with the setting's environment, so 50 didn't hold for a clean start. Whether the step wrote an Environment is asked by its value not being null, as the loop that decides trust asks it. F2 and F3 stand as they are: a saved `on.cache` key and a saved `permission.give` `always` are used for a null variable, as for an option left out (39). semgrep wasn't run: it isn't installed there | security's review, ruled by the architect, 2026-12-29 |
| 56 | An action that refuses an empty option with no setting and no default today goes on refusing it. Two change, and are as left out: `file.read` Template and `permission.give` Expires (for the run alone, the least it gives). Six get a test that they stay refused, since left out they decide whose rights run, what is allowed, how a signature is judged or which way an `if` goes: `Actor`, `permission.give` Verbs, `file.read` Signature, `signing.verify` Contracts, `signing.sign` Expires, `condition.if` Operator. (First written as "all are as left out but for three", which the codeanalyzer's walk of the catalog showed would open more) | the codeanalyzer's v2 (F2) and its walk, ruled by the architect, 2026-12-29 |
| 57 | `permission.give` asks whether it has an end by `Expires`'s value, so an empty one with a setting has the setting's end in the permission and in its signature both, and is refused beside `Always` (F1, the branch's own fault). `terminal.start`'s empty Input is its setting, never for a trusted start (F3) | the same |
| 58 | "Read before acting" means before a question too for `http.request` and `http.upload`: their options are read before the body is opened (F4). Accepted: a question may come before a late option in `terminal.start`, `terminal.open`'s folder lists, `ui.render` and `llm.query`'s schema file, since nothing has started. `error.throw` with no Data gives none, not `[null]`. http's private helpers get names in a commit of their own, as `OpenAi.cs`'s did (40) | the same |
| 54 | `terminal.start` as administrator counts an option as given by the same question `Captured` asks of Input, not by `!= null`. By reading, every such start is refused today, on runtime2 too. It is fixed here since it is one of the null checks on options that go in a file the branch touches; the same for `ui.render`'s Template and http's Body | the coder's find, ruled by the architect, 2026-12-29 |

## Checked against what has been merged since 2026-12-26

| Branch | What it could have changed here | Found |
|---|---|---|
| `permission-gate` | an option that names a file the person is asked about | the question is a value, not a failed read, so it doesn't stop as an error. Test 14 |
| `last-answer`, `two-answers` | `%!data%` in a `before` event holds the options | new row in stage 1, test 13 |
| `sensitive` | the `****` in an http url | in the plan already, test 9 |
| `loop-once` | how a loop takes its options | nothing |
| `own-names` (not merged yet) | reading a `!` name | nothing: it changes what a name answers, not what a failed read does |
