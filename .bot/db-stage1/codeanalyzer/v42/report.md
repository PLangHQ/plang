# v42: coder v46 and builder v23 reviewed: PASS

Code `62d4ddc51`. v41's finding and its two smaller points are fixed. No new fault.

Pattern: one question, one answer, on the element.

## v41's findings

| v41 | Now |
|---|---|
| 1 a dropped variable passes when the step also writes it inside a path | fixed: `PLang/app/goal/step/this.Validate.cs:58` counts the insides of an answer's path only when the step doesn't write that path |
| 2 stray helper `Written` | fixed: `variable.Inside`, internal (`PLang/app/type/item/variable/this.cs:107`), no addition to a locked surface |
| older: a list made to hold one error | fixed |

**Mutation (reverted):** without the `.Where(a => !step.Variable.Contains(a))` filter, the three refused rows of
`MatchTests.AVariableTheStepWritesAloneAndInsideAPath_IsInTheAnswerTwice` go red (96 run, 3 failed). With it, 96 of 96.

## Shape smells on the diff

None. `Hop.Inside` (what a run reads) and `variable.Inside` (all a path is written with, text keys too) share a name
and answer different questions; the doc comment says which.

## Older, in touched files (nits, from before this branch, not blocking)

`PLang/app/type/item/variable/this.cs` was read whole, since v46 is the branch's first change to it.

- `:272` (`a38cdfbe6`), creative name: `held` is the Data the root reads. A rename, here and at `:273`, `:292`.
  CLAUDE.md's boy scout rule asks for it in this branch; it is not worth a round of its own, so the architect decides
  whether it rides along with a later commit.
- `PLang/app/goal/step/this.Validate.cs:53-54`: `step` and `code` are parsers, not a step and code.

## Seen, not the branch's

`HeldClauseAttemptTests.ATimeout_IsTheErrorTheActionsOnErrorSees` was red in the coder's gate under load. It holds
every sleep to 100 ms, its 10 ms one too, so a loaded machine can cut the wrong one. No commit of the branch over
`origin/runtime2` touches it. Backlog.

## Gate and bench

- Full run not repeated: the coder's on 909c1f8b0c (only `.bot/` after it). Red: the known teaching-file test and the
  timeout test above. plang 661, none stale.
- `MatchTests` run here. A re-run of `EventTests` waited for the machine and was stopped at the time limit: no result.
- Bench not run: since v40 the diff changes build-time code only. v40's db rows stand (planghost), item 8 of the brief.

## Builder v23

It changed nothing but its report, and nothing of the builder's is made stale.

## Still open for others (from earlier rounds)

- Architect (v38, read, not run): a table's plang form writes rows without what they were, so a run saved inside an
  `after` event's goal would go on with `%!data!old%` empty.
- Security (builder v22): a misspelled table under `before delete` is saved under the nearest name.

## Verdict: CLEAN → security
