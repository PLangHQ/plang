# db-stage1 — builder summary

**Version:** v5 (run 4 of stage 1, `architect/plan/brief-run-4.md`, "The second round"). v4 was the first try, blocked
on a question (`v4/result.md`); v3 covered run 3 (git history).

## What this is

Run 4 gives a program a database (`Setup`, `db.create`, `db.insert`, `db.select`). The builder's part is to build the
nine plang tests in `test/plan/db/module/db/`.

## What was done

- **The nine tests are built and pass**, `.pr` files committed. All 94 steps (38 of them `db`) were right on the first
  uncached answer, with no retry. One build, English only.
- The coder's `[Implied]` on `Sql` (127) is what v4 asked for, and no other change was needed.
- **Teaching:** `os/system/modules/db/select.notes.md` now says why `limit 1` goes with `One`: the database looks for
  one row only (128). All 7 `return 1` steps have `One=true` and `limit 1`.
- `plang --test`: 559 pass, 0 fail, 18 stale (later runs), 1 skipped. The five decider fixtures are green with no pin
  moved. `ModulePageTests` has its one red from before the run. The C# suite wasn't run again.

```plang
- select * from users where id=%id%, return 1, write to %user%
```
```
db.select(Sql="select * from users where id = @id limit 1", Value={id: %id%}, One=true)
```

## Worth knowing

- `set %!db.setting.synchronous% = "full"` carries the decider's `Unsure` warning (`variable.set`, 0.68) in its `.pr`.
  The mapping is right.
- Some teaching examples are nearly the tests' own steps (the `users` create, the select by id), so 94 of 94 says less
  about new wording than it seems. Icelandic wasn't tried; `WordsBecomeSql` waits for run 6.
- `select.notes.md` says `limit 1` for every `One` (also "the first one"); only `return 1` is built by a test.

## What's left

Nothing for the builder in run 4. Next: codeanalyzer, security and tester.
