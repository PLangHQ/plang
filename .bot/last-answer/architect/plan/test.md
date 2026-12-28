# last-answer, the tests

One row, one test. "Plang" is a test in words under `test/plan/last-answer/`, built by the builder, at the path of what it tests. "C#" is an edge or a refusal. The test designer fills in "Today" from a run on runtime2 fd2306a4c.

## Stage 1: a goal that something else calls has a `%!data%` of its own

| # | What holds | Today | Where |
|---|---|---|---|
| 1 | `read a.txt`, `save %!data% to b.txt`, with `before saving a file, call Check`, whose goal has steps of its own: `b.txt` holds what `a.txt` holds | | plang |
| 2 | First in Check, `%!data.path%` is where the save goes and `%!data.value%` what it saves | | plang |
| 3 | `set %file% = %!data%` first in Check: `%file.path%` and `%file.value%` are right in its third step too | | plang |
| 4 | `after reading a file, call Seen`: first in Seen, `%!data%` is what the read answered | | plang |
| 5 | `set output channel as LogIt`, `write out "hello"`: `append %!data% to log.txt` in LogIt puts `hello` in the file | | plang |
| 6 | A goal on the error channel reads the failure in `%!data%`: `%!data.message%`, `%!data.key%` | | plang |
| 7 | `save %!data% to …, on error call MakeRoom, then retry`: the first try fails, MakeRoom has steps of its own, and the retry saves what the first try would have | | plang |
| 8 | `/system/permission/HandlePermissionDenied` of an app's own: `%!data.verb%` and `%!data.path%` say what was asked for, and `%verb%` and `%path%` do still | | plang |
| 9 | `set %name% = "Ann", %age% = 5` in one step sets both | | plang |
| 10 | S827 and S828, no longer skipped | | C# |
| 11 | `save %!data% to b.txt`: in Check, `%!data.value%` is what the read answered, never the properties themselves | | C# |
| 12 | A property the step left out has its default in `%!data%`; one with no default is empty | | C# |
| 13 | A step's secret in a property: `write out %!data%` and `write out %!data.value%` show `****` | | C# |
| 14 | A property that names a variable never set: Check reads the other properties, and reading that one is the error the step itself gives | | C# |
| 15 | A property that is a file: an event whose goal doesn't read it opens no file | | C# |
| 16 | An event's goal that itself saves a file, with another event on that: each has its own `%!data%`, and the outer goal's is its own again after | | C# |
| 17 | Two parallel runs of a goal with an event each: each Check reads its own | | C# |
| 18 | A goal a step calls reads the caller's last answer first, and its last answer is the caller's `%!data%` when it returns: as today | | C# |
| 19 | A recovery that succeeds with no retry: `%!data%` after the step is the recovery's answer, as today | | C# |
| 20 | First in a recovery's goal, `%!data%` is what the failed action found, as today | | C# |
| 21 | `%message%` in a channel's goal is a variable never set: an error, as any other | | C# |
| 22 | A run saved inside Check and gone on in a new app reads the same `%!data%` there | | C# |
| 23 | Before a variable is set, and before a channel is written: `%!data%` is the value on its way in | | C# |
| 40 | `before goal CreateUser, call Check`, `call CreateUser name="Ann", age=5`: first in Check, `%!data.name%` is Ann and `%!data.age%` is 5 | | plang |
| 41 | The same for a goal called with nothing: `%!data%` is empty, and never the caller's last answer | | C# |
| 42 | Before a step: `%!data.text%` is the step's text | | C# |

## Stage 2: a write never waits for itself

| # | What holds | Today | Where |
|---|---|---|---|
| 24 | `write out %r.exists%`, where the path needs a permission and an event before the check writes a line out: both lines come, and the app goes on | | plang |
| 25 | The same in a sub app with no event, where the maker's handler writes a line out | | plang |
| 26 | Many tasks write lines at once: each line is whole, as today | | C# |
| 27 | A value that fails as it's written answers its own error, and the next write goes through | | C# |
| 28 | A large file written to a channel is never held whole: a byte pin between the two states | | C# |

## Stage 3: the build's checks

| # | What holds | Today | Where |
|---|---|---|---|
| 29 | `%!data%` in the first action of a block (an `if`'s, an `on error`'s, a loop's) is refused when the step doesn't name it, and the refusal says to write the value the step names | | C# |
| 30 | The same answer for a step that does name `%!data%` is taken | | C# |
| 31 | `%!data%` in the second action of a block is taken | | C# |
| 32 | `isTrue`, `isFalse`, `isNull` and `isNotNull` of a written value are refused; of a variable they're taken; `equals` of a written value is taken | | C# |
| 33 | `delete 'workspace', recursive, ignore if not found` answered with `Key="NotFound"` is taken | | C# |
| 34 | A key plang doesn't have, that the step doesn't write, is refused | | C# |
| 43 | `divide %price% by 2` answered with `math.divide` alone, and a next step that doesn't read `%!data%`: refused, and the refusal names what is lost | | C# |
| 44 | The same is taken when the set follows, when the next step reads `%!data%`, when it is the goal's last step, when the next step calls a goal, and when the step has an `on error` | | C# |
| 45 | `check if file 'a.txt' exists` answered with `file.exists` alone and used by nothing: refused | | C# |
| 46 | `file.save`, `output.write`, `signing.verify` and `sort %people%` are never refused by it | | C# |
| 47 | `add 5 to %total%`, then `write out %total%`: the new total is written | | plang |

## What `permission-gate` left (its decision 80)

| # | What holds | Today | Where |
|---|---|---|---|
| 35 | A link moved between the gate's yes and the opening, one case each: the database file, a DLL's load, the browser's profile, the screen's display, a sandbox's folder: `PlaceMoved`, and nothing outside is opened | | C# |
| 36 | A folder link moved over a file with `overwrite` | | C# |
| 37 | A stat of an entry that becomes a link as it's asked: asked again, never answered for what it leads to | | C# |
| 38 | A stat of what goes by its name (a device, a program) is looked at after | | C# |
| 39 | A copy of a folder where an entry has become a link since: refused | | C# |
