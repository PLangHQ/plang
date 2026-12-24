# never-set: the architect's log

Cut from runtime2 aec406663 (the merge of `build-checks`), 2026-12-23. The plan (`plan/start.md`) and the tests (`plan/test.md`) went to the test designer 2026-12-24.

**Done 2026-12-24; Ingi gave the go to merge the same day ("yes merge"), and plang-docs merges it.** The codeanalyzer (v1, v2, the final review 018f17390 and what came after it, 61a0040c7), the tester, security (its leak fixed and re-run) and the auditor passed it; the docs are in. Left on purpose, all in the backlog: what joins a failure changes the error a variable holds (22), error messages that quote a value (21), a resolve error rebuilt from its parts, the required-option guard that reads twice, a plain `%` in a text, a build warning for a variable set only in a branch.

**Next:** the schema branch. Its plan is talked through with Ingi first: each addition to the locked core for his yes, and whether a schema holds expressions (an `if`, a calculation).

## What this is

`run git push %branch%`, with `%branch%` never set, runs plain `git` today: an option that can't be read acts as one the step left out. After this branch the step stops and names the variable.

## Replaced

| Was | Replaced by | What changed |
|---|---|---|
| The first shape: each option is replaced by its settled Data (`data.Settle()`) before the action runs | The shape below | The codeanalyzer broke it by running it (`codeanalyzer/settle.md`, e7abc69d0): handlers read an option as the step wrote it, two of them permission checks. A fenced program with `Write=["%given%"]` and `%given%` null ran free and wrote outside its folders |
| `if` and `assert` read null for a variable never set (Ingi, 2026-12-22) | 3 | they stop, as every step does |
| `call Foo cc=%cc%`, never set, runs with `%cc%` unset in Foo | 3 | it stops in the caller |
| My suggestion that a missing field is an error too | 4 | fields stay as they are in this branch; the schema branch settles them |
| Mine: a missing field given to a call, or a loop's item, binds null | 8 | it stays a name with nothing in it; the check asks for the name, not the value |
| "The fault is the actions' own, so it's mended there" (a value of the wrong type, below) | 9 | said once in the generated dispatcher, and by `timeout` and `cache` themselves |
| Mine: the C# exception's error goes into the refusal's list, said in the generated dispatcher | 16, 19 | it's recorded on the frame, in the action's dispatch: the found error can be one a variable holds, and it grew at each run |
| "A name that calls a method is not asked" | 14 | true only for plang's own names, whose whole path is read; it was written when the check read the value |

## Decisions

