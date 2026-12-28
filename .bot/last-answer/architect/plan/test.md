# last-answer, the tests

One row, one test. "Plang" is a test in words under `test/plan/last-answer/`, built by the builder, at the path of what it tests. "C#" is an edge or a refusal. The test designer fills in "Today" from a run on runtime2 fd2306a4c.

## Stage 1: a goal that something else calls has a `%!data%` of its own

| # | What holds | Today | Where |
|---|---|---|---|
| 1 | `read a.txt`, `save %!data% to b.txt`, with `before saving a file, call Check`, whose goal has steps of its own: `b.txt` holds what `a.txt` holds | red: b.txt is saved empty | plang |
| 2 | First in Check, `%!data.path%` is where the save goes and `%!data.value%` what it saves | red: `%!data%` is the event, it has no `path` | plang |
| 3 | `set %file% = %!data%` first in Check: `%file.path%` and `%file.value%` are right in its third step too | red: `%file%` is the event | plang |
| 4 | `after reading a file, call Seen`: first in Seen, `%!data%` is what the read answered | red: Seen reads the event, not what the read answered | plang |
| 5 | `set output channel as LogIt`, `write out "hello"`: `save %!data% to log.txt` in LogIt puts `hello` in the file | red: `%!data%` is the channel that was set (worded `save`: no step appends to a file) | plang |
| 6 | A goal on the error channel reads the failure in `%!data%`: `%!data.message%`, `%!data.key%` | red: `%!data%` is not set | plang |
| 7 | `save %!data% to …, on error call MakeRoom, then retry`: the first try fails, MakeRoom has steps of its own, and the retry saves what the first try would have | red: the retry saves what MakeRoom answered last | plang |
| 8 | `/system/permission/HandlePermissionDenied` of an app's own: `%!data.verb%` and `%!data.path%` say what was asked for, and `%verb%` and `%path%` do still | red: `%!data%` is not set | plang |
| 9 | `set %name% = "Ann", %age% = 5` in one step sets both | green | plang |
| 10 | S827 and S828, no longer skipped | red: S827 saves "", S828 sends no content | C# |
| 11 | `save %!data% to b.txt`: in Check, `%!data.value%` is what the read answered, never the properties themselves | red: `%!data%` is the text read, it has no `value` | C# |
| 12 | A property the step left out has its default in `%!data%`; one with no default is empty | red: `%!data%` is the event, it has no `path` | C# |
| 13 | A step's secret in a property: `write out %!data%` and `write out %!data.value%` show `****` | red: `%!data%` is the event (`ValueTooDeep`, no `value`) | C# |
| 14 | A property that names a variable never set: Check reads the other properties, and reading that one is the error the step itself gives | red: the event goal reads no property | C# |
| 15 | A property that is a file: an event whose goal doesn't read it opens no file | green: nothing opens it | C# |
| 16 | An event's goal that itself saves a file, with another event on that: each has its own `%!data%`, and the outer goal's is its own again after | red | C# |
| 17 | Two parallel runs of a goal with an event each: each Check reads its own | red: `%!data%` is not set in the run | C# |
| 18 | A goal a step calls reads the caller's last answer first, and its last answer is the caller's `%!data%` when it returns: as today | green | C# |
| 19 | A recovery that succeeds with no retry: `%!data%` after the step is the recovery's answer, as today | green | C# |
| 20 | First in a recovery's goal, `%!data%` is what the failed action found, as today | green | C# |
| 21 | `%message%` in a channel's goal is a variable never set: an error, as any other | red: `%message%` reads | C# |
| 22 | A run saved inside Check, called by a real event, and gone on in a new app: what Check kept of `%!data%` in a variable is there, and `%!data%` itself is not set | green | C# |
| 23 | Before a variable is set, and before a channel is written: `%!data%` is the value on its way in | red: the last answer, both | C# |
| 40 | `before goal CreateUser, call Check`, `call CreateUser name="Ann", age=5`: first in Check, `%!data.name%` is Ann and `%!data.age%` is 5 | red: `%!data%` is the event, it has no `age` | plang |
| 50 | `ask llm %!data%, validate with Check, on error call Fix, then retry`: after Check has run steps of its own, the retry sends what the first try sent | red: the retry sends what the validator's last step answered | C# |
| 51 | First in a validator, `%!data%` is the answer it judges; the program's own is as it was after the step's failure | red: the validator reads the program's, and its answers stay there | C# |
| 52 | A tool the model calls, and the goal on a tool call, have a `%!data%` of their own: first the arguments, and what the goal is handed | red: both read the program's | C# |
| 53 | A request's goal for each chunk, and for progress: first in it, `%!data%` is the chunk or the progress, and the program's own is as it was | red: the goal reads the program's, and overwrites it | C# |
| 54 | `call CheckAll item=%!data%, on error call Fix, then retry`, where CheckAll has steps of its own and fails once: the second try gets the same item | red: the second try gets another item | C# |
| 55 | A goal's answers never reach its caller's `%!data%` while it runs, whoever started it: a step, a template's `callGoal`, a page in PlangOS's shell | red: a step's goal and a template's both leave their answers | C# |
| 56 | `run program …, on output call X`: first in X, `%!data%` is the line | green | C# |
| 57 | `read a.txt`, then a run saved in the same goal and in one it calls: the snapshot holds nothing of what `a.txt` holds, and `%!call.scope.parameter%` doesn't list `!data` | red: the snapshot holds the content, and !data is listed | C# |
| 61 | Row 57 for what is handed over: a run saved inside a recovery, an event's goal before a save, and a goal called for a program's line. The snapshot holds nothing of it that no variable holds | green | C# |
| 62 | `before saving a file, call Check`, `save %GUID% to a.txt`, and Check keeps `%!data.value%` in `%seen%`: both are GUIDs, and not the same one | green on the branch | plang |
| 63 | Nothing is worked out before the event asks. A value that counts its reads, in a text with variables: with an event that reads nothing it's read once, by the action; with one that reads only `%!data.path%` the value is still read once; the same for a C# event, such as debug's | red on the branch: read twice | C# |
| 64 | `save %text% to a.txt`, and the event's goal sets `%text%`: `a.txt` holds what the goal set | green on the branch | plang |
| 65 | `on error call Fix, then retry`, where Fix sets the variable the option names: the second attempt uses the new value, and its event sees the new one | green on the branch | C# |
| 66 | An action with an event that only looks does and answers what it does with none: a set of a text with variables in it, a call's parameters, a condition, a loop, an option left out, one naming a variable never set (the same error), a secret, a signed value (its signature follows), a file not yet read (it stays unread until the action reads it) | green on the branch | C# |
| 67 | A file an option names, opened by the event and changed on the disk before the action runs: the action uses what the event read | green on the branch | C# |
| 68 | `before goal CreateUser, call Check`, `call CreateUser id=%GUID%`: the goal gets the id Check saw | green on the branch | C# |
| 69 | An option is read with the step's variables, never the event's: `before saving a file, call Check text="mine"`, `save %text% to a.txt`: `%!data.value%` in Check is the step's text | green on the branch | C# |
| 70 | Check does `set %file% = %!data%`, and the program changes `%text%` after the save: `%file.value%` is still what was saved | green on the branch | C# |
| 72 | `before each http.request, call OnlyMyServers`, which throws "not allowed", and the step has `on error write out %!error.message%`: "not allowed" is written. The same for a C# fault in an option the event reads | green on the branch | C# |
| 73 | A failing event before each step, and one after an action: the step's `on error` isn't asked, and the error is the goal's, which its caller's `on error` takes | green on the branch | C# |
| 74 | An event before a save that isn't waited for, whose goal reads `%!data.value%` after the program has changed the variable: it reads what was saved. A file named by an option isn't read for it | red on the branch: the later value is read; the file half is green | C# |
| 58 | A run saved while the goal's last answer is a running program: the save goes through, whether a variable holds it or not | green | C# |
| 59 | `remove %order%` of a goal's own parameter removes it, and a read after it never finds the caller's `%order%` | red: the parameter is still there after the remove | C# |
| 41 | The same for a goal called with nothing: `%!data%` is an empty dict, `{}`, and never the caller's last answer | red: the caller's file, not `{}` | C# |
| 42 | Before a step: `%!data.text%` is the step's text | red: the event has no `text` | C# |

