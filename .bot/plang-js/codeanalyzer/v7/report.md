# codeanalyzer v7: plang.js stage 2a after round 4, PASS, next: tester

Judged `2733dd3d0`. Patterns: one door (7), `Message.#arrived` is the one place every line of an answer passes; a type
per kind (2), who asks is an element (`Script`, `Page.follow`), never a missing argument. No C# production change.

Both v6 findings and both nits are fixed. FailureTests 32 green on the clean tree.

- **Error taken by a script:** `#arrived` stands the answer's errors after each whole line, so a script, an inline or
  loaded one, and an event of a call in the answer are all covered. Better than the two lines v6 proposed.
- **Back:** `Page.follow` is the person's ask; the page's own code asks from `app.screen.script`, which covers only its
  own errors.

## Deletion test
Announced, reverted, nothing committed.

| Removed | Result |
|---|---|
| `stand` in `Element.land` together with `Script.beside` | red: `AnErrorClearedWhileAPartsScriptLoads_NeverComesBack`, `AnErrorNothingAskedFor_IsShownAtTheTopOfThePage` |
| `stand` in `Page.land` alone | FailureTests 32 and ShowTests 20 stay green |

`Page.land`'s `stand` (from an earlier round) still does something: without it an error is off the page while a page
part's scripts run. No test says so. Not counted; the tester can take it.

## Nits (not counted)
- `app.screen.script` (`screen/this.ts:30`) sits beside `form`, `link` and `page`, which are elements of the page, so it
  reads as a `<script>` element. It is the page's own code as an asker. `code` would not collide; the call is the coder's.
- `Script` and `Page` state the same `beside` (`'prepend'`).

## OBP
Rules and smells over the changed files: naked collection, middleman, cross-file lock, stored twice, split lifecycle,
flat copy, raw hand-off, stray helper, broken seal, opened box, clr leak, late stamp, envelope, fork, eager placement,
second answer, verb+noun, glued name: no. Creative name: the nit above. Early return, history comments, `Async` names:
clean.

## Open, for the architect (not counted)
- An error stays until the next ask: an `on.call.after` of a call in the answer that takes plang's error away (to show
  its own) gets it put back; the `after` of the person's own call does not.
- Unchanged: an element call whose `value` is an error is not in `app.screen.error`; parts landing out of order in one
  `plang-target`; a page's `<body>` attributes; what a `before` answers; `on.click`; whether a script's call is the
  next ask.

## Bench
planghost (i5-11300H), `BENCH_SKIP="build birth request"`.

| | `2733dd3d0` | `ba25a9f2f` | lowest on the branch |
|---|---|---|---|
| `plang --test` | 4.5 s, 553 pass | 4.4 s | 4.4 s |
| C# sweep | 109.7 s (red: Modules, 1) | 106.4 s | 102.6 s (`4f18b958f`) |

A first sweep read 132.5 s while the load climbed to 45; it says nothing, and its row stays in `record.md`. The second is
7.1 s over the lowest, at the edge of the ±7 s band. The growth is the browser tests this stage added: `Wire` took 107 s
of its own in this run, as long as `Modules` (106 s). No production C# changed. No finding; for the tester, `Wire` is now
one of the two suites that set the sweep's time.

### Verdict: CLEAN
The round-4 fixes hold and are at the root.
