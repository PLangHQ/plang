# Verification

Each claim in `doc/`, how it was checked, and the result. `plang` is `PlangConsole/bin/Debug/net10.0/plang`, built from commit a4eb3f046. Scratch folders are outside the repo.

| # | Page | Claim | Check | Result |
|---|---|---|---|---|
| 1 | install | `dotnet build PlangConsole/PLangConsole.csproj -c Debug` builds the program to `PlangConsole/bin/Debug/net10.0/plang` | ran it (0 errors); `./dev.sh build` first made the binary | pass (incremental; a clean clone not run) |
| 2 | install | .NET 10 SDK is needed | `PlangConsole/PLangConsole.csproj:5` is `net10.0`; `dotnet --version` is 10.0.402 | pass |
| 3 | install | latest release is v0.1.17.3 from Feb 2025 and is the older generation | `gh api repos/PLangHQ/plang/releases/latest` gives tag `v0.1.17.3`, `2025-02-12` | pass for tag and date; the release was not run, so the page makes no claim about what it contains |
| 3b | install | `git clone https://github.com/PLangHQ/plang.git` | the repo's `origin` is that repo; not cloned fresh | unverified |
| 4 | install | `plang --version` is refused with `UnknownSetting` | ran it, exit 1, message as quoted | pass |
| 5 | install | `plang` in a folder with no build answers `GoalNotBuilt (404)` | ran it | pass |
| 6 | install | `plang exec` reads `exec` as a goal | ran it: `Goal /exec.goal isn't built`; `PLang/app/start/this.cs:37` | pass |
| 7 | install | `plang Name.goal` equals `plang Name` | ran both in a built folder, same output, exit 0 | pass |
| 8 | install | `ReadIntoIsADict.test` is refused as a goal name | ran it: `ArgumentRefused`; `PLang/app/start/this.cs:128-131` | pass |
| 9 | install | the decider is a separate service keyed by `TYPESAFE_API_KEY` or `llm.decider.setting.key` | `PLang/app/module/llm/decider.setting.cs:20-29`; `PLang/app/module/llm/code/TypeSafe.cs:28-41` | pass (source) |
| 10 | install | with no decider key the build fails 403 "Must supply an API key" | `OPENAI_API_KEY` set (valid, `curl` to OpenAI gave 200), `TYPESAFE_API_KEY` unset; ran `plang build`; output as quoted | pass |
| 11 | install | `OPENAI_API_KEY` does not unlock the build | same run as 10 | pass |
| 12 | install | `OPENAI_API_KEY` is read by run-time llm steps | `PLang/app/module/llm/setting/this.cs:19-22` | pass (source); no llm step run |
| 13 | install | how to get a `TYPESAFE_API_KEY`; build cost; first-build payment prompt | needs a live key | unverified |
| 14 | first-goal | first build with no `.build/app.pr` asks to create the app | `PLang/app/module/build/this.cs:44-66` | pass (source) |
| 15 | first-goal | with input redirected it stops `NoAppFound (400)` | ran `plang build` with no flag from a non-tty shell | pass |
| 16 | first-goal | `--app.setting.create=true` skips the question | ran `plang build --app.setting.create=true`, it went on to build | pass |
| 17 | first-goal | build prints `Building path:`, `Found N goals`, `Building goal:` | ran it | pass |
| 18 | first-goal | a good build ends `  Saved Start (3.4s)` | ran `plang build` with the decider key saved in the app's settings | pass |
| 18b | first-goal | `[✓]` / `[≡]` step lines | defined in `os/system/builder/templates/output/build-output.template`; not printed in any of 4 builds | unverified (page says they did not appear) |
| 18c | first-goal | rebuilding unchanged prints only `Building path:` and `Found N goals`, builds nothing | ran it | pass; "nothing charged" is inferred from no model call being made, not measured |
| 19 | first-goal | a build writes `.build/<goal>.pr` (lowercase) and `.build/traces/` | listed `.build` after builds: `.build/start.pr`, `.build/traces/<id>/Start.json` | pass (the trace from a failed build; `.pr` from the repo's built goals) |
| 20 | first-goal | the `Start.goal` here builds and `plang` prints `Ada` | built and ran in a scratch folder; `.build/start.pr` has `file.read` then `variable.set` for step 0; output `Ada`, exit 0 | pass |
| 20b | first-goal | a third step `write out %person.age%` prints `36` after `Ada` | rebuilt, ran: `Ada`, `36` | pass |
| 21 | first-goal | a built goal runs with no key, prints each `write out` line | copied `test/app/deepnavigation` (built) to scratch, ran `plang`: `found`, `2`, `3`, exit 0, `TYPESAFE_API_KEY` unset | pass |
| 22 | first-goal | a built `read config.json, write to %cfg%` then `%cfg.alpha%` reads the field | copied `test/plan/kind-is-type/app/type/json` to scratch; `plang ReadIntoIsADict.test.goal` exit 0 (its assert on `%cfg.alpha%` passed) | pass |
| 23 | first-goal | a JSON file reads into a dict | the test's `is dict` check ran with exit 0 | pass |
| 24 | first-goal | `PrFormatOutdated (400)` when the `.pr` is from an older builder | ran `plang` at the repo root: `/.build/start.pr: key 'description' isn't in this .pr format` | pass |
| 25 | when-a-step-fails | the three start-of-build failures and their changes | claims 5, 15, 16, 24 | pass |
| 26 | when-a-step-fails | `Build error in <goal>:` then the `HttpError` and the `at` line | output copied from the run in 10 | pass |
| 27 | when-a-step-fails | the `at` line names the builder's own step | `/system/builder/BuildGoal/Decide.goal:22` is in `os/`, not the user's folder | pass |
| 28 | when-a-step-fails | the trace holds `buildError` with `key`, `message`, `goal` | read `.build/traces/*/Start.json` after run 10 | pass |
| 29 | when-a-step-fails | a vague step gives `Properties rejected — retrying`, `StepsBroken (400)`, `Fix: fix the words and build again`, exit 1 | ran with `- make the data feel nicer`; output as quoted (trimmed) | pass |
| 29b | when-a-step-fails | running after that build gives `GoalBroken (400)` naming the step | ran `plang`, exit 1 | pass |
| 29c | when-a-step-fails | steps count from 0 (`step 2` is the third) | same run | pass |
| 30 | when-a-step-fails | replacing the step with `write out %person.age%` and rebuilding builds and runs | ran: `Ada`, `36` | pass |
| 30b | when-a-step-fails | which unchanged steps a rebuild keeps | no `[≡]` line printed | unverified |
| 30c | when-a-step-fails | `Step n build error`, `Planner validation failed` lines | template only; never printed | unverified |
| 31 | start | a run never builds; an unbuilt goal answers `GoalNotBuilt` | `PLang/app/goal/list/this.cs:60-63`; claim 5 | pass |
| 32 | start | the build output is `.pr` files in `.build/` | claim 19 | pass |

## Slice 2: the programmer

Scratch apps `p1`, `p2`, `p3` were built with the decider key saved and run with `plang`. "Tests" are `cd test && plang --test <path>`; each passed with the counts given.

| # | Page | Claim | Check | Result |
|---|---|---|---|---|
| 40 | goals-and-steps | steps run top to bottom; `Start` first; `plang Name` runs `Name` | p1 output order; claim 7 | pass |
| 41 | goals-and-steps | the file counts as `Found 1 goals`, the rest build as `Building sub-goal:`, all in one `.build/start.pr` | p1 build output; `ls .build` | pass |
| 42 | goals-and-steps | `GoalUnreached` printed when a built step did not reach a goal | p2 first builds: `'Flaky'`/`'Early' … not reached` when their calls were mis-built | pass for that case; the plain "no step calls it" case not run |
| 43 | goals-and-steps | indented `on error` lines belong to the step | p2 step 5 built to `goal.call` + `on.error` | pass |
| 44 | goals-and-steps | `/ ` starts a comment | test goals begin with `/ ` lines and pass | pass (by test); not run in a scratch goal alone |
| 45 | variables | `set`, `%name%` in text, dict/list literals, `%person.name%`, `%person.langs[1]%`, `[i]` | p1 output `Hello Ada`, `Ada`, `is`, `en` | pass |
| 46 | variables | `%x% + 1` builds as `math.add` then `variable.set`, with a retry message | p3 build output; p3 `marks` counted | pass |
| 47 | variables | `add "alpha" to list %items%` | `test/module/variable/scoping` 1/1 | pass (by test) |
| 48 | variables | a step that reads a variable never set stops; `set default` and `exists` are the ways out; `is empty` true for empty list and empty dict; a missing field stops | `test/plan/never-set`, in a full `plang --test`: 342, 341 pass, 1 skipped, at b8ffbc311; a missing field: `SchemaMissingTests`, 85 pass, at 9850b6a80 | pass |
| 49 | variables | `%!data%` holds the last result; `write to` keeps it | p1 `.pr`: `variable.set` Value `%!data%`; p1 output `42` | pass |
| 50 | variables | scoping: called goal sees caller's variables; fresh names land with the caller; parameters end with the call; loop item ends with the loop | tests `module/variable/scoping` 1/1, `module/goal/call` 5/5, `module/loop/foreach` 4/4 | pass |
| 51 | variables | `%!error.message%` is the handled error's text | p2 output `caught: boom` | pass |
| 52 | conditions | `if %n% is 3, call Three`, `if %n% > 2`, only the true one runs | p1 `n is three`; p2 `n is big` | pass |
| 53 | conditions | `and`, `or`, `==` | `test/module/condition/compound` 2/2 | pass (by test) |
| 54 | conditions | `else call` on one line; indented body skipped when false | `test/module/condition/if` 7/7 (`elsebranch`, `substepsfalse`) | pass (by test) |
| 55 | conditions | `return` inside `if`: `early`, else `late` | p2 output `early` for `done=true`; `IfReturnReturns` passes | pass (the `late` branch by test only) |
| 56 | conditions | operator list is on the condition module's page | `os/system/modules/condition/start.md` exists; `module/condition/operator` 12/12 | pass |
| 57 | loops | `foreach %list%, call Say item=%item%` prints each | p1 `lang: en`, `lang: is` | pass |
| 58 | loops | body writes reach the caller; item ends; dict with item and key; empty list | `module/loop/foreach` 4/4 | pass (by test) |
| 59 | calling-goals | `call Greet`; `call Double n=21, write to %answer%` gives 42 | p1, p2 outputs | pass |
| 60 | calling-goals | `return "x"` answers the goal | p2 output `early` | pass |
| 61 | calling-goals | plain call waits; `Parallel=true` answers a task | `module/goal/call` 5/5 | pass (by test, action form); the words that make the builder pick `Parallel` not tried |
| 62 | calling-goals | a call built as `Name="Early done=true"` stopped the run with `GoalNotFound (404)`; renaming the variable and rebuilding fixed it | p2, two builds | pass (one occurrence; cause unknown) |
| 63 | errors | unhandled error prints key, status, step; exit 1 | p2 run 1 | pass |
| 64 | errors | `read missing.txt, on error 404, write out …` prints and goes on | p2 output `no such file` and later lines | pass |
| 65 | errors | separate `on error retry 2 times` and `on error ignore` lines: `%attempts%` = 3 | p2 output `attempts: 3` | pass |
| 66 | errors | both clauses on one line fail to build (`StepsBroken`, Order not given) | p2 first build | pass |
| 67 | errors | `module/on/error` has 14 passing tests (chains, GoalFirst, nested) | test run 14/14 | pass |
| 68 | events | `before action output.write call Mark` runs Mark before writes (`marks: 2`) | p3 output | fail: the event path is built wrong. `before action output.write call Mark` builds `Event=%!app.type.step.on.start%` (5 of 5 builds), not the action's event, so the example is not a test of the action event; a teaching fix is pending. The earlier `marks: 2` came from `set %marks% = %marks% + 1` built set-before-add, now fixed (it builds `math.add` then `variable.set`); `marks: 3` would be right for the wrong reason. The page shows no output until the event builds right |
| 69 | events | `before each goal call X` hears the app's goals, not plang's own `/system/` goals | the built test `EachGoalIsTheAppsOwn` run in a scratch copy: 1 of 1 pass; `goal/this.cs:392-397`, `step/this.cs:118-123`, `action/this.cs:156-158` | pass (page rewritten; the earlier observation was of a build before this rule) |
| 70 | events | the other bind forms | `os/system/modules/on/event.description.md`; `module/on/event` 3/3 | pass for the text and the tests; which forms the tests bind not checked |
| 71 | events | `on.unbind` removes a binding | `os/system/modules/on/unbind.description.md` only | unverified |
| 72 | how-a-step-becomes-an-action | step to action table | `jq` over `.build/start.pr` of p1, p2, p3 | pass |
| 73 | how-a-step-becomes-an-action | the `jq` line prints index, text and actions | ran it | pass |
| 74 | how-a-step-becomes-an-action | action form `module.action(Param=value)` with `;` | tests such as `PlainCallWaits.test.goal` pass | pass (by test) |
| 75 | how-a-step-becomes-an-action | four modules have a generated `start.md` | `ls os/system/modules/*/start.md`: condition, file, loop, screen | pass |
| 76 | how-a-step-becomes-an-action | a rebuild with nothing changed builds nothing | claim 18c | pass |

## After decider-key (runtime2 b4a549d1c)

Rebuilt the CLI on b4a549d1c, then ran in a fresh scratch folder with no saved key and no `TYPESAFE_API_KEY`. Rows 10 and 26 describe the 403 the CLI gave before this merge; install.md and when-a-step-fails.md now describe what follows.

| # | Page | Claim | Check | Result |
|---|---|---|---|---|
| 77 | install | a first build with no key asks `Building needs a TypeSafe key for the decider. Paste it:` | ran `plang build --app.setting.create=true` with the key on stdin; the prompt printed, build saved, `plang` printed `Ada` | pass |
| 78 | install | the key is saved and not asked again | ran `plang build` again with empty stdin: no prompt, `Found 1 goals` | pass |
| 79 | install | with no one to answer, `MissingDeciderKey (401)` naming both ways; nothing is sent | ran with empty stdin: output as quoted; no request is evidenced by the failure coming before any HTTP error | pass for the output; "nothing sent" is the architect's statement and was not traced |
| 80 | install | in a non-app folder, `plang build` with no flag and no stdin gives `NoAppFound` | ran it | pass |
| 81 | when-a-step-fails | the trace holds `buildError` with key `MissingDeciderKey` | read `.build/traces/*/Start.json` | pass |
| 10b | install | the 403 of rows 10 and 26 no longer occurs with no key | the runs above | pass (replaced) |

## Cold reader, run 1 (a fresh agent given only doc/)

The agent installed (`dotnet build`), proved the install (`plang`, `plang --version`), wrote a goal that reads a JSON file and prints a field (`Ada`), and built and ran it. It used all 4 allowed builds. It did not reproduce the failed build of rows 29-29c.

| # | Page | Claim | Check | Result |
|---|---|---|---|---|
| 82 | when-a-step-fails | `- make the data feel nicer` as a third step always fails the build with `StepsBroken` | the agent built it: exit 0, `Saved Start`, the step's own text printed | **fail**: not always; the page now says one build failed and later ones did not |
| 83 | when-a-step-fails | `- make it better` | built exit 0; `plang` printed `Ada`, then `[ServiceError] NullReferenceException` | pass (observed once; page says so) |
| 84 | when-a-step-fails | a build that says `Saved` may still hold a wrong step | rows 82, 83 | pass |
| 85 | install | the key prompt prints when the key is piped on standard input | the agent's build 1 and my run (row 77) | pass |
| 86 | first-goal | `.build/start.pr` and `.build/traces/` exist after a build | the agent listed with `ls -a` and saw `.build` and `.data` only, not inside | pass (rows 19, 20) |

## Slice 3

Scratch apps `s1` and `s2`, built with the key from stdin, run with `plang`. Local servers on 127.0.0.1 (a static file server and a small echo server) served the http checks.

| # | Page | Claim | Check | Result |
|---|---|---|---|---|
| 87 | goals-in-other-folders | `call /tools/Shout` runs `tools/Shout.goal`, prints `from tools`; `Found 2 goals`; saved `Name="/tools/Shout"` | s1 | pass |
| 88 | goals-in-other-folders | `call tools/Shout` saved `Name="Shout"` and the run gave `GoalNotFound (404): Goal 'Shout' not found.` | s1 first build and run | pass (one build; cause untraced) |
| 89 | goals-in-other-folders | `os/system/modules/goal/call.notes.md` allows `Folder/Goal` | read at that file | pass (the text); contradicted by 88 |
| 90 | goals-in-other-folders | the repo's `sub/SubGoal` test is switched off | `test/module/goal/relative/GoalCallRelative.test.goal2` | pass |
| 91 | goals-in-other-folders | `call %which%` picks the goal; `test/module/goal` 8/8 | s1 printed `picked`; test run | pass |
| 92 | reading-a-file-line-by-line | read, `split … into lines`, foreach prints each line plus an empty one for the final newline | s1 output `name: ` | pass |
| 93 | reading-a-file-line-by-line | `drop the empty ones` in the sentence wrote no `Empty` | s2 `.pr`: `list.split` with Value and Separator only; output kept the empty line | pass (as seen) |
| 94 | reading-a-file-line-by-line | `list.split(…, Empty="drop")` drops it | s2 rebuild output | pass |
| 95 | http | `get` a local JSON file, `%weather.city%` | s1 `city: Reykjavik` | pass |
| 96 | http | `post` with headers and a JSON body arrives as POST, `Authorization: Bearer abc`, body `{"x":1}` | s2 against echo server | pass |
| 97 | http | `http.download` is for `download` steps | `os/system/modules/http/request.notes.md` | pass (text); not run |
| 98 | http | a public address works | not tried | unverified |
| 99 | timeouts | `timeout after 100ms, on error …` prints `timed out` | s1 | pass |
| 100 | timeouts | retry gets a fresh deadline; 3 attempts | `test/module/on/timeout` 2/2 | pass (by test) |
| 101 | timeouts | other duration forms (`10 seconds`, `2 minutes`) | `os/system/modules/on/timeout.description.md` | pass (text); not run |
| 102 | caching | `cache for 5 minutes` returns `first` twice after the file changed | s1 | pass |
| 103 | caching | `test/module/on/cache` 2/2 pass; recovery is never cached | test run | pass (by test) |
| 104 | caching | key and sliding forms | `os/system/modules/on/cache.examples.md`; `test/module/on/cache/basic/ReadWithKey.goal` exists | pass (text); sliding not run |
| 105 | caching | expiry; cache across runs | not tried | unverified |
| 106 | databases | the goals on the page (tables, insert, select, update, delete, lists and forms, data sources, delete data source, words in a where, upper and lower case, Setup once) | the built goal tests in `test/plan/db/`, run 45 of 45. The page's own blocks were not built as programs | pass (by test) |
| 107 | databases | error keys, data source names, the files, the question before a delete, the open-database setting, secret and encrypted values, a database in memory in a test | C# tests in `PLang.Tests/Modules/App/Modules/db/`, read | pass (by test) |
| 108 | databases | a list or dict column reads back as text; a column on a whole table renders as nothing in a template; a table saved to `.csv` reads back empty | run once in throwaway probes, no committed test | pass (not guarded) |
| 108b | databases | a data source can't be renamed; copying over an open database; what a database somebody gave you can do | from security's and code analysis runs and the source | unverified by a committed test |

## Cold reader, run 2 (a fresh agent given only doc/, slices 2 and 3)

Five tasks, 6 builds, key piped from a file and never printed. Local servers on 127.0.0.1.

| # | Page | Claim | Check | Result |
|---|---|---|---|---|
| 109 | goals-in-other-folders | `call /utils/Greet` runs a goal in a subfolder | agent task 1: `hello from utils` | pass |
| 110 | reading-a-file-line-by-line | the `list.split(…, Empty="drop")` form leaves no blank last line | agent task 2: three lines, no blank | pass |
| 111 | http | GET a JSON answer, read `%weather.city%` | agent task 3 | pass |
| 112 | http | POST sends the JSON body | agent task 3: body `{"hello":"world"}` arrived | pass |
| 113 | http | a header other than `Authorization` arrives | the test server reports only `Authorization`; the agent sent `X-Token` | unverified |
| 114 | timeouts | `timeout after 200ms, on error write out …` | agent task 4: `gave up waiting` | pass |
| 115 | caching | cached read returns the old value after the file changed | agent task 5: `first-value` twice, file held `second-value` | pass |
| 116 | first-goal | a build prints only the folder, the count, and `Saved` lines | agent saw also sub-goal lines, the key prompt and `Properties rejected` lines | **fail** as an implied limit; page now lists the extra lines |
| 117 | http | the page showed the echo server's fields as if PLang's | agent guessed `%reply.headers%` and got `VariableNotFound (404)` | **fail** (unclear); page now says the fields belong to the test server |

## Trust slice

Scratch apps `tr1`–`tr4` built with the key from stdin. Local loggers on 127.0.0.1 (ports 8767 for the decider, 8768 for the model) recorded each request's body and whether an `Authorization` header was present; key values and key lengths were not read. Row 118 is a recorded failure.

| # | Page | Claim | Check | Result |
|---|---|---|---|---|
| 118 | keys | a key marked sensitive is never printed (`PLang/app/module/llm/setting/this.cs:19-21`, `decider.setting.cs:20-23`) | the key is a `sensitive` value; `SensitiveKeyTests` (`WritingOutAKey_ShowsTheMask`, `TheSettingWrittenWhole_HasNoKey`) pass; not run as a built goal | pass (C# tests) |
| 119 | files-and-permissions | in the app's folder nothing is asked | `PLang/app/type/item/path/this.Authorize.cs` (`Standing`); `CheckOwnFolderTests` 13/13 | pass |
| 120 | files-and-permissions | outside the folder the holding app asks: `Allow an app to read "…"? The app in "…" asks for it. y: for this run, a: always, n: no, or say for how long` | `os/system/permission/HandlePermissionDenied.goal`; `HandlePermissionDeniedTests` 40/40 | pass (C# tests; not typed at a terminal) |
| 121 | files-and-permissions | `n` refuses with `PermissionDenied` | `HandlePermissionDeniedTests.No_RefusesWithPermissionDenied_AndGivesNothing` | pass |
| 122 | files-and-permissions | `y` lasts for the run, `a` is stored, a length is shown and needs a `y` | the goal; `HandlePermissionDeniedTests` | pass |
| 123 | files-and-permissions | with nobody to answer, nothing is given | `channel/type/stream/this.cs` (`NoAnswer` at end of input) | pass (read; not run) |
| 124 | files-and-permissions | a permission is for one place and verb | `module/permission/code/Default.cs` (`Check`, `Counts`) | pass (read) |
| 125 | files-and-permissions | a step's file actions are refused in any app's `.data` with `PermissionDenied` | `error/StoreDenied.cs`; `StoreDeniedTests` 17/17 | pass |
| 126 | files-and-permissions | `.data` can't be a link; no app sits in a folder named `.data` | decisions 192; `actor/this.cs` (`OutsideItsMaker`) | pass (read) |
| 127 | files-and-permissions | the os folder is read and run by every app | `this.Authorize.cs` (`Standing`) | pass (read) |
| 128 | files-and-permissions | no step revokes a stored permission | `module/permission/` has `check`, `give`, `request` | pass (read) |
| 129 | files-and-permissions | a program or DLL from the app's folder runs as the user with no question | decision 194 in `.bot/identity/architect/summary.md` | pass (read; not run) |
| 130 | files-and-permissions | a program plang holds to a folder reads the `.data` in it; on Windows a folder every user can write lets them change plang | decisions 193 and 194, `.bot/identity/architect/review-brief.md` | unverified (not run) |
| 131 | keys | the saved decider key is in `.data/setting/data.sqlite` in plain text | searched the file with the key file as the pattern (`grep -c -F -f`), 1 matching line in each of two apps; neither value displayed | pass |
| 132 | keys | the store file is `-rw-r--r--`, in a folder that opens as `rwx------` | `ls -l .data/setting` (file 644); then a scratch app with `.data` 755, `.data/setting` 755, `data.sqlite` 644 opened with the current build: `stat -c %a` gave `.data` 755, `.data/setting` 700, `data.sqlite` 644; `store/sqlite/this.cs:109-114` | pass (Linux only; Windows sets nothing, not run) |
| 133 | keys | the identity's private key is stored plain, in the settings store | `module/identity/setting/this.cs` (an `[Own]` setting), `identity/type/identity.cs` (`[Store, Sensitive] Secret`) | pass (read; the file not searched) |
| 134 | keys | a run with no model key stops with `MissingLlmKey (401)` naming both ways | ran the finding-i app with `OPENAI_API_KEY` unset | pass |
| 135 | what-leaves-the-machine | a run of built goals made 0 requests to the decider or model endpoint | ran `ReadOutside` with both endpoints pointed at loggers | pass |
| 136 | what-leaves-the-machine | a build POSTs `model`, `questions`, `state` with `Authorization`, `Content-Type`, `Content-Length`, `Host` | logger entry for one build | pass |
| 137 | what-leaves-the-machine | the build body carried a step's literal text, the module catalog (37,499 bytes), not a file's contents, not the app path | grep of the logged body: `hunter2-literal` found, `SECRETCONTENT123` 0, folder path 0 | pass for the one request |
| 138 | what-leaves-the-machine | a model step POSTs `model`, `messages`, `temperature`, `max_completion_tokens` | logger entry | pass |
| 139 | what-leaves-the-machine | a variable in the message is sent as its value; a missing one fails the step; a value holding `%x%` is not read again | `llm/query.cs:62-83`, `code/OpenAi.cs:70-74`; `RequiredVariableTests` 4/4 and `MessageRenderProbeTests` 2/2 pass | pass as C# tests; not re-run as a live request (the earlier logger entries showed the old behaviour, now fixed) |
| 140 | what-leaves-the-machine | a rebuild with nothing changed builds no goal | row 18c | pass; request count not taken |
| 141 | what-leaves-the-machine | no other request than those named | not measured | unverified (no packet capture) |
| 142 | identity-and-signing | `get identity` makes a `default` identity in an app with none | ran `tr4`: `has identity: default` | pass |
| 143 | identity-and-signing | sign then verify prints `Valid: true` | ran `tr4` | pass |
| 144 | identity-and-signing | the 7 named signing tests pass (9 of 9 in `test/module/signing`) | ran them | pass |
| 145 | identity-and-signing | `identity.export` refuses with `ExportWaitsForCriticalActions` | ran `ExportKey`: `export: ExportWaitsForCriticalActions` | pass; no test found |
| 146 | code-from-elsewhere | a sub app is never made outside its maker's folder or in its maker's stores: `OutsideItsMaker (400)` | `PLang/app/actor/this.cs:177-184`; `SubAppRootTests` 4/4 | pass |
| 147 | code-from-elsewhere | a sub app needs a permission outside its folder, and its maker can act through it by writing into it | decisions 193 and 9 in `.bot/identity/architect/summary.md`; `this.Authorize.cs` | pass (read) |
| 148 | code-from-elsewhere | a sub app writes no shared object | `Documentation/v0.2/apps.md`; guard `SharedEntryWritesTests` not run | unverified |
| 149 | what-plang-does-not-guarantee | the platform of all runs is Linux | the machine | pass |
| 150 | what-plang-does-not-guarantee | an app's text reaches a shared terminal as written | `.bot/identity/security/v1` finding 3 | pass (security's run to a shared stream; not a real terminal) |

## Cold reader, run 3 (a fresh agent given only doc/, the trust pages)

Six questions answered from the pages and three checks run (1 build): a read outside the folder with nobody to answer (`PermissionDenied` after the question), a read inside `.data/` (`PermissionDenied`, no question), `identity.export` (`ExportWaitsForCriticalActions`). All matched the pages. The agent never read a key.

| # | Page | Claim | Check | Result |
|---|---|---|---|---|
| 151 | identity-and-signing | `identity.export` as in row 145 | agent's check | pass |
| 152 | first-goal | a build prints only the lines listed | the agent saw `{"action":"file.read","key":"PermissionDenied",…}` at build time | **fail** (page now describes the diagnostic lines; cause untraced) |
| 153 | identity-and-signing | the page said identities live in `.data/data.sqlite` | an identity is a setting, so it is in `.data/setting/data.sqlite` (row 133) | **fail** (page corrected) |
| 154 | code-from-elsewhere | what a reviewer should look for | the agent found no list | page now has a list of what these runs touched; the list is not complete |

## Programmer pages, set 2 (testing, settings, modules)

Scratch apps `ts1` (tests) and `st1` (settings), built with the key from stdin. Branch `docs/doc-programmer-2`, cut off runtime2 14ef2a06a; the CLI rebuilt on it.

| # | Page | Claim | Check | Result |
|---|---|---|---|---|
| 155 | testing-your-goals | a `*.test.goal` with `assert … equals` passes under `plang --test` | ts1 `MathIsSane`: `[Pass]` | pass |
| 156 | testing-your-goals | a failing assert prints expected, actual, variables | ts1 `sub/Fails`: output as quoted | pass |
| 157 | testing-your-goals | `--test` exit 1 on a failure or a stale test, 0 on all pass | ran each, `$?` | pass |
| 158 | testing-your-goals | `plang --test sub` runs a folder; `plang --test X.test.goal` runs one file; `--test Ask` (a name, no folder) gives `NotFound (404): Directory not found: /Ask` | ran each | pass |
| 159 | testing-your-goals | a changed `.goal` without a rebuild is `[Stale]`, exit 1 | ran after editing | pass |
| 160 | testing-your-goals | `.test/results.json` is written; junit with `--test.setting={"format":"junit"}` | ran: `.test/junit.xml` and `.test/results.json` exist; junit shape as quoted | pass |
| 161 | testing-your-goals | `docs/modules/testing.md` shows results.json as `{summary, builderVersion, runs}` | the file here is an array of `{duration, hash, name, path, status, stdout, timings}` | **fail** (the page claims only that a results.json is written; the old doc differs: sent to plang-docs) |
| 162 | testing-your-goals | an unknown test setting is refused `UnknownSetting` | ran `--test.setting.bogus=1` | pass |
| 163 | testing-your-goals | `X.test.llm.json` is written on the first run: list of `{request, response}`, request keys `max_completion_tokens, messages, model, temperature`, no key text in it | ran `Ask.test.goal`; read the keys with `jq`; searched the file with the key file as the pattern: 0 matches | pass |
| 164 | testing-your-goals | a later run answers from the file with no key and a dead endpoint | `env -u OPENAI_API_KEY OPENAI_API_ENDPOINT=http://127.0.0.1:1 plang --test Ask.test.goal`: pass | pass |
| 165 | testing-your-goals | `--test.setting.llm=live` asks every time | same with the dead endpoint: `Connection refused (127.0.0.1:1)`, file unchanged | pass |
| 166 | testing-your-goals | a changed prompt is a new question | `Documentation/v0.2/building_plang_tests.md` "A Test's LLM Answers" | unverified (read, not run) |
| 167 | testing-your-goals | `ask the model "…"` always builds to a correct `llm.query` | the first build of `Ask.test.goal` gave `Message=%!data%` and the prompt as `Model`, and the test failed with `NullReferenceException`; a rebuild with a different prompt text built correctly | **fail** as an always (same cause as finding E; reported) |
| 168 | settings | `%!llm.setting.cache%` reads `use`; `set` to `skip` lasts for the run only | st1 `Start`, run twice | pass |
| 169 | settings | `save %!build.setting%` keeps it for the next run; `remove` restores the default | st1 `Keep`, `Show`, `Drop`, `Show` | pass |
| 170 | settings | the saved row is in `.data/setting/data.sqlite` | the file exists in st1; the row's table not read | pass for the location of the store; unverified for the row |
| 171 | settings | `--module.llm.setting.cache=skip` sets it for that run | `StartTests.AModulesSetting_IsReadThroughTheRegistry` (60/60) | pass (C# test) |
| 172 | settings | a `--build.setting…` flag switches the build mode on | `plang Show --build.setting.cache=use` printed `Building path:` and ran a build | pass |
| 173 | settings | the refusals: `UnknownSetting` for a path nothing answers, `ArgumentRefused` for a bad value, a mode word given a value, a second goal, a path without `--` | ran each in an empty folder, output as quoted | pass; `--debug=Start`'s own message is unreadable (reported) |
| 174 | settings | `--llm.setting.cache=skip`, without `module`, is refused | ran: `UnknownSetting`, `'llm' is no member of app` | pass |
| 175 | settings | precedence of a flag over a saved row | the run that tried it ran a build instead | unverified |
| 176 | modules | `PLang/app/module/` holds the 34 folders listed (and the table has 34 rows) | `ls PLang/app/module` | pass |
| 177 | modules | each listed module but `cache` has `os/system/modules/<m>/module.description.md` | looped over them | pass |
| 178 | modules | condition, file, loop, screen have a generated `start.md`, `db` a short one by hand | `ls os/system/modules/*/start.md` | pass |
| 179 | modules | `ai`, `install`, `plang` hold prompt files and templates only | `ls` of each | pass |
| 180 | modules | the one-line purposes | the first sentence of each `module.description.md` | pass |

## Cold reader, run 4 (a fresh agent given only doc/, testing, settings, modules)

Five tasks, 2 builds, key piped from a file and never printed. Passing and failing tests, a stale test, a setting read, changed for a run, kept and dropped, a flag, five refusals and the module map all matched the pages.

| # | Page | Claim | Check | Result |
|---|---|---|---|---|
| 181 | testing-your-goals | passing and failing test, suite, one file, stale, exit codes | agent tasks 1 and 2 | pass |
| 182 | testing-your-goals | the console failure block shows an assert's message | the agent saw the message only in `.test/junit.xml` | **fail** as implied by the page; page now says the console block does not show it |
| 183 | testing-your-goals | staleness follows the file's text | the agent rewrote the file with the same text: not stale | pass (page now says so) |
| 184 | testing-your-goals | how a test calls the goal under test | the agent used `call Add a=2, b=3, write to %sum%`, and it ran | pass (page now shows it) |
| 185 | calling-goals | a mis-built call shows only as `GoalNotFound` | the agent's build gave the test's own goal as the callee: `Call stack overflow: exceeded 1500 frames` | **fail** as the only form; page now has the loop form |
| 186 | settings | read, set for a run, keep, drop, flag, refusals | agent task 3 and 4 | pass |
| 187 | modules | the action's `description.md` lists step texts and what they build to | for `timer/sleep`, `crypto/hash`, `error/throw` it is one line; parameter names are in `.examples.md` | **fail**; page now says so |
| 188 | modules | the table finds sleep, hash, throw | agent task 5: `timer`, `crypto`, `error` | pass |
| 189 | events | `event.setting.goal` `all` lets an event hear plang's own goals; read each time an event is about to run | `event/setting/this.cs`, `event/on/side.cs:53–58` | read, not run |
| 190 | events | `in api/*` is the folder beside the goal whose step says it; `in /api/*` from the root; a later goal is heard; `..` refused | `goal/pattern/this.cs:13–19`, `goal/list/this.cs:210–215` | read, not run |
| 191 | events | a variable's own moments are `%!app.variable["x"].on.set%` | `type/item/variable/this.cs:105–117`, `on/event.examples.md` | read, not run |
| 192 | events | a sub app takes in the maker's events first; `Sub=none` keeps one out; the sub app cannot take one off | `event/list/this.cs:164–195`, `event/this.cs:42,55–58`, `event/inherited/this.cs` | read, not run |
| 193 | events | events load on the first ask; a failed load fails the ask | `event/list/this.cs:5–17,155–195` | read, not run |
