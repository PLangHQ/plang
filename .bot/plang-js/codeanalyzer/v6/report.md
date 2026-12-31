# codeanalyzer v6: plang.js stage 2a after round 3, FAIL, next: coder

Judged `ba25a9f2f`. Patterns: one door (7) and one question, one answer (12): `app.screen.error` is now the one place
that knows the errors, and the three v5 findings are fixed. No C# production change. FailureTests 27, ShowTests 20,
SendTests 11, GoalTests 7 (+32 Data) green.

The fix is at the root (one list instead of a DOM walk). It moved two things that worked on `19bc487d3`.

## js/plang/app/screen

1. **An error an answer's script takes off the page is gone, without a word** (`element/this.ts:48-50`,
   `element/page/this.ts:36-39`). `stand` moved from after the whole line to before `writer.run()`. So a script that
   re-renders the part an error stands in removes it, and nothing puts it back unless another line lands.
   Probed, answer `[error, html with a script that rewrites #box]`, inline and `src` alike:

   | scripts | errors on the page |
   |---|---|
   | `19bc487d3` | `out of stock` |
   | `ba25a9f2f` | none |

   Fix: keep the `stand` before `run` and add one after it, in both `land`s. Tried as a throwaway mutation: the error
   is shown, FailureTests and ShowTests stay green; a cleared error stays cleared, since it is out of the list.
   It needs a test, red today.

2. **Back is taken for the page's own code** (`screen/this.ts:50`, `goal/this.ts:33-34`). `popstate` calls with no
   asker, so `page.clear()` covers only errors the body asked for. An error whose asker is gone stays, and back's error
   stacks on it: `gone asker|back refused` (on `19bc487d3`: `back refused`). Back is the person's ask. The same line
   reads wrong: `Element.clear` says "The person asks from this element", and `Goal.call` and `GoalPattern.call` use
   `page.clear()` for the page's own code. Say who asks, and do not read it from a missing `asker`. Narrow: it shows
   only when back's answer is no page.

## OBP

Rules and smells over the new `screen/error`, `screen/error/list` and the changed files: naked collection, middleman,
cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off, stray helper, broken seal, opened box, clr
leak, late stamp, envelope, fork, eager placement, second answer, verb+noun, glued name: no. Creative name: one nit,
`Element.stand(error)` takes the DOM element an error is shown as, not an `Error`. Nit: `ErrorList.clear` asks
`covers` twice for each error. Early return, history comments, `Async` names: clean.

## Bench

planghost (i5-11300H), `BENCH_SKIP="build birth request"`.

| | `ba25a9f2f` | last round |
|---|---|---|
| `plang --test` | 4.4 s, 553 pass | 4.4 s |
| C# sweep | 122.5 s, then 106.4 s (red: Modules) | 104.3 s (`d067359e8`) |

The first sweep was the machine or a cold run; the second is 2 s over, and this stage added browser tests. No finding.

## Open, for the architect (not counted)

- A server's element call whose `value` is an error draws a `.plang-error` that `app.screen.error` does not hold, so no
  ask takes it away (`19bc487d3` did, when it stood beside the asker). Is it content the server placed, or an error?
- Unchanged: parts that land out of order in one `plang-target`, a page's `<body>` attributes, what a `before`
  answers, `on.click`. "Is a script's call the next ask": the coder's narrower rule reads right to me.

### Verdict: NEEDS WORK
Finding 1 must not ship; it is two lines and a test.
