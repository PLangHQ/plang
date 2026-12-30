# db-stage1: codeanalyzer summary

**Version:** v20 (run 7, data sources in a running program). **Verdict: FAIL, coder next.** Code `fc918dceb`.
Report: `v20/report.md`.

## What this is

A program has more than one database: `create data source` says what one is, `set data source` picks it along the call
stack, and a user's database is made and set up by the first write to it.

## What was done

1. An event's goal reads the step's data source name again, so after `%user.id%` changes it writes into the other user's
   database. Run. Fix: resolve once per step run and keep it on the step's frame (needs the architect's yes).
2. `Setup` fails at every start after the first when a step's data source name has a variable set by an earlier Setup step.
   Run. The architect chooses; I'd refuse the variable there.
3. A step on `data` is about 3 us (8% on select one) slower than run 6, in three A B A B pairs.
- Smaller: two readings of a step's data source, a per-step rebuild for a name said in the step, a few line-level things.
- Bench: `request` is inside its band; the first rows for a user's database are in `Tools/Bench/record.md`.

## Code example

```
- insert into orders ... in data source users/%user.id%     (user 1; %user% changes before the event)
event after the step: - insert into log ...                 -> lands in users/2
```

## Next

Architect: findings 1 and 2 (and 6, a data source can't be widened or removed). Then coder. At re-review: bench `db`
A B A B.