| # | Decision | Whose |
|---|---|---|
| 1 | A `%!…%` name that is real and holds nothing now (`%!error%` with no error) prints nothing in a text, and an option may name it. Today a text prints the name itself. | Ingi, 2026-12-23: "yes agree, it's basically empty/null, so as you suggest" |
| 2 | No option is replaced or opened by the check: it asks each variable the option names whether it's there, and leaves the option as the step wrote it | the codeanalyzer's finding, the architect |
| 3 | Reading a variable that was never set is an error in every kind of step. Outside it: writing it, listening to it, asking whether it exists | Ingi, 2026-12-23: "but shouldn't we always throw error if variable isn't initialized except for variable.set and when listening to a variable"; 2026-12-24, asked with this scope and this order of branches: "Ok, I agree". Asking whether it exists is my addition |
| 4 | Variables only: a missing field stays as it is today until the schema branch, which comes right after this one | Ingi, 2026-12-24: "Ok, I agree" |
| 5 | A template file keeps printing nothing for a name never set (`{{ name }}`) | Ingi, 2026-12-24, shown the plan's table and this suggestion: "I'm happy, don't send to coder, first few questions" |
| 6 | Tests first: the architect lists them (`plan/test.md`), the test designer writes them and they're seen red before the coder starts; the coder can't change one to make it pass. The coder gets no draft code; the architect's expected code goes to Ingi and is compared when the coder reports | Ingi asked ("should we send to test designer, full tdd??"), 2026-12-24, shown this: "Ok. go" |
| 7 | On a name of plang's own, a member of nothing is nothing: `%!error.message%` with no error is null, as `%!error%` is. So `set %y% = %!error%` with no error sets null (refused today) | the architect, from decision 1; told Ingi 2026-12-24 |
| 8 | Null and "no value given" are two things. `set default` fills only what has no value and leaves a null alone, as today. In a callee, a missing field given is a name with nothing in it, as today; a null written in the call (`phone=null`) is null there (today it isn't bound, and the caller's own is read) | Ingi, 2026-12-24, on my suggestion that `set default` fill a null: "what if the other party specifically set it to null, isn't it only set when no value has been set, data.isinitialized=false?". The rest follows from it, the architect |
| 9 | An option its type refused is the answer when the handler ended in an exception plang didn't raise; `timeout` and `cache` say it before the action. Not when the handler succeeded: the work is done and a retry would do it twice. That half is in the backlog | the codeanalyzer's probe 2, the architect |
| 10 | A clause's refusal is recorded on the action's frame, so `%!error%` in the step's recovery is that error | the architect, by reading |
| 11 | Plang says empty, never null; the teaching teaches what is meant (nothing in it, or never set), not a phrase | Ingi, 2026-12-24: "empty can be "" or null underneath, but it's a natural language", "remember plang is intent based programming language" |
| 12 | `foreach %words%, call X item=%word%` names the loop's item `%word%`, and the call gets the argument too; the same for `key=` | the syntax in the repo's CLAUDE.md; that the call gets it too is mine. It reverses my proposal of 2026-09-25 (`builder-formal/claude-md-proposals.md`: "never `item=%product%`"), which was never applied to CLAUDE.md. Told Ingi 2026-12-24 |
| 13 | Not a wrong build: an option written with its default value is left out of the row and stands among the `.pr`'s defaults (`Overflow=Promote`), and a null on an option that may be left out is the option left out (`assert.equals(Expected=null)`). It's `Reduce` (`goal/step/action/this.Build.cs:135`), and the run is the same | the architect, by reading |
| 14 | A name with a method in it is asked too, and so are the variables in a name's brackets or handed to its method (`%nme.trim()%`, `%items[i]%`) | the architect, from 3 and 8: the variable is asked by its name, so nothing is called. Told Ingi 2026-12-24 |
| 15 | An action that takes a variable by its name and reads it stops too (`list.*` but `add`, `variable.get`); the variable answers it in `Use` and `Change` | the architect, from 3; the coder asked at stage 1 |
| 16 | The check stands in the action's dispatch, not in the generated `__Live` | the coder's place, accepted by the architect |
| 17 | A text whose name can't be read stops the step with that read's own error; it never prints the error (`"Hi %name.first%"`, `%name%` a plain text). An old bug, by reading; found by the test designer | the architect |
| 18 | A write that lands nowhere is refused: into what plang answers for a `!` name (`%!error.x%`, no error in play), as into `%Now%`. A thing that takes a program's own property (`%!goal.x%`, snapshot 66, 67) keeps it, as before. A `!` name that isn't plang's is written as the program's own | the architect, from the codeanalyzer's stage 2 review; the coder showed the goal half was wrong |
| 19 | When a C# fault ends an action whose option couldn't be read, that read's error is the answer, whoever's it is; the fault is recorded on the frame and never in that error's list. What the error lacks (where it happened, the params) is filled in once, as for every error that's answered. In the action's dispatch only: a failing recovery still adds to the error in play (older, in the backlog) | the architect, from the codeanalyzer's stage 3 review |
| 20 | A variable never set inside a name that's written to (`set %items[i]% = 1`) is `VariableNotFound` too | 14 |
| 21 | An error names a variable and its type, never what it holds: `IndexNotSet` stops printing the root's contents. Other messages that quote a value are outside this branch's files (backlog) | the architect, with security and the coder; security ran the leak |
| 22 | A clause's missing variable stays in the failure's list, also when a variable holds that failure (its list then grows, once a run). It is the same shape as a failing recovery's, so both get one fix, in the backlog. Recording it on the frame instead was rejected: it would become `%!error%` for the next handler, and the printed error would no longer name it | the architect, from the auditor's finding 1 |

