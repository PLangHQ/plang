# codeanalyzer v5: plang.js stage 2a after round 2, FAIL, next: coder

Judged `19bc487d3`. Patterns: one door (7) now holds for every line of an answer, but not for an event's failure
(finding 1). One question, one answer (12): "which errors are this asker's" has two (findings 2 and 3).

The four v4 findings are fixed as asked. FailureTests, ShowTests, SendTests and GoalTests are green. No history
comments, no `Async` names, no C# production change. OBP shape smells over the fix: only the two above.

All findings below were seen in Chromium with a throwaway probe (removed).

## js/plang/app/screen, channel/type/message

1. **An error is still wiped, without a word: an event of a call that came in an answer** (v3 4 and v4 1, third site).
   A server's call runs `app.goal['/x']` inside the answer. Its `on.call.before` throws. `Element.start`
   (`screen/element/this.ts:110-116`) shows it with `this.fail`, which the message never hears of
   (`message/this.ts:70` is the only recorder). The next line replaces the asker's part: **0** `.plang-error`.
   `GoalCall.land` ignores what the call answers, so only the console has it.
   Fix: in `Goal.call`, a failure of a call with an `outer` is shown through `outer.fail`, which records it and shows
   it at the same asker. Test: the `before` row, red today.

2. **An error from before the person's next ask comes back after it.** `[error, html with a slow <script src>]` into
   the part that holds the asker. While the script loads, the error is off the page. The person clicks another link:
   `clear` (`element/this.ts:65-70`) walks only what is on the page, so this one keeps its class. When the script has
   loaded, `#stand` (`message/this.ts:94`) puts it back, after the ask that should have cleared it.
   (v6 result: "an error an ask cleared never comes back" holds only for one that was on the page.)

3. **The asker's errors are found by where they are, so a part put between loses them.** `[error, call after "#go"
   <span>]`: the error is no longer the asker's neighbour. Three asks show **three** `out of stock`. The same at the
   page's top: `[error, call prepend body <p>, error]` reads `second,first`. The walk is from stage 2a's first round;
   I missed it then.

   One root for 2 and 3: `Element.#error` (`element/this.ts:82-87`) derives from the DOM what `Message.#error` holds
   in a list. Hold what was shown, once, by the asker's node (and the page's), and let `clear` and `stand` use that
   list, on the page or not. The fix must still leave another asker's errors alone, and `#stand` must still not bring
   back a cleared one.

## Deletion test

`!element.isConnected` in `#stand` removed: three FailureTests red. Covered.

## Bench

planghost (i5-11300H), `BENCH_SKIP="build birth request"`, rows in `Tools/Bench/record.md`.

| | `19bc487d3` | `4f18b958f` |
|---|---|---|
| C# sweep, A B in one sitting, each built first | 104.1 s | 102.6 s |
| `plang --test` | 4.4 s, 553 pass | 4.4 s, 553 pass (v4) |

Two earlier runs of `19bc487d3` read 117 s; the A B says that was the machine. No finding. The sweep's red is in
Modules, the baseline's.

## Open, for the architect

- **A page's own script that calls a goal clears the errors at the page's top** (`message/this.ts:49`). Probed: an
  answer says `out of stock`, its html calls `/more` 100 ms later, the error is gone. Is a script's call "the next
  ask"? I would say only a person's (link, form, back) clears. Not counted until decided.
- Unchanged from v4: parts that land out of order in one `plang-target`, a page's `<body>` attributes, what a
  `before` answers, `on.click`.

### Verdict: NEEDS WORK
Finding 1 is the one that must not ship; 2 and 3 are narrower and share one fix.
