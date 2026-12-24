# never-set

Reading a variable that was never set is an error, in every kind of step (Ingi, 2026-12-23 and 24). The branch is cut from runtime2 aec406663.

**Status, 2026-12-24:** done. The codeanalyzer, the tester, security and the auditor have passed it, the docs are in. Ingi gave the go to merge into runtime2 the same day ("yes merge").

## Why

```
- run git push %branch%
```

With `%branch%` never set, this runs plain `git` today and the step succeeds. An option that can't be read acts as one the step left out.

And the kinds of step don't agree: `write out %nme%` stops, `if %nme% is empty` says true, `git push %branch%` runs something else. A typo is caught in one step and hidden in the next.

Our own tests hid two such mistakes: in `foreach %words%, call CountWord item=%word%`, `%word%` was never set, and the test passed.

## What changes for the developer

| | Today | After |
|---|---|---|
| `run git push %branch%`, never set | runs `git` | the step stops: `%branch%` was never set |
| `if %nme% is empty` | true | the step stops |
| `assert %nme% is empty` | fails as an assertion, or passes, by how it was built | the step stops |
| `call Foo cc=%cc%`, never set | runs, `%cc%` unset in Foo | stops in the caller |
| `if %!app.nosuch% is empty` | true | the step stops |
| `write out "Last error: %!error%"`, no error | prints `Last error: %!error%` | prints `Last error: ` |
| set, and empty | allowed | allowed |
| `if %user.phone% is empty`, no `phone` in the data | true | true (the schema branch changes fields) |

**Plang says empty, never null** (Ingi, 2026-12-24: "empty can be "" or null underneath, but it's a natural language"). Steps, teaching and error texts say empty; null is the C#'s word, and the rest of this plan uses it where it speaks of the C#. Empty and never set are two things: `%phone%` that was given empty is there.

What a developer writes for a variable that may not be there:

```
- set default %cc% to empty
- if variable %cc% exists, call AddCopy
```

The error says so itself: what was never set, and these two ways out as its fix.

## The rule

**Reading a variable that was never set is an error.** These name a variable without reading it, so they are outside it:
- **writing it:** `set`, `write to`, `add`, a loop's item and key
- **listening to it:** `on.event`'s `Event`, which keeps its own answer (`EventUnreached`)
- **asking whether it exists:** `variable.exists`
- **holding actions that run later:** a body, a recovery, a callback. Each action inside is asked when it runs.

**An option that takes a variable's name can still read it.** `list.first`, `count`, `contains`, `remove`, `join` and the others take the list by its name (`ListName`), and `variable.get` its `Name`, so the check on options passes them by. They read, so they stop too: the variable answers it in its own reading doors (`Use` and `Change`, `type/item/variable/this.cs`), and `variable.get` asks before it reads. `add` makes the list first, so it isn't touched. Today, by reading, the list actions answer `NotA` and `variable.get` succeeds with nothing.

**How much of the name is asked:**
- One of the program's variables, and the answer a run binds (`%!data%`): the variable itself, not its fields. `%user.phone%` asks about `%user%`. It's asked by its name, so nothing is read or called, and a name with a method in it is asked too: `%nme.trim()%` asks about `%nme%`.
- The variables inside a name, in its brackets or handed to its method, each in the same way: `%items[i]%` asks about `%items%` and `%i%`, `%text.replace("a", %b%)%` about `%text%` and `%b%`. The error names the one that isn't there.
- Any other `!` name: the whole path, since plang knows all of its own names. `%!app.nosuch%` stops. One that calls a method or runs a goal (`%!goal%`) is not asked, since asking would do the work twice: the action answers as it does today. The variables inside it are still asked.

## Stage 1: the check, and plang's own names that hold nothing

They land together: `os/system/shortcut/error.goal` returns `%!app.error.current%`, which the check would refuse while it answers unset.

**Where.** The action's own dispatch, just before its handler starts (`goal/step/action/this.cs`, `Missing`). The coder chose it over the generated `__Live` I had named, and it's better: the generator doesn't change, and the failure is recorded on the frame with its parameters. It's only at a run, since the build's `Bind` never reaches it. For each option the step gave, each variable it names is asked, and the first one that isn't there is the action's answer: `VariableNotFound`, 404. No option is opened, rendered, copied or replaced.

