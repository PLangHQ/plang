# v17: 0869c5200, a dict that has a row's names in a snapshot (123, point 1) — PASS

Pattern: one question, asked of the reader's own rule (`Json.IsRow`), used by the two writers that write bare.

## What I tried
Each shape as a dict plang made, a body nobody has read, and a body after a field was read; snapshot, restore, compare.
- **A dict plang holds** (top, one and two down, in a list, list under a key; a number's and a goal's row): all come back.
  All of the nested and top ones changed at the commit before. No goal is loaded for any.
- **`Type` / `VALUE` / `type.Name`:** hold. The reader asks the exact names, so does `IsRow`; none is a row to either.
- **A program's own goal** in a variable, in a dict, set into a json body read or unread: comes back, as before.
- **A body that already reads a nested row as its type** (`{"a":{"type":{"name":"number"},…}}`): the snapshot keeps
  what the program saw. That it saw a number at all is 123 (2).
- **`@schema`:** as before (a dict can't have the key, 127; one down reads null with or without a snapshot; (2)).

## Cost, a save (A B A B, 10 saves each, TieredPGO=0, load 20 to 90)
| value | before, kB | after, kB |
|---|---|---|
| unread object, 10,000 keys | 4,623 | 4,621 |
| unread list, 10,000 rows | 5,521 | 5,522 |
| dict of 10,000 keys, read | 8,195 to 8,784 | 8,613 to 8,634 |
| list of 10,000 small dicts, read | 29,121 | 29,680 |

At most 5 % (`Fields` builds the key list to ask two names). Times overlap; no difference I can tell at this load.
Only a dict answers `Fields`, so no other value's writing changed.

## Deletion test
- `IsRow`'s unread-bytes branch removed: 4 red. `Walk`'s "a format of its own names no location" removed: 1 red.
- `IsDataMarked(…) ||` removed from `IsRow`: **18 of 18 green.** No dict can have the key (127) and I found no
  value that reaches it. 123 asks for `@schema` too, so keeping it is defensible; no test can guard it.

## Seen, not this commit's doing
- **A broken json body in a variable makes the whole snapshot save throw** (`JsonReaderException`, a sender's bytes).
  Same at the commit before.
- **A sent goal nested in a body, after a field was read,** reads `null` after a restore (it was a goal before the
  snapshot; before this commit the restore threw "isn't built"). Gone with (2).

## Gate, at a6c099e1b
Modules 201 red, Wire 1, the rest green; `plang --test` 389: 376 pass, 3 fail, 9 stale, 1 skipped.
Newly red since v16's gate, none from 0869c5200:
- **`S431_…ItsBodyNotKept`, 4 rows: was green, is red.** After a refused unsigned plang answer,
  `variable.exists(%!error.detail%)` and `…detail.body%` answer **yes**, while both read `null` (nothing of the body
  is there). It passes at 0869c5200~1; by reading it came with 115's `detail` member (ca181b019). For that review.
- `FiftySchemas_…`: a timeout under load; its class passes alone (54).
- `S519…` with `@schema`, 3 rows: they expect such a dict to exist, which 127 rules out. The test-designer's.
- `S514` to `S523`, `S520a/b`, and one `.test.goal`: rows written ahead of stage 5 and 123 (2).

## Verdict: CLEAN
The fix does what 123 (1) says.
