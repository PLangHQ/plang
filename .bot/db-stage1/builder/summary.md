# db-stage1 — builder summary

**Version:** v2 (run 1 of stage 1, `architect/plan/brief-run-1.md`, the Builder part)

## v2: after codeanalyzer's review and the coder's round 2

Nothing for the builder to redo (codeanalyzer v1 says the same). Since `440ef7a83` only C#, its tests and golden,
`.gitignore` (it now ignores `orders.csv`, the "Small thing" below) and the bench record changed: no `.goal`, `.pr` or
teaching. Nothing was rebuilt or rerun. The coder's gate on `df7c80b69`, the last code commit: plang 542 pass, 0 fail,
25 stale (runs 2 and 3), 1 skipped; C# 146 red, the same names as before (`coder/v2/gate-tests.md`).

## What this is

The plang test for the `table` type the coder built: a csv file is a table, a dot is a column, `!` is the table's own.

## What was done

- `test/plan/db/app/type/table/ACsvToo.test.goal` is built (`.build/acsvtoo.test.pr`). All 14 steps were right on the
  first uncached answer, `!count`, `!first`, `!last`, `!all` and `!column.list` each written as the step writes them.
  **It passes.** Nothing else in `test/plan/db/` is built (the other three table tests are stale, as planned).
- `ReadIntoIsATable.test.pr`, which the coder had committed: a rebuild gave the same bytes, and it passes.
- No teaching and no builder source changed.
- Keys, first run: `MissingLlmKey` for the TypeSafe one as expected, the OpenAI one built. `CheckKeys.goal` and its
  `.pr` are removed. The keys are in `test/.data`, which git ignores.

```plang
- assert %order!count% equals 4
- set %columns% = %order!column.list%
```

## For the architect: a table said in words (nothing changed for it)

The test spells every member out, so I also tried a throwaway goal over a csv, three uncached builds (removed after):

| the step | what the writer wrote |
|---|---|
| set %n% to the number of rows in %order% | `list.count`, right (3 of 3) |
| if %order% has more than 3 rows … | `list.count` first (2 of 3); once `%order% > 3`, wrong |
| write out the first order | `list.first` (3 of 3) |
| write out the last order | `list.last` (2 of 3); once the whole table |
| write out the names of the columns in %order% | **the whole table (3 of 3)** |
| write out the product of the third row | `%order[2].product%` once; twice the whole table |
| foreach %order%, call ShowOrder item=%row% | right (3 of 3) |

- The writer doesn't know `!column`. **Teaching it "where the table type is described" would not reach it:** the prompt's
  types are only those of the listed actions' properties (`properties.template`), and no action takes a `table`. The
  build doesn't know either that `%order%` holds one (no `=> types:` after a csv read).
- To teach it, the prompt would have to carry it another way: a line in an action's notes (which one is not obvious,
  `output.write` and `variable.set` take anything), or the build knowing a read's type and the template showing that
  type's members. The second is a design change. I'd leave it until a developer's step needs it, or take it with run 3,
  where the build knows tables and columns.
- I didn't compare with a plain list, so whether the "last order" and "third row" misses are a table's or any list's is
  not known.

## Small thing

`ACsvToo` writes `orders.csv` beside itself when it runs, and git doesn't ignore it: a `plang --test` leaves it
untracked.

## What's left

Nothing for the builder in run 1. Runs 2 and 3 bring the rest of `test/plan/db/`.