From before the branch (in the backlog, with his words): an option naming a variable that was never set stops the step; empty and null are allowed; a `%!app…%` name that doesn't exist is an error (2026-10-12), in this branch (2026-12-23).

## The rule, and how it was reached

Ingi, 2026-12-23: "isn't it strange that it works for if/assert (no failure), but for other types of steps it fails". That led to decision 3.

**What it turns red** (the codeanalyzer, run, `codeanalyzer/count.md`, 4f78bb750): 8 C# and 14 plang tests for a variable never set. Nearly all ask on purpose whether something is null or empty. Two are real mistakes the tests hid: `foreach %words%, call CountWord item=%word%` was built as a loop with no item name, so `%word%` is never set (`type/text/TextForEachDoesNotIterateChars`, `loop/foreach/dictionary`). A missing field adds three tests: two C# questions about a missing member, and `assert %!app.system% is null`. The other twelve it adds are `%!error%` with no error, which decision 1 mends. Our tests hold little data from other services, so the count says nothing about that cost.

**A missing field** (`if %user.phone% is null`, `%user%` set with no `phone`), 2026-12-24. Ingi doesn't want it to half work: an error everywhere means endless `if %x.y% exists`, no error hides a typo, and "defining a variable is important to having a solid language, so I want the defining". Settled the same day as its own branch (backlog, "A schema is a plang type"; "yes, I think I'm happy with this"): the program may define the fields once, in a schema `variable.set` takes as its type; a defined field left out is null, an undefined one is an error in every step. This branch makes variables strict and leaves fields as they are today (decision 4).

## The shape

**The generated `__Live` asks, just before the handler starts** (`PLang.Generators/Emission/Action/this.cs:380`, called at `:447`). It already reads each required option's variable there, without touching the option. It's only at a run: the build's `Bind` never reaches it. For each option the step gave, each variable it names (`Peek().Variable`) is started, and one that answers nothing is the action's answer. A variable that calls a method is left to the action, so what the method does happens once. So is a shortcut: asking `%!goal%` runs its goal, a second time (`Names()` already tells them apart: `!Code.IsLookup || await Code.Root.Runs(context)`). A call's or a page's parameters hold their names on the rows, not on the list, so the rows are walked. It costs no bytes with names read off the option; the walk over rows is not measured.

With the rule above, the options outside it are the ones that name a variable (`variable.set`'s, `variable.exists`'s, a loop's item), an action or a list of actions, and `on.event`'s `Event`, which listens and keeps its own answer (`EventUnreached`).

**A real name with nothing in it answers null, not unset** (decision 1). By reading, these answer unset today: `current` on a node (`type/node/current/this.cs:17`) and a member read past it (`:38`), the event in play (`event/list/this.cs:41`), a shortcut whose goal answers unset (`shortcut/this.cs:62`). A null already prints nothing in a text (`type/item/text/writer.cs:60`), so the text's own rule for `!` names (`type/item/text/this.cs:163`) goes, and an unset one fails there as any variable does. `%!error.message%` with no error has to answer null too; `%!data%` before anything ran stays unset.

**A value of the wrong type** (`timeout after %t%`, "abc") is not covered by that check. `timer.sleep` with "abc" answers a NullReferenceException today, and so does `math.subtract` with a bad overflow (the codeanalyzer, run). The build's `Check` can't be asked at the same spot: it answers before the action can in its own words (11 C# red), calls a method twice, and opens a file a passing assert wouldn't. The fault is the actions' own, reading a value their option's type declined, so it's mended there. Which actions is not listed yet.

**Clauses don't pass `__Live`.** `event/clause/this.cs:54` binds them at the fire and hands the handler on. One method that takes an option asks, on something both reach (the action), called by the step and by the clause's start; `ICodeGenerated` gets no member.

**Decision 1 lands with the check:** `os/system/shortcut/error.goal` returns `%!app.error.current%`, which the check would refuse while it's unset instead of null.

- `on error key=%k%`, `%k%` never set: the program's own error stays the answer, as Ingi ruled for a filter that doesn't read (2026-12-22: "it would just return the error like there was no error handler"). My addition: the missing variable joins that error's list, so it isn't lost.
- `on timeout` and `on cache` fire before the action has run, so there the missing variable is the answer.
