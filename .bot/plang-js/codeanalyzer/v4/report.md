# codeanalyzer v4: plang.js stage 2a after round 1, FAIL, next: coder

Judged `4f18b958f`. Patterns: a type per kind (2) now holds for `Html` and the calls; one door (7) holds for an
answer's place and start (`Message.first`), and only half for its errors (finding 1).

All thirteen v3 findings are fixed as asked. SendTests, ShowTests, GoalTests and FailureTests are green. The shape
smells, run over the fix code: none. No history comments, no `Async` names, no C# production change.

## Behaviour (Chromium, throwaway probe, removed)

1. **An error is still wiped, without a word, when a later line takes the asker's place** (v3 finding 4, second site).
   `screen/element/page/this.ts:40` puts earlier errors back only when the new thing is a whole page.
   - `<div id="cart">…<a href="/add" plang-target="#cart">` answered `[error "out of stock", html of the cart]`:
     `updated cart`, **0** `.plang-error` elements.
   - The same answer in the other order: the error is seen (at the page's top).
   - `[error, call replace #cart]` (no `plang-target`): 0 errors too.

   A form inside the part it updates is an ordinary page. Only the console says anything.
   Root: the message holds its answer's errors, but only `Page.land` knows to show them again. After any line has
   landed, an error of this answer that is no longer on the page should stand again (on the page), whichever write took
   it. That replaces `Page.land`'s loop, not adds beside it. The fix must still show each error once, and the person's
   next ask must still clear it.

2. **Errors read in reverse order.** `[first, second, page]` shows `second first`: each is put nearest
   (`prepend` on the page, `after` on an element, `element/this.ts:65-70`, `page/this.ts:23`). There since stage 2a's
   first commit; v3 missed it. An answer's errors should read in the order the server said them.

## Deletion test

Both removed at once, all four classes stayed green (the built js was checked to hold the mutation):

3. `screen/writer.ts:42` `if (!parsed.isConnected) return;` Without it, a script that an earlier script took off the
   page is waited for and never loads: the answer's later lines never show.
4. `screen/element/page/this.ts:34` `first !== this.#shown`. Without it, an older answer's later lines are appended
   to a newer page.

Both fail silently, so each wants a test.

## Not counted

- `writer.ts:55` guesses which scripts the browser runs. `<script for="window" event="x" src=…>` is never run, never
  says so, and holds the rest of the answer (probed). Old IE syntax: leave it, unless the coder sees a cheap way.
- Open for the architect, unchanged from v3: parts that land out of order in one `plang-target`, a page's `<body>`
  attributes, what a `before` answers, `on.click`.

## Bench

planghost (i5-11300H), `BENCH_SKIP="build birth request"`, rows in `Tools/Bench/record.md`.

| | `4f18b958f` | again | `d067359e8` (v3) |
|---|---|---|---|
| C# sweep | 109.0 s | 105.0 s | 104.3 s |
| `plang --test` | 4.4 s, 553 pass | | 4.4 s, 553 pass |

The second sweep is back beside v3's. No finding. The sweep's one red is in Modules
(`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the baseline's).
