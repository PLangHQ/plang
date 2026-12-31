# coder v6: codeanalyzer's second round on stage 2a

Commit `8796e8c6f`. All four findings done, and the one not counted.

| # | What changed |
|---|---|
| 1 | After each line, `Message.#stand` puts the answer's errors that are off the page back, at its top. It replaces `Page.land`'s loop |
| 2 | `Element.stand` puts an error behind the ones that stand there |
| 3, 4 | A test each |
| not counted | A script with `for` and `event` isn't waited for: one condition |

## What follows from 1
- **An ask clears the page's own errors too**, not only the asker's: an error at the top may be of an element that is gone, and nothing else would ever take it away.
- **An error an ask cleared never comes back**, though its answer still arrives: clearing takes its class `plang-error`, so it is no error any more.
- **An older answer's error isn't moved to a later page** (`Page.isPast`, the question `land` asks too).

## Tests
- Red on `4f18b958f`'s scripts: the error with the asker's part replaced (before, after, by a call), the order (beside, and on the page).
- Red with its guard removed, in throwaway copies: the two the review names, `isPast` in `#stand`, the class taken in `clear`.
- `APageAskedForEarlier_…` of mine could go red under load: its first line named an element the later page takes away. It names `body` now.

## Known
- While a part's scripts load, an error that part took away is not seen until they have run.

## Gate
`./dev.sh full` on `8796e8c6f` (planghost):

| Suite | Total | Failed | Skipped |
|---|---|---|---|
| Modules | 7232 | 1 | 6 |
| Types | 1311 | 0 | 4 |
| Wire | 859 | 0 | 9 |
| Data | 978 | 0 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1679 | 0 | 6 |
| plang tests | 567 | 0 | 1 |

The red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too.
