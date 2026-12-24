# never-set

Reading a variable that was never set is an error, in every kind of step (Ingi, 2026-12-23 and 24). The branch is cut from runtime2 aec406663.

**Status: a draft for Ingi. Not sent.** Two points are being measured by the codeanalyzer and are marked *measured first*.

## Why

```
- run git push %branch%
```

With `%branch%` never set, this runs plain `git` today and the step succeeds. An option that can't be read acts as one the step left out.

And the kinds of step don't agree: `write out %nme%` stops, `if %nme% is null` says true, `git push %branch%` runs something else. A typo is caught in one step and hidden in the next.

Our own tests hid two such mistakes: in `foreach %words%, call CountWord item=%word%`, `%word%` was never set, and the test passed.

## What changes for the developer

| | Today | After |
|---|---|---|
| `run git push %branch%`, never set | runs `git` | the step stops: `%branch%` was never set |
| `if %nme% is null` | true | the step stops |
| `assert %nme% is null` | passes | the step stops |
| `call Foo cc=%cc%`, never set | runs, `%cc%` unset in Foo | stops in the caller |
| `if %!app.nosuch% is null` | true | the step stops |
| `write out "Last error: %!error%"`, no error | prints `Last error: %!error%` | prints `Last error: ` |
| set to null, or empty | allowed | allowed |
| `if %user.phone% is null`, no `phone` in the data | true | true (the schema branch changes fields) |

What a developer writes for a variable that may not be there:

```
- set default %cc% = null
- if variable %cc% exists, call AddCopy
```

The error says so itself: what was never set, and these two ways out as its fix.

## The rule

**Reading a variable that was never set is an error.** These name a variable without reading it, so they are outside it:
- **writing it:** `set`, `write to`, `add`, a loop's item and key
- **listening to it:** `on.event`'s `Event`, which keeps its own answer (`EventUnreached`)
- **asking whether it exists:** `variable.exists`
- **holding actions that run later:** a body, a recovery, a callback. Each action inside is asked when it runs.

**How much of the name is asked:**
- One of the program's variables, and the answer a run binds (`%!data%`): the variable itself, not its fields. `%user.phone%` asks about `%user%`.
- Any other `!` name: the whole path, since plang knows all of its own names. `%!app.nosuch%` stops.
- A name that calls a method (`%x.next()%`) or runs a goal (`%!goal%`) is not asked: asking would do the work twice. The action answers as it does today.

## Stage 1: the check, and plang's own names that hold nothing

They land together: `os/system/shortcut/error.goal` returns `%!app.error.current%`, which the check would refuse while it answers unset.

**Where.** The generated `__Live` (`PLang.Generators/Emission/Action/this.cs:380`, called by the dispatcher at `:447`). It runs just before the handler, only at a run (the build's `Bind` never reaches it), and already reads a required option's variable there without touching the option. For each option the step gave, each variable it names is asked, and the first one that isn't there is the action's answer: `VariableNotFound`, 404. No option is opened, rendered, copied or replaced.

**Who answers.**
- **The variable** says whether it's there, and if not, why (NEW, one internal member on `type/item/variable/this.cs`). It knows its hops, so it knows which of the cases above it is. One of the program's is asked by its name in the memory (`Variable.Contains`), so nothing is read.
- **The action** walks its option's variables (NEW, one internal member on `goal/step/action`). It is called by the generated code for a step and by `event/clause/this.cs` for a clause, which binds its handler at the fire (`:54`) and never passes `__Live`. A call's or a page's parameters keep their names on the rows, not on the list, so the rows of a list or dict with no names of its own are walked. `ICodeGenerated` gets no member.

**The words.** Why a variable didn't resolve is written in two places today: `text.Unreachable` (`type/item/text/this.cs:193`) and `variable.Value` (`type/item/variable/this.cs`, "is not set, or is not reachable in the current context"). It becomes the variable's own answer, used by both and by the check.

**What a call gives is set.** `call SendSms phone=%user.phone%`, with no `phone` in the data: `goal/call.cs` hands the callee an unset `%phone%` today, and `if %phone% is null` inside is true. With the check it would stop there, though the caller did give it. So a parameter whose value is a missing field binds null, and a loop's item the same (`loop/foreach.cs`, `Bound`). *Measured first.* After it, no row in memory should hold an unset Data; `variable/list/this.cs:103` is the third maker I found. If one can still be there, tell the architect.

**Plang's own name with nothing in it answers null** (decision 1). These answer unset today:

| Where | When |
|---|---|
| `type/node/current/this.cs:17` | `%!app.error.current%` with no error |
| `type/node/current/this.cs:38` | `%!error.message%` with no error |
| `event/list/this.cs:41` | `%!event%` with no event |
| `shortcut/this.cs:62` | a shortcut whose goal answers nothing |

A null already prints nothing in a text (`type/item/text/writer.cs:60`), so the text's own rule for `!` names (`type/item/text/this.cs:163`) goes. `%!data%` before anything ran stays unset.

**Clauses.** They're asked when they fire: `retry %n% times` may have `%n%` set after the step that binds it.
- `on error …`: the program's own error stays the answer, as if there were no handler (Ingi, 2026-12-22, for a filter that doesn't read). The missing variable joins that error's list, so it isn't lost.
- `on timeout`, `on cache`: they fire before the action, so the missing variable is the answer.

