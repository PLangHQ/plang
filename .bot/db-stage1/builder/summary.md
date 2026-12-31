# db-stage1, builder

**Version:** v18 (the end of run 12). Detail in `v18/result.md`.

## What this is
Until stage 3, a step that asks for a transaction has to stop the build, not save each row by itself in silence.

## What was done
- `os/system/modules/db/execute.examples.md`: `begin transaction`, and a transaction beside an update.
- `os/system/modules/db/module.notes.md`: such a step holds `db.execute(Sql="begin transaction")` first, and keeps it
  when refused. The coder's C# refuses it: "There are no transactions yet…".
- `pick_golden.json` re-pinned: two new example steps in the decider's first prompt.
- Measured: five of six steps stop 5/5; 50/50 ordinary writes unaffected.

## Open
- `settu %order% inn í orders, í færslu` stops only 3/5: the decider doesn't list `db.execute` for it (point 6).
- `test/.data`'s saved llm and decider settings answer `SettingsUnreadable (Signature verification failed)`. Likely
  signed before the runtime2 merge; not verified.
- For the backlog (C#): `write to %x%` alone passes the build checks when no reading action was offered.

## Code example
```plang
- begin transaction                                / stops: "There are no transactions yet…"
- insert %order% into orders, in a transaction     / db.execute("begin transaction"); db.insert(…): stops
```
