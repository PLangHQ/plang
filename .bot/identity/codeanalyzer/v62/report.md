# codeanalyzer v62 — 5d01f8b05 (merged bd6d172cf): K3.1, a failed Data gives nothing

Verdict: **PASS**, with the sign pin to rename, one behavior change to name, and one K3.2 security note about `Peek`. Sweep: Modules 1 red (standing baseline), rest green; `plang --test` 326 / 325 pass / 0 fail / 0 stale / 1 skipped. Bench not run (load 15).

## The change, first check (the five tests)
`Value()`: `if (!Success) return Empty;` (`data/this.cs:371`). T1 (whose data? the Data's own failure) and T2 (it asks what it is: failed): the logic is on the right class — the **Data** answers for its own state, so no opener asks `Success` first (the v61 question). T5: a failed Data's value is no longer opened. Level is right; nothing to move.

## Who calls `Value()` on a failed Data and used what it loaded?
- Items that fail their own read answer `data.Empty` already (`item/this.cs:137`, `list:768`, `note:71`, `source.cs:219-252`, `directory:75`): the convention was "a failing read fails the Data and answers its empty value". K3.1 makes a *second* ask answer the same, so those sites are the first-ask half of one rule, not a second answer.
- Typed ask `Value<T>()` (`:575-577`): `var value = await Value(); if (!Success) return null;` — a failed Data now returns Empty then null: same answer as before.
- Navigation: a hop on a failed previous stops (`Hop.Read` `!data.Success`); `!` facts read members/Properties of the Data (no `Value()`): `!error`, `!success` unchanged.
- `Settle`, `Output`/Debug view: read through `Peek` and the error (unchanged: "Peek and the digest are unchanged").
- Probe (throwaway, reverted): a failed Data holding `{partial: 1}`, set to a variable: `Value()` → null item; `Peek()` still holds the dict; `%bad.partial%` → the **error** ("Error: boom"), no partial read. Sweep and plang tests green: nothing relied on a failed Data's value.
- **Behavior change, to name:** before, a failed Data's next `Value()` re-read its item (the doc said "its next use reads again") and handed the result to a caller that didn't check `Success`; now it is sticky null. Nothing clears `Error` (`grep Error = null` in `data/`: none), so a Data that failed once stayed failed anyway; the retry only fed callers that ignored `Success`. Fine to drop, but it removes a recovery for a transient read failure (a file not yet there) held in a variable: re-ask means re-read the source, not reuse the Data.
- Not probed: a Data made with no context (`new Data("x","v")` with no asker) — the constructor/`Context` getter itself throws "born with its context", so a failed Data without an asker cannot reach `Empty` (`_context.App`).

## The pins
- `AFailedData_GivesItsEmptyValue_AndNeverReadsWhatItHolds`: guards the rule (red with the rule mutated out). Good.
- `AFailedDataWhoseValueThrows_IsSignedAsItsFailure_AndNothingIsRead` (the sign pin): stays green with the rule mutated out (following `%order%` carries the failure without reading the item), so "NothingIsRead" is false advertising and its `Unreadable` item is dead weight there; `got` is unused. **Keep it, renamed for what it guards**: it is the only pin that the sign action answers a failed Data as its signed failure (error key kept, layer held, value null). Name: `AFailedData_IsSignedAsItsFailure`; use a plain item (the `Unreadable` stays with the direct pin); drop `got`.

## Security — note for K3.2 (nothing in this diff)
145's "an invalid signed Data gives nothing" will `Fail` the Data first, so `Value()` returns Empty. But **`Peek()` on a failed Data is unchanged and still hands the held (forged) item**, and the sites that read through `Peek` rather than `Value()` don't ask `Success`: `path/http/this.cs:309` `(await value.Settle()).Peek()?.Plain` writes the bytes of whatever the Data holds, failed or not (no `Success` check); `text/this.cs:59-62` checks `settled.Success` (fine). T5 + T2: the question "may I use what this holds?" is the **Data**'s: a failed Data's `Peek` should give nothing too (or the sites ask `Success`). Ask for K3.2: make every `Peek`-then-use site (the v59 grep: `Settle()`→`Peek(`) answer through `Success`, and pin `http Save` with an invalid arrival.

## Patterns 11 and 12
- 11 (eager placement): none; the guard lets the first *successful* ask load (lazy kept).
- 12 (second answer): a failed Data's "value" now has one answer (`Empty`) at `Value()`; the remaining second answer is **`Peek()`** (held item) beside it, which is what the K3.2 note is about.
