# db-stage1 — builder summary

**Version:** v9 (run 5 of stage 1, `architect/plan/brief-run-5.md`, the Builder part). Earlier runs: v1 to v8, in their
folders and git history.

## v11: after codeanalyzer v16 (74d605da5)

Nothing for the builder: the fix is C# (plang's new id is bound as a number again). No teaching, goal or `.pr` changed
(`coder/v17/gate-tests.md`: plang 572 pass, 0 fail). Nothing was rebuilt or rerun.

## v10: after codeanalyzer v15 (a1e3c65b8)

Nothing for the builder. The coder's fix stops a step whose `Field` has a name the SQL lacks (`FieldUnread`); no
teaching, goal or `.pr` changed, and the built goals pass under it (`coder/v16/gate-tests.md`: plang 572 pass, 0 fail).
Nothing was rebuilt or rerun.

## What this is

Run 5 gives a program's database `update`, `delete`, `upsert`, `query`, `execute`, `alter` and `drop`, and lets `insert`,
`update` and `upsert` take a whole list or a form. The builder's part is to build thirteen plang tests in
`test/plan/db/` and give `ContainsInWords` a step that looks for `Apple`.

## What was done

- **All thirteen are built and pass**, and `ContainsInWords` with its new step. `.pr` files committed.
- **First build: 191 of 192 steps right, no wrong action of the ten, no retry.** The miss: `name=title` in a list insert
  became a column `title`.
- **Teaching:** the `Field` note of `insert`, `update` and `upsert` (`os/system/modules/db/*.notes.md`). The direction
  stood in `say:`, which the writer isn't sent. `v9/result.md` has the measuring.
- With the final teaching all 192 steps built right, and run 4's eight tests rebuild with the same actions.
- `plang --test`: 572 pass, 0 fail, 9 stale (later runs), 1 skipped. Decider fixtures green, no pin moved.
  `ModulePageTests` has its one old red. The C# suite wasn't run again.

```plang
- insert %products% into products, name=title, price, store=%store.id%
```
```
db.insert(Sql="insert into products(id, name, price, store) values (@id, @name, @price, @store)",
          Row=%products%, Field={name: "title", price: "price"}, Value={store: %store.id%})
```

## Worth knowing

- **A wrong column builds without a word** and fails only when run. Run 6's check of the SQL would catch it for a table
  the build knows.
- A rule put in a note's `say:` part never reaches the writer. That is the design; it is easy to miss when writing one.
- Only one step of the thirteen is in Icelandic, and it was in a throwaway goal. The insert example is `ListAndForm`'s
  own step.

## What's left

Nothing for the builder in run 5. Next: codeanalyzer, security and tester.
