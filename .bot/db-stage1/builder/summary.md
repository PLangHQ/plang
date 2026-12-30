# db-stage1 — builder summary

**Version:** v4 (run 4 of stage 1, `architect/plan/brief-run-4.md`, the Builder part). **Blocked**, see
`v4/verdict.json` (status `question`). v3 covered run 3 (git history).

## What this is

Run 4 gives a program a database (`Setup`, `db.create`, `db.insert`, `db.select`). The builder's part is to build the
nine plang tests in `test/plan/db/module/db/`.

## What was done

- **The nine tests are not built.** The build check (`step.Cover`) refuses every `Sql` the builder writes, since it
  isn't the step's words, and it wants the `1` of `return 1` in the answer. `v4/result.md` has the trace.
- **Teaching, committed:** with `return 1` the SQL also ends with `limit 1`, which answers the second.
  `PickListTests`, `ConfirmTemplateTests`, `ConfirmActionTemplateTests`, `LineTwinTests` and `PickOptionTests` are
  green with no pin moved. `ModulePageTests` has its one red from before the run.
- **The first needs C#:** `[Implied]` on `Sql` of the three actions. Tried and reverted: with it, all 94 steps built on
  the first answer and all 9 tests passed. So the coder's runtime ran right from built goals.

```plang
- select * from users where id=%id%, return 1, write to %user%
```
```
db.select(Sql="select * from users where id = @id limit 1", Value={id: %id%}, One=true)
```

- No `.pr` is committed, so the two new goals are still stale, as in the coder's gate. No production C# changed.

## What to do next

Once `[Implied]` is in: `./dev.sh build`, build the nine (each `X.test.goal` and the goals in `x/`), run
`plang --test --test.list=plan/db/module/db`, and commit the `.pr` files.
