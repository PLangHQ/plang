# tester v15: plang.js stage 3a, the A1 fix

**Verdict: FAIL** on `53cc66c8fc`. Next: coder, tests only. No bug found in the code.

## Run (planghost, 8 cores, loaded)
- `PLang.Tests.Js`: 227, 225 pass, 2 skipped (P-384). `LateTests` 30 times: 30 green.
- Full gate not re-run: the coder's on `c9fcfa9314` (only `.bot` since). One red, `ATeachingFileThatCantBeRead_...` (runs as root).

## Breaks on the built js, all js tests
| Break | Red |
|---|---|
| canary (selector never lands) | 75 |
| `!first.isDropped` removed / `first.drop()` removed | 1 / 1 |
| isGone removed: selector / event / move / step | 4 / 1 / 1 / 1 |
| `isLeft` back to the old line | 1 |
| `>=` to `>` in `shows` | 0, equivalent in practice |
| **`first === this.#shown` removed** | **0** |
| `isPast` removed from `move` / from `step` | 0 / 0 |
| `#turned` set only on a new address | 0 |
| (probe only) event resolves its elements before isGone | red only with the probe |

## Findings
1. **major**: `first === this.#shown ||` in Page.shows can be removed and all 227 js tests stay green. No test sends a page and then an element or event in the same answer and checks they land. Every answer of the shape 'page, then element/event' silently loses everything after the page: the page it brought is older than #turned.
2. **minor**: `page.isPast(first)` in Answer.move and in Answer.step can each be removed with all tests green: isGone now covers the cases the tests send. While back is still loading, an old answer's navigate moves the address, or its step moves the history again.
3. **minor**: Setting #turned only when the address changes leaves all tests green. result.md says a page loaded again at the same address is another page; nothing pins it. A slow write asked for on the page before lands on its reload.
4. **minor**: result.md says a gone page's element or event says no error; only the element is tested. Resolving the selector's elements before the isGone check stays green. '#nowhere names no element' shown on the next page.

`probes.cs.txt`: five tests, green on the code, each red on its break. The coder can take them into `LateTests`.

## Process
`coder/baseline-failures.txt` is still missing.
