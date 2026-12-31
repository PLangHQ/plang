# webserver, codeanalyzer v9: stage 2 run 2, the fix after v8 (165d23d67..f7459d58c)

**Verdict: CLEAN (PASS).** Nothing for the coder or the builder. With v6, v7 and v8 this covers the run from 918a8baab.
New since v8 is one catch in the body read, and its tests; I read `type/request/this.cs` and `this.Data.cs` whole.

## v8's findings: both closed

1. **`charset=utf-7` skipping `after request`.** `Read` now answers for every exception but out of memory and stack
   overflow, so the read `Close` waits for doesn't fault (pattern: one question, one answer). Tested with
   `after request` bound, through the file it saves.
2. **The `AppException` arm** has its case (the `@schema` body).

## Held by tests (mutations in `this.Data.cs`, reverted)

| Removed from the visitor's catch | `IncomingTests` (55) |
|---|---|
| `NotSupportedException` | 1 red: utf-7 |
| `IOException`, `InvalidDataException`, `JsonException`, `InvalidOperationException`, together | 8 red |

The last catch and the cause in `list` were mutated by the coder (`coder/v10/result.md`); not repeated.

## Passes

- OBP rules and shape smells on the diff: none. No member added to the locked core. No `System.IO` or `Console` in
  production code. No comment that narrates history.
- A second way past `after request`: none found by reading. `Close` was the one call in `End` outside its `try`.

## Runs

- `IncomingTests` 55/55 (under mutation as above), `AnswerTests` 107/107, `ErrorTests` 11/11 and 25/25, no red.
- Not run: `./dev.sh full` and `plang --test`. The coder's gate on `9f97602dd` stands (2 reds, both named: one waits
  for stage 4, one is red in the baseline; plang 598 pass, 1 skipped); only reports follow it.

## For the architect (no code)

- **Bench**, planghost, `f7459d58c`, birth and request: root birth 2095 KB, root request 3207 KB, sub 35 / 180 KB, each
  the same as v8's row. No rest: the diff holds nothing.
- The decisions row on run 2's bytes over run 1's (3155 → 3207 KB a root request, 2050 → 2095 KB a root birth; the
  parts are in `coder/v8/result.md`) still isn't in the log.