## Stage 2: a failed write changes nothing

1. `set %x.apple.count% = 2`, `%x%` never set, fails with "nowhere to be written" and leaves `%x%` as `{}`. `code.Set` stores the empty dict before it writes into it. After: the dict is stored with the write in it, or not at all. The event on `%x%`'s set then runs once, with the finished value; today it runs for the empty dict too.
2. `add "x" to %Now%, on error ignore`: `%Now%` stands still from then on. `Ensure` (`type/item/variable/list/this.cs:206`) keeps a copy of what plang answered, before the write is tried. After: `add` and a member write are refused on every name plang answers itself (`%Now%`, `%GUID%`, `%Identity%`), with the refusal a null one gets today (`VariableNotWritable`). `set %Now% = …` is not touched.

## Stage 3: an option of the wrong type

`wait %t%`, with `%t%` = "abc", fails today with a NullReferenceException: the handler reads an option its type refused and uses the null. 99 lines in `PLang/app/module` read that way.

After: the error is the type's own ("abc" isn't a duration), said in one place, the generated dispatcher, with no handler edited. When a handler ended in an exception plang didn't raise, and an option the step gave was refused by its type, that refusal is the answer.

*Measured first:* whether the same can hold when the handler succeeded although an option was refused (`temperature "abc"` is left out without a word today). Asking before the run is out: it broke 11 tests, opened files and called methods twice (`codeanalyzer/count.md`, D).

## Stage 4: the words and our own goals (the builder)

- **Asking whether a variable exists.** `check if %cart% exists` builds right today. `condition/if.notes.md` says of a bare `if %x%`: "is it true, does it exist, is it set", which is wrong after stage 1. To teach: `if variable %x% exists`, `if %x% is set`, `if %x% is not set` are `variable.exists(Name=%x%); condition.if(Left=%!data%) { … }`. A bare `if %x%` asks only whether it's true.
- **`assert.isNull`**: "null or unset" becomes "null". Asking that a variable isn't there is `variable.exists`, then `assert … is false`.
- **`foreach %words%, call CountWord item=%word%`** was built with no item name. Right is a loop whose item is `%word%`. Is the teaching at fault, or were these two built before it was right?
- **The 14 plang tests that turn red** (`codeanalyzer/count.md`): 12 ask on purpose and 2 are the `foreach` ones. One that means "was never set" asks `exists`. One that only needed something empty sets it to null first. The words are changed and the goal rebuilt, never the `.pr`.
- **`test/app/actor/OneDoorToAnActor`** asserts that `%!app.system%` is null, and `assert/isNull.examples.md` teaches with the same step. Both become `exists`.
- The `os/` goals read no variable that may be unset, by reading all 22. The builder's own build is the proof.

## Goes away

