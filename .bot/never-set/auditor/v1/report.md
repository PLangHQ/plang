# never-set — auditor v1

**Verdict: PASS** at 96a394551 (code head 8a20f517e), against runtime2 aec406663. Next: docs. Nothing blocks the merge. Finding 1 is for the architect to rule on; findings 2-3 are boy scout tidying that belongs in this branch if a coder commit is cheap.

## Previous reviews
- **codeanalyzer**: agree. Its v2 findings are settled; it said it didn't read every touched file whole.
- **tester**: agree. Its `on.event` gap is pinned now (D7b).
- **security**: agree. J12 was 4 red in my sweep before 8a20f517e and green after. Its re-run passed.

## Findings (by pattern)

### 1. Minor, new on this branch — a value never changes: a clause's missing variable is added to a held error, once a run
`PLang/app/event/clause/this.cs` `Answer`: `failure.list.Add(missing)`. `failure` can be an error a variable holds.

Run (a temporary C# probe, removed): `%r%` holds a failed result, `%k%` / `%n%` never set, the same goal run 4 times.

| step | answer | `%r%`'s error list after runs 1..4 |
|---|---|---|
| `output.write(Data=%r%); on.error(Key=%k%, Ignore=true)` | `Earlier` | 1, 2, 3, 4 |
| `output.write(Data=%r%); on.error(RetryCount=%n%)` | `Earlier` | 1, 2, 3, 4 |
| `… on.error(Message=%k%, Recovery=[…])` | `Earlier` | 1, 2, 3, 4 |

On the parent the filter just doesn't match and nothing is added (by reading). It is the shape codeanalyzer v2 blocked on for the dispatch (decision 19), at a third place: the two that v3 named are older. It needs a variable that holds a failure and a clause naming a never-set variable, so it is narrow. Row H1 asks for the variable to be in "that error's list", so the fix is the architect's choice: a new error holding the failure, or the missing variable on the frame only. missed_by: codeanalyzer, tester, security.

### 2. Nit, made false by this branch
- `type/item/text/this.code.md:12`: "unset %!x% → written as it is". It throws now.
- `type/item/source.code.md:48`: "an unset %!x% stays" (file not touched by the branch).
- `type/item/variable/this.cs:241-242`: "Boolean questions (conditions) tolerate absence through their own path." They stop (decision 3).

### 3. Nit, older, in files the branch touched (boy scout)
From an agent that read every touched production file whole but `OpenAi.cs`. I re-checked the first three.
- `"VariableNotFound"` is still built by hand at `variable/code/Property.cs:85` (status **400**), `variable/code/Hop.cs:104` and `data/this.cs:441` (404), beside the new `error/VariableNotFound`.
- `PLang.Generators/Emission/Action/this.cs:474`: a new `ActionError` from another error's message, key and status ("never crack a caught Error").
- `variable/list/this.cs:84-85`: "updated in-place"; `Bind` says the opposite.
- Stale comments, not re-checked: `variable/list/this.cs:362` (`Contains` also answers system names), `variable/this.cs:332`, `module/ICodeGenerated.cs:12-13`, `goal/step/action/this.cs:182`, `module/goal/call.cs:36` (`Run`), `data/this.cs:221,486` (names that don't exist), `shortcut/this.code.md:13`.

## Asked
- **The code against decisions 1-21**: matches. Finding 1 is where decision 19's "an error somebody else holds is never changed" doesn't reach; 19 limits itself to the dispatch.
- **Red rows of test.md**: each has a test (by id in `NeverSet*`, the existing tests `test-designer/tests.md` names, or `test/plan/never-set/`). That they go red without the change rests on the test designer's red-first run and the tester's and codeanalyzer's mutations; I ran no mutations. A9 and E3, parts of A4 and A5, and E6 were already green before the code, so they guard and don't pin.
- **A read that goes past the check**: none found. Looked at: every `Data<variable>` option (list actions go through `Use`/`Change`, `variable.get` asks; `channel.set`'s Encryption/Signing are refused whatever they hold), clauses before and after their moment, held actions, http callbacks (bound before the call), snapshot rows. Not checked: whether a name with nothing in it (a missing field given to a call) survives a suspend and resume.

## For plang-docs
1. **`Documentation/v0.2/architecture.md:121` is wrong and isn't on the plan's list**: "With nothing in play … the name is unset: a question reads null, a use is VariableNotFound, and a text keeps the %!x% as written". Now it is empty: a question says so, a text prints nothing, `set %y% = %!error%` sets null. `current` and shortcuts answer null, not uninitialized.
2. `variables.md`: the rule; what is outside it (writing, listening, asking whether it exists); how much of a name is asked; `set default` and `variable.exists` as the ways out; in a callee, given empty and not given differ; a write plang answers itself (`add` to `%Now%`, `%!error.x%`) is `VariableNotWritable`; a failed deep write stores nothing.
3. `data-internals.md` (by line 187) and `data-generic-design.md:643`: a read still answers not-initialized, but a step no longer gets that far.
4. `good_to_know.md`: a new action that reads a variable by its name reads through `Use`/`Change` (or asks `Missing`); a new clause is asked before its moment; `%!error.mesage%` is caught only while an error is in play.
5. `type/item/text/this.code.md`, `source.code.md` (finding 2).
6. Module docs: `variable.exists` against `is empty`; `assert.isNull` is null only.

## Run
- `./dev.sh test` on 96a394551: Modules 2196 with 1 failed (`ATeachingFileThatCantBeRead…`, known, root); Types 1096, Wire 694, Data 973, Generator 194, Runtime 1502, 0 failed.
- `plang --test`: 342, 341 pass, 0 fail, 1 skipped.
- Not run: bench (codeanalyzer's lane), mutations, live llm, a build from words, the parent's suites.
