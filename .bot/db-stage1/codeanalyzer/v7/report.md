# db-stage1 run 2 after v6: codeanalyzer v7

Judged `75ab9b1e3` (code `42b6bb0f9`, diff from `54075658a`). **PASS, next: security**, then tester, as the brief has it.

## v6's findings

| | Finding | Now |
|---|---|---|
| 1 | UTF-16 text garbled | Fixed in `column.Text`, used by both readers. Red without it (16le, 16be) |
| 2 | a kept statement held its last row | Fixed: `column.list.Row` clears in a `finally`, so also on a half-read row. Red without it |
| 3 | rows kept twice after a change | Fixed in `Open.Items`. Red without it. The write of `_all` comes before the volatile write of `_rows = []`, so an indexer that sees the empty array sees the list |
| 4 | a long text took three times its length | Fixed. Red without it |
| 5 | the 5 s claim | Corrected |
| 6 | `--debug` reads a whole table | Backlog, for run 3 (needs a member on the locked `list`) |
| 7, 8 | names, `list`'s summary | Fixed |

The coder didn't take my `Reverse` point from 3, and is right: `held.Count` counts elements, `Items.Count` rows.

## The five passes on the diff

- **OBP (1a, 1b):** nothing new. `column.Create` puts the choice of kind on the column, which closes the stray helper.
  No member added to the locked core; `Open` is `private protected`.
- **Simplification, readability, behaviour, root cause:** both blocking fixes are at the producer (the one text read,
  the one row maker), not at consumers.
- **Deletion test:** the four code fixes taken back at once: `ALongText_IsLaidOutAtItsLength`,
  `AText_IsWhole` (16le, 16be), `AKeptStatement_HoldsNoRowItGave`, `RowsAChangeHasTaken_AreKeptOnce` went red. Reverted.

## One thing, not blocking

`column.Read` could read a plain text with one SQLite call, `raw.sqlite3_column_text(statement, at).utf8_to_string()`,
in place of `column_text` then `column_blob`. Probed and reverted: all 51 of `SqlStatementTests` pass with it, `þ\0b`
over the three encodings among them. `written.cs` would keep `Text`. **The speed gain is not measured**; it may win back
some of the fix's cost. Take it with the next change there, if the bench shows it.

## Bench

planghost, i5-11300H, `DOTNET_TieredPGO=0`, load 1.87 (db), 2.69 (birth, request).

- **db:** as the coder's row. Time within noise, bytes the same. `csv` 17.6 ms (earlier run 2 rows: 20.7 to 22.9).
- **All rows:** 167 to 170 ms since the fix, 156 to 159 before. SQLite alone moves 91 to 96 in the same rows, so the
  size, about 10 ms, is rough. The reason is the coder's: one more call for each text.
- **Birth and request:** root birth 2160 KB (v6 2165), sub request 215 KB, root request 3620 KB (v6 3616, the coder's
  first run 2 row 3625). Against run 1 (2138, 3590) the root numbers are as v6 explained.

## Still for the architect (from v6)

- A `decimal` is saved as an 8-byte fraction, so past 15 digits it isn't exact. A developer sees it, with money.
- A later step's `timeout` that fires while rows are read ends that table for good.
