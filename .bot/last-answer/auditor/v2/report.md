# last-answer, auditor v2 (67aaeae0b, e6198dc42, 12c9dffec): PASS → docs

B1 was fixed by e6198dc42. B2 is ruled intended by decision 32 (12c9dffec): a listed set is trusted. B3 is in the
backlog. Nothing is left before merge from this audit; the tester's gate and the codeanalyzer's bench are still to run.
Everything here is **by reading**: no build, no test run.

## Previous reviews
- **codeanalyzer**: agree (PASS at ca3314068). It hasn't read d284640a2 and 67aaeae0b, which came after. `Tools/Bench` owed.
- **tester**: agree. v1's false green is fixed (`DataBuildTests.cs:116`). It hasn't run on this head; the architect runs the gate next.
- **security**: agree. Its medium is closed as accepted risk under decision 25 (f35f93a9c).

## Findings

**B1 — major, contract. Closed by e6198dc42** (read, not run: the new words are the description's). `PLang.Tests/Wire/App/Decider/ConfirmTemplateTests.cs:47` asserts
`- on.error: Answer when the action before it fails`. d284640a2 rewrote `os/system/modules/on/error.description.md`, and
no later commit touches the test (the builder's commit message says it is red). Missed by: none (the builder said it).
Fix: assert the new first words. No prompt or golden changes.

**B2 — minor, contract. Closed by decision 32, as intended** (found by reading, not run). `PLang/app/goal/step/pick/list/this.cs:263`: the kept set is asked about
only when the decider did not list `variable.set` for the step. Listed means a score of 0.5 or more. So for
`add %price% and %tax%` with `variable.set` listed: refused `AnswerUnused`, the second answer sets `%price%`, taken
unasked. That is the silent change decision 19 names, and 19 says the set the build asks for is asked. The test at
`DataBuildTests.cs:183` covers only the unlisted case. The builder's 20 of 20 saw no such set, so it may be rare.
Fix: ask whenever `_keeps`, or the architect records that a listed set is trusted. Missed by: codeanalyzer.

**B3 — nit.** `PLang/app/goal/step/action/option.cs:79` `Stand` moves the flow with `call.Leave(call.Current!, _frame)`.
`call.Stand(frame)` (`call/list/this.Snapshot.cs:39`) is that operation by name.

## Checked and held (by reading)
- v1 A2: the notes teach `set %file% = %!data%` and no longer say "value so far".
- A goal that keeps or passes on the lazy options gets a fixed dict: a variable read goes through `Found`, which works
  them all out, and `Settle` takes that route (`variable/this.cs:413`, `data/this.cs:150`).
- `item.Get(context)` is now asked on every variable read: the other overrides (`text`, `source`) answer only when
  they are a reference, which `Found` returns before asking.
- `%!data%` sits apart from a frame's `Parameter`, so a snapshot does not write it (21 to 23).
- The failure record moved from `Dispatch` to `Attempt`; `Dispatch` has one caller and a frame keeps an error once.
- `IsImplied` is the one new surface member seen, in the golden, under decision 26.
