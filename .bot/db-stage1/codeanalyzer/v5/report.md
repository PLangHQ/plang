# codeanalyzer v5 — db-stage1 run 1, round 5 (tests only)

**Verdict: PASS.** Judged `4567f81df`. Next: the tester.

Patterns: one question, one answer, on the element (each list says what its action may do; the tests ask the list itself).

## Production code: unchanged since v3

`git diff ef2e939bd..HEAD -- PLang PLang.Generators os test` is empty. Round 3 (`or` through `list.Of`, internal) stands
as passed in v3: nobody else builds some of a list's rows beside `Of`.

## `SqlAllowListTests.cs`: CLEAN

- The three rows v4 asked for are in `WhatAnActionIsNotFor_ItsListRefuses`.
- `AList_AllowsWhatItNames_AndNothingElse` asks each list about codes 0 to 63 and writes out what is allowed. It does
  what its comment says.
- Broken at once: `create` allowing a trigger, a select and an alter, and the `sqlite_temp` half of `act.IsMain`. Red:
  the three rows, and six of the new test. Only the new test catches the alter. Reverted.

## `TableTypeTests.cs`: CLEAN

`untouched` is `stream`.

## One thing no test catches (not blocking)

The new test sweeps codes, with one name (`users`) and one function (`upper`). So for the pragmas it never asks which
names `query` allows: I added `"journal_mode"` to `query.Describes` and no test went red for it. The code is right
today (seven describing pragmas, each with a success row; `foreign_keys` refused), and widening takes a deliberate edit
of that list. Runs 2 and 3's stubs will pin `writable_schema` and `database_list`. To close it for every name: in run 2,
ask `query` about each name in SQLite's `pragma pragma_list` and write out the seven it allows (not tried).

## Smells

On the diff (tests only): creative name, glued name, stray helper, second answer, verb+noun and the rest: no. No runtime
code for tests.

## Tests (planghost, clean source)

| class | result |
|---|---|
| SqlAllowListTests | 82, 24 red (all "Not implemented", runs 2 and 3) |
| TableTypeTests | 33/33 |
| TableStepTests | 30/30 |
| Surface | 3/3 |

Not run: the full sweep and `plang --test` (the coder's gate on `f48bd6aa9`; later commits touch only `.bot/`). No bench:
tests only.