- the text's rule that prints a `!` name as written (`type/item/text/this.cs:163`)
- `text.Unreachable`, and the sentence in `variable.Value`
- the unset row a call and a loop bind
- in `Ensure`: the copy of plang's own answer
- `AParameterNamingAnUnsetVariable_DoesNotFailTheCall`, and `…_IsUnsetInTheCallee_…`, which pin the old rule

The operators and the asserts keep reading a missing field as null.

## Not in this branch

- **Fields of data** (`%user.phone%`): the schema branch, right after this one.
- **A template file** (`{{ name }}`, `module/ui/code/Fluid.cs:321`): a name that isn't there prints nothing, as liquid does, and `{% if name %}` asks with it. It stays so (Ingi, 2026-12-24, asked with my suggestion to leave it: "I'm happy").
- Two lists or dicts in one text throw. In the backlog.

## Patterns

| Pattern | Here |
|---|---|
| One question, one answer, on the element | the variable answers whether it's there, and why not |
| One door | every step passes `__Live`, every clause its own `Start`; both ask through the action |
| The value answers | plang's own name with nothing in it answers null, instead of a text making an exception for it |
| Data flows | no option is opened to be checked |

**The locked core.** Behaviour changes in call and variable memory, with Ingi's yes. The new members are internal; `SurfaceTests` must not move. If a stage needs more, it stops and comes to the architect.

## Tests

Red without the change:
1. An option naming a variable never set stops the step before anything runs: a program with an argument, an http header, a llm model. The program didn't start.
2. The same inside a text (`"user-%id%"` as a cache key), a list (`["push", "%branch%"]`), a dict in a list, and a page's parameter.
3. `if`, `elseif`, `assert … is null` and `compare` on one never set: `VariableNotFound`, naming it, with the fix.
4. Set to null, `""`, `[]`, `0` and `false`: all go through.
5. `call Foo cc=%cc%`, never set: stops in the caller, and Foo didn't run. `call Foo phone=%user.phone%`, no `phone`: `if %phone% is null` in Foo is true.
6. `set default %cc% = null`, then `if %cc% is null`: true. `variable.exists` on one never set: false; on one holding null: true.
7. `%!error%`, `%!error.message%` and `%!event%` with nothing in play: null in an `if`, empty in a text, allowed in an option.
8. `%!app.nosuch%` in an `if`, an assert, a text and an option: stops. After `set %!app.home% = "x"`: `%!app.home%` reads. `variable.exists` on `%!app.nosuch%`: false.
9. Asking runs nothing: `%!goal%` in an option runs its goal once, `%x.next()%` once, and a file named by an option isn't opened by the check.
10. `retry %n% times`, `%n%` set after the step was bound: retries. Never set: the program's own error is the answer, with the missing one in its list. `timeout after %t%`, never set: the action didn't run.
11. An event bound on a variable never set still binds.
12. Stage 2: `%x%` isn't there after the refused write; an event on its set runs once for a good one; two writes at once both land. `%Now%` moves on after a refused `add`.
13. Stage 3: "abc" for a duration in `wait`, and for the overflow in a `subtract`: the type's own refusal, naming the option.

In plang, built from the words: 1, 3, 5, 6 and 8 (`test/plan/never-set/`).

## Measured

- Bytes per run of a call with 0, 1 and 3 parameters, before and after: inside the band. Names read off the option itself cost nothing (`codeanalyzer/count.md`, E).
- By the builder, 5 builds each: `if variable %x% exists`, `if %x% is set`, `if %x% is not set`, `check if %x% exists`, and `if 'a.txt' exists` and `if %path% exists` beside them, so the file ones stay `file.exists`; the two `foreach` steps.

## Line

coder (1, 2, 3, a report each) → codeanalyzer after each → builder (4; the teaching can start while the coder is on 1) → tester → security → auditor → docs → the merge, on Ingi's go.

Until stage 4 is in, the 14 plang tests are red by name and no others.

**Docs:** `variables.md`, `data-internals.md` (what an unset reference answers in a question), `good_to_know.md`, and the `condition`, `assert` and `variable` module docs.
