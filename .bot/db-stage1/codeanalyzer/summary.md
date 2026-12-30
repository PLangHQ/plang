# db-stage1: codeanalyzer summary

**Version:** v23 (run 7, data sources in a running program, after security v11). **Status: question for Ingi.** Code
`24be478b6` (production `e3472c457`). Report: `v23/report.md`.

## What this is

A program has more than one database: `create data source` says what one is, `set data source` picks it along the call
stack, and a user's database is made and set up by the first write to it. Security v11 found that a cached `select` gave
one user another's rows: the key of a kept answer didn't know the data source.

## What was done (the review)

The coder's fix holds: `action.Fingerprint` adds the data source the action is on. `DataSourceStackTests` 38/38, each new
guard red when broken, bench `db` part unmoved.

- **Open, needs Ingi:** `call Read, cache`, where `Read` itself picks `users/%user.id%`, still answers user 2 with user
  1's rows (run). Choices in `verdict.json`.
- Small, not blocking: `Part` answers "no data source" on any error (`source/list:196`); it works out which data source an
  action says a second time (`:191`); core `Fingerprint` asks the db module by name.

## Code example

```
Start:  call Read, cache 5 minutes          <- the key is made here
Read:   set data source users/%user.id%     <- the database is picked here, too late for the key
```

## Next

The answer to the question; the coder if it changes anything, then security (brief-run-7) and the tester.
