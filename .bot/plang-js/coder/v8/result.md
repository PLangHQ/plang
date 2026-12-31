# coder v8: codeanalyzer's fourth round on stage 2a

Commit `e730b8d13`. Both findings and both nits done.

| # | What changed |
|---|---|
| 1 | After each whole line, its scripts and events run, the answer's errors stand again (`Message.#arrived`). They still stand before the scripts run too |
| 2 | `app.screen.script` is the page's own code as an asker; `app.goal[…].call` asks from it. Back and forward is `Page.follow`: the person's ask, as a link's. Everything else asks by `Goal.start(asker, …)` |
| nits | `Element.stand(element)`; `clear` asks `covers` once |

**Not as the review put it:** it asked for one more `stand` in each `land`. An `on.call.after` of a call in the answer takes an error away just the same, and passes no `land` afterwards. One place after the line covers both.

**With it:** an error that comes puts the lost ones before it back first, so they still read in order.

## What stays as it is
What the page's own code takes away after its answer has ended (a timer, a module script, the `after` of the person's own call) stays away. The answer is over, and it is the page's to change.

## Tests
- Red on `ba25a9f2f`'s scripts: an error taken by a script (inline, and loaded), by an event (and read before the event's own), and back.
- Red with its rule removed, in throwaway copies: the stand after the line, the order in `add`, `Script.covers`.

## Gate
`./dev.sh full` on `e730b8d13` (planghost):

| Suite | Total | Failed | Skipped |
|---|---|---|---|
| Modules | 7232 | 1 | 6 |
| Types | 1311 | 0 | 4 |
| Wire | 872 | 0 | 9 |
| Data | 978 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1679 | 0 | 6 |
| plang tests | 567 | 0 | 1 |

The red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too.
