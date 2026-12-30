# db-stage1: codeanalyzer summary

**Version:** v22 (run 7, data sources in a running program, after v21). **Verdict: PASS, security then tester next.** Code
`4e8c00e37` (production `28f5741fd`). Report: `v22/report.md`.

## What this is

A program has more than one database: `create data source` says what one is, `set data source` picks it along the call
stack, and a user's database is made and set up by the first write to it.

## What was done

v21's blocking finding (a before-event deciding which database the step writes to) is fixed. A retry now works the name
out again; that replaces my v21 advice, which was wrong. Both new guards go red when broken. Bench `db` part: no change.

- Small: the catch at `source/list:194` takes every `AppException`; an earlier try's item stays when a retry can't tell its
  name.
- For the architect: the third thing on a frame, the before-event and retry rules, `Setup` once per app, and a written
  reason for +24 KB per root request and +2 us on a `data` step.

## Code example

```
/ %user% is user 1; an event before each step only logs
- set %user% = %other%, insert into orders in data source users/%user.id%    -> the row in users/2, the log in users/1
```

## Next

Security (brief-run-7), then the tester. Architect: the list above.
