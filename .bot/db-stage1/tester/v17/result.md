# tester v17: run 5 of stage 1. PASS, two minor gaps

Judged e7d62bc44, on planghost.

## Runs

| What | Result |
|---|---|
| db C# tests (`PLang.Tests.App.Modules.db`) | 542, 91 red, all `Not implemented` stubs for later runs |
| `plang --test --test.list=plan/db` | 40: 31 pass, 0 fail, 9 stale (later runs) |
| Whole suite | not rerun. Coder's gate on 74d605da5 (`coder/v17/gate-tests.md`): 92 red, plang 572 pass, 0 fail |

One red name isn't in `baseline-failures.txt`: `SqlThatReachesPastTheDatabase_IsRefusedByTheBuild`. It is the build's half of
test 19, split out as a stub for run 6 and said so in `coder/v15/gate-tests.md`. Not a regression.

## Broken on purpose (all reverted, tree clean)

Each went red in a test of its own:

- allow lists: an `update` under `delete`; an `update` statement under `upsert`; `table_list` in `query`; another schema's
  pragma;
- `update`: `Optional` ignored; the words about an unread list left out; a list's count taken as its number of rows;
- `upsert`: SQL that answers no `id` taken; the new id answered for a row that was there;
- rows: a row with no fields taken; `Row` with no `Field`; a name in both `Field` and `Value`; a `!` field path; the missing
  fields not named; the row's number off; a list of one answering one id; a list as a column's value refused;
- transaction: none for a list; a cancel not looked for between rows; the database made before the list is read;
- lists: one read list counting for all;
- `alter` and `drop`: any failing `alter` answering a warning; foreign keys left on in a `drop`.

Left green, and fine:

- `snowflake()` without `SQLITE_DIRECTONLY`: `trusted_schema=0` refuses it in a view and a trigger too.
- A connection that stays unkeyed is kept (`IsWhole` always true): reachable only if SQLite refuses the setting.
- `Row` holding null without its own check: it is still refused, as `RowRefused`.

## Findings (both minor)

1. **A self-pointing table (point 19, "another table").** In `schema/this.cs` `Pointing`, take out
   `and m.name <> @name`: no test goes red. Dropping `category(parent references category)` would then warn that `category`
   still points to the table that is gone. One case in `SetupChangeTests` closes it (coder).
2. **Two answers the brief shows have no plang test.** `insert %products% … write to %ids%` and `insert %form% into users …
   write to %id%`: the steps in `ListAndForm` have no `write to`. C# covers the answers
   (`AListOfOne_AnswersAList_AndAForm_OneId`, the list-order tests); nothing shows the builder writes them from words. A step
   and an assert each, when `ListAndForm` is next built (builder).

## Plang tests

The `.pr` steps of the run's goals match their words: the right action of the ten, `Row`/`Field`/`Value`/`Optional` as
said. The asserts check rows and values, not only success.

## Coverage

`coverage.json`: the db tests alone, over the run's C#. Nearly every line. The one larger hole is in `statement/this.cs`:
numbers, times, bytes and nested rows inside a list bound as json (lines 236 to 262), and `SqlTooLong` (166 to 168).

## Process

The session entry in `report.json` was written at the end, not at the start.