## Stage 2: a write never waits for itself

| # | What holds | Today | Where |
|---|---|---|---|
| 24 | `write out %r.exists%`, where the path needs a permission and an event before the check writes a line out: both lines come, and the app goes on | red in C#: a stream channel write times out. The plang test is green: a test run's output channel holds nothing | plang |
| 25 | The same in a sub app with no event, where the maker's handler writes a line out | red by hand: the built sub app stops for good in a real run. Its plang test is green as in 24; no C# test reproduces it | plang |
| 26 | Many tasks write lines at once: each line is whole, as today | green | C# |
| 27 | A value that fails as it's written answers its own error, and the next write goes through | green | C# |
| 28 | A large file written to a channel costs no more memory than today (it is held once): a byte pin between once and twice | green: held once (33.6 MB for a 32 MB binary file) | C# |

## Stage 3: the build's checks

| # | What holds | Today | Where |
|---|---|---|---|
| 29 | `%!data%` in the first action of a block (an `if`'s, an `on error`'s, a loop's) is refused when the step doesn't name it, and the refusal says to write the value the step names | red: all three taken | C# |
| 30 | The same answer for a step that does name `%!data%` is taken | green | C# |
| 48 | Row 29 with the block written as indented steps: refused the same | red: the indented block is taken | C# |
| 49 | `add 1 and 2`, then `write out "b"`, where the first answer leaves the second step out: the retry asks for both, and the writer is told why the first is refused | red: step 0 is refused after the last round, and the goal is saved broken | C# |
| 60 | `add %price% and %tax%`, where the second answer sets `%price%`: the decider is asked whether the step changes `%price%`, and the step is refused on a no. `divide %price% by 2` is asked the same, and taken on a yes | green | C# |
| 31 | `%!data%` in the second action of a block is taken | green | C# |
| 32 | `isTrue`, `isFalse`, `isNull` and `isNotNull` of a written value are refused; of a variable they're taken; `equals` of a written value is taken | refusals red; the taken ones green | C# |
| 33 | `delete 'workspace', recursive, ignore if not found` answered with `Key="NotFound"` is asked of the decider, and taken when it says yes | red: `your answer writes "NotFound"` | C# |
| 34 | A key the step doesn't write (`WorkspaceGone`, or `NotFound` on a plain `on error call X`) is asked too, and refused when the decider says no | red: refused by the code, the decider is not asked | C# |
| 71 | `delete 'gone.txt', ignore if not found` goes on when the file isn't there; the same step on a file the app may not touch stops with `PermissionDenied`; and `delete %pth%, ignore if not found` with a name never set stops with `VariableNotFound` | green on the branch | plang for the first, C# for the other two |
| 43 | `divide %price% by 2` answered with `math.divide` alone, and a next step that doesn't read `%!data%`: refused, and the refusal names what is lost | red: taken | C# |
| 44 | The same is taken when the set follows, when the next step reads `%!data%`, when it is the goal's last step, when the next step calls a goal, and when the step has an `on error` | green | C# |
| 45 | `check if file 'a.txt' exists` answered with `file.exists` alone and used by nothing: refused | red: taken | C# |
| 46 | `file.save`, `output.write`, `signing.verify` and `sort %people%` are never refused by it | green | C# |
| 47 | `add 5 to %total%`, then `write out %total%`: the new total is written | green | plang |

## What `permission-gate` left (its decision 80)

| # | What holds | Today | Where |
|---|---|---|---|
| 35 | A link moved between the gate's yes and the opening, one case each: the database file, a DLL's load, the browser's profile, the screen's display, a sandbox's folder: `PlaceMoved`, and nothing outside is opened | green; red with each look taken away (five cases) | C# |
| 36 | A folder link moved over a file with `overwrite` | green; red with the guard taken away | C# |
| 37 | A stat of an entry that becomes a link as it's asked: asked again, never answered for what it leads to | green; red with the guard taken away | C# |
| 38 | A stat of what goes by its name (a device, a program) is looked at after | green; red with the guard taken away | C# |
| 39 | A copy of a folder where an entry has become a link since: refused | green; red with the guard taken away | C# |
