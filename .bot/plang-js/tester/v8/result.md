# tester v8: plang.js stage 2a, PASS

Judged `2f97ffd5b`, on planghost.

## Runs
- Gate: the coder's on `e730b8d13`, not rerun (only `Tools/Bench/record.md` changed since). One red, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, in the baseline.
- `PLang.Tests.Js` (145 tests, stages 1 and 2a) 12 times in a row, load up to 24: all green, 44 to 105 s a run.
- Process: there is no `coder/baseline-failures.txt`. Compared against `coder/v1/baseline-tests.md`, taken for stage 1.
- No C# production change and no new plang action, so no C# coverage figure and no `.goal` test to ask for.

## Mutants
One batch on the built `.js` in Wire's `bin/`, plus a canary (the signature's contract). 3 reds of 145, all the canary's. So each of these goes unnoticed:

| # | Broken | What would ship unseen | Weight |
|---|---|---|---|
| 1 | `screen/this.ts`: both `defaultPrevented` guards | A page's own `preventDefault()` (a confirm on a delete link) no longer stops the send: a signed request goes although the person said no | major |
| 2 | `channel/type/message`: the last `yield await line()` | A last line with no newline is dropped, and a 200 shows nothing at all. The stand-in ends every line with one | major |
| 3 | `screen/this.ts`: `closest` to `matches` | A click on an icon or `<span>` inside a link loads a page | minor |
| 4 | `event/on`: no `after` for `submit` | `form.on.submit.after` never runs | minor |
| 5 | `element/form`: a textarea sends empty; a decimal sends 0; a multiple select with one choice sends no list; a GET form drops the button's name; an empty `action` goes elsewhere | Wrong data sent | minor |
| 6 | `channel/type/message`: no `NotPlang` check | Another error text, without the `rel="external"` hint | minor |
| 7 | `element/link`: `altKey` not looked at | Alt-click (download) is taken | minor |
| 8 | `element/page`: no `scrollTo`, `<title>` left in the body | Cosmetic | not counted |

## The code itself
A temporary test (removed) ran 1 to 6 against the real build: all behave right. Cancelled click and submit send nothing; a lone line with no newline is shown; the span click sends; `submit.after` sees the answer; textarea, decimal, multiple select and the button's name are sent; HTML answered gives `NotPlang`.

## Tests to add, smallest set
1. `SendTests`: a link and a form the page's own listener cancels send nothing (with a plain one as control), and a click on a `<span>` in a link is taken.
2. `ShowTests`: an answer whose last line has no newline is shown (the stand-in needs a way to leave it off).
3. `SendTests.AFormsInputs_AreEachWhatTheyAre`: add a textarea, `step="any"` 19.99, a multiple select with one choice.
4. `GoalTests` or `SendTests`: `on.submit.after` runs after the answer is shown.

## Why PASS
No new red name, no false green found, and every row of `test-coverage-2a.md` has its test. The list is holes beside them, over code that is right today. 1 and 2 are worth closing before stage 2b puts a real server behind this.
