# codeanalyzer v18 — efefcc6ba, 3978eac6d, and the bench at the head: PASS

## The two commits

- `efefcc6ba`: in production only `View.cs`, `Entry(secret, name)` → `Inside`, and a comment.
  `AnOptionInAVariableThatFailed_Stops` depends on the `throw` it pins: with it removed, the five `%failed%` rows are red
  (mutation, reverted); as committed, `SensitiveReadOnceTests` 125/125 and `SensitiveBuiltTextTests` 20/20.
- `3978eac6d`: the pipe test skips "the file is empty" when there is no file. A program that wrote no file got nothing,
  and the step's `SecretInside` is still asserted.

## Bench: nothing outside its band

`cc27a4a07` against its parent `d200c5ae4` (runtime2), A B A B in one sitting, each row's load under 3. Birth, request,
`plang --test`, sweep; no build, no long rests (the diff doesn't touch the store's pool or what a request app holds).
The four rows are in `Tools/Bench/record.md`.

| Number | sensitive 1 / 2 | runtime2 1 / 2 | Band |
|---|---|---|---|
| Sub birth, ms | 0.19 / 0.17 | 0.25 / 0.21 | ±0.02 (branch no slower) |
| Sub birth, KB | 55 / 55 | 53 / 53 | ±5 |
| Root birth, ms | 16.30 / 13.81 | 13.74 / 14.48 | ±1.5 (first pair +2.6, not repeated) |
| Root birth, KB | 2219 / 2214 | 2201 / 2201 | ±25 |
| Sub request, ms | 1.10 / 1.09 | 1.07 / 1.11 | ±0.15 |
| Sub request, KB | 245 / 244 | 243 / 245 | ±10 |
| Root request, ms | 26.87 / 28.35 | 26.85 / 29.67 | ±1 (the parent moves 2.8 between its own two) |
| Root request, KB | 4043 / 4043 | 4080 / 4080 | ±120 |
| Held MB | 1.6 → 2.2, flat; sub 0.1 → 2.1, flat | the same | |
| `plang --test`, s | 4.1 / 4.5 (338) | 4.0 / 3.9 (334) | ±0.5 (second pair +0.6, means +0.35) |
| C# sweep, s | 69.5 / 68.8 | 64.7 / 65.9 | ±7 |

Both trees have the same one red, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, so it is runtime2's too.

## What a write on a `!` name costs (94, 101)

The bench's request goal writes no `!` name, so its rows don't see it. A throwaway test ran one `set` step 2,000 times in
both trees (Debug build, TieredPGO off, twice; deleted after):

| Step | sensitive | runtime2 | |
|---|---|---|---|
| `%x% = true` (control) | 14,881 B | 14,864 B | the same |
| `%!http.setting.unsigned% = true` | 57,144 B | 55,528–55,562 B | +1.6 KB, 3% |
| `%!app.note% = "hello"` | 20,897 B | 18,408 B | +2.5 KB, 14% |
| `%!http.request.setting.defaultheaders%` = 100 entries | 156,880–157,648 B | 155,754–155,976 B | +1.1–1.7 KB, 1% |

The extra is about fixed: 100 entries add no more than one. Time moved too (`%!app.note%` 120–125 µs against 62–65), but
the control's time also moved between the trees and between rounds (72–121 µs), so only the bytes are a measure. Decision
94 (judged as a send is) and 101 (read there) explain it.

## Not looked at

The commits after `cc27a4a07` (the CLAUDE.md proposal, the builder's `0c7baa1a3`).

### Verdict: CLEAN
