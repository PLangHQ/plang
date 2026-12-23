# build-checks security v1: FAIL

Reviewed d6ed8ad09 against runtime2 0ea52f1b5, on my own build.

## Findings, by OBP pattern

### 1. Medium: `%identity%` kills the process (one question, one answer: what a name holds)

`variable/list/this.cs` `Ensure`, the null branch. New in this branch.

`%Identity%` is a built-in that answers null for a user. `Ensure` sees a null and calls `Replace`. `Replace` compares against `Find`, which never sees built-ins, so it answers the same null, and `Ensure` calls itself again. There is no end: stack overflow, exit 134. `on error` cannot catch it, and a server would go down whole.

`Get` and `Find` answer "what does this name hold" differently.

Run with the built `plang`, both as formal goals (no LLM):

```
- list.add(ListName=%identity%, Value="x"); on.error(Ignore=true)
- variable.set(Name=%identity.name%, Value="x"); on.error(Ignore=true)
```

Both print the step before, then `Stack overflow.` The path form overflows too; it does not hang.

It needs the program's own step. No outside data reaches it, since a step's variable names are fixed at build.

Parent (from the diff, not run): the null is bound as a row and `add` refuses it.

Ruled as decision 28: only a null the memory holds acts as never set; a built-in's null is an error by that name.

### 2. Low: a before-set that sets the null again never lets the birth land (same method)

New in this branch. Decision 28 does not cover it, as the null is the memory's.

A before-set event on `%cart%` that sets `%cart%` to null makes `Replace` answer a newer null every time, and `Ensure` recurses. In a C# probe the birth re-ran 3000 times and only my cap stopped it. Uncapped it overflows. `code.Ensure`'s `while (true)` would spin the same way (from reading, not run). A program has to write that event. A bounded retry that answers an error covers it.

## The architect's question: does a trust decision read `%identity%` from the program's memory?

- **C#: no.** Signing, the wire, snapshot, `permission.give`'s signer and `permission.check` ask `actor.Identity(context)` directly. I found no `Variable.Get` of `identity` or `MyIdentity`.
- **plang: one place.** `os/system/permission/HandlePermissionDenied.goal` gives `%identity%` the permission. There `%identity%` is the parameter C# passes into the call's own frame (`permission/code/Default.cs:136`), which wins over memory, and no step in the goal writes it. It holds.
- A developer's own `if %identity% == …` reads memory, so their own `set %identity% = …` shadows it, as on the parent.

## Checked, no finding

- **The yes/no.** The decider reads the step's words and the writer's line, both of which come from whoever wrote the step, who can already ask for any action outright. It is a check of build quality, not a security boundary. A question with no answer refuses. The walk covers the top level, bodies, recoveries and held actions; an unlisted action inside an option's or event's action is still refused. (Read; `MatchTests`, `RefusedAnswerBuildTests`, `ConfirmActionTemplateTests` green.)
- **The missing-goal lookup.** It is the lookup `Callee` already made: under the app's root and the os, `..` refused. It reports misses only, as warnings. (Read; `UnreachedTests` green.)
- **`!` names.** The birth and the write-back write through the same door as `variable.set`, which has no guard of its own for `!` names, so they reach nothing `set` could not. (Read, not run; including the sub app case.)
- **The loop.** An item runs `action.list.Start`, the same as a step: conditions, clauses, events. A cancelled event stays cancelled. `on.timeout` judges by the token, so the new catch of the cancel does not hide a timeout. (Read; `ForeachChainTests`, `TaskTests` green.)

## Info

- A left-out certain action (say `permission.check`) now stands when the decider answers under 0.5, where the parent refused at once. By design (decision 14).
- Two tasks adding to the same null under a `!` name can lose a row. The parent does the same for an unset one.

## Not run

Full C# sweep, `plang --test`, semgrep (not installed). Tests run: `MatchTests` 67, `RefusedAnswerBuildTests` 28, `ForeachChainTests` 10, `UnreachedTests` 20, `ConfirmActionTemplateTests` 1, `TaskTests` 48, none failed. The temporary probe is removed. No production change.
