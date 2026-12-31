# db-stage1, builder

**Version:** v17 (run 12). Detail in `v17/result.md`. **Verdict: `question`.**

## What this is
Three small things before the merge: the index test built, what a transaction step builds as, and `in the database`
under `set data source`.

## What was done
- Built `test/plan/db/module/db/setup/AnIndexIsUsed` (test, its app's two goals) and `plan/db/start.goal`.
  `plan/db` 46/46.
- `in the database`: 30/30 steps with no `Source`.
- Transactions, measured only: `begin transaction` in English stops the build. `byrjaðu færslu` (`output.write`),
  `byrjaðu færslu á data` (`db.set data`) and `insert %order% into orders, in a transaction` in both languages
  (a plain `db.insert`) build and run with no word, 5/5 each.

## Open
- **For the architect, before the merge:** should a step that asks for a transaction be refused until stage 3?
- `test/.data`'s saved llm and decider settings answer `SettingsUnreadable (Signature verification failed)`, so
  nothing builds in `test/` with the saved keys. Likely signed before the runtime2 merge; not verified.
- For the backlog (C#): `write to %x%` alone passes the build checks when no reading action was offered.

## Code example
```plang
- insert %order% into orders, in a transaction   / db.insert, no word: there is no transaction
- begin transaction                              / stops: "does not parse"
- select * from orders in the database           / no Source: the step's set data source holds
```
