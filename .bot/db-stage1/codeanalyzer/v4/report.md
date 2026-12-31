# codeanalyzer v4 — db-stage1 run 1, round 4 (tests only)

**Verdict: FAIL.** Judged `ac3ba128f`. Next: coder (three test rows), then the tester. No production code needs to change.

Patterns: one question, one answer, on the element (each list says what its action may do; a test pins each refusal).

`git diff a9b0eaef1..ac3ba128f` outside `.bot/` is four test files, 187 added lines. No production line.

## `Modules/App/Modules/db/SqlAllowListTests.cs`: NEEDS WORK

The settings test and the two action tables check what they say. But three refusals can be broken with no red test. I
broke all three at once in the source and `SqlAllowListTests` kept the same 24 reds, all "Not implemented" stubs:

| Break | What it lets through | Row that catches it, in `WhatAnActionIsNotFor_ItsListRefuses` |
|---|---|---|
| `allow/create.cs`: `SQLITE_CREATE_TRIGGER` allowed | `create` makes a trigger | `("create", "create trigger t after insert on users begin select 1; end", "create the trigger t")` |
| `allow/create.cs`: `SQLITE_SELECT` allowed | `create table … as select` copies rows under an action that may not read them out | `("create", "create table copy as select name from users", "select")` |
| `allow/act/this.cs:12`: the `sqlite_temp` half of `IsMain` dropped | `select count(*) from sqlite_temp_master` | `("select", "select count(*) from sqlite_temp_master", "read sqlite_temp_master")` |

The three rows were tried: green on the code as it is, each red with the source broken. All reverted.

The coder's summary states the first two as decided behaviour of `create`, and security saw them refused. The stubs of
runs 2 and 3 cover triggers and views under `query` and `execute` only. The third half of `IsMain` looks dead under the
new tests, but isn't: the existing row `select name from sqlite_temp_master` gets `temp` as the database name, so only
a read of no column reaches that half.

This is the same kind of gap as the tester's finding 2 (allow lists unguarded), so I don't call it polish.

## `TableTypeTests.cs`: CLEAN, one nit

`:147` `using var untouched = new MemoryStream()`: a creative name (named for the moment it is used in). `stream`.

## `TableStepTests.cs`, `KeptFileTests.cs`: CLEAN

## Tracked, not new: `select` counts a temp table's rows

Security v3 finding 2 (low, latent, to be fixed with events). I didn't see it in v1 to v3. A probe confirms it:

```
select count(*) from hidden      RAN         [read 'hidden' '' db=null  yes]
select 1 from hidden             RAN         [read 'hidden' '' db=null  yes]
select a from hidden             SqlRefused  [read 'hidden' 'a' db=temp NO]
select count(*) from users       RAN         [read 'users' '' db=null  yes]
```

The last line matters for the fix: the program's own table gets no database name either, so refusing "none" is not an
option. Also for stage 3: with a second database attached, `count(*)` from an unqualified table there would read as
main the same way (from the same rule in the code; not run).

## Shape smells on the diff

glued name, naked collection, middleman, cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off,
stray helper, broken seal, opened box, clr leak, late stamp, envelope, fork, eager placement, second answer,
verb+noun: no. creative name: yes, the nit above. No runtime code for tests: none (the handle is reached by reflection
in the test).

## Tests (planghost)

| class | result on `ac3ba128f` |
|---|---|
| SqlAllowListTests | 67, 24 red (all "Not implemented", runs 2 and 3) |
| TableTypeTests | 33/33 |
| TableStepTests | 30/30 |
| KeptFileTests | 142/142 |

Not run: the full sweep and `plang --test` (the coder's gate on `ce89c75da`; later commits touch only `.bot/`). No bench:
tests only.
