# coder v7: codeanalyzer's third round on stage 2a

Commit `b34065208`. All three findings done.

## The change
`app.screen.error` (`screen/error/list`) is the one place that knows the errors on the screen. `Message` holds none, and no element looks for them in the DOM.

| # | What changed |
|---|---|
| 1 | `Goal.call` hands `outer` to `Element.start`, so an event's failure is part of the answer the call came in |
| 2 | An ask clears from the list, whether the error is on the page just then or not |
| 3 | An error goes behind the last one of the same place in the list, wherever that stands |

## Found while tracing, fixed too
- **A `before` that throws piled up an error at every click**: the clearing sat in the send, which never came. It is now where the person asks (`Link.follow`, `Form.submit`).
- **A form cleared the error of what its own `before` had called.** One ask clears once.
- **An error was out of sight while a part's scripts loaded** (v6's known limit). It stands again before they run.

## The open question, narrowed
"Is a script's call the next ask?" What the page's own code calls now clears only the errors of what it called before, and none of the person's. Without that, a part that loads more by itself would take its own answer's error away before anyone saw it. It is one line (`Page.covers`), if the architect wants the other.

## Tests
- Red on `19bc487d3`'s scripts: findings 1, 2, 3 (beside the asker, and on the page), and the `before` that called a goal.
- Red with its rule removed, in throwaway copies: an answer's errors only, a new page drops the others', put back on a page, an asker that is gone, another asker's left alone, the page's own code.
- `Site.Script`: a script the stand-in sends when told to.

## Gate
`./dev.sh full` on `b34065208` (planghost):

| Suite | Total | Failed | Skipped |
|---|---|---|---|
| Modules | 7232 | 1 | 6 |
| Types | 1311 | 0 | 4 |
| Wire | 867 | 0 | 9 |
| Data | 978 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1679 | 0 | 6 |
| plang tests | 567 | 0 | 1 |

The red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too.