**Who answers.**
- **The variable** says whether it's there, and if not, why (NEW, one internal member on `type/item/variable/this.cs`). It knows its hops, so it knows which of the cases above it is. One of the program's is asked by its name in the memory (`Variable.Contains`), so nothing is read.
- **The action** walks its option's variables (NEW, one internal member on `goal/step/action`). It is called by the dispatch for a step and by `event/clause/this.cs` for a clause, which binds its handler at the fire and never passes the dispatch. A call's or a page's parameters keep their names on the rows, not on the list, so the rows of a list or dict with no names of its own are walked. `ICodeGenerated` gets no member.

**The words.** Why a variable didn't resolve is written in two places today: `text.Unreachable` (`type/item/text/this.cs:193`) and `variable.Value` (`type/item/variable/this.cs`, "is not set, or is not reachable in the current context"). It becomes the variable's own answer, used by both and by the check.

**What a call gives, the callee has.** Null and "no value given" stay two different things (Ingi, 2026-12-24: "what if the other party specifically set it to null, isn't it only set when no value has been set, data.isinitialized=false?"). `set default` is not touched: it fills what has no value (`IsInitialized` false) and leaves a null alone.

| In the callee | `if %phone% is empty` | `set default %phone% = "none"` | `if variable %phone% exists` |
|---|---|---|---|
| `call Save phone=%user.phone%`, no `phone` in the data | true, as today | "none", as today | false, as today |
| `call Save phone=empty` (null in the `.pr`) | true | stays empty | true |
| `call Save` | stops | "none" | false |

- **A missing field** needs no change in the call. `goal/call.cs:115` binds the name with nothing in it, and the check asks whether the memory holds the name (`Variable.Contains`), never whether it holds a value (`IsInitialized`). The name is there, so the step goes on and `%phone%` answers as a missing field does today. The codeanalyzer's probe asked for the value, which is why it was refused there.
- **A null written in the step** binds null. `goal/call.cs:106` takes a row with no value as a tool's declaration and binds nothing, so a caller's own `%phone%` is read in its place, today too.
- **A tool's argument the model left out** is a name with nothing in it, like the missing field. With the line above, its declaration (`{city: null}`) would bind null. So the runner supplies what the model gave: for a name declared with no value that the model left out, nothing (`module/llm/code/OpenAi.cs`, `Tool.Arguments`), and a supplied name wins as today (`Supplies`).

**Plang's own name with nothing in it answers null** (decision 1). These answer unset today:

| Where | When |
|---|---|
| `type/node/current/this.cs:17` | `%!app.error.current%` with no error |
| `type/node/current/this.cs:38` | `%!app.error.message%` with no error |
| `event/list/this.cs:41` | `%!app.event.current%` with no event |
| `shortcut/this.cs:62` | `%!error%`, `%!event%`: a shortcut whose goal answers nothing |
| `type/item/variable/code/Variable.cs:36` | `%!test%` with no test running: an app's member that holds nothing |

**On a name of plang's own, a member of nothing is nothing.** `%!error.message%` with no error doesn't pass `current/this.cs`: `%!error%` answers null, and `.message` is then read off that null, which is unset. It must be null too, or `if %!error.message% is null` stops and `"Failed: %!error.message%"` fails its step. So on these names, a path that reaches a null is null. `%user.phone%` with `%user%` null, and `%!data.phone%`, stay as they are: those are fields. The price: a typo like `%!error.mesage%` is caught only while an error is in play.

So `set %y% = %!error%` with no error sets null. Today it's refused.

A null already prints nothing in a text (`type/item/text/writer.cs:60`), so the text's own rule for `!` names (`type/item/text/this.cs:163`) goes. `%!data%` before anything ran stays unset.

**Clauses.** They're asked when they fire: `retry %n% times` may have `%n%` set after the step that binds it.
- `on error …`: the program's own error stays the answer, as if there were no handler (Ingi, 2026-12-22, for a filter that doesn't read). The missing variable joins that error's list, so it isn't lost.
- `on timeout`, `on cache`: they fire before the action, so the missing variable is the answer, and the action doesn't run. The step's own `on error` can take it.
- **Such an answer is recorded on the action's frame** (`call.Record`), as the timeout's own error is (`module/on/timeout.cs`, `End`). By reading, only the dispatch records today, so a clause's refusal isn't the error in play: inside the recovery `%!error%` would hold nothing, and after decision 1 that is a quiet null.

