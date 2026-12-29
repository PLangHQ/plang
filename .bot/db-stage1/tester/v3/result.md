# tester v3, db-stage1 run 1, on 28c9a0c59: FAIL (tests only)

## What holds
- The three named `SqlAllowListTests`, the coder's own tests and the changed old tests check what their comments say. No stub's name or comment was changed.
- `ACsvToo.test.pr` matches its steps. It and `ReadIntoIsATable` pass.
- `surface_golden.txt` moved only for `table` and `column`.
- The pool list allowing everything goes red (`AConnectionInThePool`).

## Findings
Full text in `../../test-report.json`.

1. **major** Connection settings unguarded: extensions on, trusted_schema on, no value limit, all 7 real tests green.
2. **major** Allow lists unguarded: select reads temp, create inserts anywhere, query has no pragmas, load_extension is plain.
3. **major** A list joining a table is unchecked by any test (`Admit(list)`).
4. **major** `!column` alone and `!random` unguarded in run 1.
5. minor: a column of a table with no rows.
6. minor: `!count` on a file that can't be read.
7. minor: no `coder/baseline-failures.txt`.

## Method
Two batches of seven mutations (SQLite: `SqlAllowListTests`; table: the whole C# suite), each batch applied together and then reverted. A batch that stays green means no test saw any of its breaks. With the table batch in, the C# reds were 146, the names and counts in `coder/v1/gate-tests.md`.

Attach limit, fkey, defensive and the list left on after a run were not mutated: their assertions were read and look right.

## Not run
Coverage, and a second full run of the committed code.
