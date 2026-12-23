# build-checks — auditor v1

**Verdict: PASS** at 2b8713349, against runtime2 0ea52f1b5. **Next: docs.** Nothing blocks the merge.

## Previous reviews
| Reviewer | Assessment |
|---|---|
| codeanalyzer (v1–v5) | agree. v5 landed during this audit (PASS on 28, 29) |
| tester (v1, three runs) | agree. The decisions it covers have tests that say what they say |
| security (v1, v2) | agree. Both findings are closed; the older `%Now%` copy is the codeanalyzer's v5 note |

## Checked
| What | Result |
|---|---|
| Built my own binary; `plang --test` from `test/` | 336: 335 pass, 0 fail, 1 skipped |
| C# sweep | 6,449: one red, `ATeachingFileThatCantBeRead…` (I run as root) |
| Goals and templates against the C# (`Match`, `Confirm`, `%questions%`, `%modules%`, each field a template reads, the refusal keys `FixSteps` takes) | they meet |
| 14–18, refused against asked: bodies (`Own` is recursive), held actions, a body inside a recovery, a held `goal.call` | hold |
| 22–27: write-back against keeps, clauses, bodies, recoveries and a loop's chain | hold, but for finding 1's family |
| Write-back with odd names (`%g[%i%]%`, `%g["a)b"]%`, `%g[0].items%`, `%x.a!b%`), temporary test | all write back, none throws |

The branch holds together as one thing. 19–29 all sit in the same two places (how a step judges its answer, and the write-back and null birth that the measured `clear` needed), and I found no late decision that breaks an early one.

## Findings (by pattern)

**1. "The value answers" — the write-back doesn't see that its query failed. Minor, not blocking. The parent has it at the top of a step (from reading its `Route`); 22 brought it to bodies, recoveries and loops.**
`PLang/app/goal/step/action/list/this.Route.cs`. This is the known `on error ignore` item, and it is wider than "empties the list". With **any** recovery the list takes the recovery's answer. Run (temporary test, `%people%` holding a list that can't be ordered):
```
- sort %people%, on error set %note% = 'sort failed'
```
ran with success, and `%people%` was the text `sort failed`. `on error call Log` is the same shape.
Suggestion: add this case to the backlog entry that waits for Ingi ("A sort should change its list as `add` does"), so he rules on the whole of it. Missed by: none (the cause is known; this face of it wasn't written down).

**2. "One question, one answer" — `empty %cart%` has no test from its words. Nit. New in the branch (decision 17).**
Plan test 15 (`ClearThenAdd.test.goal`) uses `clear` only. `empty` appears in `MatchTests` and the confirm golden with a hand-written answer, so only the builder's live measure says the words build to a null. A step `- empty %cart%` in that test goal would keep a built example of it. Missed by: tester.

**3. Docs. Nit, for the docs bot. New in the branch.**
`Documentation/v0.2/build-checks.md` is on the plan's list; these lines of its "Agree" part are now wrong: an unlisted action in the main work or a recovery is asked about, not refused (73); "only `goal.call` may be held unlisted" (74); a certain action left out is asked about when it is certain only through its module (63–68). It also says nothing of the questions or of the write-back. I found no other doc that is now wrong outside the plan's list.

## Not run
The bench, mutations, a live llm run. I did not run the parent's suites; "one red" is by name against the known one.
