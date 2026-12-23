# v108 — build-checks stage 1 (C#), 91d3db8c8 against 0ea52f1b5

Verdict: **FAIL, small** — tests only: five limits/branches no test pins (findings 2–6). The shape holds.

## Pattern first
12 (one question, one answer, on the element): `question` holds each kind's limit and its yes/no meaning in `Stands`; `Refused` is the one door. 11: nothing eager.

## Questions asked
1. **Each type holds its own limit.** `number.Stands` (≥ 0.5), `action.Stands` (Left: < 0.5; Main/Recovery: ≥ 0.9); nothing outside asks which kind. Except `Kind`: `question.Kind` (enum + abstract property) has **no reader in C#** (`grep`: only the two overrides). It exists "for a template"; the goals read nothing of it yet. If stage 2 does not read it, delete it; if it does, a template that tells kinds apart by an enum is the fork this shape removed (the question's own `Text`/words would render). Finding 1.
2. **Every path that refused before.** Walked `Agree`'s old refusals: left-out certain (still refused unless asked), unlisted action in main/recovery (asked), unlisted in a body or held by a non-clause (still refused), `goal.call` held stays free. No path is neither: a question with no answer is refused (`noanswer` mutation red ×2). A step under a question and refused for something else keeps its refusal on `step.Error` and its code empty; the question is still asked (one wasted yes/no, never a lost refusal). Two questions of one id: numbers and actions are `Distinct()`ed as records, an action's id carries its place, so one id is one question.
3. **An open question is never saved: run it.** `RefusedAnswerBuildTests` on the tip, the builder's goals old: the build ends **`GoalInvalid`**, no `.pr` of a built step. Not the `StepsBroken` it is meant to reach (red until stage 2, as said). Mutation: remove `(confirmed == null && open.Count > 0)` from the reopen line → 3 tests red (`…StaysOpen`, `…Recovery…`, `…StandsOnAYes`). Held.
4. **`build.match`'s answer, every caller:** one C# caller (`Default.Match` → `Step.Read`); `Start.goal` lines 36 (empty answer, formal steps: `Read` of "" returns Ok with an empty list), 39, 49, 60 call it. They still recover on `Key="UnwrittenNumber"` and read `%!error.Details.numbers%`, and `confirm.template`/`confirm.state.template` still read the old shape: none of it fires now; a question comes back as Ok. Stage 2's.

## Mutations (MatchTests 54, PickOptionTests 19, ConfirmTemplateTests 2, BrokenStepTests 11)
| Mutation | Result |
|---|---|
| number `>= 0.5` → `> 0.5` | **nothing red** |
| number limit 0.6 / 0.4 | **nothing red** |
| action run `>= 0.9` → `> 0.9` | red `AnUnlistedAction_StandsOnASureYes(0.9, True)` |
| action run limit 0.9 → 0.8 | **nothing red** |
| left-out `< 0.5` → `<= 0.5` | red `ALeftOutAction_…(0.5, False)` |
| left-out ask without `Share < Near` (a certain module asked too) | **nothing red** |
| held-in-a-clause place Recovery → none | red ×2 |
| a body action's place none → Main (asked, not refused) | **nothing red** |
| reopen line without `open.Count > 0` | red ×3 |
| `Match` without `CountRaw > 0` early return | **nothing red** |
| `Refused` with no answer → stands | red ×2 |

## Findings, numbered
1. **`question.Kind` unread** (above): delete, or name the reader.
2. **The number's limit is unpinned**: 0.4, 0.5 exclusive, 0.6 all pass. The only numbers tested are far from the cut. One pair at 0.5 and 0.49.
3. **The action's lower side (0.9 → 0.8) is unpinned**: the test sits at 0.9 and 1.0 only; add 0.85, a no.
4. **A left-out action whose module is certain is refused, not asked** (`Share(name) < Near`): unpinned. One row: a certain module, its action left out.
5. **A body action unlisted is refused, never asked**: no test. One row.
6. **`Match` returns at the questions before `Route`**: unpinned. Without it `Route` inserts a `variable.set` for a result-only step that is still open. Pin: a step with a question and a destination-less result-only action gets no insert yet.
7. **`Place?` as "no place, refuse"** (`(string, Place?)`, `Held` yielding `null`): a flag standing in for a fourth place. A `Place.None` (or the body's own) makes the loop one rule, not a null check. Small.
8. **Boy scout, `goal/step/list/this.cs`**: `Read` is one 190-line method with a local `Check` and `Steps`; `var questions = new List<object?>()` holds only `question.@this` (the list item wants the type, not `object?`); `Details["steps"]` is a joined string a goal re-splits. Older (not this commit): the `Head` regex and the long method.
9. **Interim**: from 91d3db8c8 until stage 2, a built step with a number or an action question ends `GoalInvalid`; nothing asks. Fine as a stage, wrong to merge alone.

## Bench
Not run: `Step.Read` and `Match` run only in a build (one C# caller); no birth, request or sweep path touched. Held to the architect's expectation.

Mutations announced and reverted; plang-review clean.
