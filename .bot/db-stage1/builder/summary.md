# db-stage1 — builder summary

**Version:** v3 (run 3 of stage 1, `architect/plan/brief-run-3.md`, the Builder part). v2 covered run 1 (git history).

## What this is

The builder's part of `row`, the type of a table's row: build the coder's eight plang tests, and see to what the new
type word moved.

## What was done

- The eight goals in `test/plan/db/app/type/table/row/` are built. Every step was mapped as written on the first
  uncached answer, with quoted `"5"` kept as text and `5` as a number. One note: `add {…} to %products%` carries the
  warning `Unsure` (`list.add`, 0.99); its mapping is right.
- **Three of the goals had a wrong line**, which I fixed and rebuilt: `SetInARow`, `SetInATablesRow` and
  `SetOnATableIsRefused` ended with `!count` on `%…!column.list%`, which is a plain list, and a list has no `!count`.
  It is `.count` now:

  ```plang
  - set %columns% = %products!column.list%
  - assert %columns.count% equals 2
  ```

- **All 8 pass**, and `ACsvToo` still does. The other three table tests are stale, as before (later runs).
- The coder's two new reds: `PickListTests/AcceptTheFixture` re-pinned `pick_golden.json`. The whole diff is
  `"row": null` added to the type choices of `variable.set`'s `Type`, 25 times. `PickListTests`,
  `ConfirmTemplateTests`, `ConfirmActionTemplateTests`, `LineTwinTests` and `PickOptionTests` are green.
- No teaching, builder source or production C# changed. I did not run the whole `plang --test` or C# sweep again (the
  coder's gate is in `coder/v9/gate-tests.md`; since it, only these three goals, the eight `.pr` and the pin changed).
- Keys: nothing to set up. The ones saved in `test/.data` from run 1 built on the first try.

## For the architect

- `!count` is how a table is counted, and on a plain list it is an error (`a list has no '!count'`). The goals' own
  author wrote it on a list, so a developer may too. Not changed: it is the list's behaviour, not this run's.
- The builder can now choose `row` as a step's type (`as row`), though only a table makes a row, so anything else
  stops with `CreateItemDeclined`. In the four builds of `set %row% = %products[0]%` no type was written. I didn't probe
  other wordings.

## What's left

Nothing for the builder in run 3. Next in the chain: codeanalyzer.
