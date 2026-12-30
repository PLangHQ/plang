# file-in-text part 3 — what the llm can tell apart (first answers, 10 builds each)

E = `variable.exists` (the thing), D = `variable.defined` (the variable), F = `file.exists`.
The number is how often the expected one came. `today` is today's build and teaching.

| step | expected | today | round 1 | round 2 |
|---|---|---|---|---|
| if %path% exists | E | 8 (F 2) | 10 | 10 |
| if %x% does not exist | E, negated | 10 | 1 (D 9) | 10 |
| check if %cart% exists, write to %there% | E | 10 | 10 | 10 |
| assert %path% exists | E | 3 (compare on %path% alone 7) | 10 | 10 |
| if %path% is there | E | 0 (truth 5, F 3, isnotempty 2) | 10 | 10 |
| if there is a file at %path% | E or F (both ask the disk) | F 10 | F 10 | F 10 |
| if %x% is set | D | (E 10) | 10 | 10 |
| if variable %x% exists | D | (E 10) | 10 | 10 |
| if %x% is not defined | D | (E 10) | 10 | 10 |
| if nobody gave %path% | D | (E 10) | 10 | 10 |
| check if variable %x% exists, write to %there% | D | (E 10) | 10 | 0 (E 10) |
| if 'a.txt' exists | F | 10 | 10 | 10 |
| if %x% is empty | isempty | 10 | 10 | 10 |
| if %x% | truth | 10 | 10 | 10 |

Today there is no D, so for the D rows the old action (the same answer as D will give) is in brackets.

- The decider picks the action; the writer follows it in every case seen.
- Round 2 flipped the last D row by dropping, from `variable.defined`'s description, "or the step calls it a variable
  and asks whether it exists" (decider 0.99 for D before, 0.98-0.99 for E after). Putting that half sentence back on
  top of round 2 is the obvious third try; it is not counted.
## Third count: round 2 with that half sentence back, on the real `variable.defined` (95dc37a1e)

15 of 16 rows 10 of 10, `check if variable %x% exists` (D), `if variable %x% does not exist` (D) and
`assert %path% does not exist` (E) among them. `if %x% does not exist` (E): **4** (D 6; decider 0.90-0.96 for D).
The half sentence moves both rows together: without it that row is 10 and `check if variable …` is 0; with it, 4 and 10.
Stopped there, as told. Nothing under `os/` changed. `two-actions-round3.patch`, `defined.description.md` (round 3's).

- The operator (first ask, 5 builds of the thing steps before it was stopped): 25 of 30 used it.

Files: `two-actions-round2.patch` (against the tree), `defined.description.md`, `defined.examples.md`,
`round1-edits.py.txt` / `round2-edits.py.txt` (each round as edits), `operator-draft.patch`.