## Stage 2: a failed write changes nothing

1. `set %x.apple.count% = 2`, `%x%` never set, fails with "nowhere to be written" and leaves `%x%` as `{}`. `code.Set` stores the empty dict before it writes into it. After: the dict is stored with the write in it, or not at all. The event on `%x%`'s set then runs once, with the finished value; today it runs for the empty dict too.
2. `add "x" to %Now%, on error ignore`: `%Now%` stands still from then on. `Ensure` (`type/item/variable/list/this.cs:206`) keeps a copy of what plang answered, before the write is tried. After: `add` and a member write are refused on every name plang answers itself (`%Now%`, `%GUID%`, `%Identity%`), with the refusal a null one gets today (`VariableNotWritable`). `set %Now% = …` is not touched.

## Stage 3: an option of the wrong type

`wait %t%`, with `%t%` = "abc", fails today with a NullReferenceException: the handler reads an option its type refused and uses the null. 99 lines in `PLang/app/module` read that way.

After:
1. **In a step's action:** the error is the type's own ("abc" isn't a duration), said in one place, the action's dispatch, with no handler edited. When the handler ended in an exception plang didn't raise, and an option couldn't be read, that read's error is the answer, as it is: the type's refusal, or the failure its variable holds. The exception's own error is recorded on the action's frame before it, so nothing is hidden and an error somebody else holds is never changed. Run by the codeanalyzer: it mends `wait` and math's overflow and precision, and turns nothing red.
2. **In `timeout after %t%` and `cache for %t%`:** a clause never passes the dispatcher. Its NullReferenceException goes past the action to the step's walk (`goal/step/action/list/this.cs:60`), so the step's `on error` doesn't run, and `cache` fails only after the work is done. Each opens its duration in its `Begin`, before the action, and answers the slot when its type refused it, as `foreach` does with its item (`if (await Item!.Value() is not { } itemVariable) return Item;`). It's recorded as in stage 1.

**Not in this branch:** an option its type refused on a handler that goes on without it (`foreach … in parallel` with "abc" runs one after another; `on error ignore=%t%` with "abc" ignores the error). Saying it after the run is out: the work is done by then, and a retry would do it twice. Asking before the run is out too: it broke 11 tests, opened files and called methods twice (`codeanalyzer/count.md`, D). Each handler has to say it where it opens the option. In the backlog.

## Stage 4: the words and our own goals (the builder)

- **Asking whether a variable exists.** `check if %cart% exists` builds right today. `condition/if.notes.md` says of a bare `if %x%`: "is it true, does it exist, is it set", which is wrong after stage 1. To teach: `if variable %x% exists`, `if %x% is set`, `if %x% is not set` are `variable.exists(Name=%x%); condition.if(Left=%!data%) { … }`. A bare `if %x%` asks only whether it's true.
- **Teach what is meant, not a phrase** (Ingi, 2026-12-24: "remember plang is intent based programming language"). There are two intents here, and any words a person uses for one build to it:
  - *nothing in it*: empty, null, blank, has no phone, not filled in. As a value (`set default %cc% to empty`, `call Save phone=empty`) it is null; as a question in an `if` it is `isempty`, as today. `if %x% is null` keeps its compare in this branch: it joins `isempty` when that no longer takes 0 (backlog, "Empty is one intent").
  - *never set*: whether the variable exists, is set, is defined. It is `variable.exists`.

  The steps quoted in this plan are examples. The plang tests of this branch say empty, and so does the error's fix. The one on `assert … is null` keeps its words: that action changes in the later branch, with the rest of the asserts.
- **`assert.isNull`**: "null or unset" becomes "null". Asking that a variable isn't there is `variable.exists`, then `assert … is false`.
- **`foreach %words%, call CountWord item=%word%`** means: call CountWord with each word. So the loop's item is `%word%` (`Item=%word%`), and the call gets `item=%word%` too: what the step gives the goal is not dropped, and a goal that reads `%item%` works as well as one that reads `%word%`. The same for `key=%key%`. It is the syntax in the repo's CLAUDE.md. The teaching is at fault (the builder, 2026-12-24): `loop/foreach.notes.md` takes only `as %word%` as the name. What the narrowing was made for stays right: `foreach %x%, set %seen% = %item%` names no item, and `with key %sku%` names the key.
- **A call's name is a name.** `call /plan/never-set/module/assert/isNull/NeverSetStops` got an `assert.isNull()` of its own, 5 of 5: the decider took the path's words as things to do. What follows `call` says which goal, whatever words are in it.
- **The plang tests that pin the old rule** (named in `test.md`): 15 for the rule, of which 13 ask on purpose and 2 are the `foreach` ones, and 2 for plang's own names. One that means "was never set" asks `exists`. One that only needed something empty sets it to null first. The test designer changes the words, the builder rebuilds the goal; nobody edits a `.pr`.
- **`test/app/actor/OneDoorToAnActor`** asserts that `%!app.system%` is null, and `assert/isNull.examples.md` teaches with the same step. Both become `exists`.
- The `os/` goals read no variable that may be unset, by reading all 22. The builder's own build is the proof.

## Goes away

- the text's rule that prints a `!` name as written (`type/item/text/this.cs:163`)
- `text.Unreachable`, and the sentence in `variable.Value`
- the call's rule that a row with no value binds nothing (`goal/call.cs:106`)
- in `Ensure`: the copy of plang's own answer
- the tests that pin the old rule, named in `test.md`; the test designer turns each around

The operators and the asserts keep reading a missing field as null.

## Not in this branch

- **Fields of data** (`%user.phone%`): the schema branch, right after this one.
- **A template file** (`{{ name }}`, `module/ui/code/Fluid.cs:321`): a name that isn't there prints nothing, as liquid does, and `{% if name %}` asks with it. It stays so (Ingi, 2026-12-24, asked with my suggestion to leave it: "I'm happy").
- Two lists or dicts in one text throw. In the backlog.

## Patterns

| Pattern | Here |
|---|---|
| One question, one answer, on the element | the variable answers whether it's there, and why not |
| One door | every step passes the action's dispatch, every clause its own `Start`; both ask through the action |
| The value answers | plang's own name with nothing in it answers null, instead of a text making an exception for it |
| Data flows | no option is opened to be checked |

**The locked core.** Behaviour changes in call and variable memory, with Ingi's yes. The new members are internal; `SurfaceTests` must not move. If a stage needs more, it stops and comes to the architect.

## Tests

In `test.md`, a row for each behaviour. The test designer writes them first, and they're seen red before the coder starts (Ingi, 2026-12-24). The coder can't change one to make it pass; one that looks wrong comes to the architect.

## Measured

- Bytes per run of a call with 0, 1 and 3 parameters: no difference in the probe (`codeanalyzer/probe.md`), and names read off the option cost nothing (`count.md`, E). The coder's code is measured the same way.
- By the builder, 5 builds each: `if variable %x% exists`, `if %x% is set`, `if %x% is not set`, `check if %x% exists`, and `if 'a.txt' exists` and `if %path% exists` beside them, so the file ones stay `file.exists`; the two `foreach` steps, with the guards `foreach %x%, set %seen% = %item%`, `call X item=%item%`, `call X customer=%customer%` with `%customer%` set before the loop, and `with key %sku%`; the plan's `start.goal`. And wordings the teaching doesn't quote, for both intents ("if there's no phone", "if nobody gave a %phone%", one in Icelandic): they show whether the intent was taught or the phrase.

## Line

test designer (`test.md`) → coder (1, 2, 3, a report each) → codeanalyzer after each → builder (4, and the `.pr` of the plang tests; the teaching can start while the coder is on 1) → tester → security → auditor → docs → the merge, on Ingi's go.

Until the coder is done, the red tests are the ones the test designer lists by name, and no others.

**Docs:** `variables.md`, `data-internals.md` (what an unset reference answers in a question), `good_to_know.md`, `architecture.md` (what a name of plang's own answers with nothing in play), `data-generic-design.md`, the `.code.md` files beside `text`, `source` and `shortcut`, and the `condition`, `assert` and `variable` module docs. The auditor's list: `auditor/v1/report.md`, "For plang-docs".
