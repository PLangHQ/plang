# db-stage1: codeanalyzer summary

**Version:** v21 (run 7, data sources in a running program, after v20). **Verdict: FAIL, coder next.** Code `24be3a3cb`.
Report: `v21/report.md`.

## What this is

A program has more than one database: `create data source` says what one is, `set data source` picks it along the call
stack, and a user's database is made and set up by the first write to it.

## What was done

v20's two bugs (an event after a step writing for another user; `Setup` failing from the second start) are fixed.

1. **Blocking:** a before-event resolves the step's data source name before the step runs and the step takes that answer. A
   step that sets the variable and then writes, with any logging event bound before it, writes into the earlier user's
   database. Run. The idea was mine (v20). Fix: only the action lays the answer; an event reads it, or resolves for itself
   and stores nothing.
- For the architect: a retried step keeps its first database; a `Setup` step with a variable in its name now runs once per
  app; the third thing on a frame; 2 us on a `data` step to accept.
- For the coder: root request +24 KB over run 6 (band ±3), unexplained.

## Code example

```
/ %user% is user 1; an event before each step only logs
- set %user% = %other%, insert into orders in data source users/%user.id%    -> lands in users/1
```

## Next

Architect: what a before-event is on. Then coder. At re-review: the table in finding 1, and root request KB.
